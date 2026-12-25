using Geometry;
using Marus.Core;
using Marus.Networking;
using Sensorstreaming;
using Std;
using UnityEngine;
using static Sensorstreaming.SensorStreaming;

namespace OkmrSim.Sensors
{
    /// <summary>
    /// Streams noiseless ground-truth twist over MARUS's generic twist-carrying DVL request.
    /// The distinct address keeps it separate from the measured DVL stream.
    /// </summary>
    [RequireComponent(typeof(OkmrGroundTruthSensor))]
    public class OkmrGroundTruthTwistGrpc : SensorStreamer<SensorStreamingClient, DvlStreamingRequest>
    {
        private OkmrGroundTruthSensor sensor;

        private new void Start()
        {
            sensor = GetComponent<OkmrGroundTruthSensor>();
            StreamSensor(sensor, streamingClient.StreamDvlSensor);
            base.Start();
        }

        protected override DvlStreamingRequest ComposeMessage()
        {
            var twist = new TwistWithCovarianceStamped
            {
                Header = new Header
                {
                    FrameId = "unity_body",
                    Timestamp = TimeHandler.Instance.TimeDouble
                },
                Twist = new TwistWithCovariance
                {
                    Twist = new Twist
                    {
                        Linear = sensor.linearVelocityUnityBody.AsMsg(),
                        Angular = sensor.angularVelocityUnityBody.AsMsg()
                    }
                }
            };
            twist.Twist.Covariance.AddRange(new double[36]);

            return new DvlStreamingRequest
            {
                Address = address,
                Data = twist
            };
        }
    }
}
