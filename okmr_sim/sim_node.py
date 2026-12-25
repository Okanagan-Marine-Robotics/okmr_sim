#!/usr/bin/env python3

import threading
import time

import rclpy
from geometry_msgs.msg import Vector3
from nav_msgs.msg import Odometry
from okmr_msgs.msg import Dvl, MotorThrust
from rclpy.node import Node
from rclpy.qos import QoSProfile, ReliabilityPolicy
from sensor_msgs.msg import FluidPressure, Imu

from okmr_sim.dvl_assembler import flat_floor_beam_distances, pressure_dbar
from okmr_sim.frame_conversions import body_flu_to_optical
from okmr_sim.ground_truth import (
    unity_body_angular_to_flu,
    unity_body_linear_to_flu,
    unity_quaternion_to_ros,
    unity_world_to_ros_position,
)
from okmr_sim.grpc_server import create_grpc_server
from okmr_sim.motor_thrust import validate_thrust_values, zero_thrust


class UnitySim(Node):
    def __init__(self):
        super().__init__("okmr_sim")
        self.declare_parameter("grpc_bind_address", "0.0.0.0")
        self.declare_parameter("grpc_port", 30052)
        self.declare_parameter("vehicle_name", "ogopogo")
        self.declare_parameter("remote_control_rate_hz", 50.0)
        self.declare_parameter("command_timeout_s", 1.0)
        self.declare_parameter("pool_floor_depth_m", 3.0)
        self.declare_parameter("water_temperature_c", 15.0)
        self.declare_parameter("speed_of_sound_m_s", 1480.0)
        self.declare_parameter("battery_voltage_v", 16.0)

        self._grpc_bind_address = self.get_parameter("grpc_bind_address").value
        self._grpc_port = int(self.get_parameter("grpc_port").value)
        self._remote_rate_hz = float(self.get_parameter("remote_control_rate_hz").value)
        self._command_timeout_s = float(self.get_parameter("command_timeout_s").value)
        self._pool_floor_depth_m = float(self.get_parameter("pool_floor_depth_m").value)
        self._water_temperature_c = float(self.get_parameter("water_temperature_c").value)
        self._speed_of_sound_m_s = float(self.get_parameter("speed_of_sound_m_s").value)
        self._battery_voltage_v = float(self.get_parameter("battery_voltage_v").value)

        imu_qos = QoSProfile(depth=10, reliability=ReliabilityPolicy.BEST_EFFORT)
        self._imu_pub = self.create_publisher(Imu, "/ogopogo/front/imu", imu_qos)
        self._dvl_pub = self.create_publisher(Dvl, "/dvl", 10)
        self._ground_truth_pub = self.create_publisher(Odometry, "/okmr_sim/ground_truth", 10)
        self.create_subscription(MotorThrust, "/motor_thrust", self._on_thrust, 10)

        self._command_lock = threading.Lock()
        self._forces = zero_thrust()
        self._last_command_time = None
        self._depth_lock = threading.Lock()
        self._depth_m = 0.0
        self._ground_truth_lock = threading.Lock()
        self._ground_truth_pose = None
        self._ground_truth_twist = None

        self._grpc_server = create_grpc_server(
            self._grpc_bind_address,
            self._grpc_port,
            self._current_forces,
            self._handle_imu,
            self._handle_depth,
            self._handle_dvl,
            self._remote_rate_hz,
            pose_callback=self._handle_ground_truth_pose,
        )
        self._grpc_server.start()
        self.get_logger().info(
            f"Unity simulator gRPC server listening on {self._grpc_bind_address}:{self._grpc_port}"
        )

    def stop(self):
        if self._grpc_server is not None:
            self._grpc_server.stop(grace=1.0)
            self._grpc_server = None

    def _on_thrust(self, msg):
        try:
            forces = validate_thrust_values(msg.thrust)
        except ValueError as exc:
            self.get_logger().error(str(exc))
            return
        with self._command_lock:
            self._forces = forces
            self._last_command_time = time.monotonic()

    def _current_forces(self):
        with self._command_lock:
            if self._last_command_time is None:
                return zero_thrust()
            if time.monotonic() - self._last_command_time > self._command_timeout_s:
                return zero_thrust()
            return list(self._forces)

    def _handle_imu(self, request):
        data = request.data
        stamp = self.get_clock().now().to_msg()

        accel = body_flu_to_optical(
            data.linearAcceleration.x,
            data.linearAcceleration.y,
            data.linearAcceleration.z,
        )
        gyro = body_flu_to_optical(
            data.angularVelocity.x,
            data.angularVelocity.y,
            data.angularVelocity.z,
        )

        msg = Imu()
        msg.header.stamp = stamp
        msg.header.frame_id = "front_imu_optical_frame"
        msg.orientation_covariance[0] = -1.0
        msg.linear_acceleration.x = accel[0]
        msg.linear_acceleration.y = accel[1]
        msg.linear_acceleration.z = accel[2]
        msg.angular_velocity.x = gyro[0]
        msg.angular_velocity.y = gyro[1]
        msg.angular_velocity.z = gyro[2]

        variance = 0.005 * 0.005
        msg.linear_acceleration_covariance[0] = variance
        msg.linear_acceleration_covariance[4] = variance
        msg.linear_acceleration_covariance[8] = variance
        msg.angular_velocity_covariance[0] = variance
        msg.angular_velocity_covariance[4] = variance
        msg.angular_velocity_covariance[8] = variance
        self._imu_pub.publish(msg)

    def _handle_depth(self, request):
        depth = float(request.data.pose.pose.position.z)
        with self._depth_lock:
            self._depth_m = max(0.0, depth)

    def _current_depth(self):
        with self._depth_lock:
            return self._depth_m

    def _handle_dvl(self, request):
        if request.address == "ogopogo/ground_truth_twist":
            self._handle_ground_truth_twist(request)
            return

        stamp = self.get_clock().now().to_msg()
        linear = request.data.twist.twist.linear
        depth = self._current_depth()

        msg = Dvl()
        msg.header.stamp = stamp
        msg.header.frame_id = "dvl"
        msg.velocity = Vector3(x=float(linear.x), y=float(linear.y), z=float(linear.z))
        msg.water_temperature = self._water_temperature_c

        pressure = FluidPressure()
        pressure.header.stamp = stamp
        pressure.header.frame_id = "dvl"
        pressure.fluid_pressure = float(pressure_dbar(depth))
        pressure.variance = 0.001 * 0.001
        msg.pressure = pressure

        msg.figure_of_merit = 0.0
        msg.beam_distances = flat_floor_beam_distances(depth, self._pool_floor_depth_m)
        msg.battery_voltage = self._battery_voltage_v
        msg.speed_of_sound = self._speed_of_sound_m_s
        msg.status = 0x000FFFFF
        self._dvl_pub.publish(msg)

    def _handle_ground_truth_pose(self, request):
        pose = request.data.pose.pose
        with self._ground_truth_lock:
            self._ground_truth_pose = pose
            twist = self._ground_truth_twist
        self._publish_ground_truth(pose, twist)

    def _handle_ground_truth_twist(self, request):
        with self._ground_truth_lock:
            self._ground_truth_twist = request.data.twist.twist

    def _publish_ground_truth(self, pose, twist):
        if pose is None:
            return

        position = unity_world_to_ros_position(
            pose.position.x,
            pose.position.y,
            pose.position.z,
        )
        orientation = unity_quaternion_to_ros(
            pose.orientation.x,
            pose.orientation.y,
            pose.orientation.z,
            pose.orientation.w,
        )

        msg = Odometry()
        msg.header.stamp = self.get_clock().now().to_msg()
        msg.header.frame_id = "map"
        msg.child_frame_id = "base_link"
        msg.pose.pose.position.x = position[0]
        msg.pose.pose.position.y = position[1]
        msg.pose.pose.position.z = position[2]
        msg.pose.pose.orientation.x = orientation[0]
        msg.pose.pose.orientation.y = orientation[1]
        msg.pose.pose.orientation.z = orientation[2]
        msg.pose.pose.orientation.w = orientation[3]

        if twist is not None:
            linear = unity_body_linear_to_flu(
                twist.linear.x,
                twist.linear.y,
                twist.linear.z,
            )
            angular = unity_body_angular_to_flu(
                twist.angular.x,
                twist.angular.y,
                twist.angular.z,
            )
            msg.twist.twist.linear.x = linear[0]
            msg.twist.twist.linear.y = linear[1]
            msg.twist.twist.linear.z = linear[2]
            msg.twist.twist.angular.x = angular[0]
            msg.twist.twist.angular.y = angular[1]
            msg.twist.twist.angular.z = angular[2]

        self._ground_truth_pub.publish(msg)


def main(args=None):
    rclpy.init(args=args)
    node = UnitySim()
    try:
        rclpy.spin(node)
    finally:
        node.stop()
        node.destroy_node()
        rclpy.shutdown()


if __name__ == "__main__":
    main()
