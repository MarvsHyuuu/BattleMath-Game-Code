using UnityEngine;
using UnityEngine.UI;

public class PausePanelController : MonoBehaviour
{
    [Header("Assign in Inspector")]
    public Button showButton;     // Button to show panel and pause
    public Button hideButton;     // Button to hide panel (no resume)
    public Button resumeButton;   // Button to hide panel and resume game
    public GameObject targetPanel; // The panel to show/hide

    void Start()
    {
        // Hide the panel by default
        if (targetPanel != null)
            targetPanel.SetActive(false);

        // Add button listeners
        if (showButton != null)
            showButton.onClick.AddListener(ShowPanel);

        if (hideButton != null)
            hideButton.onClick.AddListener(HidePanel);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);
    }

    void ShowPanel()
    {
        if (targetPanel == null) return;

        targetPanel.SetActive(true);
        Time.timeScale = 0f; // Pause the game
    }

    void HidePanel()
    {
        if (targetPanel == null) return;

        targetPanel.SetActive(false);
        // Keeps game paused (useful if you just want to close panel but stay paused)
    }

    void ResumeGame()
    {
        if (targetPanel == null) return;

        targetPanel.SetActive(false);
        Time.timeScale = 1f; // Resume the game
    }
}
