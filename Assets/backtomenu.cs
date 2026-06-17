using UnityEngine;
using UnityEngine.UI;       // for Button
using UnityEngine.SceneManagement; // for scene loading

public class BackToScene : MonoBehaviour
{
    [Header("Assign UI Button here")]
    public Button backButton;

    [Header("Scene name to load")]
    public string sceneName;

    void Start()
    {
        // Make sure the button is assigned
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackButtonClicked);
        }
        else
        {
            Debug.LogWarning("BackToScene: No button assigned in the Inspector!");
        }
    }

    void OnBackButtonClicked()
    {
        // Load the scene specified in the Inspector
        SceneManager.LoadScene(sceneName);
    }
}

