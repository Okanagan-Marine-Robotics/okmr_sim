"""Coordinate conversion helpers for the Unity Ogopogo simulator."""

def body_flu_to_optical(x, y, z):
    """Convert a vector from ROS forward-left-up body coordinates to RealSense optical coordinates.

    ROS body: x forward, y left, z up.
    RealSense optical: x right, y down, z forward.
    """
    return (-float(y), -float(z), float(x))


def ros_body_to_unity(x, y, z):
    """Convert ROS forward-left-up body coordinates to Unity x-right/y-up/z-forward body coordinates."""
    return (-float(y), float(z), float(x))


def unity_to_ros_body(x, y, z):
    """Convert Unity x-right/y-up/z-forward body coordinates to ROS forward-left-up."""
    return (float(z), -float(x), float(y))
