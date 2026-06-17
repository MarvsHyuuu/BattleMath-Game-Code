using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneButtonLoader : MonoBehaviour
{
    [Header("Assign Button and Scene Name")]
    public Button buttonToPress;      // Drag your button here in Inspector
    public string sceneToLoad;        // Type the exact scene name here

    private void Start()
    {
        if (buttonToPress != null)
        {
            buttonToPress.onClick.AddListener(LoadScene);
        }
        else
        {
            Debug.LogWarning("Button not assigned!");
        }
    }

    private void LoadScene()
    {
        if (!string.IsNullOrEmpty(sceneToLoad))
        {
            SceneManager.LoadScene(sceneToLoad);
        }
        else
        {
            Debug.LogWarning("Scene name not assigned!");
        }
    }
}
