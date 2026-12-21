using UnityEngine;

/// <summary>
/// Scrolls material UV offsets over time to animate a tiny stream inside the garden.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ScrollingWaterUV : MonoBehaviour
{
    public Vector2 scrollSpeed = new Vector2(0.15f, 0.35f);
    public string texturePropertyName = "_BaseMap";

    private Material targetMaterial;
    private Vector2 currentOffset;
    private int propertyId;

    // Caches the material instance and shader texture property ID at startup.
    private void Start()
    {
        Renderer rend = GetComponent<Renderer>();
        if (rend == null) return;

        targetMaterial = rend.material;
        if (!targetMaterial.HasProperty(texturePropertyName) && targetMaterial.HasProperty("_MainTex"))
            texturePropertyName = "_MainTex";

        propertyId = Shader.PropertyToID(texturePropertyName);
        if (targetMaterial.HasProperty(propertyId))
            currentOffset = targetMaterial.GetTextureOffset(propertyId);
    }

    // Advances and wraps the UV offset every frame using Time.deltaTime.
    private void Update()
    {
        if (targetMaterial == null || !targetMaterial.HasProperty(propertyId)) return;

        currentOffset += scrollSpeed * Time.deltaTime;
        currentOffset.x = Mathf.Repeat(currentOffset.x, 1f);
        currentOffset.y = Mathf.Repeat(currentOffset.y, 1f);

        targetMaterial.SetTextureOffset(propertyId, currentOffset);
    }
}
