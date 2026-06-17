using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Stage4OptionsManager : MonoBehaviour
{
    [Header("Level Buttons (B16 to B20)")]
    public Button B16;
    public Button B17;
    public Button B18;
    public Button B19;
    public Button B20;

    [Header("Reset Button")]
    public Button resetProgressButton;

    [Header("Total Stars Text")]
    public TMP_Text totalStarsText;

    [Header("B16 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B16Stars;

    [Header("B17 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B17Stars;

    [Header("B18 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B18Stars;

    [Header("B19 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B19Stars;

    [Header("B20 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B20Stars;

    private Button[] stageButtons;

    void Start()
    {
        // Only B17–B20 are locked at start
        stageButtons = new Button[] { B17, B18, B19, B20 };

        if (resetProgressButton != null)
            resetProgressButton.onClick.AddListener(ResetButtons);

        // ⭐ Load player progress from Firebase FIRST before refreshing UI
        Debug.Log("[Stage4OptionsManager] Loading player progress from Firebase...");
        LoadPlayerProgressFromFirebase(() =>
        {
            Debug.Log("[Stage4OptionsManager] ✓ Firebase progress loaded, now refreshing UI...");
            RefreshUI();
        });
    }

    void LoadPlayerProgressFromFirebase(System.Action onComplete)
    {
        // Get current player name
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        Debug.Log($"[Stage4OptionsManager] Loading Firebase data for: {playerName}");

        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[Stage4OptionsManager] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[Stage4OptionsManager] No Firebase progress found for {playerName}");
                }

                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[Stage4OptionsManager] PlayerProgressManager not found, loading from Firebase directly...");
            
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
                Debug.Log($"[Stage4OptionsManager] ✓ Loaded progress (created instance): {progress.GetProgressString()}");
            }
            else
            {
                Debug.Log($"[Stage4OptionsManager] No Firebase progress found for {playerName}");
            }

            onComplete?.Invoke();
        });
    }

    public void RefreshUI()
    {
        Debug.Log("[Stage4OptionsManager] 🔄 Refreshing Level Selection UI...");
        
        // Unlock system for B17–B20
        for (int i = 0; i < stageButtons.Length; i++)
        {
            string key = "Unlocked_B" + (i + 17);   // B17 = Unlocked_B17, B18 = Unlocked_B18 ...
            int unlocked = PlayerPrefs.GetInt(key, 0);

            stageButtons[i].interactable = unlocked == 1;

            ColorBlock colors = stageButtons[i].colors;
            colors.normalColor = unlocked == 1 ? Color.white : Color.gray;
            colors.highlightedColor = unlocked == 1 ? Color.white : Color.gray;
            stageButtons[i].colors = colors;
            
            Debug.Log($"[Stage4OptionsManager] B{i + 17}: {(unlocked == 1 ? "🔓 UNLOCKED" : "🔒 LOCKED")}");
        }

        // STAR DISPLAY SYSTEM ----------------------
        Debug.Log("[Stage4OptionsManager] Loading and displaying stars for each level...");

        ShowStars(B16Stars, "Stage16_Stars", "B16");
        ShowStars(B17Stars, "Stage17_Stars", "B17");
        ShowStars(B18Stars, "Stage18_Stars", "B18");
        ShowStars(B19Stars, "Stage19_Stars", "B19");
        ShowStars(B20Stars, "Stage20_Stars", "B20");

        // TOTAL STARS ------------------------------
        int totalStars =
            PlayerPrefs.GetInt("Stage16_Stars", 0) +
            PlayerPrefs.GetInt("Stage17_Stars", 0) +
            PlayerPrefs.GetInt("Stage18_Stars", 0) +
            PlayerPrefs.GetInt("Stage19_Stars", 0) +
            PlayerPrefs.GetInt("Stage20_Stars", 0);

        if (totalStarsText != null)
            totalStarsText.text = totalStars + "/15";
        
        Debug.Log("[Stage4OptionsManager] ✅ UI Refresh Complete! Total Stars: " + totalStars);
    }

    private void ShowStars(GameObject[] starArray, string key, string levelName)
    {
        if (starArray == null || starArray.Length != 3)
        {
            Debug.LogWarning($"[Stage4OptionsManager] ⚠️ {levelName}Stars array not assigned or incorrect length!");
            return;
        }

        int stars = PlayerPrefs.GetInt(key, 0);
        Debug.Log($"[Stage4OptionsManager] {levelName}: {stars}⭐ (PlayerPrefs key: {key})");

        for (int i = 0; i < starArray.Length; i++)
        {
            bool shouldShow = i < stars;
            starArray[i].SetActive(shouldShow);
            Debug.Log($"[Stage4OptionsManager]   Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
        }
    }

    public void ResetButtons()
    {
        // Reset unlocks for B17–B20
        PlayerPrefs.SetInt("Unlocked_B17", 0);
        PlayerPrefs.SetInt("Unlocked_B18", 0);
        PlayerPrefs.SetInt("Unlocked_B19", 0);
        PlayerPrefs.SetInt("Unlocked_B20", 0);

        // Reset star ratings
        PlayerPrefs.SetInt("Stage16_Stars", 0);
        PlayerPrefs.SetInt("Stage17_Stars", 0);
        PlayerPrefs.SetInt("Stage18_Stars", 0);
        PlayerPrefs.SetInt("Stage19_Stars", 0);
        PlayerPrefs.SetInt("Stage20_Stars", 0);

        PlayerPrefs.Save();
        RefreshUI();
    }
}
