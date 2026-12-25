using System;
using Marus.Core;
using OkmrSim.Utilities;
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

        [Header("Noise")]
        public float accelNoiseSigma = 0.005f;
        public float gyroNoiseSigma = 0.005f;
        public int noiseSeed = 1001;

        [NonSerialized] public Vector3 linearAccelerationUnityBody;
        [NonSerialized] public Vector3 angularVelocityUnityBody;
        [NonSerialized] public Quaternion orientationUnity = Quaternion.identity;
        [NonSerialized] public double[] linearAccelerationCovariance = new double[9];
        [NonSerialized] public double[] angularVelocityCovariance = new double[9];
        [NonSerialized] public double[] orientationCovariance = new double[9];

        private Vector3 lastLocalVelocity;
        private double lastSampleTime = double.NegativeInfinity;
        private bool hasLastVelocity;
        private System.Random noiseRandom;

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

            noiseRandom ??= new System.Random(noiseSeed);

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

            linearAccelerationUnityBody.x += OkmrNoise.Gaussian(noiseRandom, accelNoiseSigma);
            linearAccelerationUnityBody.y += OkmrNoise.Gaussian(noiseRandom, accelNoiseSigma);
            linearAccelerationUnityBody.z += OkmrNoise.Gaussian(noiseRandom, accelNoiseSigma);
            angularVelocityUnityBody.x += OkmrNoise.Gaussian(noiseRandom, gyroNoiseSigma);
            angularVelocityUnityBody.y += OkmrNoise.Gaussian(noiseRandom, gyroNoiseSigma);
            angularVelocityUnityBody.z += OkmrNoise.Gaussian(noiseRandom, gyroNoiseSigma);

            double accelVariance = accelNoiseSigma * accelNoiseSigma;
            double gyroVariance = gyroNoiseSigma * gyroNoiseSigma;
            linearAccelerationCovariance[0] = accelVariance;
            linearAccelerationCovariance[4] = accelVariance;
            linearAccelerationCovariance[8] = accelVariance;
            angularVelocityCovariance[0] = gyroVariance;
            angularVelocityCovariance[4] = gyroVariance;
            angularVelocityCovariance[8] = gyroVariance;

            lastLocalVelocity = localVelocity;
            lastSampleTime = now;
            hasData = true;
        }
    }
}
