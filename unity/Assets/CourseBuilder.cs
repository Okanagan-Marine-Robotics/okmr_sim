using UnityEngine;

// From RoboSub 2026 handbook sizes.
// 1 Unity unit = 1 metre. Water surface at y = 0. The AUV approaches the gate along +Z.
public class CourseBuilder : MonoBehaviour
{
    const float PoolDepth = 2.1f;
    const float PoolLength = 30f;
    const float PoolWidth = 20f;

    void Start()
    {
        Transform course = new GameObject("Course").transform;

        // Pool floor
        Box("PoolFloor", new Vector3(0, -PoolDepth - 0.05f, PoolLength / 2 - 5),
            new Vector3(PoolWidth, 0.1f, PoolLength), new Color(0.55f, 0.65f, 0.7f), course);

        BuildGate(course, Vector3.zero);

        // Orange path marker on the floor after the gate, angled towards the slalom
        GameObject path = Box("PathMarker", new Vector3(0, -PoolDepth + 0.01f, 2.5f),
            new Vector3(0.15f, 0.02f, 1.2f), new Color(1f, 0.5f, 0f), course);
        path.transform.localRotation = Quaternion.Euler(0, 30, 0);

        // Murky water
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.1f, 0.35f, 0.4f);
        RenderSettings.fogDensity = 0.12f;

        // Main camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0, -1f, -3f);
            cam.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
        }
    }

    // Gate: 3 m wide x 1.5 m tall, floating just below the surface.
    // Right leg: red on top, black below ("Red, Right, Above"). Left leg: the opposite.
    void BuildGate(Transform parent, Vector3 position)
    {
        Transform gate = new GameObject("Gate").transform;
        gate.SetParent(parent, false);
        gate.localPosition = position;

        float top = -0.1f, height = 1.5f, width = 3f;
        float pipe = 0.05f, panel = 0.076f;
        float half = height / 2f;

        Box("TopBar", new Vector3(0, top, 0), new Vector3(width, pipe, pipe), Color.white, gate);

        Box("RightUpper", new Vector3(width / 2, top - half / 2, 0), new Vector3(panel, half, panel), Color.red, gate);
        Box("RightLower", new Vector3(width / 2, top - half * 1.5f, 0), new Vector3(panel, half, panel), Color.black, gate);
        Box("LeftUpper", new Vector3(-width / 2, top - half / 2, 0), new Vector3(panel, half, panel), Color.black, gate);
        Box("LeftLower", new Vector3(-width / 2, top - half * 1.5f, 0), new Vector3(panel, half, panel), Color.red, gate);

        // Red divider hanging from the middle of the top bar (24 in = 0.61 m)
        Box("Divider", new Vector3(0, top - 0.305f, 0), new Vector3(0.05f, 0.61f, 0.01f), Color.red, gate);
    }

    GameObject Box(string name, Vector3 pos, Vector3 size, Color color, Transform parent)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = color;
        g.GetComponent<Renderer>().material = m;
        return g;
    }
}