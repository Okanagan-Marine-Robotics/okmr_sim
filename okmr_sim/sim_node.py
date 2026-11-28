#!/usr/bin/env python3

import json
import math
import os
import threading
import time

import numpy as np
import rclpy
from ament_index_python.packages import get_package_share_directory
from geometry_msgs.msg import Vector3
from okmr_msgs.msg import Dvl, MotorThrust
from rclpy.node import Node
from rclpy.qos import QoSProfile, ReliabilityPolicy
from sensor_msgs.msg import CameraInfo, FluidPressure, Image, Imu

from okmr_sim.transforms import (
    color_bgr,
    depth_m_from_position_z,
    depth_meters,
    finite_beams,
    frd_to_optical,
    hovering_auv_forces,
    pressure_dbar,
)

COMMAND_TIMEOUT_S = 1.0
HORIZONTAL_FOV_DEG = 80.0


def load_scenario(scenario_name):
    path = scenario_name
    if not os.path.isabs(path):
        path = os.path.join(
            get_package_share_directory("okmr_sim"), "scenarios", scenario_name
        )
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle), path


def sensor_hz(scenario, sensor_name, default):
    for agent in scenario.get("agents", []):
        for sensor in agent.get("sensors", []):
            if sensor.get("sensor_name") == sensor_name:
                return float(sensor.get("Hz", default))
    return float(default)


def sensor_sample(state, agent_name, sensor_name):
    payload = state
    if isinstance(payload, dict) and isinstance(payload.get(agent_name), dict):
        payload = payload[agent_name]
    if not isinstance(payload, dict) or sensor_name not in payload:
        return None
    return np.asarray(payload[sensor_name])


def camera_info(width, height, frame_id, stamp, fov_deg=HORIZONTAL_FOV_DEG):
    info = CameraInfo()
    info.header.stamp = stamp
    info.header.frame_id = frame_id
    info.width = int(width)
    info.height = int(height)
    hfov = math.radians(fov_deg)
    fx = (width / 2.0) / math.tan(hfov / 2.0)
    vfov = 2.0 * math.atan(math.tan(hfov / 2.0) * (height / float(width)))
    fy = (height / 2.0) / math.tan(vfov / 2.0)
    cx = width / 2.0
    cy = height / 2.0
    info.k = [fx, 0.0, cx, 0.0, fy, cy, 0.0, 0.0, 1.0]
    info.p = [fx, 0.0, cx, 0.0, 0.0, fy, cy, 0.0, 0.0, 0.0, 1.0, 0.0]
    info.r = [1.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 1.0]
    info.distortion_model = "plumb_bob"
    info.d = [0.0, 0.0, 0.0, 0.0, 0.0]
    return info


