using UnityEngine;

// Generates a hill from code using Unity's Mesh API: vertices, triangles, UVs, normals.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class HillMesh : MonoBehaviour
{
    public int resolution = 40;     // grid cells per side
    public float size = 3.6f;       // width and depth of the hill
    public float height = 0.6f;     // peak height
    public float noiseScale = 1.5f; // bumpiness

    void Start()
    {
        Mesh mesh = new Mesh();
        int n = resolution + 1;
        Vector3[] verts = new Vector3[n * n];
        Vector2[] uvs = new Vector2[n * n];
        int[] tris = new int[resolution * resolution * 6];

        // Vertices: a grid where height = smooth dome shape + Perlin noise
        for (int z = 0; z < n; z++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / resolution;
                float v = (float)z / resolution;
                float dx = u - 0.5f, dz = v - 0.5f;
                float dome = Mathf.Clamp01(1f - (dx * dx + dz * dz) * 4f); // 1 in the middle, 0 at edges
                float noise = Mathf.PerlinNoise(u * noiseScale * 4f, v * noiseScale * 4f) * 0.15f;
                float y = dome * height + noise * dome;
                verts[z * n + x] = new Vector3((u - 0.5f) * size, y, (v - 0.5f) * size);
                uvs[z * n + x] = new Vector2(u, v);
            }
        }

        // Triangles: two per grid cell
        int t = 0;
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int i = z * n + x;
                tris[t++] = i; tris[t++] = i + n; tris[t++] = i + 1;
                tris[t++] = i + 1; tris[t++] = i + n; tris[t++] = i + n + 1;
            }
        }

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.uv = uvs;
        mesh.RecalculateNormals(); // smooth lighting
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;
    }
}