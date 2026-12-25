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

    /// <summary>
    /// Stateful Gaussian generator backed by a large precomputed unit-normal table. Depth images
    /// need hundreds of thousands of samples per frame, so evaluating transcendental functions per
    /// pixel dominates the editor main loop. The table is larger than one image and indexed
    /// continuously, which keeps samples deterministic without repeating within a frame.
    /// </summary>
    public sealed class OkmrGaussianNoise
    {
        private const int TableBits = 20;
        private const int TableSize = 1 << TableBits;
        private const int TableMask = TableSize - 1;

        private readonly float[] samples = new float[TableSize];
        private int index;

        public OkmrGaussianNoise(int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < TableSize; i += 2)
            {
                double x;
                double y;
                double radiusSquared;
                do
                {
                    x = 2.0 * random.NextDouble() - 1.0;
                    y = 2.0 * random.NextDouble() - 1.0;
                    radiusSquared = x * x + y * y;
                } while (radiusSquared >= 1.0 || radiusSquared == 0.0);

                double scale = System.Math.Sqrt(-2.0 * System.Math.Log(radiusSquared) / radiusSquared);
                samples[i] = (float)(x * scale);
                samples[i + 1] = (float)(y * scale);
            }
        }

        public float Gaussian(float sigma)
        {
            if (sigma <= 0.0f)
            {
                return 0.0f;
            }

            float unit = samples[index];
            index = (index + 1) & TableMask;
            return sigma * unit;
        }
    }
}
