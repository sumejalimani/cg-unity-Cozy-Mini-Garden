using UnityEngine;

// A plant that gets thirsty, grows when watered, and blooms when fully grown.
public class GardenPlant : MonoBehaviour
{
    public float growSpeed = 0.05f;    // growth per second while watered
    public float thirstSpeed = 0.04f;  // water lost per second
    public Color healthyColor = new Color(0.30f, 0.69f, 0.31f);
    public Color thirstyColor = new Color(0.55f, 0.45f, 0.25f);
    public Color bloomColor = new Color(0.95f, 0.40f, 0.60f);
    public GameObject flower;          // optional: a child that appears when it blooms

    [Range(0, 1)] public float water = 0.6f;
    [Range(0, 1)] public float growth = 0f;

    Vector3 fullScale;
    float groundY;
    Renderer rend;

    void Start()
    {
        fullScale = transform.localScale;
        groundY = transform.position.y;          // the click point on the ground
        rend = GetComponentInChildren<Renderer>();
        if (flower) flower.SetActive(false);
        Apply();
    }

    public void Water() { water = 1f; }

    void Update()
    {
        water = Mathf.Max(0f, water - thirstSpeed * Time.deltaTime);
        if (water > 0.15f && growth < 1f)
            growth = Mathf.Min(1f, growth + growSpeed * Time.deltaTime);
        Apply();
    }

    void Apply()
    {
        // Scale up as it grows, and keep its base on the ground
        float s = Mathf.Lerp(0.2f, 1f, growth);
        transform.localScale = fullScale * s;
        Vector3 p = transform.position;
        p.y = groundY + transform.localScale.y;  // a capsule is 2 units tall, so half = scale.y
        transform.position = p;

        if (rend != null)
            rend.material.color = growth >= 1f
                ? bloomColor
                : Color.Lerp(thirstyColor, healthyColor, Mathf.Clamp01(water / 0.5f));

        if (flower) flower.SetActive(growth >= 1f);
    }
}
