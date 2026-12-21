using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keyboard controller for the Gardener: WASD/Arrows to walk, E/Space to water plants, Q to wave.
/// </summary>
public class GardenerPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 2.0f;
    public float turnSpeed = 10f;
    public Vector2 boundsMinXZ = new Vector2(-4.4f, -1.9f);
    public Vector2 boundsMaxXZ = new Vector2(4.4f, 1.9f);
    public float floorHeight = 0.04f;

    [Header("Watering")]
    public float waterRange = 1.4f;
    public float waterDuration = 2.5f;
    public ParticleSystem waterDroplets;

    [Header("Animation")]
    public Animator animator;
    public string speedParam = "Speed";
    public string waterTrigger = "Water";
    public string waveTrigger = "Wave";

    private Camera cam;
    private float waterTimer = 0f;
    private bool isWatering = false;
    private float animSpeed = 0f;

    // Caches the main camera, Animator reference, and disables watering particles on startup.
    private void Start()
    {
        cam = Camera.main;
        if (animator == null)
            animator = GetComponent<Animator>();

        Vector3 p = transform.position;
        p.y = floorHeight;
        transform.position = p;

        SetWateringParticles(false);
    }

    // Reads keyboard input for movement, watering nearby flowers, and waving.
    private void Update()
    {
        if (Time.timeScale == 0f) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (isWatering)
        {
            waterTimer -= Time.deltaTime;
            animSpeed = 0f;
            WaterNearbyPlants();
            if (waterTimer <= 0f)
            {
                isWatering = false;
                SetWateringParticles(false);
            }
            UpdateAnimatorSpeed();
            return;
        }

        // E or Space triggers watering action
        if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
        {
            StartWatering();
            return;
        }

        // Q triggers wave animation
        if (kb.qKey.wasPressedThisFrame)
        {
            if (animator != null && !string.IsNullOrEmpty(waveTrigger))
                animator.SetTrigger(waveTrigger);
        }

        // WASD / Arrow keys movement relative to camera view
        float h = 0f;
        float v = 0f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;

        Vector3 moveDir = GetCameraRelativeDirection(h, v);
        float inputAmount = Mathf.Clamp01(moveDir.magnitude);

        if (inputAmount > 0.01f)
        {
            moveDir.Normalize();
            Vector3 nextPos = transform.position + moveDir * (moveSpeed * Time.deltaTime);
            nextPos.x = Mathf.Clamp(nextPos.x, boundsMinXZ.x, boundsMaxXZ.x);
            nextPos.z = Mathf.Clamp(nextPos.z, boundsMinXZ.y, boundsMaxXZ.y);
            nextPos.y = floorHeight;
            transform.position = nextPos;

            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        animSpeed = inputAmount;
        UpdateAnimatorSpeed();
    }

    // Projects keyboard axes onto the horizontal plane relative to the active camera.
    private Vector3 GetCameraRelativeDirection(float h, float v)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return new Vector3(h, 0f, v);

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = cam.transform.up;
            forward.y = 0f;
        }
        forward.Normalize();

        Vector3 right = cam.transform.right;
        right.y = 0f;
        right.Normalize();

        return forward * v + right * h;
    }

    // Starts the watering animation, timer, and blue water-droplet particles.
    private void StartWatering()
    {
        isWatering = true;
        waterTimer = waterDuration;
        animSpeed = 0f;
        SetWateringParticles(true);

        if (animator != null && !string.IsNullOrEmpty(waterTrigger))
            animator.SetTrigger(waterTrigger);
    }

    // Waters any PlantCare flowers within waterRange of the Gardener.
    private void WaterNearbyPlants()
    {
        PlantCare[] plants = FindObjectsByType<PlantCare>(FindObjectsSortMode.None);
        for (int i = 0; i < plants.Length; i++)
        {
            PlantCare plant = plants[i];
            if (plant == null) continue;
            float dist = Vector3.Distance(transform.position, plant.transform.position);
            if (dist <= waterRange)
                plant.Water();
        }
    }

    // Enables or stops emitting droplets from the watering can particle system.
    private void SetWateringParticles(bool active)
    {
        if (waterDroplets == null) return;

        var emission = waterDroplets.emission;
        emission.enabled = active;

        if (active)
        {
            if (!waterDroplets.isPlaying)
                waterDroplets.Play();
        }
        else
        {
            waterDroplets.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    // Updates the Animator Speed float smoothly for Idle/Walk blending.
    private void UpdateAnimatorSpeed()
    {
        if (animator == null || string.IsNullOrEmpty(speedParam)) return;
        animator.SetFloat(speedParam, animSpeed, 0.12f, Time.deltaTime);
    }
}
