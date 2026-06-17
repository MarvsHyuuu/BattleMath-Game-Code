using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SelectStageManager : MonoBehaviour
{
    [Header("Stage Buttons (Stage1–Stage4 example)")]
    public Button Stage1; // Always unlocked
    public Button Stage2;
    public Button Stage3;
    public Button Stage4;

    [Header("Reset Progress Button")]
    public Button resetProgressButton;

    private Button[] stageButtons;

    void Start()
    {
        // Stage 2–4 buttons are locked by default
        stageButtons = new Button[] { Stage2, Stage3, Stage4 };

        if (resetProgressButton != null)
            resetProgressButton.onClick.AddListener(ResetProgress);

        // Setup stage button listeners
        if (Stage1 != null)
            Stage1.onClick.AddListener(() => OnStageButtonClicked(1));
        if (Stage2 != null)
            Stage2.onClick.AddListener(() => OnStageButtonClicked(2));
        if (Stage3 != null)
            Stage3.onClick.AddListener(() => OnStageButtonClicked(3));
        if (Stage4 != null)
            Stage4.onClick.AddListener(() => OnStageButtonClicked(4));

        // ⭐ Load player progress from Firebase FIRST before refreshing UI
        Debug.Log("[SelectStageManager] Loading player progress from Firebase...");
        LoadPlayerProgressFromFirebase(() =>
        {
            Debug.Log("[SelectStageManager] ✓ Firebase progress loaded, now refreshing UI...");
            RefreshUI();
        });
    }

    void LoadPlayerProgressFromFirebase(System.Action onComplete)
    {
        // Get current player name
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        Debug.Log($"[SelectStageManager] Loading Firebase data for: {playerName}");

        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[SelectStageManager] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[SelectStageManager] No Firebase progress found for {playerName}");
                }

                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[SelectStageManager] PlayerProgressManager not found, creating dynamically...");
            
            GameObject progressGO = new GameObject("PlayerProgressManager");
            progressManager = progressGO.AddComponent<PlayerProgressManager>();
            
            StartCoroutine(LoadProgressWithDelay(progressManager, playerName, onComplete));
        }
    }

    IEnumerator LoadProgressWithDelay(PlayerProgressManager progressManager, string playerName, System.Action onComplete)
    {
        yield return null; // Wait one frame for initialization
        
        progressManager.LoadPlayerProgress(playerName, (progress) =>
        {
            if (progress != null)
            {
                Debug.Log($"[SelectStageManager] ✓ Loaded progress (created instance): {progress.GetProgressString()}");
            }
            else
            {
                Debug.Log($"[SelectStageManager] No Firebase progress found for {playerName}");
            }

            onComplete?.Invoke();
        });
    }

    public void RefreshUI()
    {
        // Unlock stages based on PlayerPrefs
        for (int i = 0; i < stageButtons.Length; i++)
        {
            string key = "Unlocked_Stage" + (i + 2);
            int unlocked = PlayerPrefs.GetInt(key, 0);
            stageButtons[i].interactable = unlocked == 1;

            ColorBlock colors = stageButtons[i].colors;
            colors.normalColor = unlocked == 1 ? Color.white : Color.gray;
            colors.highlightedColor = unlocked == 1 ? Color.white : Color.gray;
            stageButtons[i].colors = colors;
        }
    }

    // Call this when a stage is completed to unlock the next stage
    public void UnlockNextStage(int stageNumber)
    {
        string key = "Unlocked_Stage" + stageNumber;
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
        RefreshUI();
        Debug.Log("Stage " + stageNumber + " unlocked!");
    }

    public void ResetProgress()
    {
        // Lock Stage 2–4
        for (int i = 2; i <= 4; i++)
        {
            PlayerPrefs.SetInt("Unlocked_Stage" + i, 0);
        }

        PlayerPrefs.Save();
        RefreshUI();
        Debug.Log("Progress reset: Stage2–4 locked.");
    }

    private void OnStageButtonClicked(int stageNumber)
    {
        // Check if stage is unlocked
        string unlockKey = stageNumber == 1 ? "Unlocked_Stage1" : "Unlocked_Stage" + stageNumber;
        int unlocked = PlayerPrefs.GetInt(unlockKey, stageNumber == 1 ? 1 : 0);  // Stage 1 is always unlocked

        if (unlocked != 1)
        {
            Debug.LogWarning($"[SelectStageManager] Stage {stageNumber} is locked!");
            return;
        }

        // Load the appropriate stage scene
        string sceneName = "stage" + stageNumber + "levelunluck";  // stage1levelunluck, stage2levelunlock, etc.
        Debug.Log($"[SelectStageManager] Loading scene: {sceneName}");
        SceneManager.LoadScene(sceneName);
    }
}
