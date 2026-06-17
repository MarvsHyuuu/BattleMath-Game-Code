using UnityEngine;
using UnityEngine.UI;

public class LevelUnlockManager : MonoBehaviour
{
    [Header("Assign Level Buttons")]
    public Button level1Button;
    public Button level2Button; // Initially locked

    [Header("Player Progress")]
    public bool level1Completed = false; // Set to true when level 1 is finished

    void Start()
    {
        // Ensure level 2 button is interactable only if unlocked
        if (level2Button != null)
            level2Button.interactable = level1Completed;

        // Optional: Add listener to level1Button to simulate completion
        if (level1Button != null)
            level1Button.onClick.AddListener(OnLevel1Complete);
    }

    // Call this when player wins Level 1
    public void OnLevel1Complete()
    {
        level1Completed = true;

        if (level2Button != null)
            level2Button.interactable = true;

        Debug.Log("Level 2 unlocked!");
    }
}
