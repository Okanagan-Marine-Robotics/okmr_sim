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

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// A simple and dumb camera script that can be controlled using WASD and the mouse.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public float linSpeed = 2f;
    public float rotSpeed = 500f;

    public bool simForwardInput = false;
    public bool _requireRMBToMove = false;
    public bool makeActiveOnStart = true;

    [Header("UI Overlay")]
    [Tooltip("Show camera controls overlay hint on screen.")]
    public bool showControlsUI = true;

    private Texture2D _bgTexture;
    private GUIStyle _boxStyle;
    private GUIStyle _titleStyle;
    private GUIStyle _itemStyle;
    private GUIStyle _hintStyle;

    Vector2 _lastMousePos = -Vector2.one;
    bool _dragging = false;
    Camera _camera;

    public float _fixedDt = 1 / 60f;
    private readonly List<KeyCode> keycodes = new List<KeyCode>{KeyCode.W, KeyCode.S, KeyCode.E, KeyCode.Q, KeyCode.A, KeyCode.D, KeyCode.X, KeyCode.Y};

    Transform _targetTransform;
    Vector3 _initialPosition;
    Quaternion _initialRotation;
    Vector3 _initialLocalPosition;
    Quaternion _initialLocalRotation;

    [System.Serializable]
    class DebugFields
    {
        [Tooltip("Disables the XR occlusion mesh for debugging purposes. Only works with legacy XR.")]
        public bool disableOcclusionMesh = false;

        [Tooltip("Sets the XR occlusion mesh scale. Useful for debugging refractions. Only works with legacy XR."), Range(1f, 2f)]
        public float occlusionMeshScale = 1f;
    }

    [SerializeField] DebugFields _debug = new DebugFields();

    void Awake()
    {
        _targetTransform = transform;
        _camera = gameObject.GetComponent<Camera>();
        AgentManager.Instance.Register(gameObject);
        // We cannot change the Camera's transform when XR is enabled. This is not an issue with the new XR plugin.
        if (XRSettings.enabled)
        {
            // Disable XR temporarily so we can change the transform of the camera.
#if !UNITY_6000_0_OR_NEWER
            XRSettings.enabled = false;
#endif
            // The VR camera is moved in local space, so we can move the camera if we move its parent we create instead.
            var parent = new GameObject("VRCameraOffset");
            parent.transform.parent = _targetTransform.parent;
            // Copy the transform over to the parent.
            parent.transform.position = _targetTransform.position;
            parent.transform.rotation = _targetTransform.rotation;
            // Parent camera to offset and reset transform. Scale changes slightly in editor so we will reset that too.
            _targetTransform.parent = parent.transform;
            _targetTransform.localPosition = Vector3.zero;
            _targetTransform.localRotation = Quaternion.identity;
            _targetTransform.localScale = Vector3.one;
            // We want to manipulate this transform.
            _targetTransform = parent.transform;
#if !UNITY_6000_0_OR_NEWER
            XRSettings.enabled = true;
#endif

            // Seems like the best place to put this for now. Most XR debugging happens using this component.
            XRSettings.useOcclusionMesh = !_debug.disableOcclusionMesh;
            XRSettings.occlusionMaskScale = _debug.occlusionMeshScale;
        }

        if (_targetTransform != null)
        {
            _initialPosition = _targetTransform.position;
            _initialRotation = _targetTransform.rotation;
            _initialLocalPosition = _targetTransform.localPosition;
            _initialLocalRotation = _targetTransform.localRotation;
        }
    }

    void Start()
    {
        if (makeActiveOnStart && AgentManager.Instance != null)
        {
            AgentManager.Instance.SetActiveAgent(gameObject);
        }
    }

    void Update()
    {

        if (Input.GetKeyDown(KeyCode.H))
        {
            showControlsUI = !showControlsUI;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            if (AgentManager.Instance == null || AgentManager.Instance.activeAgent == gameObject)
            {
                ResetView();
            }
        }

        float dt = Time.deltaTime;
        if (_fixedDt > 0f)
            dt = _fixedDt;

        var speed = linSpeed;


        if (Input.GetKey(KeyCode.LeftShift))
        {
            speed *= 3f;
        }

        foreach (var item in keycodes)
        {
            if (Input.GetKey(item))
            UpdateMovement(dt, item, speed);
        }

        // These aren't useful and can break for XR hardware.
        if (!XRSettings.enabled || XRSettings.loadedDeviceName == "MockHMD")
        {
            UpdateDragging(dt);
            UpdateKillRoll();
        }

        if (XRSettings.enabled)
        {
            // Check if property has changed.
            if (XRSettings.useOcclusionMesh == _debug.disableOcclusionMesh)
            {
                XRSettings.useOcclusionMesh = !_debug.disableOcclusionMesh;
            }

            XRSettings.occlusionMaskScale = _debug.occlusionMeshScale;
        }
    }

    void UpdateMovement(float dt, KeyCode key, float speed)
    {

        if (AgentManager.Instance.activeAgent != gameObject)
            return;

        if (!Input.GetMouseButton(1) && _requireRMBToMove) return;

        _targetTransform.position += speed * _targetTransform.forward * (key == KeyCode.W ? 1 : 0) * dt;
        _targetTransform.position -= speed * _targetTransform.forward * (key == KeyCode.S ? 1 : 0) * dt;
        _targetTransform.position += speed * _targetTransform.up * (key == KeyCode.E ? 1 : 0) * dt;
        _targetTransform.position -= speed * _targetTransform.up * (key == KeyCode.Q ? 1 : 0) * dt;
        _targetTransform.position -= speed * _targetTransform.right * (key == KeyCode.A ? 1 : 0) * dt;
        _targetTransform.position += speed * _targetTransform.right * (key == KeyCode.D ? 1 : 0) * dt;

        {
            float rotate = 0f;
            rotate += (key == KeyCode.X ? 1 : 0);
            rotate -= (key == KeyCode.Y ? 1 : 0);
            Vector3 ea = _targetTransform.eulerAngles;
            ea.y += 0.1f * rotSpeed * rotate * dt;
            _targetTransform.eulerAngles = ea;
        }
    }

    void UpdateDragging(float dt)
    {
        Vector2 mousePos;
        mousePos.x = Input.mousePosition.x;
        mousePos.y = Input.mousePosition.y;

        if (!_dragging && Input.GetMouseButtonDown(1))
        {
            _dragging = true;
            _lastMousePos = mousePos;
        }
        if (_dragging && Input.GetMouseButtonUp(1))
        {
            _dragging = false;
            _lastMousePos = -Vector2.one;
        }

        if (_dragging)
        {
            Vector2 delta = mousePos - _lastMousePos;

            Vector3 ea = _targetTransform.eulerAngles;
            ea.x += -0.1f * rotSpeed * delta.y * dt;
            ea.y += 0.1f * rotSpeed * delta.x * dt;
            _targetTransform.eulerAngles = ea;

            _lastMousePos = mousePos;
        }
    }

    void UpdateKillRoll()
    {
        Vector3 ea = _targetTransform.eulerAngles;
        ea.z = 0f;
        transform.eulerAngles = ea;
    }

    public void ResetView()
    {
        if (_targetTransform == null) return;

        if (_targetTransform.parent != null)
        {
            _targetTransform.localPosition = _initialLocalPosition;
            _targetTransform.localRotation = _initialLocalRotation;
        }
        else
        {
            _targetTransform.position = _initialPosition;
            _targetTransform.rotation = _initialRotation;
        }
    }

    private void InitGUIStyles()
    {
        if (_bgTexture == null)
        {
            _bgTexture = new Texture2D(1, 1);
            _bgTexture.SetPixel(0, 0, new Color(0.06f, 0.09f, 0.14f, 0.85f));
            _bgTexture.Apply();
        }

        if (_boxStyle == null)
        {
            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _bgTexture;
        }

        if (_titleStyle == null)
        {
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.35f, 0.78f, 1f, 1f) }
            };
        }

        if (_itemStyle == null)
        {
            _itemStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                richText = true,
                normal = { textColor = new Color(0.92f, 0.92f, 0.92f, 1f) }
            };
        }

        if (_hintStyle == null)
        {
            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                richText = true,
                normal = { textColor = new Color(0.6f, 0.65f, 0.7f, 0.85f) }
            };
        }
    }

    void OnGUI()
    {
        if (!showControlsUI) return;
        if (AgentManager.Instance != null && AgentManager.Instance.activeAgent != gameObject) return;

        InitGUIStyles();

        float width = 230f;
        float height = 180f;
        Rect rect = new Rect(20f, Screen.height - height - 20f, width, height);

        GUI.Box(rect, GUIContent.none, _boxStyle);

        GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, rect.height - 16f));
        GUILayout.Label("Camera Controls", _titleStyle);
        GUILayout.Space(3f);

        string move = _requireRMBToMove ? "Hold RMB + WASD" : "WASD";
        GUILayout.Label($"<b>{move}</b> : Move", _itemStyle);
        GUILayout.Label("<b>Hold RMB + Mouse</b> : Look", _itemStyle);
        GUILayout.Label("<b>Q / E</b> : Down / Up", _itemStyle);
        GUILayout.Label("<b>Shift</b> : 3x Speed", _itemStyle);
        GUILayout.Label("<b>R</b> : Reset view", _itemStyle);
        GUILayout.Space(2f);
        GUILayout.Label("<color=#888888>[H] Toggle help</color>", _hintStyle);
        GUILayout.EndArea();
    }

    void OnDestroy()
    {
        if (_bgTexture != null)
        {
            Destroy(_bgTexture);
        }
    }
}
