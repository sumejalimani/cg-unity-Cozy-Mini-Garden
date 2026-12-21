using UnityEngine;

/// <summary>
/// Generates a procedural checkerboard Texture2D at runtime and applies it to the windowsill surface.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ProceduralCheckerboard : MonoBehaviour
{
    [Header("Texture Settings")]
    public int textureSize = 256;
    [Range(2, 32)] public int squaresPerSide = 8;
    public Color colorA = new Color(0.76f, 0.62f, 0.45f, 1f);
    public Color colorB = new Color(0.46f, 0.34f, 0.22f, 1f);
    public Vector2 tiling = new Vector2(2f, 1f);
    public FilterMode filterMode = FilterMode.Point;

    private Texture2D checkerTexture;

    // Generates and assigns the checkerboard texture when the object starts.
    private void Start()
    {
        ApplyCheckerboard();
    }

    // Releases the dynamically allocated texture when destroyed.
    private void OnDestroy()
    {
        if (checkerTexture != null)
            Destroy(checkerTexture);
    }

    // Creates a procedural checkerboard Texture2D and binds it to the material's base/main map.
    [ContextMenu("Regenerate Checkerboard")]
    public void ApplyCheckerboard()
    {
        Renderer rend = GetComponent<Renderer>();
        if (rend == null) return;

        int safeSize = Mathf.Max(16, textureSize);
        int safeSquares = Mathf.Max(2, squaresPerSide);

        if (checkerTexture != null)
            Destroy(checkerTexture);

        checkerTexture = new Texture2D(safeSize, safeSize, TextureFormat.RGBA32, true)
        {
            name = "ProceduralCheckerboard",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = filterMode
        };

        float cellSize = (float)safeSize / safeSquares;
        Color[] pixels = new Color[safeSize * safeSize];

        for (int y = 0; y < safeSize; y++)
        {
            int cy = Mathf.FloorToInt(y / cellSize);
            for (int x = 0; x < safeSize; x++)
            {
                int cx = Mathf.FloorToInt(x / cellSize);
                bool isLight = ((cx + cy) % 2) == 0;
                pixels[y * safeSize + x] = isLight ? colorA : colorB;
            }
        }

        checkerTexture.SetPixels(pixels);
        checkerTexture.Apply();

        Material mat = Application.isPlaying ? rend.material : rend.sharedMaterial;
        if (mat == null) return;

        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", checkerTexture);
            mat.SetTextureScale("_BaseMap", tiling);
        }
        else if (mat.HasProperty("_MainTex"))
        {
            mat.SetTexture("_MainTex", checkerTexture);
            mat.SetTextureScale("_MainTex", tiling);
        }
    }
}
