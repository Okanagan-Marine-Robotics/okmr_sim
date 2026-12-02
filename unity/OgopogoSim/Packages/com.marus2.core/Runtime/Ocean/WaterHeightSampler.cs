// Copyright 2022 Laboratory for Underwater Systems and Technologies (LABUST)
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Marus.Utils;

namespace Marus.Ocean
{
    public class WaterHeightSampler : Singleton<WaterHeightSampler>
    {
        private bool crestInScene = false;

        private static Type _oceanRendererType;
        private static PropertyInfo _instanceProp;
        private static PropertyInfo _collProviderProp;
        private static PropertyInfo _seaLevelProp;
        private static MethodInfo _queryMethod;
        private static MethodInfo _retrieveSucceededMethod;
        private static bool _crestResolved;

        private static void ResolveCrest()
        {
            if (_crestResolved) return;
            _crestResolved = true;

            _oceanRendererType = Type.GetType("Crest.OceanRenderer, Crest") ??
                                 Type.GetType("Crest.OceanRenderer, Crest.HDRP");
            if (_oceanRendererType == null)
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    _oceanRendererType = asm.GetType("Crest.OceanRenderer");
                    if (_oceanRendererType != null) break;
                }
            }

            if (_oceanRendererType != null)
            {
                _instanceProp = _oceanRendererType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                _collProviderProp = _oceanRendererType.GetProperty("CollisionProvider", BindingFlags.Public | BindingFlags.Instance);
                _seaLevelProp = _oceanRendererType.GetProperty("SeaLevel", BindingFlags.Public | BindingFlags.Instance);

                var collProviderType = _collProviderProp?.PropertyType;
                if (collProviderType != null)
                {
                    _queryMethod = collProviderType.GetMethod("Query", new[] {
                        typeof(int), typeof(float), typeof(Vector3[]), typeof(float[]), typeof(Vector3[]), typeof(Vector3[])
                    });
                    _retrieveSucceededMethod = collProviderType.GetMethod("RetrieveSucceeded", new[] { typeof(int) });
                }
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (instance != this)
            {
                return;
            }

            ResolveCrest();
            if (_oceanRendererType != null)
            {
#if UNITY_6000_0_OR_NEWER
                crestInScene = UnityEngine.Object.FindFirstObjectByType(_oceanRendererType) != null;
#else
                crestInScene = UnityEngine.Object.FindObjectOfType(_oceanRendererType) != null;
#endif
            }
        }

        /// <summary>
        /// Returns the water level at given location.
        /// </summary>
        /// <param name="position">World position</param>
        /// <param name="minSpatialLength">Smallest length scale</param>
        /// <returns>Water level</returns>
        public float GetWaterLevel(Vector3 position, float minSpatialLength = 0.5f)
        {
            var pts = new[] { position };
            var heights = new float[1];
            GetWaterLevel(pts, heights, 1, minSpatialLength);
            return heights[0];
        }

        public void GetWaterLevel(Vector3[] i_points, float[] o_heights, int i_array_size, float i_minSpatialLength = 0.5f)
        {
            ResolveCrest();
            if (crestInScene && _instanceProp != null && _collProviderProp != null && _queryMethod != null)
            {
                var oceanInstance = _instanceProp.GetValue(null);
                var collProvider = oceanInstance != null ? _collProviderProp.GetValue(oceanInstance) : null;
                if (collProvider != null)
                {
                    var args = new object[] { GetHashCode(), i_minSpatialLength, i_points, o_heights, null, null };
                    int status = (int)_queryMethod.Invoke(collProvider, args);

                    bool succeeded = _retrieveSucceededMethod != null
                        ? (bool)_retrieveSucceededMethod.Invoke(collProvider, new object[] { status })
                        : true;

                    if (!succeeded && _seaLevelProp != null)
                    {
                        float seaLevel = (float)_seaLevelProp.GetValue(oceanInstance);
                        for (int i = 0; i < i_array_size; i++)
                        {
                            o_heights[i] = seaLevel;
                        }
                    }
                    return;
                }
            }

            for (int i = 0; i < i_array_size; i++)
            {
                o_heights[i] = 0.0f;
            }
        }

        public float[] GetWaterLevel(List<Vector3> points, float minSpatialLength = 0.5f)
        {
            float[] heights = new float[points.Count];
            if (points.Count == 0) return heights;
            GetWaterLevel(points.ToArray(), heights, points.Count, minSpatialLength);
            return heights;
        }
    }
}