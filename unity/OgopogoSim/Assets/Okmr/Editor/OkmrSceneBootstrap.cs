using System.Collections.Generic;
using System.IO;
using Marus.Networking;
using OkmrSim.Networking;
using OkmrSim.Sensors;
using OkmrSim.Vehicle;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;

namespace OkmrSim.EditorTools
{
    /// <summary>
    /// Builds the motion-first scene from code so the repository does not depend on
    /// hand-edited Unity scene YAML. It can also be run in batch mode with
    /// -executeMethod OkmrSim.EditorTools.OkmrSceneBootstrap.CreateMotionTestScene.
    /// </summary>
    public static class OkmrSceneBootstrap
    {
        private const string ScenePath = "Assets/Okmr/Scenes/MotionTest.unity";
        private const string MaterialsFolder = "Assets/Okmr/Materials";
        private const string DepthShaderPath = "Assets/Okmr/Shaders/OkmrLinearEyeDepth.shader";
        private const int CameraImageWidth = 640;
        private const int CameraImageHeight = 480;
        private const float CameraRateHz = 15.0f;
        private const float CameraHorizontalFovDeg = 62.0f;
        private const float FrontMinDepthM = 0.4f;
        private const float FrontMaxDepthM = 6.0f;
        private const float FrontDepthNoiseCoefficient = 0.005f;
        private const float BottomMinDepthM = 0.07f;
        private const float BottomMaxDepthM = 2.0f;
        private const float BottomDepthNoiseCoefficient = 0.01f;
        private const float NetPositiveBuoyancyFraction = 0.01f;
        private static readonly Color WaterColor = new Color(0.05f, 0.30f, 0.38f);

        [MenuItem("Okmr/Create Motion Test Scene")]
        public static void CreateMotionTestSceneMenu()
        {
            CreateMotionTestScene();
        }

