from okmr_sim.frame_conversions import (
    body_flu_to_optical,
    ros_body_to_unity,
    unity_to_ros_body,
)


def test_body_flu_to_optical_axes():
    assert body_flu_to_optical(1.0, 0.0, 0.0) == (0.0, 0.0, 1.0)
    assert body_flu_to_optical(0.0, 1.0, 0.0) == (-1.0, 0.0, 0.0)
    assert body_flu_to_optical(0.0, 0.0, 1.0) == (0.0, -1.0, 0.0)


def test_ros_unity_body_round_trip():
    ros = (1.0, 2.0, 3.0)
    unity = ros_body_to_unity(*ros)
    assert unity == (-2.0, 3.0, 1.0)
    assert unity_to_ros_body(*unity) == ros
