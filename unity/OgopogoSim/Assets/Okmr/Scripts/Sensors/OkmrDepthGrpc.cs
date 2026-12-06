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
    [RequireComponent(typeof(OkmrDepthSensor))]
    public class OkmrDepthGrpc : SensorStreamer<SensorStreamingClient, DepthStreamingRequest>
    {
        private OkmrDepthSensor sensor;

        private new void Start()
        {
            sensor = GetComponent<OkmrDepthSensor>();
            StreamSensor(sensor, streamingClient.StreamDepthSensor);
            base.Start();
        }

        protected override DepthStreamingRequest ComposeMessage()
        {
            var output = new DepthStreamingRequest
            {
                Address = address,
                Data = new PoseWithCovarianceStamped
                {
                    Header = new Header
                    {
                        FrameId = sensor.frameId,
                        Timestamp = TimeHandler.Instance.TimeDouble
                    },
                    Pose = new PoseWithCovariance
                    {
                        Pose = new ProtoPose
                        {
                            Position = new Point { X = 0.0, Y = 0.0, Z = sensor.depth },
                            Orientation = new ProtoQuaternion { W = 1.0 }
                        }
                    }
                }
            };

            var covariance = new double[36];
            covariance[14] = sensor.covariance;
            output.Data.Pose.Covariance.AddRange(covariance);
            return output;
        }
    }
}
