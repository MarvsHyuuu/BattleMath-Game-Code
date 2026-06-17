using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Stage2OptionsManager : MonoBehaviour
{
    [Header("Level Buttons (B6 to B10)")]
    public Button B6;
    public Button B7;
    public Button B8;
    public Button B9;
    public Button B10;

    [Header("Reset Button")]
    public Button resetProgressButton;

    [Header("Total Stars Text")]
    public TMP_Text totalStarsText;

    [Header("B6 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B6Stars;

    [Header("B7 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B7Stars;

    [Header("B8 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B8Stars;

    [Header("B9 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B9Stars;

    [Header("B10 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B10Stars;

    private Button[] stageButtons;

    void Start()
    {
        // Only B7–B10 are locked at start
        stageButtons = new Button[] { B7, B8, B9, B10 };

        if (resetProgressButton != null)
            resetProgressButton.onClick.AddListener(ResetButtons);

        // ⭐ Load player progress from Firebase FIRST before refreshing UI
        Debug.Log("[Stage2OptionsManager] Loading player progress from Firebase...");
        LoadPlayerProgressFromFirebase(() =>
        {
            Debug.Log("[Stage2OptionsManager] ✓ Firebase progress loaded, now refreshing UI...");
            RefreshUI();
        });
    }

    void LoadPlayerProgressFromFirebase(System.Action onComplete)
    {
        // Get current player name
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        Debug.Log($"[Stage2OptionsManager] Loading Firebase data for: {playerName}");

        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[Stage2OptionsManager] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[Stage2OptionsManager] No Firebase progress found for {playerName}");
                }

                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[Stage2OptionsManager] PlayerProgressManager not found, loading from Firebase directly...");
            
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
                Debug.Log($"[Stage2OptionsManager] ✓ Loaded progress (created instance): {progress.GetProgressString()}");
            }
            else
            {
                Debug.Log($"[Stage2OptionsManager] No Firebase progress found for {playerName}");
            }

            onComplete?.Invoke();
        });
    }

    public void RefreshUI()
    {
        Debug.Log("[Stage2OptionsManager] 🔄 Refreshing Level Selection UI...");
        
        // Unlock system for B7–B10
        for (int i = 0; i < stageButtons.Length; i++)
        {
            string key = "Unlocked_B" + (i + 7);   // B7 = Unlocked_B7, B8 = Unlocked_B8 ...
            int unlocked = PlayerPrefs.GetInt(key, 0);

            stageButtons[i].interactable = unlocked == 1;

            ColorBlock colors = stageButtons[i].colors;
            colors.normalColor = unlocked == 1 ? Color.white : Color.gray;
            colors.highlightedColor = unlocked == 1 ? Color.white : Color.gray;
            stageButtons[i].colors = colors;
            
            Debug.Log($"[Stage2OptionsManager] B{i + 7}: {(unlocked == 1 ? "🔓 UNLOCKED" : "🔒 LOCKED")}");
        }

        // STAR DISPLAY SYSTEM ----------------------
        Debug.Log("[Stage2OptionsManager] Loading and displaying stars for each level...");

        ShowStars(B6Stars, "Stage6_Stars", "B6");
        ShowStars(B7Stars, "Stage7_Stars", "B7");
        ShowStars(B8Stars, "Stage8_Stars", "B8");
        ShowStars(B9Stars, "Stage9_Stars", "B9");
        ShowStars(B10Stars, "Stage10_Stars", "B10");

        // TOTAL STARS ------------------------------
        int totalStars =
            PlayerPrefs.GetInt("Stage6_Stars", 0) +
            PlayerPrefs.GetInt("Stage7_Stars", 0) +
            PlayerPrefs.GetInt("Stage8_Stars", 0) +
            PlayerPrefs.GetInt("Stage9_Stars", 0) +
            PlayerPrefs.GetInt("Stage10_Stars", 0);

        if (totalStarsText != null)
            totalStarsText.text = totalStars + "/15";
        
        Debug.Log("[Stage2OptionsManager] ✅ UI Refresh Complete! Total Stars: " + totalStars);
    }

    private void ShowStars(GameObject[] starArray, string key, string levelName)
    {
        if (starArray == null || starArray.Length != 3)
        {
            Debug.LogWarning($"[Stage2OptionsManager] ⚠️ {levelName}Stars array not assigned or incorrect length!");
            return;
        }

        int stars = PlayerPrefs.GetInt(key, 0);
        Debug.Log($"[Stage2OptionsManager] {levelName}: {stars}⭐ (PlayerPrefs key: {key})");

        for (int i = 0; i < starArray.Length; i++)
        {
            bool shouldShow = i < stars;
            starArray[i].SetActive(shouldShow);
            Debug.Log($"[Stage2OptionsManager]   Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
        }
    }

    public void ResetButtons()
    {
        // Reset unlocks for B7–B10
        PlayerPrefs.SetInt("Unlocked_B7", 0);
        PlayerPrefs.SetInt("Unlocked_B8", 0);
        PlayerPrefs.SetInt("Unlocked_B9", 0);
        PlayerPrefs.SetInt("Unlocked_B10", 0);

        // Reset star ratings
        PlayerPrefs.SetInt("Stage6_Stars", 0);
        PlayerPrefs.SetInt("Stage7_Stars", 0);
        PlayerPrefs.SetInt("Stage8_Stars", 0);
        PlayerPrefs.SetInt("Stage9_Stars", 0);
        PlayerPrefs.SetInt("Stage10_Stars", 0);

        PlayerPrefs.Save();
        RefreshUI();
    }
}
