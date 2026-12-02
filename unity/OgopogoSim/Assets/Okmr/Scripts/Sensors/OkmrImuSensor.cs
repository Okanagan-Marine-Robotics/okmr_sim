using System;
using Marus.Core;
using UnityEngine;

namespace OkmrSim.Sensors
{
    /// <summary>
    /// Rigidbody-backed IMU sample in Unity body axes.
    /// Acceleration is estimated by differentiating body-frame velocity and includes
    /// the upward specific force caused by gravity when the vehicle is stationary.
    /// </summary>
    public class OkmrImuSensor : SensorBase
    {
        public Rigidbody body;
        public bool includeGravitySpecificForce = true;

        [NonSerialized] public Vector3 linearAccelerationUnityBody;
        [NonSerialized] public Vector3 angularVelocityUnityBody;
        [NonSerialized] public Quaternion orientationUnity = Quaternion.identity;
        [NonSerialized] public double[] linearAccelerationCovariance = new double[9];
        [NonSerialized] public double[] angularVelocityCovariance = new double[9];
        [NonSerialized] public double[] orientationCovariance = new double[9];

        private Vector3 lastLocalVelocity;
        private double lastSampleTime = double.NegativeInfinity;
        private bool hasLastVelocity;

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

            double now = Time.fixedTimeAsDouble;
            Quaternion inverseRotation = Quaternion.Inverse(body.rotation);
            Vector3 localVelocity = inverseRotation * body.linearVelocity;

            if (hasLastVelocity)
            {
                double dt = now - lastSampleTime;
                if (dt > 0.0)
                {
                    linearAccelerationUnityBody = (localVelocity - lastLocalVelocity) / (float)dt;
                }
            }
            else
            {
                linearAccelerationUnityBody = Vector3.zero;
                hasLastVelocity = true;
            }

            if (includeGravitySpecificForce)
            {
                linearAccelerationUnityBody -= inverseRotation * Physics.gravity;
            }

            // Rigidbody.angularVelocity is world-space in Unity PhysX. Convert it into body axes.
            angularVelocityUnityBody = inverseRotation * body.angularVelocity;
            orientationUnity = body.rotation;

            lastLocalVelocity = localVelocity;
            lastSampleTime = now;
            hasData = true;
        }
    }
}