class HoloOceanSim(Node):
    def __init__(self):
        super().__init__("okmr_sim")
        self.declare_parameter("scenario", "simple_underwater.json")
        self.declare_parameter("show_viewport", True)

        scenario_name = self.get_parameter("scenario").get_parameter_value().string_value
        self._show_viewport = (
            self.get_parameter("show_viewport").get_parameter_value().bool_value
        )
        self._scenario, self._scenario_path = load_scenario(scenario_name)
        self._agent_name = self._scenario["agents"][0]["agent_name"]
        self._rates = {
            "IMU": sensor_hz(self._scenario, "IMU", 200),
            "DVL": sensor_hz(self._scenario, "DVL", 8),
            "Depth": sensor_hz(self._scenario, "Depth", 8),
            "FrontColor": sensor_hz(self._scenario, "FrontColor", 15),
            "FrontDepth": sensor_hz(self._scenario, "FrontDepth", 15),
            "BottomColor": sensor_hz(self._scenario, "BottomColor", 15),
            "BottomDepth": sensor_hz(self._scenario, "BottomDepth", 15),
        }

        imu_qos = QoSProfile(depth=10, reliability=ReliabilityPolicy.BEST_EFFORT)
        self._imu_pub = self.create_publisher(Imu, "/ogopogo/front/imu", imu_qos)
        self._dvl_pub = self.create_publisher(Dvl, "/dvl", 10)
        self._front_color_pub = self.create_publisher(
            Image, "/ogopogo/front/color/image_raw", 10
        )
        self._front_color_info_pub = self.create_publisher(
            CameraInfo, "/ogopogo/front/color/camera_info", 10
        )
        self._front_depth_pub = self.create_publisher(
            Image, "/ogopogo/front/depth/image_rect_raw", 10
        )
        self._front_depth_info_pub = self.create_publisher(
            CameraInfo, "/ogopogo/front/depth/camera_info", 10
        )
        self._bottom_color_pub = self.create_publisher(
            Image, "/ogopogo/bottom/color/image_raw", 10
        )
        self._bottom_color_info_pub = self.create_publisher(
            CameraInfo, "/ogopogo/bottom/color/camera_info", 10
        )
        self._bottom_depth_pub = self.create_publisher(
            Image, "/ogopogo/bottom/depth/image_rect_raw", 10
        )
        self._bottom_depth_info_pub = self.create_publisher(
            CameraInfo, "/ogopogo/bottom/depth/camera_info", 10
        )
        self.create_subscription(MotorThrust, "/motor_thrust", self._on_thrust, 10)

        self._lock = threading.Lock()
        self._forces = [0.0] * 8
        self._last_command = 0.0
        self._last_publish = {}
        self._depth_m = 0.0
        self._missing = set()
        self._stop = threading.Event()
        self._env = None
        self._thread = threading.Thread(target=self._run, name="holoocean", daemon=True)
        self._thread.start()

    def _on_thrust(self, msg):
        try:
            forces = hovering_auv_forces(msg.thrust)
        except ValueError as exc:
            self.get_logger().error(str(exc))
            return
        with self._lock:
            self._forces = forces
            self._last_command = time.monotonic()

    def _command(self):
        with self._lock:
            if time.monotonic() - self._last_command > COMMAND_TIMEOUT_S:
                return [0.0] * 8
            return list(self._forces)

    def _due(self, name):
        period = 1.0 / self._rates[name]
        now = time.monotonic()
        if now - self._last_publish.get(name, 0.0) >= period * 0.9:
            self._last_publish[name] = now
            return True
        return False

    def _warn_missing(self, name):
        if name in self._missing:
            return
        self._missing.add(name)
        self.get_logger().warn(f"HoloOcean state has no '{name}' sample yet")

    def _run(self):
        try:
            import holoocean
        except ImportError:
            self.get_logger().error(
                "Python package 'holoocean' is not installed. Run "
                "scripts/install_holoocean.sh after linking GitHub to an Epic Games account."
            )
            return

        self.get_logger().info(
            f"Starting HoloOcean scenario {self._scenario_path} "
            f"(viewport={'on' if self._show_viewport else 'off'})"
        )
        try:
            self._env = holoocean.make(
                scenario_cfg=self._scenario, show_viewport=self._show_viewport
            )
        except Exception as exc:
            self.get_logger().error(f"Failed to start HoloOcean: {exc}")
            return

        while not self._stop.is_set():
            try:
                self._env.act(self._agent_name, np.asarray(self._command(), dtype=np.float32))
                state = self._env.tick()
                self._publish(state)
            except Exception as exc:
                if self._stop.is_set():
                    break
                self.get_logger().error(f"HoloOcean tick failed: {exc}")
                break

    def _publish(self, state):
        stamp = self.get_clock().now().to_msg()
        if self._due("IMU"):
            self._publish_imu(state, stamp)
        if self._due("Depth"):
            self._cache_depth(state)
        if self._due("DVL"):
            self._publish_dvl(state, stamp)
        if self._due("FrontColor"):
            self._publish_color(
                state,
                "FrontColor",
                "front_color_optical_frame",
                self._front_color_pub,
                self._front_color_info_pub,
                stamp,
            )
        if self._due("FrontDepth"):
            self._publish_depth_image(
                state,
                "FrontDepth",
                "front_depth_optical_frame",
                self._front_depth_pub,
                self._front_depth_info_pub,
                stamp,
            )
        if self._due("BottomColor"):
            self._publish_color(
                state,
                "BottomColor",
                "bottom_color_optical_frame",
                self._bottom_color_pub,
                self._bottom_color_info_pub,
                stamp,
            )
        if self._due("BottomDepth"):
            self._publish_depth_image(
                state,
                "BottomDepth",
                "bottom_depth_optical_frame",
                self._bottom_depth_pub,
                self._bottom_depth_info_pub,
                stamp,
            )

    def _publish_imu(self, state, stamp):
        sample = sensor_sample(state, self._agent_name, "IMU")
        if sample is None or sample.shape[0] < 2:
            self._warn_missing("IMU")
            return
        accel = frd_to_optical(sample[0, 0], sample[0, 1], sample[0, 2])
        gyro = frd_to_optical(sample[1, 0], sample[1, 1], sample[1, 2])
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

    def _cache_depth(self, state):
        sample = sensor_sample(state, self._agent_name, "Depth")
        if sample is None or sample.size < 1:
            self._warn_missing("Depth")
            return
        self._depth_m = depth_m_from_position_z(sample.reshape(-1)[0])

    def _publish_dvl(self, state, stamp):
        sample = sensor_sample(state, self._agent_name, "DVL")
        if sample is None or sample.size < 3:
            self._warn_missing("DVL")
            return
        values = sample.reshape(-1)
        velocity = []
        for value in values[:3]:
            number = float(value)
            velocity.append(number if math.isfinite(number) else 0.0)
        beams = finite_beams(values[3:7]) if values.size >= 7 else [0.0, 0.0, 0.0, 0.0]

        msg = Dvl()
        msg.header.stamp = stamp
        msg.header.frame_id = "dvl"
        msg.velocity = Vector3(x=velocity[0], y=velocity[1], z=velocity[2])
        msg.water_temperature = 15.0
        pressure = FluidPressure()
        pressure.header.stamp = stamp
        pressure.header.frame_id = "dvl"
        pressure.fluid_pressure = pressure_dbar(self._depth_m)
        pressure.variance = 0.0
        msg.pressure = pressure
        msg.figure_of_merit = 0.1
        msg.beam_distances = beams
        msg.battery_voltage = 12.0
        msg.speed_of_sound = 1500.0
        msg.status = 0
        self._dvl_pub.publish(msg)

    def _publish_color(self, state, name, frame_id, image_pub, info_pub, stamp):
        sample = sensor_sample(state, self._agent_name, name)
        if sample is None:
            self._warn_missing(name)
            return
        try:
            bgr = color_bgr(sample)
        except ValueError as exc:
            self.get_logger().error(str(exc))
            return
        msg = Image()
        msg.header.stamp = stamp
        msg.header.frame_id = frame_id
        msg.height = int(bgr.shape[0])
        msg.width = int(bgr.shape[1])
        msg.encoding = "bgr8"
        msg.is_bigendian = 0
        msg.step = int(bgr.shape[1] * 3)
        msg.data = bgr.tobytes()
        image_pub.publish(msg)
        info_pub.publish(camera_info(msg.width, msg.height, frame_id, stamp))

    def _publish_depth_image(self, state, name, frame_id, image_pub, info_pub, stamp):
        sample = sensor_sample(state, self._agent_name, name)
        if sample is None:
            self._warn_missing(name)
            return
        try:
            depth = depth_meters(sample)
        except ValueError as exc:
            self.get_logger().error(str(exc))
            return
        msg = Image()
        msg.header.stamp = stamp
        msg.header.frame_id = frame_id
        msg.height = int(depth.shape[0])
        msg.width = int(depth.shape[1])
        msg.encoding = "32FC1"
        msg.is_bigendian = 0
        msg.step = int(depth.shape[1] * 4)
        msg.data = depth.tobytes()
        image_pub.publish(msg)
        info_pub.publish(camera_info(msg.width, msg.height, frame_id, stamp))

    def destroy_node(self):
        self._stop.set()
        if self._thread.is_alive():
            self._thread.join(timeout=5.0)
        env = self._env
        self._env = None
        if env is not None:
            try:
                env.__exit__(None, None, None)
            except Exception as exc:
                self.get_logger().warn(f"HoloOcean shutdown: {exc}")
        super().destroy_node()


def main(args=None):
    rclpy.init(args=args)
    node = HoloOceanSim()
    try:
        rclpy.spin(node)
    except KeyboardInterrupt:
        pass
    finally:
        node.destroy_node()
        if rclpy.ok():
            rclpy.shutdown()


if __name__ == "__main__":
    main()
