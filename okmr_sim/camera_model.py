"""Pinhole camera intrinsics used by the simulated RealSense cameras."""

import math


def focal_length_px(width, horizontal_fov_deg):
    return (float(width) / 2.0) / math.tan(math.radians(float(horizontal_fov_deg)) / 2.0)


def vertical_fov_deg(width, height, horizontal_fov_deg):
    horizontal = math.radians(float(horizontal_fov_deg)) / 2.0
    return math.degrees(2.0 * math.atan(math.tan(horizontal) * float(height) / float(width)))


def pinhole_model(width, height, horizontal_fov_deg):
    width = int(width)
    height = int(height)
    fx = focal_length_px(width, horizontal_fov_deg)
    fy = fx
    cx = width / 2.0
    cy = height / 2.0
    return {
        "width": width,
        "height": height,
        "fx": fx,
        "fy": fy,
        "cx": cx,
        "cy": cy,
        "d": [0.0] * 5,
        "r": [1.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 1.0],
        "p": [fx, 0.0, cx, 0.0, 0.0, fy, cy, 0.0, 0.0, 0.0, 1.0, 0.0],
    }
