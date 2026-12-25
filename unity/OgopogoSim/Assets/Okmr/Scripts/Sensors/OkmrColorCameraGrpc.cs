using Google.Protobuf;
using Marus.Core;
using Marus.Networking;
using Sensorstreaming;
using Std;
using UnityEngine;
using static Sensorstreaming.SensorStreaming;

namespace OkmrSim.Sensors
{
    [RequireComponent(typeof(OkmrColorCameraSensor))]
    public class OkmrColorCameraGrpc : SensorStreamer<SensorStreamingClient, CameraStreamingRequest>
    {
        private OkmrColorCameraSensor sensor;

        private new void Start()
        {
            sensor = GetComponent<OkmrColorCameraSensor>();
            MessageQueueSize = 2;
            StreamSensor(sensor, streamingClient.StreamCameraSensor);
            base.Start();
        }

        protected override CameraStreamingRequest ComposeMessage()
        {
            if (sensor == null)
            {
                return null;
            }

            lock (sensor.DataLock)
            {
                if (!sensor.hasData || sensor.Data == null || sensor.Data.Length == 0)
                {
                    return null;
                }

                return new CameraStreamingRequest
                {
                    Address = address,
                    Image = new Sensor.Image
                    {
                        Header = new Header
                        {
                            FrameId = sensor.frameId,
                            Timestamp = TimeHandler.Instance.TimeDouble
                        },
                        Encoding = "rgb8",
                        Step = (uint)(sensor.ImageWidth * 3),
                        Height = (uint)sensor.ImageHeight,
                        Width = (uint)sensor.ImageWidth,
                        IsBigEndian = false,
                        Data = ByteString.CopyFrom(sensor.Data)
                    }
                };
            }
        }
    }
}
