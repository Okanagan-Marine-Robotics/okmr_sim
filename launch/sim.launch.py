from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument
from launch.substitutions import LaunchConfiguration
from launch_ros.actions import Node
from launch_ros.parameter_descriptions import ParameterValue


def generate_launch_description():
    return LaunchDescription(
        [
            DeclareLaunchArgument(
                "grpc_bind_address",
                default_value="0.0.0.0",
                description="Address used by the ROS-side MARUS-compatible gRPC server",
            ),
            DeclareLaunchArgument(
                "grpc_port",
                default_value="30052",
                description="Port used by the ROS-side MARUS-compatible gRPC server",
            ),
            DeclareLaunchArgument(
                "vehicle_name",
                default_value="ogopogo",
                description="Vehicle name used by the Unity scene",
            ),
            DeclareLaunchArgument(
                "remote_control_rate_hz",
                default_value="50.0",
                description="Rate at which force commands are streamed to Unity",
            ),
            DeclareLaunchArgument(
                "command_timeout_s",
                default_value="1.0",
                description="Zero simulated thrust after this many seconds without /motor_thrust",
            ),
            DeclareLaunchArgument(
                "pool_floor_depth_m",
                default_value="3.0",
                description="Flat pool floor depth used to synthesize initial DVL beam distances",
            ),
            Node(
                package="okmr_sim",
                executable="sim_node",
                name="okmr_sim",
                output="screen",
                parameters=[
                    {
                        "grpc_bind_address": LaunchConfiguration("grpc_bind_address"),
                        "grpc_port": ParameterValue(
                            LaunchConfiguration("grpc_port"), value_type=int
                        ),
                        "vehicle_name": LaunchConfiguration("vehicle_name"),
                        "remote_control_rate_hz": ParameterValue(
                            LaunchConfiguration("remote_control_rate_hz"), value_type=float
                        ),
                        "command_timeout_s": ParameterValue(
                            LaunchConfiguration("command_timeout_s"), value_type=float
                        ),
                        "pool_floor_depth_m": ParameterValue(
                            LaunchConfiguration("pool_floor_depth_m"), value_type=float
                        ),
                    }
                ],
            ),
        ]
    )
