import pytest

from okmr_sim.motor_thrust import validate_thrust_values, zero_thrust


def test_validate_thrust_values_accepts_eight_numbers():
    assert validate_thrust_values([1, 2, 3, 4, 5, 6, 7, 8]) == [1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0]


def test_validate_thrust_values_rejects_wrong_length():
    with pytest.raises(ValueError):
        validate_thrust_values([1, 2, 3])


def test_validate_thrust_values_rejects_non_finite():
    with pytest.raises(ValueError):
        validate_thrust_values([0, 0, 0, 0, float("nan"), 0, 0, 0])


def test_zero_thrust():
    assert zero_thrust() == [0.0] * 8
