using System;
using System.Threading;
using System.Threading.Tasks;
using Marus.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace OkmrSim.Sensors
{
    /// <summary>
    /// Manually renders an RGB camera and exposes top-row-first RGB24 bytes.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class OkmrColorCameraSensor : SensorBase
    {
        public int ImageWidth = 640;
        public int ImageHeight = 480;

        [HideInInspector] public byte[] Data;
        public object DataLock => bufferLock;

        private Camera sensorCamera;
        private RenderTexture renderTexture;
        private byte[] frontBuffer;
        private byte[] backBuffer;
        private byte[] rowScratch;
        private int conversionActive;
        private readonly object bufferLock = new object();

        private void Start()
        {
            sensorCamera = GetComponent<Camera>();
            sensorCamera.enabled = false;
            InitializeBuffers();
        }

        private void InitializeBuffers()
        {
            ReleaseTexture();
            renderTexture = new RenderTexture(ImageWidth, ImageHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = $"{gameObject.name}_ColorRT",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            renderTexture.Create();
            sensorCamera.targetTexture = renderTexture;

            int byteCount = ImageWidth * ImageHeight * 3;
            lock (bufferLock)
            {
                frontBuffer = new byte[byteCount];
                backBuffer = new byte[byteCount];
                rowScratch = new byte[ImageWidth * 3];
                Data = frontBuffer;
            }
        }

        protected override void SampleSensor()
        {
            if (renderTexture == null || renderTexture.width != ImageWidth || renderTexture.height != ImageHeight)
            {
                InitializeBuffers();
            }

            if (conversionActive != 0)
            {
                return;
            }

            sensorCamera.Render();
            AsyncGPUReadback.Request(renderTexture, 0, TextureFormat.RGB24, ReadbackCompleted);
        }

        private void ReadbackCompleted(AsyncGPUReadbackRequest request)
        {
            if (request.hasError)
            {
                Debug.LogWarning($"[OkmrColorCameraSensor] AsyncGPUReadback error on {gameObject.name}");
                return;
            }

            var nativeData = request.GetData<byte>();
            int expectedSize = ImageWidth * ImageHeight * 3;
            if (nativeData.Length != expectedSize)
            {
                return;
            }

            if (backBuffer == null || backBuffer.Length != expectedSize)
            {
                backBuffer = new byte[expectedSize];
                rowScratch = new byte[ImageWidth * 3];
            }
            if (Interlocked.CompareExchange(ref conversionActive, 1, 0) != 0)
            {
                return;
            }

            nativeData.CopyTo(backBuffer);
            int width = ImageWidth;
            int height = ImageHeight;
            Task.Run(() => ConvertReadback(width, height));
        }

        private void ConvertReadback(int width, int height)
        {
            try
            {
                FlipRowsInPlace(backBuffer, width, height);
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

        private void FlipRowsInPlace(byte[] buffer, int width, int height)
        {
            int rowBytes = width * 3;
            if (rowScratch == null || rowScratch.Length != rowBytes)
            {
                rowScratch = new byte[rowBytes];
            }
            for (int y = 0; y < height / 2; y++)
            {
                int top = y * rowBytes;
                int bottom = (height - 1 - y) * rowBytes;
                Buffer.BlockCopy(buffer, top, rowScratch, 0, rowBytes);
                Buffer.BlockCopy(buffer, bottom, buffer, top, rowBytes);
                Buffer.BlockCopy(rowScratch, 0, buffer, bottom, rowBytes);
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
