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

            var cameraGo = new GameObject("Scene Camera");
            cameraGo.transform.position = new Vector3(3.0f, 0.8f, -4.0f);
            Vector3 target = new Vector3(0.0f, -1.0f, 0.0f);
            cameraGo.transform.rotation = Quaternion.LookRotation(target - cameraGo.transform.position, Vector3.up);
            var camera = cameraGo.AddComponent<Camera>();
            camera.fieldOfView = 55.0f;
        }

        private static void CreatePool()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Pool Floor";
            floor.transform.position = new Vector3(0.0f, -3.1f, 0.0f);
            floor.transform.localScale = new Vector3(8.0f, 0.2f, 8.0f);

            CreateWall("North Wall", new Vector3(0.0f, -1.5f, 4.0f), new Vector3(8.0f, 3.2f, 0.2f));
            CreateWall("South Wall", new Vector3(0.0f, -1.5f, -4.0f), new Vector3(8.0f, 3.2f, 0.2f));
            CreateWall("East Wall", new Vector3(4.0f, -1.5f, 0.0f), new Vector3(0.2f, 3.2f, 8.0f));
            CreateWall("West Wall", new Vector3(-4.0f, -1.5f, 0.0f), new Vector3(0.2f, 3.2f, 8.0f));
        }

        private static void CreateWall(string name, Vector3 position, Vector3 scale)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.position = position;
            wall.transform.localScale = scale;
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
            dynamics.displacedVolumeM3 = body.mass / dynamics.waterDensityKgPerM3;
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
            RemoveTfStreamers(dvlGo);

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

        private static void RemoveTfStreamers(GameObject target)
        {
            foreach (TfStreamerGrpc streamer in target.GetComponents<TfStreamerGrpc>())
            {
                Object.DestroyImmediate(streamer);
            }
        }
    }
}
