using Google.Protobuf;
using Marus.Core;
using Marus.Networking;
using Sensorstreaming;
using Std;
using UnityEngine;
using static Sensorstreaming.SensorStreaming;

namespace OkmrSim.Sensors
{
    [RequireComponent(typeof(OkmrDepthCameraSensor))]
    public class OkmrDepthCameraGrpc : SensorStreamer<SensorStreamingClient, CameraStreamingRequest>
    {
        private OkmrDepthCameraSensor sensor;

        private new void Start()
        {
            sensor = GetComponent<OkmrDepthCameraSensor>();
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
                        Encoding = "16UC1",
                        Step = (uint)(sensor.ImageWidth * 2),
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
