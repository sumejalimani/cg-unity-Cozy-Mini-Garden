using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the player click, drag, and place stones anywhere on the greenhouse floor inside the glass walls.
/// </summary>
public class StoneDragger : MonoBehaviour
{
    [Header("Camera & Raycast")]
    public Camera targetCamera;
    public LayerMask stoneLayers = ~0;
    public float maxRayDistance = 100f;

    [Header("Placement Bounds (Greenhouse Interior)")]
    public Vector2 boundsMinXZ = new Vector2(-4.5f, -2.0f);
    public Vector2 boundsMaxXZ = new Vector2(4.5f, 2.0f);
    public float groundHeight = 0.25f;
    public float liftHeight = 0.45f;
    public float followSpeed = 18f;

    private Rigidbody draggedBody;
    private Collider draggedCollider;
    private Plane dragPlane;
    private bool wasKinematic;

    // Caches the main camera reference at startup.
    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        dragPlane = new Plane(Vector3.up, new Vector3(0f, groundHeight + liftHeight, 0f));
    }

    // Handles picking up, dragging along the floor plane, and dropping stones anywhere inside the greenhouse.
    private void Update()
    {
        if (Time.timeScale == 0f) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (targetCamera == null)
            targetCamera = Camera.main;
        if (targetCamera == null) return;

        if (mouse.leftButton.wasPressedThisFrame)
            TryPickUpStone(mouse.position.ReadValue());

        if (draggedBody != null && mouse.leftButton.isPressed)
            DragStone(mouse.position.ReadValue());

        if (draggedBody != null && mouse.leftButton.wasReleasedThisFrame)
            ReleaseStone();
    }

    // Raycasts from the cursor to pick up any stone tagged/named as a pebble or having a Rigidbody.
    private void TryPickUpStone(Vector2 screenPos)
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Ray ray = targetCamera.ScreenPointToRay(screenPos);
        if (!Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, stoneLayers))
            return;

        if (hit.rigidbody == null) return;

        draggedBody = hit.rigidbody;
        draggedCollider = hit.collider;
        wasKinematic = draggedBody.isKinematic;
        draggedBody.isKinematic = true;
        draggedBody.linearVelocity = Vector3.zero;
        draggedBody.angularVelocity = Vector3.zero;
        dragPlane = new Plane(Vector3.up, new Vector3(0f, Mathf.Max(groundHeight, hit.point.y) + liftHeight, 0f));
    }

    // Moves the held stone smoothly to the cursor's clamped position inside the greenhouse.
    private void DragStone(Vector2 screenPos)
    {
        Ray ray = targetCamera.ScreenPointToRay(screenPos);
        if (!dragPlane.Raycast(ray, out float enter))
            return;

        Vector3 point = ray.GetPoint(enter);
        float clampedX = Mathf.Clamp(point.x, boundsMinXZ.x, boundsMaxXZ.x);
        float clampedZ = Mathf.Clamp(point.z, boundsMinXZ.y, boundsMaxXZ.y);
        float y = groundHeight + liftHeight;

        if (draggedCollider != null)
            draggedCollider.enabled = false;

        if (Physics.Raycast(new Vector3(clampedX, 5f, clampedZ), Vector3.down, out RaycastHit groundHit, 10f))
            y = groundHit.point.y + liftHeight;

        if (draggedCollider != null)
            draggedCollider.enabled = true;

        Vector3 targetPos = new Vector3(clampedX, y, clampedZ);
        draggedBody.transform.position = Vector3.Lerp(draggedBody.transform.position, targetPos, followSpeed * Time.deltaTime);
    }

    // Releases the held stone onto the greenhouse floor so it settles where placed.
    private void ReleaseStone()
    {
        if (draggedBody != null)
        {
            draggedBody.isKinematic = wasKinematic;
            draggedBody.linearVelocity = Vector3.zero;
            draggedBody.angularVelocity = Vector3.zero;
        }

        draggedBody = null;
        draggedCollider = null;
    }
}
