using UnityEngine;

namespace OkmrSim.Utilities
{
    public static class OkmrNoise
    {
        public static float Gaussian(System.Random random, float sigma)
        {
            if (sigma <= 0.0f || random == null)
            {
                return 0.0f;
            }

            float u1 = 1.0f - (float)random.NextDouble();
            float u2 = (float)random.NextDouble();
            return sigma * Mathf.Sqrt(-2.0f * Mathf.Log(u1)) * Mathf.Cos(2.0f * Mathf.PI * u2);
        }
    }
}
