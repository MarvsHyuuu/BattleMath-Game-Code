using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Stage3OptionsManager : MonoBehaviour
{
    [Header("Level Buttons (B11 to B15)")]
    public Button B11;
    public Button B12;
    public Button B13;
    public Button B14;
    public Button B15;

    [Header("Reset Button")]
    public Button resetProgressButton;

    [Header("Total Stars Text")]
    public TMP_Text totalStarsText;

    [Header("B11 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B11Stars;

    [Header("B12 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B12Stars;

    [Header("B13 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B13Stars;

    [Header("B14 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B14Stars;

    [Header("B15 Stars (assign 3 star JPEG images here)")]
    public GameObject[] B15Stars;

    private Button[] stageButtons;

    void Start()
    {
        // Only B12–B15 are locked at start
        stageButtons = new Button[] { B12, B13, B14, B15 };

        if (resetProgressButton != null)
            resetProgressButton.onClick.AddListener(ResetButtons);

        // ⭐ Load player progress from Firebase FIRST before refreshing UI
        Debug.Log("[Stage3OptionsManager] Loading player progress from Firebase...");
        LoadPlayerProgressFromFirebase(() =>
        {
            Debug.Log("[Stage3OptionsManager] ✓ Firebase progress loaded, now refreshing UI...");
            RefreshUI();
        });
    }

    void LoadPlayerProgressFromFirebase(System.Action onComplete)
    {
        // Get current player name
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        Debug.Log($"[Stage3OptionsManager] Loading Firebase data for: {playerName}");

        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[Stage3OptionsManager] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[Stage3OptionsManager] No Firebase progress found for {playerName}");
                }

                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[Stage3OptionsManager] PlayerProgressManager not found, loading from Firebase directly...");
            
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
                Debug.Log($"[Stage3OptionsManager] ✓ Loaded progress (created instance): {progress.GetProgressString()}");
            }
            else
            {
                Debug.Log($"[Stage3OptionsManager] No Firebase progress found for {playerName}");
            }

            onComplete?.Invoke();
        });
    }

    public void RefreshUI()
    {
        Debug.Log("[Stage3OptionsManager] 🔄 Refreshing Level Selection UI...");
        
        // Unlock system for B12–B15
        for (int i = 0; i < stageButtons.Length; i++)
        {
            string key = "Unlocked_B" + (i + 12);   // B12 = Unlocked_B12, B13 = Unlocked_B13 ...
            int unlocked = PlayerPrefs.GetInt(key, 0);

            stageButtons[i].interactable = unlocked == 1;

            ColorBlock colors = stageButtons[i].colors;
            colors.normalColor = unlocked == 1 ? Color.white : Color.gray;
            colors.highlightedColor = unlocked == 1 ? Color.white : Color.gray;
            stageButtons[i].colors = colors;
            
            Debug.Log($"[Stage3OptionsManager] B{i + 12}: {(unlocked == 1 ? "🔓 UNLOCKED" : "🔒 LOCKED")}");
        }

        // STAR DISPLAY SYSTEM ----------------------
        Debug.Log("[Stage3OptionsManager] Loading and displaying stars for each level...");

        ShowStars(B11Stars, "Stage11_Stars", "B11");
        ShowStars(B12Stars, "Stage12_Stars", "B12");
        ShowStars(B13Stars, "Stage13_Stars", "B13");
        ShowStars(B14Stars, "Stage14_Stars", "B14");
        ShowStars(B15Stars, "Stage15_Stars", "B15");

        // TOTAL STARS ------------------------------
        int totalStars =
            PlayerPrefs.GetInt("Stage11_Stars", 0) +
            PlayerPrefs.GetInt("Stage12_Stars", 0) +
            PlayerPrefs.GetInt("Stage13_Stars", 0) +
            PlayerPrefs.GetInt("Stage14_Stars", 0) +
            PlayerPrefs.GetInt("Stage15_Stars", 0);

        if (totalStarsText != null)
            totalStarsText.text = totalStars + "/15";
        
        Debug.Log("[Stage3OptionsManager] ✅ UI Refresh Complete! Total Stars: " + totalStars);
    }

    private void ShowStars(GameObject[] starArray, string key, string levelName)
    {
        if (starArray == null || starArray.Length != 3)
        {
            Debug.LogWarning($"[Stage3OptionsManager] ⚠️ {levelName}Stars array not assigned or incorrect length!");
            return;
        }

        int stars = PlayerPrefs.GetInt(key, 0);
        Debug.Log($"[Stage3OptionsManager] {levelName}: {stars}⭐ (PlayerPrefs key: {key})");

        for (int i = 0; i < starArray.Length; i++)
        {
            bool shouldShow = i < stars;
            starArray[i].SetActive(shouldShow);
            Debug.Log($"[Stage3OptionsManager]   Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
        }
    }

    public void ResetButtons()
    {
        // Reset unlocks for B12–B15
        PlayerPrefs.SetInt("Unlocked_B12", 0);
        PlayerPrefs.SetInt("Unlocked_B13", 0);
        PlayerPrefs.SetInt("Unlocked_B14", 0);
        PlayerPrefs.SetInt("Unlocked_B15", 0);

        // Reset star ratings
        PlayerPrefs.SetInt("Stage11_Stars", 0);
        PlayerPrefs.SetInt("Stage12_Stars", 0);
        PlayerPrefs.SetInt("Stage13_Stars", 0);
        PlayerPrefs.SetInt("Stage14_Stars", 0);
        PlayerPrefs.SetInt("Stage15_Stars", 0);

        PlayerPrefs.Save();
        RefreshUI();
    }
}
