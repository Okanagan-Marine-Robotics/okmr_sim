using Geometry;
using Marus.Core;
using Marus.Networking;
using Sensorstreaming;
using Std;
using UnityEngine;
using static Sensorstreaming.SensorStreaming;
using ProtoPose = Geometry.Pose;
using ProtoQuaternion = Geometry.Quaternion;

namespace OkmrSim.Sensors
{
    [RequireComponent(typeof(OkmrGroundTruthSensor))]
    public class OkmrGroundTruthPoseGrpc : SensorStreamer<SensorStreamingClient, PoseStreamingRequest>
    {
        private OkmrGroundTruthSensor sensor;

        private new void Start()
        {
            sensor = GetComponent<OkmrGroundTruthSensor>();
            StreamSensor(sensor, streamingClient.StreamPoseSensor);
            base.Start();
        }

        protected override PoseStreamingRequest ComposeMessage()
        {
            return new PoseStreamingRequest
            {
                Address = address,
                Data = new PoseWithCovarianceStamped
                {
                    Header = new Header
                    {
                        FrameId = "unity_world",
                        Timestamp = TimeHandler.Instance.TimeDouble
                    },
                    Pose = new PoseWithCovariance
                    {
                        Pose = new ProtoPose
                        {
                            Position = new Point
                            {
                                X = sensor.positionUnityWorld.x,
                                Y = sensor.positionUnityWorld.y,
                                Z = sensor.positionUnityWorld.z
                            },
                            Orientation = new ProtoQuaternion
                            {
                                X = sensor.orientationUnity.x,
                                Y = sensor.orientationUnity.y,
                                Z = sensor.orientationUnity.z,
                                W = sensor.orientationUnity.w
                            }
                        }
                    }
                }
            };
        }
    }
}
