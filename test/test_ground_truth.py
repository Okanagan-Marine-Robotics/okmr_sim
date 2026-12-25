import math

from okmr_sim.ground_truth import (
    unity_body_angular_to_flu,
    unity_body_linear_to_flu,
    unity_quaternion_to_ros,
    unity_world_to_ros_position,
)


def test_unity_world_position_to_ros_map():
    assert unity_world_to_ros_position(1.0, -2.0, 3.0) == (3.0, -1.0, -2.0)


def test_unity_identity_orientation_is_ros_identity():
    assert unity_quaternion_to_ros(0.0, 0.0, 0.0, 1.0) == (0.0, 0.0, 0.0, 1.0)


def test_positive_unity_yaw_maps_to_negative_ros_yaw():
    half = math.sin(math.pi / 4.0)
    c = math.cos(math.pi / 4.0)
    qx, qy, qz, qw = unity_quaternion_to_ros(0.0, half, 0.0, c)
    assert qx == 0.0
    assert qy == 0.0
    assert abs(qz + half) < 1e-12
    assert abs(qw - c) < 1e-12


def test_unity_body_linear_velocity_to_flu():
    assert unity_body_linear_to_flu(1.0, 2.0, 3.0) == (3.0, -1.0, 2.0)


def test_unity_body_angular_velocity_to_flu():
    assert unity_body_angular_to_flu(1.0, 2.0, 3.0) == (-3.0, 1.0, -2.0)
