using Point = Geometry.Point;
using Marus.Core;
using Marus.Networking;
using Sensorstreaming;
using Std;
using UnityEngine;
using static Sensorstreaming.SensorStreaming;

namespace OkmrSim.Sensors
{
    [RequireComponent(typeof(OkmrDvlBeamSensor))]
    public class OkmrDvlBeamsGrpc : SensorStreamer<SensorStreamingClient, PointCloudStreamingRequest>
    {
        private OkmrDvlBeamSensor sensor;

        private new void Start()
        {
            sensor = GetComponent<OkmrDvlBeamSensor>();
            MessageQueueSize = 4;
            StreamSensor(sensor, streamingClient.StreamSonarSensor);
            base.Start();
        }

        protected override PointCloudStreamingRequest ComposeMessage()
        {
            var output = new PointCloudStreamingRequest
            {
                Address = address,
                Data = new Sensor.PointCloud
                {
                    Header = new Header
                    {
                        FrameId = sensor.frameId,
                        Timestamp = TimeHandler.Instance.TimeDouble
                    }
                }
            };

            for (int i = 0; i < 4; i++)
            {
                Vector3 point = sensor.beamHitPointsRosBody[i];
                output.Data.Points.Add(new Point { X = point.x, Y = point.y, Z = point.z });
            }
            return output;
        }
    }
}
