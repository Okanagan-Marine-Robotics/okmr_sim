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
                "front_hfov_deg",
                default_value="62.0",
                description="Horizontal field of view of the simulated front camera",
            ),
            DeclareLaunchArgument(
                "bottom_hfov_deg",
                default_value="62.0",
                description="Horizontal field of view of the simulated bottom camera",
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
                        "front_hfov_deg": ParameterValue(
                            LaunchConfiguration("front_hfov_deg"), value_type=float
                        ),
                        "bottom_hfov_deg": ParameterValue(
                            LaunchConfiguration("bottom_hfov_deg"), value_type=float
                        ),
                    }
                ],
            ),
        ]
    )
