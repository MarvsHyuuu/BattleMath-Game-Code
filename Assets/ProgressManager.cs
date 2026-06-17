using Firebase.Database;
using Firebase.Auth;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ProgressManager - Syncs player progress to Firebase so it persists across devices
/// Automatically saves and loads: stars, unlocked levels, achievements
/// </summary>
public class ProgressManager : MonoBehaviour
{
    private static ProgressManager instance;
    private DatabaseReference dbRef;
    private FirebaseUser currentUser;
    private bool isSyncing = false;

    // Keys for all saveable progress
    private readonly List<string> progressKeys = new List<string>
    {
        // Stars
        "Stage1_Stars", "Stage2_Stars", "Stage3_Stars", "Stage4_Stars", "Stage5_Stars",
        "Stage6_Stars", "Stage7_Stars", "Stage8_Stars", "Stage9_Stars", "Stage11_Stars",
        "Stage12_Stars", "Stage13_Stars",
        
        // Unlocks
        "Unlocked_B1", "Unlocked_B2", "Unlocked_B3", "Unlocked_B4", "Unlocked_B5",
        "Unlocked_B6", "Unlocked_B7", "Unlocked_B8", "Unlocked_B9", "Unlocked_B10",
        "Unlocked_B11", "Unlocked_B12", "Unlocked_B13", "Unlocked_B14", "Unlocked_B15",
        "Unlocked_B16", "Unlocked_B17", "Unlocked_B18",
        "Unlocked_Stage2", "Unlocked_Stage3", "Unlocked_Stage4",
        
        // Completions
        "Stage1_Complete", "Stage2_Complete", "Stage3_Complete"
    };

