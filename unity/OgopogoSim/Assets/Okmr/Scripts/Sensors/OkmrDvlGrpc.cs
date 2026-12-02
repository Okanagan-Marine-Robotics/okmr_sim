using Geometry;
using Marus.Core;
using Marus.Networking;
using Sensorstreaming;
using Std;
using UnityEngine;
using static Sensorstreaming.SensorStreaming;

namespace OkmrSim.Sensors
{
    [RequireComponent(typeof(OkmrDvlSensor))]
    public class OkmrDvlGrpc : SensorStreamer<SensorStreamingClient, DvlStreamingRequest>
    {
        private OkmrDvlSensor sensor;

        private new void Start()
        {
            sensor = GetComponent<OkmrDvlSensor>();
            StreamSensor(sensor, streamingClient.StreamDvlSensor);
            base.Start();
        }

        protected override DvlStreamingRequest ComposeMessage()
        {
            var twist = new TwistWithCovarianceStamped
            {
                Header = new Header
                {
                    FrameId = sensor.frameId,
                    Timestamp = TimeHandler.Instance.TimeDouble
                },
                Twist = new TwistWithCovariance
                {
                    Twist = new Twist
                    {
                        Linear = sensor.groundVelocityUnityBody.Unity2Body().AsMsg()
                    }
                }
            };
            twist.Twist.Covariance.AddRange(sensor.velocityCovariance);

            return new DvlStreamingRequest
            {
                Address = address,
                Data = twist
            };
        }
    }
}
