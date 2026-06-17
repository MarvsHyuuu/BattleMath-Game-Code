using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIButtonSceneLoader : MonoBehaviour
{
    [Header("Assign the Button")]
    public Button sceneButton;

    [Header("Scene to Load")]
    public string sceneName; // Assign the scene name in Inspector

    void Start()
    {
        if (sceneButton != null)
        {
            // Add listener to the button
            sceneButton.onClick.AddListener(OnButtonClicked);
        }
        else
        {
            Debug.LogWarning("Scene Button not assigned in UIButtonSceneLoader!");
        }
    }

    void OnButtonClicked()
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.LogWarning("Scene name not set in UIButtonSceneLoader!");
        }
    }
}
