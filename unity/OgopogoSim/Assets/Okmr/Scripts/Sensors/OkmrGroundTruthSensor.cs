using System;
using Marus.Core;
using UnityEngine;

namespace OkmrSim.Sensors
{
    /// <summary>
    /// Noiseless rigidbody state in Unity coordinates. Python performs the ROS frame conversion
    /// so the conversion is unit-testable outside Unity.
    /// </summary>
    public class OkmrGroundTruthSensor : SensorBase
    {
        public Rigidbody body;

        [NonSerialized] public Vector3 positionUnityWorld;
        [NonSerialized] public Quaternion orientationUnity = Quaternion.identity;
        [NonSerialized] public Vector3 linearVelocityUnityBody;
        [NonSerialized] public Vector3 angularVelocityUnityBody;

        protected override void SampleSensor()
        {
            if (body == null)
            {
                body = GetComponentInParent<Rigidbody>();
                if (body == null)
                {
                    return;
                }
            }

            Quaternion inverseRotation = Quaternion.Inverse(body.rotation);
            positionUnityWorld = body.position;
            orientationUnity = body.rotation;
            linearVelocityUnityBody = inverseRotation * body.linearVelocity;
            angularVelocityUnityBody = inverseRotation * body.angularVelocity;
            hasData = true;
        }
    }
}
