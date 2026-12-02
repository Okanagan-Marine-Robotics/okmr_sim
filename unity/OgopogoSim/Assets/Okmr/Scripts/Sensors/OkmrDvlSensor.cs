using System;
using Marus.Core;
using UnityEngine;

namespace OkmrSim.Sensors
{
    /// <summary>
    /// Rigidbody-backed ground velocity sample in Unity body axes.
    /// The motion-first vehicle treats the DVL as mounted at the body origin.
    /// </summary>
    public class OkmrDvlSensor : SensorBase
    {
        public Rigidbody body;

        [NonSerialized] public Vector3 groundVelocityUnityBody;
        [NonSerialized] public double[] velocityCovariance = new double[36];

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

            groundVelocityUnityBody = Quaternion.Inverse(body.rotation) * body.linearVelocity;
            hasData = true;
        }
    }
}
