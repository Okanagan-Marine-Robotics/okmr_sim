import numpy as np

from okmr_sim.transforms import (
    color_bgr,
    depth_m_from_position_z,
    depth_meters,
    finite_beams,
    frd_to_optical,
    hovering_auv_forces,
    pressure_dbar,
)


def test_thruster_reorder_and_clamp():
    thrust = [1, 2, 3, 4, 5, 6, 7, 8]
    # fri, fli, bli, bri, fro, flo, blo, bro, with 8 clamped to 7
    assert hovering_auv_forces(thrust) == [2, 1, 3, 4, 6, 5, 7, 7]


def test_thruster_length():
    try:
        hovering_auv_forces([0, 0, 0])
    except ValueError:
        return
    raise AssertionError("expected ValueError")


def test_optical_frame():
    assert frd_to_optical(1.0, 2.0, 3.0) == (2.0, 3.0, 1.0)


def test_depth_and_pressure():
    assert depth_m_from_position_z(-2.0) == 2.0
    assert depth_m_from_position_z(1.0) == 0.0
    # Surface pressure is one atmosphere, expressed in dBar.
    assert abs(pressure_dbar(0.0) - 10.1325) < 1e-4


def test_depth_image_decodes_packed_float():
    meters = np.array([[1.5, 2.5]], dtype=np.float32)
    packed = np.ascontiguousarray(meters).view(np.uint8).reshape(1, 2, 4)
    decoded = depth_meters(packed)
    assert decoded.shape == (1, 2)
    assert abs(float(decoded[0, 0]) - 1.5) < 1e-6
    assert abs(float(decoded[0, 1]) - 2.5) < 1e-6


def test_color_swaps_to_bgr():
    rgba = np.zeros((2, 2, 4), dtype=np.uint8)
    rgba[:, :, 0] = 10
    rgba[:, :, 2] = 30
    bgr = color_bgr(rgba)
    assert bgr.shape == (2, 2, 3)
    assert int(bgr[0, 0, 0]) == 30
    assert int(bgr[0, 0, 2]) == 10


def test_beams_replace_non_finite():
    assert finite_beams([1.0, float("nan"), 3.0]) == [1.0, 0.0, 3.0, 0.0]
    assert len(finite_beams(np.array([1, 2, 3, 4, 5]))) == 4
