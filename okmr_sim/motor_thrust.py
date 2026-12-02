"""Validation helpers for okmr_msgs/MotorThrust command vectors."""

import math

MOTOR_NAMES = ("fli", "fri", "bli", "bri", "flo", "fro", "blo", "bro")


def validate_thrust_values(values):
    """Return eight finite float thrust values or raise ValueError."""
    try:
        result = [float(value) for value in values]
    except (TypeError, ValueError) as exc:
        raise ValueError("MotorThrust values must be numeric") from exc

    if len(result) != 8:
        raise ValueError(f"MotorThrust must contain exactly 8 values, got {len(result)}")
    if any(not math.isfinite(value) for value in result):
        raise ValueError("MotorThrust values must be finite")
    return result


def zero_thrust():
    return [0.0] * 8
