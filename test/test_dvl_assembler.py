from types import SimpleNamespace

from okmr_sim.dvl_assembler import beam_distances_from_flu_points, pressure_dbar


def test_surface_pressure_is_one_atmosphere_in_dbar():
    assert abs(pressure_dbar(0.0) - 10.1325) < 1e-4


def test_pressure_increases_with_depth():
    assert pressure_dbar(2.0) > pressure_dbar(1.0)


def test_beam_distances_from_flu_points():
    points = [
        SimpleNamespace(z=-2.1),
        SimpleNamespace(z=-1.9),
        SimpleNamespace(z=0.0),
        SimpleNamespace(z=-3.0),
    ]
    assert beam_distances_from_flu_points(points) == [2.1, 1.9, 0.0, 3.0]


def test_beam_distances_pad_missing_points():
    assert beam_distances_from_flu_points([SimpleNamespace(z=-2.0)]) == [2.0, 0.0, 0.0, 0.0]
