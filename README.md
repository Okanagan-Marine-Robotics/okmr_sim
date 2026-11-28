# okmr_sim

HoloOcean 2.4 bridge for the Ogopogo stack. The vehicle is the stock HoveringAUV: eight thrusters, a DVL, an IMU, a depth sensor, and front and bottom color and depth cameras.

The node subscribes to `/motor_thrust` and publishes the topics the rest of the stack already uses:

- `/dvl` (`okmr_msgs/Dvl`, frame `dvl`)
- `/ogopogo/front/imu` (`sensor_msgs/Imu`, frame `front_imu_optical_frame`)
- `/ogopogo/front/color/image_raw` and `/ogopogo/front/depth/image_rect_raw`
- `/ogopogo/bottom/color/image_raw` and `/ogopogo/bottom/depth/image_rect_raw`

Matching `camera_info` topics are published beside each image. Depth images are `32FC1` meters. Color images are `bgr8`.

## Install HoloOcean

The client and the Ocean worlds are not in this repo. Link a GitHub account to Epic Games, then from a machine with a Vulkan GPU:

```bash
./scripts/install_holoocean.sh
```

The script clones `byu-holoocean/HoloOcean` at tag `v2.4.0` (override with `HOLOOCEAN_REF`) into `~/holoocean` (override with `HOLOOCEAN_DIR`), installs the Python client, and downloads the Ocean package. That download is several gigabytes.

HoloOcean needs a GPU even when the viewport is hidden. There is no CPU-only mode.

## Run

```bash
ros2 launch okmr_sim sim.launch.py
```

`show_viewport:=false` hides the window. The scenario is `scenarios/simple_underwater.json` (the Ocean `SimpleUnderwater` world). The vehicle starts at 2 m depth. Stock worlds do not include a RoboSub gate.

Thruster commands are reordered from `MotorThrust` (`fli, fri, bli, bri, flo, fro, blo, bro`) into HoveringAUV control scheme 0 and clamped to ±7 N. Commands older than one second are replaced with zeros.
