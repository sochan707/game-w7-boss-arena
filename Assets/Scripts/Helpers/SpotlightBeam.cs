using UnityEngine;
using UnityEngine.Rendering;

// Draws a transparent cone along a Spot Light's forward axis.
[RequireComponent(typeof(Light))]
public sealed class SpotlightBeam : MonoBehaviour
{
    public Material beamMaterial;
    [Range(0f, 1f)] public float opacity = 0.18f;

    const string BeamName = "__SpotlightBeam";
    const int Segments = 24;
    static readonly int OpacityId = Shader.PropertyToID("_Opacity");

    GameObject beamObject;
    Mesh beamMesh;
    MaterialPropertyBlock properties;
    float lastRange = -1f;
    float lastAngle = -1f;

    void OnEnable()
    {
        if (Application.isPlaying) Refresh();
    }

    void LateUpdate()
    {
        if (Application.isPlaying) Refresh();
    }

    void OnDisable() => RemoveBeam();

    void Refresh()
    {
        Light spot = GetComponent<Light>();
        if (spot.type != LightType.Spot || !spot.enabled || beamMaterial == null)
        {
            RemoveBeam();
            return;
        }

        if (beamObject == null)
        {
            Transform existing = transform.Find(BeamName);
            beamObject = existing != null ? existing.gameObject : new GameObject(BeamName);
            beamObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
            beamObject.transform.SetParent(transform, false);
            beamObject.transform.localPosition = Vector3.zero;
            beamObject.transform.localRotation = Quaternion.identity;
            beamObject.transform.localScale = Vector3.one;
        }

        MeshFilter filter = beamObject.GetComponent<MeshFilter>();
        if (filter == null) filter = beamObject.AddComponent<MeshFilter>();

        MeshRenderer renderer = beamObject.GetComponent<MeshRenderer>();
        if (renderer == null) renderer = beamObject.AddComponent<MeshRenderer>();

        if (beamMesh == null)
        {
            beamMesh = new Mesh { name = BeamName, hideFlags = HideFlags.DontSave };
            lastRange = -1f;
        }

        if (!Mathf.Approximately(lastRange, spot.range) || !Mathf.Approximately(lastAngle, spot.spotAngle))
        {
            BuildCone(spot.range, spot.spotAngle);
            lastRange = spot.range;
            lastAngle = spot.spotAngle;
        }

        filter.sharedMesh = beamMesh;
        renderer.sharedMaterial = beamMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        if (properties == null) properties = new MaterialPropertyBlock();
        properties.SetFloat(OpacityId, opacity);
        renderer.SetPropertyBlock(properties);
    }

    void BuildCone(float range, float angle)
    {
        float length = Mathf.Max(0.01f, range);
        float slope = Mathf.Tan(angle * 0.5f * Mathf.Deg2Rad);
        float[] distances = { 0.01f, length * 0.35f, length };
        float[] alphas = { 0f, 0.75f, 0f };
        Vector3[] vertices = new Vector3[Segments * distances.Length];
        Color[] colors = new Color[vertices.Length];
        int[] triangles = new int[Segments * (distances.Length - 1) * 6];

        for (int ring = 0; ring < distances.Length; ring++)
        {
            float radius = distances[ring] * slope;
            for (int side = 0; side < Segments; side++)
            {
                float radians = side * 2f * Mathf.PI / Segments;
                int index = ring * Segments + side;
                vertices[index] = new Vector3(Mathf.Cos(radians) * radius,
                    Mathf.Sin(radians) * radius, distances[ring]);
                colors[index] = new Color(1f, 1f, 1f, alphas[ring]);
            }
        }

        int triangle = 0;
        for (int ring = 0; ring < distances.Length - 1; ring++)
        {
            for (int side = 0; side < Segments; side++)
            {
                int next = (side + 1) % Segments;
                int a = ring * Segments + side;
                int b = ring * Segments + next;
                int c = (ring + 1) * Segments + side;
                int d = (ring + 1) * Segments + next;
                triangles[triangle++] = a;
                triangles[triangle++] = c;
                triangles[triangle++] = b;
                triangles[triangle++] = b;
                triangles[triangle++] = c;
                triangles[triangle++] = d;
            }
        }

        beamMesh.Clear();
        beamMesh.vertices = vertices;
        beamMesh.colors = colors;
        beamMesh.triangles = triangles;
        beamMesh.RecalculateBounds();
    }

    void RemoveBeam()
    {
        if (beamObject == null)
        {
            Transform existing = transform.Find(BeamName);
            if (existing != null) beamObject = existing.gameObject;
        }

        if (beamObject != null)
        {
            if (Application.isPlaying) Destroy(beamObject);
            else DestroyImmediate(beamObject);
            beamObject = null;
        }

        if (beamMesh != null)
        {
            if (Application.isPlaying) Destroy(beamMesh);
            else DestroyImmediate(beamMesh);
            beamMesh = null;
        }
        lastRange = -1f;
        lastAngle = -1f;
    }
}
