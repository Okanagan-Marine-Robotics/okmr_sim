using System;
using Marus.Core;
using UnityEngine;

namespace OkmrSim.Sensors
{
    /// <summary>Positive meters below the Unity water plane y=0.</summary>
    public class OkmrDepthSensor : SensorBase
    {
        public Transform body;

        [NonSerialized] public double depth;
        [NonSerialized] public double covariance;

        protected override void SampleSensor()
        {
            Transform source = body != null ? body : transform;
            depth = Math.Max(0.0, -source.position.y);
            hasData = true;
        }
    }
}
