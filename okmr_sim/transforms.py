"""Conversions between HoloOcean HoveringAUV data and the Ogopogo ROS interface."""

import math

import numpy as np

# MotorThrust order is fli, fri, bli, bri, flo, fro, blo, bro.
# HoveringAUV control scheme 0 is front-right vertical, front-left vertical,
# back-left vertical, back-right vertical, then the same order for the angled thrusters.
_HOLO_FROM_MOTOR = (1, 0, 2, 3, 5, 4, 6, 7)

# Stonefish capped each thruster at 7 N. Keep that limit so the tuned controllers
# see the same actuator range.
MAX_THRUST_N = 7.0

# DepthSensor returns world position_z with z up and the surface at 0.
ATM_PA = 101325.0
WATER_DENSITY = 1025.0
GRAVITY = 9.80665
PA_PER_DBAR = 10000.0


def hovering_auv_forces(thrust, max_thrust=MAX_THRUST_N):
    """Reorder and clamp an 8-vector MotorThrust into HoveringAUV forces, in newtons."""
    values = [float(value) for value in thrust]
    if len(values) != 8:
        raise ValueError(f"MotorThrust must contain 8 values, got {len(values)}")
    limit = float(max_thrust)
    return [min(limit, max(-limit, values[index])) for index in _HOLO_FROM_MOTOR]


def frd_to_optical(x, y, z):
    """Convert a HoveringAUV IMU sample into the RealSense optical frame.

    IMUSocket is forward-right-down. The navigation static transform expects
    front_imu_optical_frame: x right, y down, z forward.
    """
    return (float(y), float(z), float(x))


def depth_m_from_position_z(position_z):
    """Meters below the surface from a z-up world position."""
    return max(0.0, -float(position_z))


def pressure_dbar(depth_m):
    """Absolute pressure in dBar, matching okmr_msgs/Dvl on the vehicle."""
    pascals = ATM_PA + WATER_DENSITY * GRAVITY * float(depth_m)
    return pascals / PA_PER_DBAR


def depth_meters(array):
    """Return an HxW float32 depth image in meters.

    HoloOcean may return a float image or a uint8 RGBA buffer whose four bytes
    are a little-endian float32 depth.
    """
    sample = np.asarray(array)
    if sample.ndim == 2:
        return np.ascontiguousarray(sample, dtype=np.float32)
    if sample.ndim == 3 and sample.shape[2] == 1:
        return np.ascontiguousarray(sample[:, :, 0], dtype=np.float32)
    if sample.ndim == 3 and sample.shape[2] == 4:
        if sample.dtype == np.uint8:
            packed = np.ascontiguousarray(sample).view(np.float32)
            return packed.reshape(sample.shape[0], sample.shape[1])
        return np.ascontiguousarray(sample[:, :, 0], dtype=np.float32)
    raise ValueError(f"Unexpected depth image shape {sample.shape}")


def color_bgr(array):
    """RGBA or RGB image to a contiguous bgr8 array."""
    sample = np.asarray(array)
    if sample.ndim != 3 or sample.shape[2] < 3:
        raise ValueError(f"Unexpected color image shape {sample.shape}")
    rgb = np.ascontiguousarray(sample[:, :, :3])
    if rgb.dtype != np.uint8:
        if rgb.size and float(np.nanmax(rgb)) <= 1.0:
            rgb = np.clip(rgb, 0.0, 1.0) * 255.0
        rgb = rgb.astype(np.uint8)
    return np.ascontiguousarray(rgb[:, :, ::-1])


def finite_beams(ranges):
    """Four DVL beam ranges, with non-finite samples replaced by 0."""
    beams = []
    for value in list(ranges)[:4]:
        number = float(value)
        beams.append(number if math.isfinite(number) else 0.0)
    while len(beams) < 4:
        beams.append(0.0)
    return beams
