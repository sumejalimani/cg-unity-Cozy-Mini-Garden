using UnityEngine;

/// <summary>
/// Rotates the blades of a hierarchical windmill (Base -> Hub -> Blades) smoothly over time.
/// </summary>
public class WindmillSpinner : MonoBehaviour
{
    [Header("Hierarchy References")]
    public Transform hub;
    public Transform blades;

    [Header("Rotation Settings")]
    public float degreesPerSecond = 90f;
    public Vector3 spinAxis = Vector3.forward;

    // Auto-assigns the Blades child if not linked manually in the Inspector.
    private void Awake()
    {
        if (blades == null)
        {
            if (hub != null)
            {
                Transform found = hub.Find("Blades");
                blades = found != null ? found : hub;
            }
            else
            {
                Transform foundHub = transform.Find("Hub");
                if (foundHub != null)
                {
                    hub = foundHub;
                    Transform foundBlades = foundHub.Find("Blades");
                    blades = foundBlades != null ? foundBlades : foundHub;
                }
                else
                {
                    blades = transform;
                }
            }
        }
    }

    // Rotates the blades smoothly around the configured local axis using Time.deltaTime.
    private void Update()
    {
        Transform target = blades != null ? blades : transform;
        target.Rotate(spinAxis.normalized, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
