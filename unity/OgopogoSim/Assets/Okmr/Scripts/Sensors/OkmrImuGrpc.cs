using Marus.Core;
using Marus.Networking;
using Sensor;
using Sensorstreaming;
using Std;
using UnityEngine;
using static Sensorstreaming.SensorStreaming;

namespace OkmrSim.Sensors
{
    [RequireComponent(typeof(OkmrImuSensor))]
    public class OkmrImuGrpc : SensorStreamer<SensorStreamingClient, ImuStreamingRequest>
    {
        private OkmrImuSensor sensor;

        private new void Start()
        {
            sensor = GetComponent<OkmrImuSensor>();
            StreamSensor(sensor, streamingClient.StreamImuSensor);
            base.Start();
        }

        protected override ImuStreamingRequest ComposeMessage()
        {
            var imuOut = new Imu
            {
                Header = new Header
                {
                    FrameId = sensor.frameId,
                    Timestamp = TimeHandler.Instance.TimeDouble
                },
                Orientation = sensor.orientationUnity.Unity2Map().AsMsg(),
                // Unity and ROS use opposite angular handedness, hence the sign flip before axis conversion.
                AngularVelocity = (-sensor.angularVelocityUnityBody).Unity2Body().AsMsg(),
                LinearAcceleration = sensor.linearAccelerationUnityBody.Unity2Body().AsMsg()
            };
            imuOut.OrientationCovariance.AddRange(sensor.orientationCovariance);
            imuOut.LinearAccelerationCovariance.AddRange(sensor.linearAccelerationCovariance);
            imuOut.AngularVelocityCovariance.AddRange(sensor.angularVelocityCovariance);

            return new ImuStreamingRequest
            {
                Data = imuOut,
                Address = address
            };
        }
    }
}