        public static void CreateMotionTestScene()
        {
            Directory.CreateDirectory("Assets/Okmr/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLightingAndCamera();
            CreatePool();
            CreateGate();
            CreateObstacles();
            GameObject vehicle = CreateVehicle();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[OkmrSceneBootstrap] Wrote {ScenePath} with vehicle '{vehicle.name}'.");
        }

        private static void CreateLightingAndCamera()
        {
            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(50.0f, -30.0f, 0.0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.None;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = WaterColor;
            RenderSettings.fogDensity = 0.12f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.28f, 0.32f);

            var cameraGo = new GameObject("Scene Camera");
            cameraGo.transform.position = new Vector3(6.0f, 1.8f, -8.5f);
            Vector3 target = new Vector3(0.0f, -1.8f, 0.5f);
            cameraGo.transform.rotation = Quaternion.LookRotation(target - cameraGo.transform.position, Vector3.up);
            var camera = cameraGo.AddComponent<Camera>();
            camera.fieldOfView = 55.0f;
            camera.enabled = false;
        }

        private static void CreatePool()
        {
            Material floorMaterial = CreateMaterialAsset("PoolFloorSandy", new Color(0.68f, 0.57f, 0.35f));
            Material wallMaterial = CreateMaterialAsset("PoolWallLightBlue", new Color(0.45f, 0.72f, 0.85f));

            // 14 x 14 m pool so every Stonefish simple.scn obstacle fits inside the walls.
            // Floor top stays at y = -3.0 (Stonefish depth 3.0) and wall inner faces sit at +/-7 m.
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Pool Floor";
            floor.transform.position = new Vector3(0.0f, -3.1f, 0.0f);
            floor.transform.localScale = new Vector3(14.0f, 0.2f, 14.0f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
            PoolWallMaterial = wallMaterial;

            CreateWall("North Wall", new Vector3(0.0f, -1.5f, 7.1f), new Vector3(14.4f, 3.2f, 0.2f));
            CreateWall("South Wall", new Vector3(0.0f, -1.5f, -7.1f), new Vector3(14.4f, 3.2f, 0.2f));
            CreateWall("East Wall", new Vector3(7.1f, -1.5f, 0.0f), new Vector3(0.2f, 3.2f, 14.4f));
            CreateWall("West Wall", new Vector3(-7.1f, -1.5f, 0.0f), new Vector3(0.2f, 3.2f, 14.4f));
        }

        private static void CreateWall(string name, Vector3 position, Vector3 scale)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = position;
            wall.transform.localScale = scale;
            if (PoolWallMaterial != null)
            {
                wall.GetComponent<Renderer>().sharedMaterial = PoolWallMaterial;
            }
        }

        private static Material PoolWallMaterial;

        // Stonefish simple.scn rebuild. Stonefish world is NED (x north, y east, z down);
        // the conversion into this scene is unity_pos = (ned_y, -ned_z, ned_x), so Stonefish
        // north becomes Unity +z (vehicle forward at spawn), east becomes Unity +x, and depth
        // becomes negative Unity y. Box dimensions map axis-wise the same way:
        // NED (dx, dy, dz) becomes Unity (dy, dz, dx). Yaw signs are flipped.

        private static Vector3 NedToUnity(float nedX, float nedY, float nedZ)
        {
            return new Vector3(nedY, -nedZ, nedX);
        }

        private static void CreateGate()
        {
            Material red = CreateMaterialAsset("GateRed", new Color(1.0f, 0.0f, 0.0f));
            Material black = CreateMaterialAsset("GateBlack", new Color(0.0f, 0.0f, 0.0f));
            Material gray = CreateMaterialAsset("GateGray", new Color(0.3f, 0.3f, 0.3f));

            // Gate at Stonefish (x=3.0, y=-1.0, z=2.0): dead ahead of the spawn, opening
            // spanning Unity x in [-1, 2] at Unity z = 3.0, post tops at depth 2.0 (y=-2.0).
            // Each post is a red 0.75 m box on top of a black 0.75 m box; the black bottoms
            // reach depth 3.5 and are buried in the floor, as in the original scenario.
            float gateZ = 3.0f;
            float[] postX = { -1.0f, 2.0f };
            for (int i = 0; i < postX.Length; i++)
            {
                CreateBox(
                    $"Gate Post {i + 1} Red",
                    new Vector3(postX[i], -2.375f, gateZ),
                    new Vector3(0.1f, 0.75f, 0.1f),
                    red
                );
                CreateBox(
                    $"Gate Post {i + 1} Black",
                    new Vector3(postX[i], -3.125f, gateZ),
                    new Vector3(0.1f, 0.75f, 0.1f),
                    black
                );
            }

            // Crossbar across the posts at the vertical middle of the 1.5 m opening
            // (opening spans depth 2.0..3.5, middle depth 2.75).
            CreateBox(
                "Gate Crossbar",
                new Vector3(0.5f, -2.75f, gateZ),
                new Vector3(3.0f, 0.1f, 0.1f),
                gray
            );

            // Red middle bar at the width center, depth z + 0.8 = 2.8.
            CreateBox(
                "Gate Middle Bar",
                new Vector3(0.5f, -2.8f, gateZ),
                new Vector3(0.1f, 0.6f, 0.1f),
                red
            );
        }

        private static void CreateObstacles()
        {
            Material orange = CreateMaterialAsset("ObstacleOrange", new Color(1.0f, 0.06f, 0.0f));
            Material sand = CreateMaterialAsset("BoulderSand", new Color(0.85f, 0.72f, 0.35f));

            CreateObstacleSphere("Rock1", 0.3f, NedToUnity(2.4f, -1.7f, 2.7f), orange);
            CreateObstacleSphere("Rock2", 0.25f, NedToUnity(-3.1f, 3.6f, 2.75f), orange);
            CreateObstacleCylinder("Pipe1", 0.15f, 1.2f, NedToUnity(4.8f, -2.3f, 2.4f), orange);
            CreateObstacleCylinder("Pipe2", 0.1f, 0.8f, NedToUnity(-1.9f, 4.7f, 2.6f), orange);
            CreateObstacleBox("Crate1", new Vector3(0.5f, 0.4f, 0.5f), NedToUnity(0.7f, -4.5f, 2.8f), -0.5f, orange);
            CreateObstacleBox("Crate2", new Vector3(0.6f, 0.3f, 0.8f), NedToUnity(-4.2f, 0.9f, 2.85f), 0.6f, orange);
            CreateObstacleCylinder("Barrel", 0.2f, 0.6f, NedToUnity(3.5f, 2.1f, 2.7f), orange);
            CreateObstacleSphere("Boulder1", 0.4f, NedToUnity(-2.6f, -1.8f, 2.6f), sand);
            CreateObstacleSphere("SmallRock1", 0.15f, NedToUnity(1.2f, 4.1f, 2.85f), orange);
            CreateObstacleSphere("SmallRock2", 0.12f, NedToUnity(-4.7f, -2.9f, 2.88f), orange);
            CreateObstacleBox("Obstacle1", new Vector3(0.3f, 0.8f, 0.3f), NedToUnity(4.1f, 0.3f, 2.6f), -0.8f, orange);
            CreateObstacleBox("Obstacle2", new Vector3(0.2f, 0.6f, 0.4f), NedToUnity(-0.4f, -3.2f, 2.7f), 0.3f, orange);
        }

        private static GameObject CreateBox(string name, Vector3 center, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.position = center;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        private static void CreateObstacleSphere(string name, float radius, Vector3 center, Material material)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = name;
            sphere.transform.position = center;
            sphere.transform.localScale = Vector3.one * (radius * 2.0f);
            sphere.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateObstacleCylinder(string name, float radius, float height, Vector3 center, Material material)
        {
            // Unity's cylinder primitive is 1 m in diameter and 2 m tall before scaling, axis vertical.
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.position = center;
            cylinder.transform.localScale = new Vector3(radius * 2.0f, height * 0.5f, radius * 2.0f);
            cylinder.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateObstacleBox(string name, Vector3 size, Vector3 center, float yawRad, Material material)
        {
            GameObject box = CreateBox(name, center, size, material);
            box.transform.rotation = Quaternion.Euler(0.0f, yawRad * Mathf.Rad2Deg, 0.0f);
        }

        private static Material CreateMaterialAsset(string name, Color color)
        {
            Directory.CreateDirectory(MaterialsFolder);
            string path = $"{MaterialsFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject CreateVehicle()
        {
            var rosGo = new GameObject("ROS Connection");
            var ros = rosGo.AddComponent<RosConnection>();
            ros.serverIP = "127.0.0.1";
            ros.serverPort = 30052;
            ros.DisplayTf = false;

            if (!System.Linq.Enumerable.Contains(InternalEditorUtility.tags, "Vehicle"))
            {
                InternalEditorUtility.AddTag("Vehicle");
            }

            var vehicle = new GameObject("Ogopogo");
            vehicle.tag = "Vehicle";
            vehicle.transform.position = new Vector3(0.0f, -1.0f, 0.0f);

            var body = vehicle.AddComponent<Rigidbody>();
            body.mass = 25.0f;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            body.centerOfMass = Vector3.zero;

            var collider = vehicle.AddComponent<BoxCollider>();
            collider.size = new Vector3(0.50f, 0.28f, 0.75f);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Greybox Hull Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(vehicle.transform, false);
            visual.transform.localScale = collider.size;

            var dynamics = vehicle.AddComponent<UnderwaterDynamics>();
            // Realistic small AUVs carry slight reserve buoyancy so they surface passively when thrust stops.
            dynamics.displacedVolumeM3 = (body.mass / dynamics.waterDensityKgPerM3) * (1.0f + NetPositiveBuoyancyFraction);
            dynamics.centerOfBuoyancyLocal = new Vector3(0.0f, 0.02f, 0.0f);

            var thrusterController = vehicle.AddComponent<OgopogoThrusterController>();
            AddThrusters(vehicle, body, thrusterController);

            var remote = vehicle.AddComponent<OgopogoRemoteControl>();
            remote.commandAddress = "ogopogo/thruster_force";

            AddSensors(vehicle, body);
            return vehicle;
        }

        private static void AddThrusters(GameObject vehicle, Rigidbody body, OgopogoThrusterController controller)
        {
            controller.thrusters.Clear();

            // Positions and directions are the existing ROS thrust-allocation geometry converted
            // from ROS forward-left-up into Unity x-right, y-up, z-forward coordinates.
            AddThruster(vehicle, body, controller, "fli", new Vector3(-0.20f, 0.0f, 0.16f), Vector3.up);
            AddThruster(vehicle, body, controller, "fri", new Vector3(0.20f, 0.0f, 0.16f), Vector3.up);
            AddThruster(vehicle, body, controller, "bli", new Vector3(-0.20f, 0.0f, -0.16f), Vector3.up);
            AddThruster(vehicle, body, controller, "bri", new Vector3(0.20f, 0.0f, -0.16f), Vector3.up);
            AddThruster(vehicle, body, controller, "flo", new Vector3(-0.24f, 0.0f, 0.3175f), new Vector3(0.5f, 0.0f, 0.866f).normalized);
            AddThruster(vehicle, body, controller, "fro", new Vector3(0.24f, 0.0f, 0.3175f), new Vector3(-0.5f, 0.0f, 0.866f).normalized);
            AddThruster(vehicle, body, controller, "blo", new Vector3(-0.24f, 0.0f, -0.3175f), new Vector3(0.5f, 0.0f, -0.866f).normalized);
            AddThruster(vehicle, body, controller, "bro", new Vector3(0.24f, 0.0f, -0.3175f), new Vector3(-0.5f, 0.0f, -0.866f).normalized);
        }

        private static void AddThruster(
            GameObject vehicle,
            Rigidbody body,
            OgopogoThrusterController controller,
            string motorName,
            Vector3 localPosition,
            Vector3 direction)
        {
            var mount = new GameObject(motorName);
            mount.transform.SetParent(vehicle.transform, false);
            mount.transform.localPosition = localPosition;

            var thruster = mount.AddComponent<OgopogoThruster>();
            thruster.motorName = motorName;
            thruster.vehicleBody = body;
            thruster.thrustDirectionBody = direction.normalized;
            controller.thrusters.Add(thruster);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = motorName + " visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(mount.transform, false);
            visual.transform.localScale = new Vector3(0.07f, 0.07f, 0.10f);
        }

        private static void AddSensors(GameObject vehicle, Rigidbody body)
        {
            var imuGo = new GameObject("IMU");
            imuGo.transform.SetParent(vehicle.transform, false);
            var imu = imuGo.AddComponent<OkmrImuSensor>();
            imu.body = body;
            imu.frameId = "front_imu_optical_frame";
            imu.SampleFrequency = 200.0f;
            var imuGrpc = imuGo.AddComponent<OkmrImuGrpc>();
            imuGrpc.address = "ogopogo/front/imu";
            imuGrpc.UpdateFrequency = 200.0f;
            RemoveTfStreamers(imuGo);

            var depthGo = new GameObject("Depth");
            depthGo.transform.SetParent(vehicle.transform, false);
            var depth = depthGo.AddComponent<OkmrDepthSensor>();
            depth.body = vehicle.transform;
            depth.frameId = "dvl";
            depth.SampleFrequency = 8.0f;
            var depthGrpc = depthGo.AddComponent<OkmrDepthGrpc>();
            depthGrpc.address = "ogopogo/depth_raw";
            depthGrpc.UpdateFrequency = 8.0f;
            RemoveTfStreamers(depthGo);

            var dvlGo = new GameObject("DVL");
            dvlGo.transform.SetParent(vehicle.transform, false);
            var dvl = dvlGo.AddComponent<OkmrDvlSensor>();
            dvl.body = body;
            dvl.frameId = "dvl";
            dvl.SampleFrequency = 8.0f;
            var dvlGrpc = dvlGo.AddComponent<OkmrDvlGrpc>();
            dvlGrpc.address = "ogopogo/dvl_raw";
            dvlGrpc.UpdateFrequency = 8.0f;
            var dvlBeams = dvlGo.AddComponent<OkmrDvlBeamSensor>();
            dvlBeams.frameId = "dvl";
            dvlBeams.SampleFrequency = 8.0f;
            var dvlBeamsGrpc = dvlGo.AddComponent<OkmrDvlBeamsGrpc>();
            dvlBeamsGrpc.address = "ogopogo/dvl_beams";
            dvlBeamsGrpc.UpdateFrequency = 8.0f;
            RemoveTfStreamers(dvlGo);

            AddCameras(vehicle);

            var truthGo = new GameObject("Ground Truth");
            truthGo.transform.SetParent(vehicle.transform, false);
            var truth = truthGo.AddComponent<OkmrGroundTruthSensor>();
            truth.body = body;
            truth.frameId = "base_link";
            truth.SampleFrequency = 50.0f;
            var truthPose = truthGo.AddComponent<OkmrGroundTruthPoseGrpc>();
            truthPose.address = "ogopogo/ground_truth_pose";
            truthPose.UpdateFrequency = 50.0f;
            var truthTwist = truthGo.AddComponent<OkmrGroundTruthTwistGrpc>();
            truthTwist.address = "ogopogo/ground_truth_twist";
            truthTwist.UpdateFrequency = 50.0f;
            RemoveTfStreamers(truthGo);
        }

        private static void AddCameras(GameObject vehicle)
        {
            Shader depthShader = AssetDatabase.LoadAssetAtPath<Shader>(DepthShaderPath);
            if (depthShader == null)
            {
                Debug.LogError($"[OkmrSceneBootstrap] Missing depth shader at {DepthShaderPath}");
            }

            AddCameraPair(
                vehicle,
                "Front Camera",
                new Vector3(0.0f, 0.0f, 0.22f),
                Quaternion.identity,
                "front_color_optical_frame",
                "front_depth_optical_frame",
                "ogopogo/front/color",
                "ogopogo/front/depth",
                FrontMinDepthM,
                FrontMaxDepthM,
                FrontDepthNoiseCoefficient,
                5101,
                depthShader
            );

            AddCameraPair(
                vehicle,
                "Bottom Camera",
                new Vector3(0.0f, -0.05f, -0.025f),
                Quaternion.Euler(45.0f, 0.0f, 0.0f),
                "bottom_color_optical_frame",
                "bottom_depth_optical_frame",
                "ogopogo/bottom/color",
                "ogopogo/bottom/depth",
                BottomMinDepthM,
                BottomMaxDepthM,
                BottomDepthNoiseCoefficient,
                5201,
                depthShader
            );
        }

        private static void AddCameraPair(
            GameObject vehicle,
            string name,
            Vector3 localPosition,
            Quaternion localRotation,
            string colorFrameId,
            string depthFrameId,
            string colorAddress,
            string depthAddress,
            float minDepthM,
            float maxDepthM,
            float noiseCoefficient,
            int noiseSeed,
            Shader depthShader)
        {
            var mount = new GameObject(name);
            mount.transform.SetParent(vehicle.transform, false);
            mount.transform.localPosition = localPosition;
            mount.transform.localRotation = localRotation;

            float verticalFov = VerticalCameraFovDeg();

            var colorGo = new GameObject("Color");
            colorGo.transform.SetParent(mount.transform, false);
            var colorCamera = colorGo.AddComponent<Camera>();
            ConfigureSceneCamera(colorCamera, verticalFov);
            var colorSensor = colorGo.AddComponent<OkmrColorCameraSensor>();
            colorSensor.ImageWidth = CameraImageWidth;
            colorSensor.ImageHeight = CameraImageHeight;
            colorSensor.frameId = colorFrameId;
            colorSensor.SampleFrequency = CameraRateHz;
            var colorGrpc = colorGo.AddComponent<OkmrColorCameraGrpc>();
            colorGrpc.address = colorAddress;
            colorGrpc.UpdateFrequency = CameraRateHz;
            RemoveTfStreamers(colorGo);

            var depthGo = new GameObject("Depth");
            depthGo.transform.SetParent(mount.transform, false);
            var depthCamera = depthGo.AddComponent<Camera>();
            ConfigureSceneCamera(depthCamera, verticalFov);
            var depthSensor = depthGo.AddComponent<OkmrDepthCameraSensor>();
            depthSensor.ImageWidth = CameraImageWidth;
            depthSensor.ImageHeight = CameraImageHeight;
            depthSensor.horizontalFovDeg = CameraHorizontalFovDeg;
            depthSensor.minDepthM = minDepthM;
            depthSensor.maxDepthM = maxDepthM;
            depthSensor.noiseSigmaCoefficient = noiseCoefficient;
            depthSensor.noiseSeed = noiseSeed;
            depthSensor.depthShader = depthShader;
            depthSensor.frameId = depthFrameId;
            depthSensor.SampleFrequency = CameraRateHz;
            var depthGrpc = depthGo.AddComponent<OkmrDepthCameraGrpc>();
            depthGrpc.address = depthAddress;
            depthGrpc.UpdateFrequency = CameraRateHz;
            RemoveTfStreamers(depthGo);
        }

        private static void ConfigureSceneCamera(Camera camera, float verticalFov)
        {
            camera.fieldOfView = verticalFov;
            camera.nearClipPlane = 0.03f;
            camera.farClipPlane = 20.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = WaterColor;
        }

        private static float VerticalCameraFovDeg()
        {
            float horizontal = CameraHorizontalFovDeg * Mathf.Deg2Rad * 0.5f;
            return Mathf.Rad2Deg * 2.0f * Mathf.Atan(
                Mathf.Tan(horizontal) * CameraImageHeight / (float)CameraImageWidth
            );
        }

        private static void RemoveTfStreamers(GameObject target)
        {
            foreach (TfStreamerGrpc streamer in target.GetComponents<TfStreamerGrpc>())
            {
                Object.DestroyImmediate(streamer);
            }
        }
    }
}
