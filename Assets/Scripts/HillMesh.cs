using UnityEngine;

// Generates a smooth meadow ground from code using Unity's Mesh API:
// vertices, triangles, UVs and normals.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class HillMesh : MonoBehaviour
{
    public int resolution = 100;      // grid cells per side
    public float sizeX = 10.2f;       // width, same as the glass and moss slab
    public float sizeZ = 5.2f;        // depth, same as the glass and moss slab
    public float bumpHeight = 0.06f;  // how tall the soft swells are
    public float bumpScale = 0.35f;   // lower = wider, calmer swells
    public float edgeFade = 6f;       // higher = flat border is narrower

    void Start()
    {
        Mesh mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        int n = resolution + 1;
        Vector3[] verts = new Vector3[n * n];
        Vector2[] uvs = new Vector2[n * n];
        int[] tris = new int[resolution * resolution * 6];

        for (int z = 0; z < n; z++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / resolution;
                float v = (float)z / resolution;
                float px = (u - 0.5f) * sizeX;
                float pz = (v - 0.5f) * sizeZ;

                // Smooth noise: smoothstep rounds off the peaks and valleys
                float n1 = Mathf.PerlinNoise(px * bumpScale + 20f, pz * bumpScale + 20f);
                n1 = n1 * n1 * (3f - 2f * n1);

                // Fade to flat near the border so it blends with the moss slab
                float edgeX = Mathf.SmoothStep(0f, 1f, Mathf.Min(u, 1f - u) * edgeFade);
                float edgeZ = Mathf.SmoothStep(0f, 1f, Mathf.Min(v, 1f - v) * edgeFade);

                float y = n1 * bumpHeight * edgeX * edgeZ;

                verts[z * n + x] = new Vector3(px, y, pz);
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