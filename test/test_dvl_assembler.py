from okmr_sim.dvl_assembler import flat_floor_beam_distances, pressure_dbar


def test_surface_pressure_is_one_atmosphere_in_dbar():
    assert abs(pressure_dbar(0.0) - 10.1325) < 1e-4


def test_pressure_increases_with_depth():
    assert pressure_dbar(2.0) > pressure_dbar(1.0)


def test_flat_floor_beams():
    assert flat_floor_beam_distances(1.0, 3.0) == [2.0, 2.0, 2.0, 2.0]
    assert flat_floor_beam_distances(4.0, 3.0) == [0.0, 0.0, 0.0, 0.0]
