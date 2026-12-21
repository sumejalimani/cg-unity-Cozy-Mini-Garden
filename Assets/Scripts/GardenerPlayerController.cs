using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Keyboard controller for the Gardener: WASD/Arrows to walk grounded on the hill, E/Space to water with the arm, Q to wave with the hand.
/// </summary>
public class GardenerPlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 2.0f;
    public float turnSpeed = 10f;
    public Vector2 boundsMinXZ = new Vector2(-4.4f, -1.9f);
    public Vector2 boundsMaxXZ = new Vector2(4.4f, 1.9f);
    public float fallbackFloorHeight = 0.10f;
    public float footOffset = 0.02f;

    [Header("Watering")]
    public float waterRange = 1.6f;
    public float waterDuration = 2.5f;
    public ParticleSystem waterDroplets;

    [Header("Waving")]
    public float waveDuration = 1.8f;

    [Header("Animation")]
    public Animator animator;
    public string speedParam = "Speed";
    public string waterTrigger = "Water";
    public string waveTrigger = "Wave";

    private Camera cam;
    private float waterTimer = 0f;
    private float waveTimer = 0f;
    private bool isWatering = false;
    private bool isWaving = false;
    private float animSpeed = 0f;
    private float actionBlend = 0f;

    // Humanoid arm bones for clean upper-body posing (no whole-body tilting/diving!)
    private Transform rightUpperArm;
    private Transform rightLowerArm;
    private Transform rightHand;
    private Transform leftUpperArm;
    private Transform leftLowerArm;
    private bool hasHumanoidBones = false;

    // Caches camera, Animator, humanoid arm bones, and places feet accurately on the terrain.
    private void Start()
    {
        cam = Camera.main;
        if (animator == null)
            animator = GetComponent<Animator>();

        CacheArmBones();
        GroundFeetOnTerrain();
        SetWateringParticles(false);
    }

    // Reads keyboard input for movement, watering nearby flowers, and hand-waving.
    private void Update()
    {
        if (Time.timeScale == 0f) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // Tick watering timer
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

        // Tick wave timer
        if (isWaving)
        {
            waveTimer -= Time.deltaTime;
            if (waveTimer <= 0f)
                isWaving = false;
        }

        // E or Space triggers watering action (right arm pours water, body stays upright!)
        if (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
        {
            isWaving = false;
            StartWatering();
            return;
        }

        // Q triggers friendly hand wave (only the right arm waves!)
        if (kb.qKey.wasPressedThisFrame && !isWaving)
        {
            isWaving = true;
            waveTimer = waveDuration;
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
            transform.position = nextPos;

            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        GroundFeetOnTerrain();
        animSpeed = inputAmount;
        UpdateAnimatorSpeed();
    }

    // Applies smooth right-arm poses on top of the Idle/Walk animation for realistic waving and watering.
    private void LateUpdate()
    {
        if (!hasHumanoidBones) return;

        float targetBlend = (isWatering || isWaving) ? 1f : 0f;
        actionBlend = Mathf.MoveTowards(actionBlend, targetBlend, 6f * Time.deltaTime);
        if (actionBlend <= 0.001f) return;

        if (isWaving)
        {
            // Raise the right arm beside the head and wave the forearm/hand gently back and forth.
            float waveOsc = Mathf.Sin(Time.time * 10f) * 26f;

            if (rightUpperArm != null)
            {
                Quaternion waveShoulder = rightUpperArm.localRotation * Quaternion.Euler(-25f, 0f, -108f);
                rightUpperArm.localRotation = Quaternion.Slerp(rightUpperArm.localRotation, waveShoulder, actionBlend);
            }
            if (rightLowerArm != null)
            {
                Quaternion waveElbow = rightLowerArm.localRotation * Quaternion.Euler(0f, 0f, -35f + waveOsc);
                rightLowerArm.localRotation = Quaternion.Slerp(rightLowerArm.localRotation, waveElbow, actionBlend);
            }
            if (rightHand != null)
            {
                Quaternion waveWrist = rightHand.localRotation * Quaternion.Euler(0f, 0f, waveOsc * 0.4f);
                rightHand.localRotation = Quaternion.Slerp(rightHand.localRotation, waveWrist, actionBlend);
            }
        }
        else if (isWatering)
        {
            // Keep the body completely upright; lift and tilt only the right arm forward to pour the watering can.
            float gentlePour = Mathf.Sin(Time.time * 3.5f) * 4f;

            if (rightUpperArm != null)
            {
                Quaternion pourShoulder = rightUpperArm.localRotation * Quaternion.Euler(-52f + gentlePour, 12f, -18f);
                rightUpperArm.localRotation = Quaternion.Slerp(rightUpperArm.localRotation, pourShoulder, actionBlend);
            }
            if (rightLowerArm != null)
            {
                Quaternion pourElbow = rightLowerArm.localRotation * Quaternion.Euler(-24f, 0f, -12f);
                rightLowerArm.localRotation = Quaternion.Slerp(rightLowerArm.localRotation, pourElbow, actionBlend);
            }
            if (rightHand != null)
            {
                Quaternion pourWrist = rightHand.localRotation * Quaternion.Euler(28f + gentlePour, 0f, 0f);
                rightHand.localRotation = Quaternion.Slerp(rightHand.localRotation, pourWrist, actionBlend);
            }
        }
    }

    // Finds the Mixamo/Humanoid arm and hand bones so waving and watering only move the arm.
    private void CacheArmBones()
    {
        if (animator != null && animator.isHuman)
        {
            rightUpperArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightLowerArm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftUpperArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftLowerArm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        }

        if (rightUpperArm == null) rightUpperArm = FindChildRecursive(transform, "mixamorig:RightArm");
        if (rightLowerArm == null) rightLowerArm = FindChildRecursive(transform, "mixamorig:RightForeArm");
        if (rightHand == null) rightHand = FindChildRecursive(transform, "mixamorig:RightHand");

        hasHumanoidBones = (rightUpperArm != null || rightLowerArm != null || rightHand != null);
    }

    // Raycasts downward onto the greenhouse hill/floor so the Gardener's feet always rest visibly on the surface.
    private void GroundFeetOnTerrain()
    {
        Vector3 origin = new Vector3(transform.position.x, 4.0f, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 8.0f);

        float highestGroundY = fallbackFloorHeight;
        bool foundGround = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Transform hitTransform = hits[i].collider.transform;
            if (hitTransform == transform || hitTransform.IsChildOf(transform))
                continue;

            string hitName = hitTransform.name;
            if (hitName == "ProceduralHill" || hitName == "BoxFloor" || hitName == "HillMesh" || hitName == "Moss")
            {
                if (!foundGround || hits[i].point.y > highestGroundY)
                {
                    highestGroundY = hits[i].point.y;
                    foundGround = true;
                }
            }
        }

        Vector3 p = transform.position;
        p.y = highestGroundY + footOffset;
        transform.position = p;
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

    // Starts the watering timer and turns on the blue water-droplet particle stream.
    private void StartWatering()
    {
        isWatering = true;
        waterTimer = waterDuration;
        animSpeed = 0f;
        SetWateringParticles(true);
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

    // Recursively finds a child Transform by exact name.
    private static Transform FindChildRecursive(Transform root, string targetName)
    {
        if (root.name == targetName) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindChildRecursive(root.GetChild(i), targetName);
            if (found != null) return found;
        }
        return null;
    }
}
