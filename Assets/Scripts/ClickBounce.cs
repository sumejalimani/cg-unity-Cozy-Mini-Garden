using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Raycasts on mouse click so pebbles and acorns with a Rigidbody bounce lightly inside the glass box.
/// </summary>
public class ClickBounce : MonoBehaviour
{
    [Header("Raycast Settings")]
    public Camera targetCamera;
    public LayerMask clickableLayers = ~0;
    public float maxDistance = 100f;

    [Header("Bounce Settings")]
    public float bounceImpulse = 2.6f;
    public float horizontalJitter = 0.5f;
    public float torqueImpulse = 0.4f;
    public bool bounceOnlyThisObject = false;

    private Rigidbody cachedBody;

    // Caches the active camera and optional local Rigidbody reference.
    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        cachedBody = GetComponent<Rigidbody>();
    }

    // Detects left mouse clicks using the Input System and raycasts into the scene.
    private void Update()
    {
        if (Time.timeScale == 0f) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (targetCamera == null)
            targetCamera = Camera.main;
        if (targetCamera == null) return;

        Ray ray = targetCamera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, clickableLayers))
            return;

        if (bounceOnlyThisObject)
        {
            if (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform))
                ApplyBounce(cachedBody != null ? cachedBody : hit.rigidbody);
            return;
        }

        if (hit.rigidbody != null)
            ApplyBounce(hit.rigidbody);
    }

    // Applies a gentle upward impulse and slight spin to the clicked Rigidbody.
    public void ApplyBounce(Rigidbody body)
    {
        if (body == null) return;

        Vector3 randomSide = new Vector3(
            Random.Range(-horizontalJitter, horizontalJitter),
            0f,
            Random.Range(-horizontalJitter, horizontalJitter)
        );
        Vector3 impulse = Vector3.up * bounceImpulse + randomSide;
        body.AddForce(impulse, ForceMode.Impulse);

        Vector3 torque = new Vector3(
            Random.Range(-torqueImpulse, torqueImpulse),
            Random.Range(-torqueImpulse, torqueImpulse),
            Random.Range(-torqueImpulse, torqueImpulse)
        );
        body.AddTorque(torque, ForceMode.Impulse);
    }
}
