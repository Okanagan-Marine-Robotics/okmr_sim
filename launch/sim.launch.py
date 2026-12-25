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
            # Camera frames. The simulated front camera sits 0.22 m ahead of base_link and the
            # bottom camera sits slightly behind/below the origin, pitched 45 deg downward.
            # Orientations are the ROS optical-frame convention (z forward, x right, y down)
            # expressed in base_link FLU, verified so that optical z maps to base_link +x for the
            # front camera and to (0.707, 0, -0.707) for the bottom camera.
            Node(
                package="tf2_ros",
                executable="static_transform_publisher",
                name="front_color_optical_frame_tf",
                arguments=[
                    "--x", "0.22", "--y", "0.0", "--z", "0.0",
                    "--qx", "-0.5", "--qy", "0.5", "--qz", "-0.5", "--qw", "0.5",
                    "--frame-id", "base_link",
                    "--child-frame-id", "front_color_optical_frame",
                ],
            ),
            Node(
                package="tf2_ros",
                executable="static_transform_publisher",
                name="front_depth_optical_frame_tf",
                arguments=[
                    "--x", "0.22", "--y", "0.0", "--z", "0.0",
                    "--qx", "-0.5", "--qy", "0.5", "--qz", "-0.5", "--qw", "0.5",
                    "--frame-id", "base_link",
                    "--child-frame-id", "front_depth_optical_frame",
                ],
            ),
            Node(
                package="tf2_ros",
                executable="static_transform_publisher",
                name="bottom_color_optical_frame_tf",
                arguments=[
                    "--x", "-0.025", "--y", "0.0", "--z", "-0.05",
                    "--qx", "-0.6532815", "--qy", "0.6532815", "--qz", "-0.2705981", "--qw", "0.2705981",
                    "--frame-id", "base_link",
                    "--child-frame-id", "bottom_color_optical_frame",
                ],
            ),
            Node(
                package="tf2_ros",
                executable="static_transform_publisher",
                name="bottom_depth_optical_frame_tf",
                arguments=[
                    "--x", "-0.025", "--y", "0.0", "--z", "-0.05",
                    "--qx", "-0.6532815", "--qy", "0.6532815", "--qz", "-0.2705981", "--qw", "0.2705981",
                    "--frame-id", "base_link",
                    "--child-frame-id", "bottom_depth_optical_frame",
                ],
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
