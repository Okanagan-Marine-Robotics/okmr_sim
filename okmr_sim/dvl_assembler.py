"""Pure helpers used to assemble okmr_msgs/Dvl messages."""

import math

ATMOSPHERIC_PRESSURE_PA = 101325.0
FRESH_WATER_DENSITY_KG_M3 = 1000.0
GRAVITY_M_S2 = 9.80665
PA_PER_DBAR = 10000.0


def pressure_dbar(depth_m, density=FRESH_WATER_DENSITY_KG_M3):
    """Absolute pressure in dBar for a positive depth in meters."""
    depth = max(0.0, float(depth_m))
    return (ATMOSPHERIC_PRESSURE_PA + density * GRAVITY_M_S2 * depth) / PA_PER_DBAR


def flat_floor_beam_distances(depth_m, floor_depth_m):
    """Four equal vertical beam distances for the flat motion-test pool."""
    depth = float(depth_m)
    floor_depth = float(floor_depth_m)
    if not math.isfinite(depth) or not math.isfinite(floor_depth):
        return [0.0, 0.0, 0.0, 0.0]
    distance = max(0.0, floor_depth - depth)
    return [distance, distance, distance, distance]
