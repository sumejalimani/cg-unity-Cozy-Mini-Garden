using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Smoothly orbits the garden using Quaternion.Slerp and toggles between Perspective and top-down Orthographic views.
/// </summary>
[RequireComponent(typeof(Camera))]
public class GardenCameraController : MonoBehaviour
{
    [Header("Target & Orbit")]
    public Transform target;
    public float distance = 9f;
    public float minDistance = 3.5f;
    public float maxDistance = 16f;
    public float orbitSensitivity = 0.25f;
    public float zoomSpeed = 0.01f;
    public float rotationSmoothing = 8f;

    [Header("Angles")]
    public float yaw = 30f;
    public float pitch = 30f;
    public float minPitch = 10f;
    public float maxPitch = 82f;

    [Header("Projection")]
    public bool startOrthographic = false;
    public Key toggleViewKey = Key.P;

    private Camera cam;
    private bool isOrthographic;
    private float defaultYaw;
    private float defaultPitch;
    private float defaultDistance;

    // Exposes whether the camera is currently in top-down orthographic mode.
    public bool IsOrthographic => isOrthographic;

    // Initializes camera references and saves default framing values for reset.
    private void Awake()
    {
        cam = GetComponent<Camera>();
        defaultYaw = yaw;
        defaultPitch = pitch;
        defaultDistance = distance;
        isOrthographic = startOrthographic;
        ApplyProjectionMode();
    }

    // Reads mouse/keyboard input and smoothly interpolates camera rotation and position.
    private void LateUpdate()
    {
        Mouse mouse = Mouse.current;
        Keyboard kb = Keyboard.current;

        if (kb != null && kb[toggleViewKey].wasPressedThisFrame)
            ToggleProjectionMode();

        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * orbitSensitivity;
                if (!isOrthographic)
                    pitch = Mathf.Clamp(pitch - delta.y * orbitSensitivity, minPitch, maxPitch);
            }

            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
                distance = Mathf.Clamp(distance - scrollY * zoomSpeed, minDistance, maxDistance);
        }

        if (target == null) return;

        float targetPitch = isOrthographic ? 90f : pitch;
        Quaternion targetRotation = Quaternion.Euler(targetPitch, yaw, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSmoothing * Time.deltaTime);
        transform.position = target.position - transform.rotation * Vector3.forward * distance;

        if (cam != null && isOrthographic)
            cam.orthographicSize = distance * 0.55f;
    }

    // Toggles between Perspective orbit view and top-down Orthographic view.
    public void ToggleProjectionMode()
    {
        isOrthographic = !isOrthographic;
        ApplyProjectionMode();
    }

    // Sets the camera projection mode explicitly from UI or other scripts.
    public void SetOrthographic(bool orthographic)
    {
        isOrthographic = orthographic;
        ApplyProjectionMode();
    }

    // Applies the current projection flag and orthographic sizing to the Camera component.
    private void ApplyProjectionMode()
    {
        if (cam == null) return;
        cam.orthographic = isOrthographic;
        if (isOrthographic)
            cam.orthographicSize = distance * 0.55f;
    }

    // Restores the camera angle, zoom distance, and default projection mode.
    public void ResetView()
    {
        yaw = defaultYaw;
        pitch = defaultPitch;
        distance = defaultDistance;
        isOrthographic = startOrthographic;
        ApplyProjectionMode();
    }
}
