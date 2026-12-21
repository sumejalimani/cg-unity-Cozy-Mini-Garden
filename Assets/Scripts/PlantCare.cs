using UnityEngine;

/// <summary>
/// Tracks plant moisture over time so the Gardener AI can find dry flowers and water them back to health.
/// </summary>
public class PlantCare : MonoBehaviour
{
    [Header("Hydration")]
    [Range(0f, 1f)] public float moisture = 0.35f;
    public float dryRatePerSecond = 0.025f;
    public float wateredBoost = 1.0f;

    [Header("Visual Feedback")]
    public Renderer petalRenderer;
    public Color healthyPetalColor = new Color(0.95f, 0.42f, 0.62f, 1f);
    public Color dryPetalColor = new Color(0.68f, 0.52f, 0.34f, 1f);
    public float droopAngle = 14f;

    private Quaternion initialRotation;
    private Material petalMaterial;

    // Caches initial transform rotation and petal material instance for visual health cues.
    private void Start()
    {
        initialRotation = transform.localRotation;

        if (petalRenderer == null)
        {
            Transform petals = transform.Find("Petals");
            if (petals != null)
                petalRenderer = petals.GetComponentInChildren<Renderer>();
            else
                petalRenderer = GetComponentInChildren<Renderer>();
        }

        if (petalRenderer != null)
            petalMaterial = petalRenderer.material;

        ApplyVisualState();
    }

    // Gradually dries out the plant each frame and updates its color and slight droop.
    private void Update()
    {
        moisture = Mathf.Max(0f, moisture - dryRatePerSecond * Time.deltaTime);
        ApplyVisualState();
    }

    // Restores the plant's moisture to full health when watered by the Gardener or player.
    public void Water()
    {
        moisture = Mathf.Clamp01(wateredBoost);
        ApplyVisualState();
    }

    // Blends petal color and droop angle based on current moisture level.
    private void ApplyVisualState()
    {
        float health = Mathf.Clamp01(moisture / 0.5f);

        if (petalMaterial != null)
        {
            Color targetColor = Color.Lerp(dryPetalColor, healthyPetalColor, health);
            if (petalMaterial.HasProperty("_BaseColor"))
                petalMaterial.SetColor("_BaseColor", targetColor);
            else if (petalMaterial.HasProperty("_Color"))
                petalMaterial.color = targetColor;
        }

        float tilt = Mathf.Lerp(droopAngle, 0f, health);
        transform.localRotation = initialRotation * Quaternion.Euler(tilt, 0f, 0f);
    }
}
