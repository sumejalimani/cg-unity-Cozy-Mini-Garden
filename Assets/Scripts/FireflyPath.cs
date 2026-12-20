using UnityEngine;

// Moves the firefly along a cubic Bezier curve (De Casteljau, my own implementation).
// Rotates smoothly toward the direction of travel with a quaternion.
public class FireflyPath : MonoBehaviour
{
    public Transform p0, p1, p2, p3;   // control points
    public float duration = 8f;        // seconds per loop
    public float turnSpeed = 5f;

    float t;

    // De Casteljau: repeated linear interpolation between control points
    Vector3 Bezier(float u)
    {
        Vector3 a = Vector3.Lerp(p0.position, p1.position, u);
        Vector3 b = Vector3.Lerp(p1.position, p2.position, u);
        Vector3 c = Vector3.Lerp(p2.position, p3.position, u);
        Vector3 d = Vector3.Lerp(a, b, u);
        Vector3 e = Vector3.Lerp(b, c, u);
        return Vector3.Lerp(d, e, u);
    }

    void Update()
    {
        // ping-pong so the firefly flies back and forth along the curve
        t += Time.deltaTime / duration;
        float u = Mathf.PingPong(t, 1f);

        Vector3 pos = Bezier(u);
        Vector3 ahead = Bezier(Mathf.Clamp01(u + 0.01f));
        Vector3 dir = ahead - pos;

        transform.position = pos;
        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
        }
    }

    // Draw the curve in the Scene view so you can see and tune it
    void OnDrawGizmos()
    {
        if (p0 == null || p1 == null || p2 == null || p3 == null) return;
        Gizmos.color = Color.yellow;
        Vector3 prev = Bezier(0f);
        for (int i = 1; i <= 30; i++)
        {
            Vector3 next = Bezier(i / 30f);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}