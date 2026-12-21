using UnityEngine;

/// <summary>
/// Autonomous Gardener AI that walks to the driest plant below 0.5, waters it for ~3s, and waves at home when idle.
/// </summary>
public class GardenerAI : MonoBehaviour
{
    private enum State
    {
        ReturningHome,
        IdleAtHome,
        WalkingToPlant,
        Watering
    }

    [Header("Movement & Bounds")]
    public float walkSpeed = 1.6f;
    public float turnSpeed = 8f;
    public float stopDistance = 0.8f;
    public Vector2 boundsMinXZ = new Vector2(-4.4f, -1.9f);
    public Vector2 boundsMaxXZ = new Vector2(4.4f, 1.9f);

    [Header("Watering Behavior")]
    [Range(0f, 1f)] public float dryThreshold = 0.5f;
    public float waterDuration = 3.0f;
    public float waveInterval = 10.0f;
    public ParticleSystem waterDroplets;

    [Header("Animation")]
    public Animator animator;
    public string speedParam = "Speed";
    public string waterTrigger = "Water";
    public string waveTrigger = "Wave";

    [Header("Optional Primitive Fallback Limbs")]
    public Transform rightArmPivot;

    private State currentState = State.IdleAtHome;
    private Vector3 homePosition;
    private PlantCare targetPlant;
    private float stateTimer;
    private float waveTimer;
    private float currentAnimSpeed;

    // Stores the starting home position and ensures water droplets start turned off.
    private void Start()
    {
        homePosition = ClampInsideGreenhouse(transform.position);
        transform.position = homePosition;

        if (animator == null)
            animator = GetComponent<Animator>();

        SetWateringParticles(false);
        waveTimer = waveInterval;
    }

    // Drives the Gardener state machine for finding dry plants, walking, watering, returning home, and waving.
    private void Update()
    {
        if (Time.timeScale == 0f) return;

        switch (currentState)
        {
            case State.IdleAtHome:
                UpdateIdleAtHome();
                break;

            case State.WalkingToPlant:
                UpdateWalkingToPlant();
                break;

            case State.Watering:
                UpdateWatering();
                break;

            case State.ReturningHome:
                UpdateReturningHome();
                break;
        }

        UpdateAnimatorSpeed();
    }

    // Checks for thirsty plants while waiting at home and triggers a friendly wave every 10 seconds.
    private void UpdateIdleAtHome()
    {
        currentAnimSpeed = 0f;
        PlantCare driest = FindDriestPlantBelowThreshold();
        if (driest != null)
        {
            targetPlant = driest;
            currentState = State.WalkingToPlant;
            return;
        }

        waveTimer -= Time.deltaTime;
        if (waveTimer <= 0f)
        {
            waveTimer = waveInterval;
            TriggerWave();
        }
    }

    // Walks smoothly toward the target dry plant and stops once within stopDistance.
    private void UpdateWalkingToPlant()
    {
        if (targetPlant == null)
        {
            currentState = State.ReturningHome;
            return;
        }

        Vector3 dest = targetPlant.transform.position;
        dest.y = homePosition.y;
        float dist = Vector3.Distance(new Vector3(transform.position.x, homePosition.y, transform.position.z), dest);

        if (dist <= stopDistance)
        {
            FacePosition(dest);
            BeginWatering();
            return;
        }

        MoveToward(dest);
    }

    // Waters the current plant for waterDuration seconds with blue droplets active, then seeks the next dry plant.
    private void UpdateWatering()
    {
        currentAnimSpeed = 0f;
        if (targetPlant != null)
        {
            FacePosition(targetPlant.transform.position);
            targetPlant.Water();
        }

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            SetWateringParticles(false);
            PlantCare next = FindDriestPlantBelowThreshold();
            if (next != null)
            {
                targetPlant = next;
                currentState = State.WalkingToPlant;
            }
            else
            {
                targetPlant = null;
                currentState = State.ReturningHome;
            }
        }
    }

    // Walks back to the home spot inside the greenhouse when all plants are healthy.
    private void UpdateReturningHome()
    {
        PlantCare urgent = FindDriestPlantBelowThreshold();
        if (urgent != null)
        {
            targetPlant = urgent;
            currentState = State.WalkingToPlant;
            return;
        }

        float dist = Vector3.Distance(transform.position, homePosition);
        if (dist <= 0.12f)
        {
            transform.position = homePosition;
            currentAnimSpeed = 0f;
            waveTimer = waveInterval;
            currentState = State.IdleAtHome;
            return;
        }

        MoveToward(homePosition);
    }

    // Moves the Gardener toward a target point using MoveTowards while staying inside greenhouse bounds.
    private void MoveToward(Vector3 targetPos)
    {
        targetPos.y = homePosition.y;
        Vector3 next = Vector3.MoveTowards(transform.position, targetPos, walkSpeed * Time.deltaTime);
        transform.position = ClampInsideGreenhouse(next);
        FacePosition(targetPos);
        currentAnimSpeed = 1f;
    }

    // Smoothly rotates the Gardener around the Y axis to face the given world position.
    private void FacePosition(Vector3 worldPos)
    {
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        Quaternion lookRot = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, turnSpeed * Time.deltaTime);
    }

    // Starts the watering animation, timer, and blue water-droplet particles.
    private void BeginWatering()
    {
        currentState = State.Watering;
        stateTimer = waterDuration;
        currentAnimSpeed = 0f;
        SetWateringParticles(true);

        if (animator != null && !string.IsNullOrEmpty(waterTrigger))
            animator.SetTrigger(waterTrigger);
    }

    // Fires the Wave animation trigger when the Gardener is idling at home.
    private void TriggerWave()
    {
        if (animator != null && !string.IsNullOrEmpty(waveTrigger))
            animator.SetTrigger(waveTrigger);
    }

    // Enables or stops the watering can droplet particle system cleanly.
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

    // Scans all PlantCare components in the scene and returns the driest one below dryThreshold.
    private PlantCare FindDriestPlantBelowThreshold()
    {
        PlantCare[] allPlants = FindObjectsByType<PlantCare>(FindObjectsSortMode.None);
        PlantCare driest = null;
        float lowestMoisture = dryThreshold;

        for (int i = 0; i < allPlants.Length; i++)
        {
            PlantCare plant = allPlants[i];
            if (plant == null) continue;

            if (plant.moisture < lowestMoisture)
            {
                lowestMoisture = plant.moisture;
                driest = plant;
            }
        }

        return driest;
    }

    // Clamps any position to the greenhouse interior rectangle while keeping current ground height.
    private Vector3 ClampInsideGreenhouse(Vector3 pos)
    {
        pos.x = Mathf.Clamp(pos.x, boundsMinXZ.x, boundsMaxXZ.x);
        pos.z = Mathf.Clamp(pos.z, boundsMinXZ.y, boundsMaxXZ.y);
        return pos;
    }

    // Feeds the smoothed movement speed into the Animator Controller blend tree.
    private void UpdateAnimatorSpeed()
    {
        if (animator == null || string.IsNullOrEmpty(speedParam)) return;
        animator.SetFloat(speedParam, currentAnimSpeed, 0.12f, Time.deltaTime);
    }
}
