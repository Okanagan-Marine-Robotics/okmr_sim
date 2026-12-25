import math

import pytest

from okmr_sim.camera_model import focal_length_px, pinhole_model, vertical_fov_deg


def test_focal_length_for_realsense_wide_fov():
    assert focal_length_px(640, 62.0) == pytest.approx(532.566, abs=0.01)


def test_vertical_fov_uses_aspect_ratio():
    hfov = math.radians(62.0)
    expected = math.degrees(2.0 * math.atan(math.tan(hfov / 2.0) * 480.0 / 640.0))
    assert vertical_fov_deg(640, 480, 62.0) == pytest.approx(expected, abs=1e-9)


def test_pinhole_model_layout():
    model = pinhole_model(640, 480, 62.0)
    assert model["width"] == 640
    assert model["height"] == 480
    assert model["fx"] == model["fy"]
    assert model["cx"] == 320.0
    assert model["cy"] == 240.0
    assert model["d"] == [0.0] * 5
    assert model["r"] == [1.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 1.0]
    assert model["p"] == [
        model["fx"], 0.0, 320.0, 0.0,
        0.0, model["fy"], 240.0, 0.0,
        0.0, 0.0, 1.0, 0.0,
    ]
