"""Ground-truth conversion helpers for the Unity Ogopogo simulator."""

from okmr_sim.frame_conversions import unity_to_ros_body


def unity_world_to_ros_position(x, y, z):
    """Convert Unity world coordinates to the ROS map frame x=Unity z, y=-Unity x, z=Unity y."""
    return (float(z), -float(x), float(y))


def unity_quaternion_to_ros(x, y, z, w):
    """Convert a Unity world orientation quaternion to the ROS map/body convention.

    The vector coordinate change is the same improper signed permutation for world and body
    axes. For quaternion vector parts this introduces the opposite-handedness sign flip:
    (x, y, z, w) -> (-z, x, -y, w). Identity remains identity.
    """
    return (-float(z), float(x), -float(y), float(w))


def unity_body_linear_to_flu(x, y, z):
    """Convert a linear vector in Unity body axes to ROS forward-left-up body axes."""
    return unity_to_ros_body(x, y, z)


def unity_body_angular_to_flu(x, y, z):
    """Convert an angular-rate pseudovector in Unity body axes to ROS forward-left-up body axes."""
    return (-float(z), float(x), -float(y))
