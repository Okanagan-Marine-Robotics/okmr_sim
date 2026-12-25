# okmr_sim

Unity-based underwater simulator bridge for the Ogopogo stack.

This branch replaces the HoloOcean implementation with a Unity 6 project stored in
`unity/OgopogoSim`. The first milestone is motion-first: `/motor_thrust` actuates a
rigidbody Ogopogo model in Unity, and the ROS bridge publishes simulated IMU, DVL,
ground-truth, and RealSense-style camera data.

## What is implemented

- Unity rigidbody vehicle with collisions
- waterline-aware buoyancy and hydrodynamic damping, with slight positive reserve buoyancy so the vehicle floats up and settles at the surface when thrust stops
- eight Newton-commanded thrusters in Ogopogo `MotorThrust` order
- MARUS-compatible gRPC transport, vendored and pinned
- `/ogopogo/front/imu` as `sensor_msgs/Imu`
- `/dvl` as `okmr_msgs/Dvl`
- raycast DVL beam distances
- `/okmr_sim/ground_truth` as `nav_msgs/Odometry`
- front and bottom colour/depth image streams with matching camera info

The first version deliberately does not stream Unity TF. The existing static transforms in
`okmr_navigation` remain the source of the `front_imu_optical_frame`, `base_link`, and `dvl` tree.
`sim.launch.py` additionally publishes static transforms from `base_link` to the four camera
optical frames (`front_color_optical_frame`, `front_depth_optical_frame`,
`bottom_color_optical_frame`, `bottom_depth_optical_frame`). The front cameras sit 0.22 m ahead
of `base_link` looking forward; the bottom cameras sit slightly behind and below the origin,
pitched 45 deg downward, matching the camera mounts in the Unity scene.

## Prerequisites

System tools:

- Unity Hub
- Unity `6000.5.11f1`
- Git LFS

ROS dependencies:

```bash
sudo apt install python3-grpcio python3-protobuf
```

Use the apt protobuf package rather than a newer pip-installed protobuf. The vendored MARUS
protobuf bindings require protobuf 4.x for the fast cpp parser; the pure-Python compatibility
fallback is too slow for the camera streams.

If the Unity project needs LFS assets, run `git lfs pull` after cloning. The MARUS core package
uses LFS for `MathNet.Numerics.dll`; this repository tracks it through Git LFS as well.

## Build the ROS package

```bash
cd ros2_ws
colcon build --packages-select okmr_sim
source install/setup.bash
```

## Generate the Unity scene

Open `unity/OgopogoSim` in Unity `6000.5.11f1`. Package resolution can take a while on the first open.
Then run the menu item:

```text
Okmr > Create Motion Test Scene
```

Alternatively, from a terminal:

```bash
/Applications/Unity/Hub/Editor/6000.5.11f1/Unity.app/Contents/MacOS/Unity   -batchmode   -projectPath ros2_ws/src/okmr_sim/unity/OgopogoSim   -executeMethod OkmrSim.EditorTools.OkmrSceneBootstrap.CreateMotionTestScene   -quit
```

The generated scene is `Assets/Okmr/Scenes/MotionTest.unity`. It contains a greybox Ogopogo,
a 14 x 14 m pool with floor and walls, a rebuild of the Stonefish `simple.scn` contents
(red/black gate ahead of the spawn plus orange rocks, pipes, crates, a barrel, and other
obstacles resting on the floor), a ROS connection object, IMU/depth/DVL streaming components,
front and bottom cameras, ground-truth streaming, and eight thrusters.

## Run

Start the ROS-side server:

```bash
ros2 launch okmr_sim sim.launch.py
```

Then press Play in the Unity scene. On macOS with ROS inside Docker or a devcontainer, the container
must publish or forward port `30052`. The Unity `ROS Connection` object currently targets
`127.0.0.1:30052`.

Launch arguments (all optional, shown with defaults):

```bash
ros2 launch okmr_sim sim.launch.py \
  grpc_bind_address:=0.0.0.0 \
  grpc_port:=30052 \
  vehicle_name:=ogopogo \
  remote_control_rate_hz:=50.0 \
  command_timeout_s:=1.0 \
  front_hfov_deg:=62.0 \
  bottom_hfov_deg:=62.0
```

`front_hfov_deg` and `bottom_hfov_deg` set the horizontal field of view used for the published
`camera_info` intrinsics of the front and bottom cameras. Keep them in sync with the Unity-side
camera field of view (62 deg horizontal at 640 x 480 in the generated scene) if you change it.
Image resolution is not configurable end to end yet: the Unity cameras render at a fixed
640 x 480, so only the horizontal field of view can be tuned from the launch file.

Useful checks:

```bash
ros2 topic hz /ogopogo/front/imu
ros2 topic hz /dvl
ros2 topic echo /dvl
ros2 topic hz /ogopogo/front/color/image_raw
ros2 topic hz /ogopogo/front/depth/image_rect_raw
```

To command vertical thrust manually, publish eight Newton values in the normal order:
`fli, fri, bli, bri, flo, fro, blo, bro`.

## Headless check

To exercise the scene without the Editor UI, start the ROS-side server and then run play mode in
batch mode. It logs the vehicle pose once a second and exits after the given number of seconds:

```bash
/Applications/Unity/Hub/Editor/6000.5.11f1/Unity.app/Contents/MacOS/Unity   -batchmode   -projectPath ros2_ws/src/okmr_sim/unity/OgopogoSim   -executeMethod OkmrSim.EditorTools.OkmrPlayModeSmoke.Run   -okmrSmokeSeconds 30   -logFile /tmp/okmr_unity.log
```

## Coordinate conventions

Unity vehicle-body axes are x right, y up, z forward. ROS body axes are x forward, y left, z up.
The gRPC payload converts Unity body vectors into ROS forward-left-up. `okmr_sim` then converts
forward-left-up IMU vectors into the RealSense optical frame expected by navigation:
x right, y down, z forward.

## Current limitations

- No water currents, waves, added mass, or full Fossen hydrodynamics yet.
- Buoyancy and hydrodynamic drag scale with the submerged fraction of the hull, so the vehicle
  settles into a partially emerged floating equilibrium at the waterline instead of rising past
  it. The immersion model treats the hull as a box and ignores waves and water surface tension.
- IMU orientation is marked unavailable with covariance `-1`, matching the real RealSense IMU
  which outputs only acceleration and angular velocity; navigation uses those.
- MARUS has no scalar sonar or generic odometry transport, so ground-truth twist rides the DVL
  twist stream under a distinct address (`ogopogo/ground_truth_twist`). It works, but a cleaner
  upstream transport would be welcome.
- DVL beams are raycasts against scene geometry; no-lock/dropout behaviour (e.g. Nortek -32.768)
  is not yet modelled, so the beams always report a valid fix.
- No lockstep `/clock` or `use_sim_time` integration yet.
- Unity Editor validation is manual until CI has a Unity license/test runner setup.

## Third-party code

Selected MARUS 2.0 packages and generated protobuf files are vendored under Apache-2.0.
See `THIRD_PARTY_NOTICES.md` for exact upstream revisions.
