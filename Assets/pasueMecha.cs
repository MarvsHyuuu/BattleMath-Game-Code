using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PauseMenuManager : MonoBehaviour
{
    [Header("Pause Panel")]
    public GameObject pausePanel; // Assign your panel here

    [Header("Buttons")]
    public Button pauseButton;    // The button that triggers pause
    public Button resumeButton;   // Button to resume the game
    public Button loadSceneButton; // Button to load another scene
    public Button reloadButton;    // Button to reload current scene

    [Header("Scene Settings")]
    public string sceneToLoad;    // Assign scene name to load for button 2

    private bool isPaused = false;

    void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false); // Make sure panel is hidden at start

        // Add listeners
        if (pauseButton != null)
            pauseButton.onClick.AddListener(PauseGame);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (loadSceneButton != null)
            loadSceneButton.onClick.AddListener(LoadAssignedScene);

        if (reloadButton != null)
            reloadButton.onClick.AddListener(ReloadCurrentScene);
    }

    void PauseGame()
    {
        if (isPaused) return;

        isPaused = true;
        Time.timeScale = 0f; // Freeze the game

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    void ResumeGame()
    {
        if (!isPaused) return;

        isPaused = false;
        Time.timeScale = 1f; // Resume the game

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    void LoadAssignedScene()
    {
        Time.timeScale = 1f; // Ensure timeScale reset
        if (!string.IsNullOrEmpty(sceneToLoad))
            SceneManager.LoadScene(sceneToLoad);
    }

    void ReloadCurrentScene()
    {
        Time.timeScale = 1f; // Reset timeScale
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
