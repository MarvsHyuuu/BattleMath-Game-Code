using UnityEngine;
using UnityEngine.UI;

public class UnfreezeGameOnButton : MonoBehaviour
{
    [Header("Assign UI Button")]
    public Button unfreezeButton;

    private void Start()
    {
        if (unfreezeButton != null)
        {
            unfreezeButton.onClick.AddListener(UnfreezeGame);
        }
        else
        {
            Debug.LogWarning("⚠️ Unfreeze button not assigned!");
        }
    }

    private void UnfreezeGame()
    {
        Time.timeScale = 1f; // Resume normal time
        Debug.Log("⏯ Game unpaused via button click.");
    }

    private void OnDestroy()
    {
        // Remove listener to prevent memory leaks
        if (unfreezeButton != null)
            unfreezeButton.onClick.RemoveListener(UnfreezeGame);
    }
}
