using System;
using Marus.Core;
using OkmrSim.Utilities;
using UnityEngine;

namespace OkmrSim.Sensors
{
    /// <summary>
    /// Raycasts the four DVL beams and stores hit positions relative to the DVL in ROS body FLU.
    /// A zero vector means no valid hit.
    /// </summary>
    public class OkmrDvlBeamSensor : SensorBase
    {
        [Header("Beam Geometry")]
        public float tiltFromDownDeg = 22.5f;
        public float minRangeM = 0.05f;
        public float maxRangeM = 50.0f;

        [Header("Noise")]
        public float verticalNoiseSigma = 0.005f;
        public int noiseSeed = 4001;

        [NonSerialized] public Vector3[] beamHitPointsRosBody = new Vector3[4];

        private static readonly float[] AzimuthsDeg = { 45.0f, 135.0f, 225.0f, 315.0f };
        private System.Random noiseRandom;

        protected override void SampleSensor()
        {
            noiseRandom ??= new System.Random(noiseSeed);
            Transform vehicleTransform = vehicle;

            for (int i = 0; i < AzimuthsDeg.Length; i++)
            {
                beamHitPointsRosBody[i] = Vector3.zero;
                Vector3 direction = BeamDirectionWorld(AzimuthsDeg[i]);
                RaycastHit[] hits = Physics.RaycastAll(transform.position, direction, maxRangeM);
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (RaycastHit hit in hits)
                {
                    if (hit.distance < minRangeM)
                    {
                        continue;
                    }
                    if (hit.collider != null && hit.collider.transform.IsChildOf(vehicleTransform))
                    {
                        continue;
                    }

                    Vector3 localHit = transform.InverseTransformPoint(hit.point);
                    Vector3 rosHit = UnityFrameConversions.UnityToRosBodyVector(localHit);
                    rosHit.z += OkmrNoise.Gaussian(noiseRandom, verticalNoiseSigma);
                    beamHitPointsRosBody[i] = rosHit;
                    break;
                }
            }

            hasData = true;
        }

        private Vector3 BeamDirectionWorld(float azimuthDeg)
        {
            float tilt = tiltFromDownDeg * Mathf.Deg2Rad;
            float azimuth = azimuthDeg * Mathf.Deg2Rad;
            float horizontal = Mathf.Sin(tilt);
            Vector3 rosDirection = new Vector3(
                Mathf.Cos(azimuth) * horizontal,
                Mathf.Sin(azimuth) * horizontal,
                -Mathf.Cos(tilt)
            );
            Vector3 localUnityDirection = UnityFrameConversions.RosBodyToUnityVector(rosDirection);
            return transform.TransformDirection(localUnityDirection).normalized;
        }
    }
}
