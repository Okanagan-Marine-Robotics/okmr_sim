using System;
using Marus.Core;
using OkmrSim.Utilities;
using UnityEngine;

namespace OkmrSim.Sensors
{
    /// <summary>Positive meters below the Unity water plane y=0.</summary>
    public class OkmrDepthSensor : SensorBase
    {
        public Transform body;

        [Header("Noise")]
        public float depthNoiseSigma = 0.001f;
        public int noiseSeed = 3001;

        [NonSerialized] public double depth;
        [NonSerialized] public double covariance;

        private System.Random noiseRandom;

        protected override void SampleSensor()
        {
            noiseRandom ??= new System.Random(noiseSeed);
            Transform source = body != null ? body : transform;
            float noisyDepth = -source.position.y + OkmrNoise.Gaussian(noiseRandom, depthNoiseSigma);
            depth = Math.Max(0.0, noisyDepth);
            covariance = depthNoiseSigma * depthNoiseSigma;
            hasData = true;
        }
    }
}
