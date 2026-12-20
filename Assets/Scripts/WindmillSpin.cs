using UnityEngine;

// Scripted transform every frame: rotate, move and scale, all scaled by Time.deltaTime
public class WindmillSpin : MonoBehaviour
{
    public float spinSpeed = 90f;      // degrees per second
    public float bobAmount = 0.02f;    // small up/down movement
    public float pulseAmount = 0.05f;  // small scale pulse

    Vector3 startPos;
    Vector3 startScale;
    float t;

    void Start()
    {
        startPos = transform.localPosition;
        startScale = transform.localScale;
    }

    void Update()
    {
        t += Time.deltaTime;

        // Rotate around the LOCAL Z axis (the windmill's axle)
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);

        // Move and scale gently with a sine wave
        transform.localPosition = startPos + Vector3.up * Mathf.Sin(t) * bobAmount;
        transform.localScale = startScale * (1f + Mathf.Sin(t * 2f) * pulseAmount);
    }
}