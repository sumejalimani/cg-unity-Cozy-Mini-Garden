using UnityEngine;
using UnityEngine.InputSystem;

// WASD movement relative to the camera. The model turns smoothly with a quaternion Slerp.
public class PlayerController : MonoBehaviour
{
    public float speed = 3f;
    public float turnSpeed = 12f;
    public Vector2 limitsXZ = new Vector2(4.8f, 2.3f);  // stay inside the glass box
    public Animator animator;                            // added later with the Mixamo character

    Camera cam;

    void Start() { cam = Camera.main; }

    void Update()
    {
        if (Time.timeScale == 0f) return;                // menu open
        var kb = Keyboard.current;
        if (kb == null) return;

        float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);

        // Camera-relative directions, flattened onto the ground
        Vector3 f = cam.transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.01f) f = cam.transform.up; f.y = 0f;   // top-down view
        f.Normalize();
        Vector3 r = cam.transform.right; r.y = 0f; r.Normalize();

        Vector3 dir = f * v + r * h;
        float amount = Mathf.Clamp01(dir.magnitude);

        if (amount > 0.01f)
        {
            dir.Normalize();
            Vector3 p = transform.position + dir * speed * Time.deltaTime;
            p.x = Mathf.Clamp(p.x, -limitsXZ.x, limitsXZ.x);
            p.z = Mathf.Clamp(p.z, -limitsXZ.y, limitsXZ.y);
            transform.position = p;
            transform.rotation = Quaternion.Slerp(transform.rotation,
                                 Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }

        if (animator != null) animator.SetFloat("Speed", amount, 0.1f, Time.deltaTime);
    }
}