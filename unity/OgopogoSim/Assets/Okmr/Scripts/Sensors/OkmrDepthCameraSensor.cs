using System;
using System.Threading;
using System.Threading.Tasks;
using Marus.Core;
using OkmrSim.Utilities;
using UnityEngine;
using UnityEngine.Rendering;

namespace OkmrSim.Sensors
{
    /// <summary>
    /// Renders planar eye depth into an RFloat target and exposes top-row-first little-endian 16UC1 millimetres.
    /// Invalid or out-of-range pixels are zero.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class OkmrDepthCameraSensor : SensorBase
    {
        public int ImageWidth = 640;
        public int ImageHeight = 480;
        public float horizontalFovDeg = 62.0f;
        public float minDepthM = 0.4f;
        public float maxDepthM = 6.0f;
        public float noiseSigmaCoefficient = 0.005f;
        public int noiseSeed = 5001;
        public Shader depthShader;

        [HideInInspector] public byte[] Data;
        public object DataLock => bufferLock;

        private Camera sensorCamera;
        private RenderTexture renderTexture;
        private byte[] frontBuffer;
        private byte[] backBuffer;
        private readonly object bufferLock = new object();
        private OkmrGaussianNoise noiseRandom;
        private float[] conversionFloats;
        private int conversionActive;
        private bool warnedMissingShader;

        private void Start()
        {
            sensorCamera = GetComponent<Camera>();
            sensorCamera.enabled = false;
            sensorCamera.clearFlags = CameraClearFlags.SolidColor;
            sensorCamera.backgroundColor = Color.black;
            sensorCamera.fieldOfView = VerticalFovDeg();
            sensorCamera.nearClipPlane = 0.03f;
            sensorCamera.farClipPlane = Mathf.Max(1.0f, maxDepthM + 1.0f);
            noiseRandom = new OkmrGaussianNoise(noiseSeed);
            InitializeBuffers();
        }

        public float VerticalFovDeg()
        {
            float horizontal = horizontalFovDeg * Mathf.Deg2Rad * 0.5f;
            return Mathf.Rad2Deg * 2.0f * Mathf.Atan(Mathf.Tan(horizontal) * ImageHeight / (float)ImageWidth);
        }

        private void InitializeBuffers()
        {
            ReleaseTexture();
            renderTexture = new RenderTexture(ImageWidth, ImageHeight, 0, RenderTextureFormat.RFloat)
            {
                name = $"{gameObject.name}_DepthRT",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            renderTexture.Create();
            sensorCamera.targetTexture = renderTexture;

            int byteCount = ImageWidth * ImageHeight * 2;
            lock (bufferLock)
            {
                frontBuffer = new byte[byteCount];
                backBuffer = new byte[byteCount];
                conversionFloats = new float[ImageWidth * ImageHeight];
                Data = frontBuffer;
            }
        }

        protected override void SampleSensor()
        {
            if (depthShader == null)
            {
                if (!warnedMissingShader)
                {
                    Debug.LogError($"[OkmrDepthCameraSensor] No depth shader assigned on {gameObject.name}");
                    warnedMissingShader = true;
                }
                return;
            }
            if (renderTexture == null || renderTexture.width != ImageWidth || renderTexture.height != ImageHeight)
            {
                InitializeBuffers();
            }

            if (conversionActive != 0)
            {
                return;
            }

            sensorCamera.fieldOfView = VerticalFovDeg();
            sensorCamera.farClipPlane = Mathf.Max(1.0f, maxDepthM + 1.0f);
            sensorCamera.RenderWithShader(depthShader, "RenderType");
            AsyncGPUReadback.Request(renderTexture, 0, TextureFormat.RFloat, ReadbackCompleted);
        }

        private void ReadbackCompleted(AsyncGPUReadbackRequest request)
        {
            if (request.hasError)
            {
                Debug.LogWarning($"[OkmrDepthCameraSensor] AsyncGPUReadback error on {gameObject.name}");
                return;
            }

            var nativeData = request.GetData<float>();
            int pixelCount = ImageWidth * ImageHeight;
            if (nativeData.Length != pixelCount)
            {
                return;
            }
            if (conversionFloats == null || conversionFloats.Length != pixelCount)
            {
                conversionFloats = new float[pixelCount];
            }
            if (Interlocked.CompareExchange(ref conversionActive, 1, 0) != 0)
            {
                return;
            }

            nativeData.CopyTo(conversionFloats);
            int width = ImageWidth;
            int height = ImageHeight;
            float minDepth = minDepthM;
            float maxDepth = maxDepthM;
            float noiseCoefficient = noiseSigmaCoefficient;
            Task.Run(() => ConvertReadback(width, height, minDepth, maxDepth, noiseCoefficient));
        }

        private void ConvertReadback(int width, int height, float minDepth, float maxDepth, float noiseCoefficient)
        {
            try
            {
                int pixelCount = width * height;
                byte[] target;
                lock (bufferLock)
                {
                    if (backBuffer == null || backBuffer.Length != pixelCount * 2)
                    {
                        backBuffer = new byte[pixelCount * 2];
                    }
                    target = backBuffer;
                }

                for (int outY = 0; outY < height; outY++)
                {
                    int sourceY = height - 1 - outY;
                    int sourceRow = sourceY * width;
                    int outputRow = outY * width;
                    for (int x = 0; x < width; x++)
                    {
                        float depth = conversionFloats[sourceRow + x];
                        int millimetres = 0;
                        if (float.IsFinite(depth) && depth >= minDepth && depth <= maxDepth)
                        {
                            float sigma = noiseCoefficient * depth * depth;
                            float noisyDepth = depth + noiseRandom.Gaussian(sigma);
                            if (noisyDepth >= minDepth && noisyDepth <= maxDepth)
                            {
                                millimetres = (int)(noisyDepth * 1000.0f + 0.5f);
                                if (millimetres > ushort.MaxValue)
                                {
                                    millimetres = ushort.MaxValue;
                                }
                            }
                        }

                        int outputIndex = (outputRow + x) * 2;
                        target[outputIndex] = (byte)(millimetres & 0xff);
                        target[outputIndex + 1] = (byte)(millimetres >> 8);
                    }
                }

                lock (bufferLock)
                {
                    byte[] oldFront = frontBuffer;
                    frontBuffer = backBuffer;
                    backBuffer = oldFront;
                    Data = frontBuffer;
                    hasData = true;
                }
            }
            finally
            {
                Interlocked.Exchange(ref conversionActive, 0);
            }
        }

        private void ReleaseTexture()
        {
            if (sensorCamera != null && sensorCamera.targetTexture == renderTexture)
            {
                sensorCamera.targetTexture = null;
            }
            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
                renderTexture = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseTexture();
        }
    }
}
