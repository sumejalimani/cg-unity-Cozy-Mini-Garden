using UnityEngine;

/// <summary>
/// Rapidly flutters a firefly's left and right wings and gently pulses its glowing tail light.
/// </summary>
public class FireflyWingFlap : MonoBehaviour
{
    [Header("Wings")]
    public Transform leftWing;
    public Transform rightWing;
    public float flapSpeed = 38f;
    public float flapAngle = 32f;

    [Header("Glow Pulse")]
    public Light glowLight;
    public float baseIntensity = 1.6f;
    public float pulseAmount = 0.7f;
    public float pulseSpeed = 3.2f;

    private Quaternion leftBaseRot;
    private Quaternion rightBaseRot;

    // Stores the wings' resting rotations at startup.
    private void Start()
    {
        if (leftWing != null) leftBaseRot = leftWing.localRotation;
        if (rightWing != null) rightBaseRot = rightWing.localRotation;
    }

    // Flaps both wings symmetrically and softly pulses the firefly's glow intensity.
    private void Update()
    {
        float flap = Mathf.Sin(Time.time * flapSpeed) * flapAngle;

        if (leftWing != null)
            leftWing.localRotation = leftBaseRot * Quaternion.Euler(0f, 0f, flap);

        if (rightWing != null)
            rightWing.localRotation = rightBaseRot * Quaternion.Euler(0f, 0f, -flap);

        if (glowLight != null)
            glowLight.intensity = baseIntensity + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
    }
}
