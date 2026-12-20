using UnityEngine;
using UnityEngine.InputSystem;

// Left-click the soil to place the selected item. 1-3 select the item, Space drops an acorn.
public class GardenPlacer : MonoBehaviour
{
    public GameObject[] items;      // Plant, Mushroom, Stone
    public GameObject acornPrefab;
    public float dropHeight = 3f;

    int selected;
    Camera cam;

    void Start() { cam = GetComponent<Camera>(); }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (kb.digit1Key.wasPressedThisFrame) selected = 0;
        if (kb.digit2Key.wasPressedThisFrame) selected = 1;
        if (kb.digit3Key.wasPressedThisFrame) selected = 2;

        // Raycast from the camera through the mouse position
        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            if (mouse.leftButton.wasPressedThisFrame && hit.collider.name == "HillMesh")
                Instantiate(items[selected], hit.point, Quaternion.identity);

            if (kb.spaceKey.wasPressedThisFrame)
                Instantiate(acornPrefab, hit.point + Vector3.up * dropHeight, Quaternion.identity);
        }
    }
}