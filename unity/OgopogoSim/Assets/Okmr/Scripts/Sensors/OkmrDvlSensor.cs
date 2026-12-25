using System;
using Marus.Core;
using OkmrSim.Utilities;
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

        [Header("Noise")]
        public float velocityNoiseSigmaBase = 0.005f;
        public float velocityNoiseSigmaPerSpeed = 0.005f;
        public int noiseSeed = 2001;

        [NonSerialized] public Vector3 groundVelocityUnityBody;
        [NonSerialized] public double[] velocityCovariance = new double[36];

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

            Vector3 velocity = Quaternion.Inverse(body.rotation) * body.linearVelocity;
            float sigmaX = velocityNoiseSigmaBase + velocityNoiseSigmaPerSpeed * Mathf.Abs(velocity.x);
            float sigmaY = velocityNoiseSigmaBase + velocityNoiseSigmaPerSpeed * Mathf.Abs(velocity.y);
            float sigmaZ = velocityNoiseSigmaBase + velocityNoiseSigmaPerSpeed * Mathf.Abs(velocity.z);
            velocity.x += OkmrNoise.Gaussian(noiseRandom, sigmaX);
            velocity.y += OkmrNoise.Gaussian(noiseRandom, sigmaY);
            velocity.z += OkmrNoise.Gaussian(noiseRandom, sigmaZ);
            groundVelocityUnityBody = velocity;

            velocityCovariance[0] = sigmaX * sigmaX;
            velocityCovariance[7] = sigmaY * sigmaY;
            velocityCovariance[14] = sigmaZ * sigmaZ;
            hasData = true;
        }
    }
}
