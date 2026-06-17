using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Stage1OptionsManager : MonoBehaviour
{
    [Header("Level Buttons (B1 to B5)")]
    public Button B1;
    public Button B2;
    public Button B3;
    public Button B4;
    public Button B5;

    [Header("Reset Button")]
    public Button resetProgressButton;

    [Header("Total Stars Text")]
    public TMP_Text totalStarsText;

    [Header("B1 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B1Stars;

    [Header("B2 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B2Stars;

    [Header("B3 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B3Stars;

    [Header("B4 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B4Stars;

    [Header("B5 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B5Stars;

    private Button[] stageButtons;

    void Start()
    {
        stageButtons = new Button[] { B2, B3, B4, B5 };

        if (resetProgressButton != null)
            resetProgressButton.onClick.AddListener(ResetButtons);

        // ⭐ Load player progress from Firebase FIRST before refreshing UI
        Debug.Log("[Stage1OptionsManager] Loading player progress from Firebase...");
        LoadPlayerProgressFromFirebase(() =>
        {
            Debug.Log("[Stage1OptionsManager] ✓ Firebase progress loaded, now refreshing UI...");
            RefreshUI();
        });
    }

    void LoadPlayerProgressFromFirebase(System.Action onComplete)
    {
        // Get current player name
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        Debug.Log($"[Stage1OptionsManager] Loading Firebase data for: {playerName}");

        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[Stage1OptionsManager] ✓ Loaded progress: {progress.GetProgressString()}");
                    // Progress is now in PlayerPrefs, RefreshUI will use it
                }
                else
                {
                    Debug.Log($"[Stage1OptionsManager] No Firebase progress found for {playerName}");
                }

                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[Stage1OptionsManager] PlayerProgressManager not found, loading from Firebase directly...");
            
            // If PlayerProgressManager doesn't exist, create it and use it
            GameObject progressGO = new GameObject("PlayerProgressManager");
            progressManager = progressGO.AddComponent<PlayerProgressManager>();
            
            // Give it a moment to initialize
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
                Debug.Log($"[Stage1OptionsManager] ✓ Loaded progress (created instance): {progress.GetProgressString()}");
            }
            else
            {
                Debug.Log($"[Stage1OptionsManager] No Firebase progress found for {playerName}");
            }

            onComplete?.Invoke();
        });
    }

    public void RefreshUI()
    {
        Debug.Log("[Stage1OptionsManager] 🔄 Refreshing Level Selection UI...");
        
        // Unlock system for B2 to B5
        for (int i = 0; i < stageButtons.Length; i++)
        {
            string key = "Unlocked_B" + (i + 2);
            int unlocked = PlayerPrefs.GetInt(key, 0);

            stageButtons[i].interactable = unlocked == 1;

            ColorBlock colors = stageButtons[i].colors;
            colors.normalColor = unlocked == 1 ? Color.white : Color.gray;
            colors.highlightedColor = unlocked == 1 ? Color.white : Color.gray;
            stageButtons[i].colors = colors;
            
            Debug.Log($"[Stage1OptionsManager] B{i + 2}: {(unlocked == 1 ? "🔓 UNLOCKED" : "🔒 LOCKED")}");
        }

        Debug.Log("[Stage1OptionsManager] Loading and displaying stars for each level...");
        UpdateStars(B1Stars,  "Stage1_Stars", "B1");
        UpdateStars(B2Stars,  "Stage2_Stars", "B2");
        UpdateStars(B3Stars,  "Stage3_Stars", "B3");
        UpdateStars(B4Stars,  "Stage4_Stars", "B4");
        UpdateStars(B5Stars,  "Stage5_Stars", "B5");

        UpdateTotalStars();
        Debug.Log("[Stage1OptionsManager] ✅ UI Refresh Complete!");
    }

    private void UpdateStars(GameObject[] starsObj, string key, string levelName)
    {
        if (starsObj != null && starsObj.Length == 3)
        {
            int stars = PlayerPrefs.GetInt(key, 0);
            Debug.Log($"[Stage1OptionsManager] {levelName}: {stars}⭐ (PlayerPrefs key: {key})");
            
            for (int i = 0; i < starsObj.Length; i++)
            {
                bool shouldShow = i < stars;
                starsObj[i].SetActive(shouldShow);
                Debug.Log($"[Stage1OptionsManager]   Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
            }
        }
        else
        {
            Debug.LogWarning($"[Stage1OptionsManager] ⚠️ {levelName}Stars array not assigned or incorrect length in Inspector!");
        }
    }

    private void UpdateTotalStars()
    {
        int total =
            PlayerPrefs.GetInt("Stage1_Stars", 0) +
            PlayerPrefs.GetInt("Stage2_Stars", 0) +
            PlayerPrefs.GetInt("Stage3_Stars", 0) +
            PlayerPrefs.GetInt("Stage4_Stars", 0) +
            PlayerPrefs.GetInt("Stage5_Stars", 0);

        totalStarsText.text = total + "/15";
    }

    public void ResetButtons()
    {
        PlayerPrefs.DeleteAll();
        RefreshUI();
    }
}
