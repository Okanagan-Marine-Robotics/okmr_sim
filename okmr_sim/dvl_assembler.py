"""Pure helpers used to assemble okmr_msgs/Dvl messages."""

ATMOSPHERIC_PRESSURE_PA = 101325.0
FRESH_WATER_DENSITY_KG_M3 = 1000.0
GRAVITY_M_S2 = 9.80665
PA_PER_DBAR = 10000.0


def pressure_dbar(depth_m, density=FRESH_WATER_DENSITY_KG_M3):
    """Absolute pressure in dBar for a positive depth in meters."""
    depth = max(0.0, float(depth_m))
    return (ATMOSPHERIC_PRESSURE_PA + density * GRAVITY_M_S2 * depth) / PA_PER_DBAR


def beam_distances_from_flu_points(points):
    """Vertical DVL beam distances from hit points expressed in ROS body FLU."""
    distances = []
    for point in list(points)[:4]:
        try:
            z = float(point.z)
        except (AttributeError, TypeError, ValueError):
            z = 0.0
        distances.append(max(0.0, -z))
    while len(distances) < 4:
        distances.append(0.0)
    return distances