    public static ProgressManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("ProgressManager");
                instance = go.AddComponent<ProgressManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // Get Firebase reference - handle DllNotFoundException on Android
        try
        {
            dbRef = FirebaseDatabase.DefaultInstance.RootReference;
            
            // Try to load progress after login
            if (FirebaseAuth.DefaultInstance.CurrentUser != null)
            {
                LoadProgressFromFirebase();
            }
        }
        catch (System.DllNotFoundException)
        {
            Debug.Log("[ProgressManager] Firebase SDK not available (expected on Android APK)");
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ProgressManager] Error accessing Firebase in Start: {ex.Message}");
        }
    }

    /// <summary>
    /// Call this after user logs in to load their cloud progress
    /// </summary>
    public void LoadProgressFromFirebase()
    {
        try
        {
            currentUser = FirebaseAuth.DefaultInstance.CurrentUser;
        }
        catch (System.DllNotFoundException)
        {
            Debug.LogWarning("[ProgressManager] Firebase SDK unavailable on Android");
            return;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ProgressManager] Error accessing Firebase Auth: {ex.Message}");
            return;
        }
        
        if (currentUser == null)
        {
            Debug.LogWarning("[ProgressManager] No logged-in user to load progress for");
            return;
        }

        if (isSyncing) return;
        isSyncing = true;

        try
        {
            string userId = currentUser.UserId;
            dbRef.Child("users").Child(userId).Child("progress").GetValueAsync().ContinueWith(task =>
            {
                isSyncing = false;

                if (task.IsFaulted)
                {
                    Debug.LogWarning("[ProgressManager] Failed to load progress from Firebase: " + task.Exception);
                    return;
                }

                if (task.IsCompleted)
                {
                    DataSnapshot snapshot = task.Result;
                    
                    if (snapshot.Exists)
                    {
                        // Load all progress data from Firebase to PlayerPrefs
                        foreach (var child in snapshot.Children)
                        {
                            string key = child.Key;
                            object value = child.Value;

                            if (value != null)
                            {
                                if (int.TryParse(value.ToString(), out int intValue))
                                {
                                    PlayerPrefs.SetInt(key, intValue);
                                }
                                else if (float.TryParse(value.ToString(), out float floatValue))
                                {
                                PlayerPrefs.SetFloat(key, floatValue);
                            }
                        }
                    }

                    PlayerPrefs.Save();
                    Debug.Log("[ProgressManager] ✓ Progress loaded from Firebase");
                }
                else
                {
                    Debug.Log("[ProgressManager] No progress found in Firebase (new user)");
                }
            }
        });
        }
        catch (System.DllNotFoundException ex)
        {
            isSyncing = false;
            Debug.LogWarning($"[ProgressManager] Firebase SDK error during load: {ex.Message}");
        }
        catch (System.Exception ex)
        {
            isSyncing = false;
            Debug.LogWarning($"[ProgressManager] Error loading progress from Firebase: {ex.Message}");
        }
    }

    /// <summary>
    /// Call this whenever player progress changes (level completed, unlocked new level, etc.)
    /// Syncs updated progress to Firebase
    /// </summary>
    public void SaveProgressToFirebase()
    {
        // Try to access Firebase SDK, but handle DllNotFoundException on Android APKs
        try
        {
            currentUser = FirebaseAuth.DefaultInstance.CurrentUser;
        }
        catch (System.DllNotFoundException ex)
        {
            Debug.LogWarning($"[ProgressManager] Firebase SDK unavailable on Android: {ex.Message}");
            Debug.Log("[ProgressManager] Progress will be saved via REST API instead");
            return;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ProgressManager] Error accessing Firebase Auth: {ex.Message}");
            return;
        }
        
        if (currentUser == null)
        {
            Debug.LogWarning("[ProgressManager] No logged-in user to save progress for");
            return;
        }

        if (isSyncing) return;
        isSyncing = true;

        // Collect all progress data from PlayerPrefs
        Dictionary<string, object> progressData = new Dictionary<string, object>();

        foreach (string key in progressKeys)
        {
            if (PlayerPrefs.HasKey(key))
            {
                // Try to get as int first, then float
                try
                {
                    int intValue = PlayerPrefs.GetInt(key);
                    progressData[key] = intValue;
                }
                catch
                {
                    try
                    {
                        float floatValue = PlayerPrefs.GetFloat(key);
                        progressData[key] = floatValue;
                    }
                    catch { }
                }
            }
        }

        // Save to Firebase
        try
        {
            string userId = currentUser.UserId;
            dbRef.Child("users").Child(userId).Child("progress").SetValueAsync(progressData).ContinueWith(task =>
            {
                isSyncing = false;

                if (task.IsFaulted)
                {
                    Debug.LogWarning("[ProgressManager] Failed to save progress to Firebase: " + task.Exception);
                    return;
                }

                if (task.IsCompleted)
                {
                    Debug.Log("[ProgressManager] ✓ Progress saved to Firebase");
                }
            });
        }
        catch (System.DllNotFoundException ex)
        {
            isSyncing = false;
            Debug.LogWarning($"[ProgressManager] Firebase SDK error during save: {ex.Message}");
        }
        catch (System.Exception ex)
        {
            isSyncing = false;
            Debug.LogWarning($"[ProgressManager] Error saving progress to Firebase: {ex.Message}");
        }
    }

    /// <summary>
    /// Quick save - call from level completion scripts
    /// Usage: ProgressManager.Instance.SaveStars("Stage1", 3);
    /// </summary>
    public void SaveStars(string stageName, int stars)
    {
        string key = stageName + "_Stars";
        PlayerPrefs.SetInt(key, stars);
        Debug.Log($"[ProgressManager] ⭐ Saved {stars} stars to {stageName}");
        SaveProgressToFirebase();
        
        // Refresh achievements after stars are saved
        CheckAchievements();
    }

    /// <summary>
    /// Check achievements after level completion
    /// </summary>
    private void CheckAchievements()
    {
        AchievementManager achievementManager = FindObjectOfType<AchievementManager>();
        if (achievementManager != null)
        {
            Debug.Log("[ProgressManager] 🎯 Triggering achievement refresh...");
            achievementManager.RefreshAchievements();
        }
        else
        {
            Debug.LogWarning("[ProgressManager] ⚠️ AchievementManager not found in scene");
        }
        
        // Also refresh trophy status
        TrophyLocksystem trophySystem = FindObjectOfType<TrophyLocksystem>();
        if (trophySystem != null)
        {
            Debug.Log("[ProgressManager] 🏆 Triggering trophy refresh...");
            trophySystem.RefreshTrophyStatus();
        }
    }

    /// <summary>
    /// Save unlock - call when unlocking new level
    /// Usage: ProgressManager.Instance.SaveUnlock("Unlocked_B2");
    /// </summary>
    public void SaveUnlock(string unlockKey)
    {
        PlayerPrefs.SetInt(unlockKey, 1);
        Debug.Log($"[ProgressManager] 🔓 Unlocked: {unlockKey}");
        SaveProgressToFirebase();
        
        // Refresh achievements after unlocking
        CheckAchievements();
    }

    /// <summary>
    /// Get stars for a stage
    /// </summary>
    public int GetStars(string stageName)
    {
        return PlayerPrefs.GetInt(stageName + "_Stars", 0);
    }

    /// <summary>
    /// Check if level is unlocked
    /// </summary>
    public bool IsUnlocked(string unlockKey)
    {
        return PlayerPrefs.GetInt(unlockKey, 0) == 1;
    }
}
