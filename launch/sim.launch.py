from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument
from launch.substitutions import LaunchConfiguration
from launch_ros.actions import Node
from launch_ros.parameter_descriptions import ParameterValue


def generate_launch_description():
    return LaunchDescription(
        [
            DeclareLaunchArgument(
                "scenario",
                default_value="simple_underwater.json",
                description="Scenario JSON in the okmr_sim share/scenarios directory",
            ),
            DeclareLaunchArgument(
                "show_viewport",
                default_value="true",
                description="Open the Unreal viewport. A Vulkan GPU is required either way.",
            ),
            Node(
                package="okmr_sim",
                executable="sim_node",
                name="okmr_sim",
                output="screen",
                parameters=[
                    {
                        "scenario": LaunchConfiguration("scenario"),
                        "show_viewport": ParameterValue(
                            LaunchConfiguration("show_viewport"), value_type=bool
                        ),
                    }
                ],
            ),
        ]
    )
