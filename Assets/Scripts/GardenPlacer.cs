using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Tools: 1 Seed, 2 Water, 3 Mushroom, 4 Stone, 5 Acorn. Left-click uses the tool.
public class GardenPlacer : MonoBehaviour
{
    public GameObject[] items;      // Plant, Mushroom, Stone
    public GameObject acornPrefab;
    public float dropHeight = 3f;

    int tool;                       // 0 seed, 1 water, 2 mushroom, 3 stone, 4 acorn
    Camera cam;

    void Start() { cam = GetComponent<Camera>(); }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (kb.digit1Key.wasPressedThisFrame) tool = 0;
        if (kb.digit2Key.wasPressedThisFrame) tool = 1;
        if (kb.digit3Key.wasPressedThisFrame) tool = 2;
        if (kb.digit4Key.wasPressedThisFrame) tool = 3;
        if (kb.digit5Key.wasPressedThisFrame) tool = 4;

        if (!mouse.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) return;

        // Watering: click a plant
        if (tool == 1)
        {
            GardenPlant plant = hit.collider.GetComponentInParent<GardenPlant>();
            if (plant != null) plant.Water();
            return;
        }

        // Everything else: click the ground
        string n = hit.collider.name;
        if (n != "HillMesh" && n != "Moss") return;

        if (tool == 0) Instantiate(items[0], hit.point, Quaternion.identity);
        else if (tool == 2) Instantiate(items[1], hit.point + Vector3.up * 0.15f, Quaternion.identity);
        else if (tool == 3) Instantiate(items[2], hit.point + Vector3.up * 0.15f, Quaternion.identity);
        else if (tool == 4) Instantiate(acornPrefab, hit.point + Vector3.up * dropHeight, Quaternion.identity);
    }
}