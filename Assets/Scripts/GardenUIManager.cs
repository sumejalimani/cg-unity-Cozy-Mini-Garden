using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Manages Start/Reset UI controls, camera projection toggling, and eased opening/closing of the glass lid.
/// </summary>
public class GardenUIManager : MonoBehaviour
{
    [Header("References")]
    public GardenCameraController cameraController;
    public GameObject startMenuPanel;
    public Text cameraModeLabel;
    public Text lidButtonLabel;

    [Header("Glass Lid Animation")]
    public Transform glassLidPivot;
    public Animator glassLidAnimator;
    public string animatorTriggerName = "ToggleLid";
    public float lidOpenAngle = 70f;
    public float lidAnimationSpeed = 2.5f;
    public bool startMenuOpen = false;

    private bool isLidOpen = false;
    private float lidProgress = 0f;
    private Quaternion lidClosedRotation;
    private Quaternion lidOpenRotation;

    // Initializes lid rotations, UI labels, and starting menu visibility.
    private void Start()
    {
        if (cameraController == null)
            cameraController = FindFirstObjectByType<GardenCameraController>();

        if (glassLidPivot != null)
        {
            lidClosedRotation = glassLidPivot.localRotation;
            lidOpenRotation = lidClosedRotation * Quaternion.Euler(lidOpenAngle, 0f, 0f);
        }

        if (startMenuPanel != null)
            startMenuPanel.SetActive(startMenuOpen);

        Time.timeScale = startMenuOpen ? 0f : 1f;
        UpdateLabels();
    }

    // Smoothly eases the glass lid pivot between closed and open angles each frame.
    private void Update()
    {
        if (glassLidPivot == null || glassLidAnimator != null) return;

        float target = isLidOpen ? 1f : 0f;
        if (!Mathf.Approximately(lidProgress, target))
        {
            lidProgress = Mathf.MoveTowards(lidProgress, target, lidAnimationSpeed * Time.deltaTime);
            float eased = Mathf.SmoothStep(0f, 1f, lidProgress);
            glassLidPivot.localRotation = Quaternion.Slerp(lidClosedRotation, lidOpenRotation, eased);
        }
    }

    // Hides the start menu overlay and resumes normal simulation time.
    public void StartGarden()
    {
        if (startMenuPanel != null)
            startMenuPanel.SetActive(false);

        Time.timeScale = 1f;
    }

    // Reloads the active scene cleanly to reset the garden to its initial state.
    public void ResetGarden()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Toggles the camera between Perspective orbit and top-down Orthographic modes.
    public void ToggleCameraView()
    {
        if (cameraController == null)
            cameraController = FindFirstObjectByType<GardenCameraController>();

        if (cameraController != null)
            cameraController.ToggleProjectionMode();

        UpdateLabels();
    }

    // Toggles opening or closing the glass garden lid via Animator trigger or eased pivot rotation.
    public void ToggleGlassLid()
    {
        isLidOpen = !isLidOpen;

        if (glassLidAnimator != null && !string.IsNullOrEmpty(animatorTriggerName))
            glassLidAnimator.SetTrigger(animatorTriggerName);

        UpdateLabels();
    }

    // Refreshes optional UI button labels to reflect current camera and lid states.
    private void UpdateLabels()
    {
        if (cameraModeLabel != null && cameraController != null)
            cameraModeLabel.text = cameraController.IsOrthographic ? "View: Top-Down (Ortho)" : "View: Orbit (Persp)";

        if (lidButtonLabel != null)
            lidButtonLabel.text = isLidOpen ? "Close Glass Lid" : "Open Glass Lid";
    }
}
