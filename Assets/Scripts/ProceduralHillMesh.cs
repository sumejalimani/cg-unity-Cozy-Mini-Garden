using UnityEngine;

/// <summary>
/// Generates a mossy dirt hill mesh inside the glass garden box using a 4x4 bicubic Bezier patch.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class ProceduralHillMesh : MonoBehaviour
{
    [Header("Patch Dimensions")]
    [Min(0.5f)] public float width = 10.0f;
    [Min(0.5f)] public float depth = 5.0f;
    [Range(4, 64)] public int subdivisions = 24;

    [Header("4x4 Control Point Heights (Row-Major: z=0..3, x=0..3)")]
    public float[] controlHeights = new float[16]
    {
        0.00f, 0.05f, 0.05f, 0.00f,
        0.05f, 0.65f, 0.55f, 0.05f,
        0.05f, 0.50f, 0.70f, 0.05f,
        0.00f, 0.05f, 0.05f, 0.00f
    };

    [Header("Vertex Color Blending")]
    public Color soilColor = new Color(0.36f, 0.25f, 0.16f, 1f);
    public Color mossColor = new Color(0.28f, 0.56f, 0.24f, 1f);
    [Range(0f, 1f)] public float mossHeightThreshold = 0.20f;

    [Header("Editor Debug")]
    public bool showControlPoints = true;

    private Mesh generatedMesh;

    // Generates the hill mesh when the component starts.
    private void Start()
    {
        BuildMesh();
    }

    // Rebuilds the hill mesh whenever Inspector values change.
    private void OnValidate()
    {
        EnsureControlArray();
        subdivisions = Mathf.Clamp(subdivisions, 4, 64);
        BuildMesh();
    }

    // Cleans up the procedurally created mesh instance when destroyed.
    private void OnDestroy()
    {
        if (generatedMesh != null)
        {
            if (Application.isPlaying)
                Destroy(generatedMesh);
            else
                DestroyImmediate(generatedMesh);
        }
    }

    // Ensures the 4x4 control-height array always contains exactly 16 entries.
    private void EnsureControlArray()
    {
        if (controlHeights == null || controlHeights.Length != 16)
        {
            float[] resized = new float[16];
            if (controlHeights != null)
            {
                int copyLen = Mathf.Min(controlHeights.Length, 16);
                for (int i = 0; i < copyLen; i++)
                    resized[i] = controlHeights[i];
            }
            controlHeights = resized;
        }
    }

    // Computes a cubic Bernstein basis polynomial B_{i,3}(t).
    private float Bernstein(int i, float t)
    {
        float inv = 1f - t;
        switch (i)
        {
            case 0: return inv * inv * inv;
            case 1: return 3f * t * inv * inv;
            case 2: return 3f * t * t * inv;
            case 3: return t * t * t;
            default: return 0f;
        }
    }

    // Evaluates a 3D point on the 4x4 bicubic Bezier patch at normalized parameters (u, v).
    public Vector3 EvaluatePatch(float u, float v)
    {
        EnsureControlArray();
        Vector3 point = Vector3.zero;
        for (int row = 0; row < 4; row++)
        {
            float bv = Bernstein(row, v);
            for (int col = 0; col < 4; col++)
            {
                float bu = Bernstein(col, u);
                float x = ((col / 3f) - 0.5f) * width;
                float z = ((row / 3f) - 0.5f) * depth;
                float y = controlHeights[row * 4 + col];
                point += new Vector3(x, y, z) * (bu * bv);
            }
        }
        return point;
    }

    // Builds vertex, UV, color, normal, and triangle buffers for the Bezier hill mesh.
    [ContextMenu("Rebuild Hill Mesh")]
    public void BuildMesh()
    {
        EnsureControlArray();

        MeshFilter filter = GetComponent<MeshFilter>();
        MeshCollider col = GetComponent<MeshCollider>();
        if (filter == null) return;

        if (generatedMesh == null)
        {
            generatedMesh = new Mesh { name = "ProceduralBezierHill" };
        }
        else
        {
            generatedMesh.Clear();
        }

        int side = subdivisions + 1;
        Vector3[] vertices = new Vector3[side * side];
        Vector2[] uvs = new Vector2[side * side];
        Color[] colors = new Color[side * side];
        int[] triangles = new int[subdivisions * subdivisions * 6];

        float maxH = 0.01f;
        for (int i = 0; i < controlHeights.Length; i++)
            maxH = Mathf.Max(maxH, controlHeights[i]);

        for (int z = 0; z < side; z++)
        {
            float v = (float)z / subdivisions;
            for (int x = 0; x < side; x++)
            {
                float u = (float)x / subdivisions;
                int index = z * side + x;
                Vector3 pos = EvaluatePatch(u, v);
                vertices[index] = pos;
                uvs[index] = new Vector2(u, v);

                float normalizedHeight = Mathf.Clamp01(pos.y / maxH);
                float mossFactor = Mathf.SmoothStep(mossHeightThreshold, 1f, normalizedHeight);
                colors[index] = Color.Lerp(soilColor, mossColor, mossFactor);
            }
        }

        int triIndex = 0;
        for (int z = 0; z < subdivisions; z++)
        {
            for (int x = 0; x < subdivisions; x++)
            {
                int i = z * side + x;
                triangles[triIndex++] = i;
                triangles[triIndex++] = i + side;
                triangles[triIndex++] = i + 1;

                triangles[triIndex++] = i + 1;
                triangles[triIndex++] = i + side;
                triangles[triIndex++] = i + side + 1;
            }
        }

        generatedMesh.vertices = vertices;
        generatedMesh.uv = uvs;
        generatedMesh.colors = colors;
        generatedMesh.triangles = triangles;
        generatedMesh.RecalculateNormals();
        generatedMesh.RecalculateBounds();

        filter.sharedMesh = generatedMesh;
        if (col != null)
            col.sharedMesh = generatedMesh;
    }

    // Draws the 4x4 Bezier control-point net in the Scene view for easy tweaking.
    private void OnDrawGizmosSelected()
    {
        if (!showControlPoints) return;
        EnsureControlArray();

        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                Vector3 local = new Vector3(
                    ((col / 3f) - 0.5f) * width,
                    controlHeights[row * 4 + col],
                    ((row / 3f) - 0.5f) * depth
                );
                Vector3 world = transform.TransformPoint(local);
                Gizmos.DrawSphere(world, 0.08f);

                if (col < 3)
                {
                    Vector3 rightLocal = new Vector3(
                        (((col + 1) / 3f) - 0.5f) * width,
                        controlHeights[row * 4 + (col + 1)],
                        ((row / 3f) - 0.5f) * depth
                    );
                    Gizmos.DrawLine(world, transform.TransformPoint(rightLocal));
                }

                if (row < 3)
                {
                    Vector3 nextRowLocal = new Vector3(
                        ((col / 3f) - 0.5f) * width,
                        controlHeights[(row + 1) * 4 + col],
                        (((row + 1) / 3f) - 0.5f) * depth
                    );
                    Gizmos.DrawLine(world, transform.TransformPoint(nextRowLocal));
                }
            }
        }
    }
}
