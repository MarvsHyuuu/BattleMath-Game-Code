using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LevelSelectManager : MonoBehaviour
{
    [Header("Level Buttons (Assign all your level buttons in order)")]
    public Button[] levelButtons;        // Example: [Level1, Level2, Level3...]

    [Header("Scene Names for Each Level")]
    public string[] levelSceneNames;     // Example: ["Level1Scene", "Level2Scene", ...]

    [Header("Locked Level Settings")]
    [Tooltip("Index of the level button that starts locked (0-based).")]
    public int lockedButtonIndex = 1;    // Example: 1 = Level 2 is locked

    [Tooltip("PlayerPrefs key used to unlock this button.")]
    public string unlockKey = "Level2Unlocked"; 

    [Tooltip("Value stored in PlayerPrefs to mark the button as unlocked.")]
    public string requiredValue = "1";

    void Start()
    {
        SetupButtons();
    }

    void SetupButtons()
    {
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool unlocked = true;

            // Check if this is the locked button
            if (i == lockedButtonIndex)
            {
                if (PlayerPrefs.HasKey(unlockKey) && PlayerPrefs.GetString(unlockKey) == requiredValue)
                    unlocked = true;
                else
                    unlocked = false;
            }

            levelButtons[i].interactable = unlocked;

            // Assign scene loading if unlocked
            if (unlocked)
            {
                int index = i;
                levelButtons[i].onClick.RemoveAllListeners();
                levelButtons[i].onClick.AddListener(() =>
                {
                    if (index < levelSceneNames.Length)
                        SceneManager.LoadScene(levelSceneNames[index]);
                });
            }
        }
    }

    /// <summary>
    /// Call this to unlock the next level button from Level1
    /// </summary>
    public void UnlockNextLevel()
    {
        PlayerPrefs.SetString(unlockKey, requiredValue);
        PlayerPrefs.Save();

        // Re-setup buttons to reflect unlocked state
        SetupButtons();
    }
}
