using UnityEngine;
using UnityEngine.InputSystem;

// Orbit camera: right-drag to orbit, scroll to zoom, P toggles perspective/orthographic
public class CameraOrbit : MonoBehaviour
{
    public Transform target;          // drag GardenBox here
    public float distance = 8f;
    public float sensitivity = 0.2f;
    public float zoomSpeed = 1f;
    public float smoothing = 10f;

    float yaw = 30f;
    float pitch = 30f;
    Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        Mouse mouse = Mouse.current;
        Keyboard kb = Keyboard.current;
        if (mouse == null || target == null) return;

        // Orbit with right mouse button
        if (mouse.rightButton.isPressed)
        {
            Vector2 d = mouse.delta.ReadValue();
            yaw += d.x * sensitivity;
            pitch = Mathf.Clamp(pitch - d.y * sensitivity, 10f, 80f);
        }

        // Zoom with scroll wheel
        distance = Mathf.Clamp(distance - mouse.scroll.ReadValue().y * zoomSpeed * 0.01f, 3f, 15f);

        // P switches between perspective and orthographic
        if (kb != null && kb.pKey.wasPressedThisFrame)
            cam.orthographic = !cam.orthographic;

        // Orthographic = top-down map view; perspective = free orbit
        float targetPitch = cam.orthographic ? 90f : pitch;
        Quaternion targetRot = Quaternion.Euler(targetPitch, yaw, 0f);

        // Quaternion Slerp = smooth rotation without gimbal lock
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, smoothing * Time.deltaTime);
        transform.position = target.position - transform.rotation * Vector3.forward * distance;

        if (cam.orthographic) cam.orthographicSize = distance * 0.5f;
    }
}