using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Achievement Manager
/// Manages achievement unlocking based on player stars earned across all levels.
/// Checks Firebase progress and syncs achievements across devices.
/// Achievements can require:
/// - All stars in a specific level (3 stars)
/// - All stars in a stage (15 stars: 5 levels × 3 stars each)
/// - All stars in entire game (60 stars: 4 stages × 15 stars each)
/// - Specific level combinations
///
/// CROSS-DEVICE SYNC:
/// All achievement states are saved to Firebase under:
/// user_achievements/{username}/{achievementId} = true/false
/// When user logs in on different device, achievements sync automatically.
/// </summary>
public class AchievementManager : MonoBehaviour
{
    [System.Serializable]
    public class Achievement
    {
        public string achievementId;              // e.g., "lvl1_master", "stage1_complete", "game_complete"
        public string displayName;                // e.g., "Level 1 Master"
        public string description;                // e.g., "Earn all 3 stars in Level 1"
        public AchievementType type;              // Type of achievement
        public int requiredStars;                 // Total stars needed for this achievement
        public List<string> requiredLevels;       // Which levels need to be checked (e.g., ["lvl1"])
        public GameObject unlockedUI;             // UI element to show when unlocked
        public AudioClip unlockSound;             // Sound to play when unlocked

        public Achievement()
        {
            requiredLevels = new List<string>();
        }
    }

    public enum AchievementType
    {
        LevelComplete,      // All 3 stars in single level
        StageComplete,      // All 15 stars in stage (5 levels)
        GameComplete,       // All 60 stars in game (4 stages)
        CustomRequirement   // Custom star combination
    }

    [SerializeField] private List<Achievement> achievements = new List<Achievement>();
    [SerializeField] private AudioSource achievementAudioSource;

    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseManager firebaseManager;
    private Dictionary<string, bool> achievementStates = new Dictionary<string, bool>();
    private System.Action<Achievement> onAchievementUnlocked;
    private bool isSyncingFromFirebase = false;

    private void Awake()
    {
        Debug.Log("[Achievement] 🎯 AchievementManager AWAKE - Script is loaded!");
    }

    private void Start()
    {
        Debug.Log("[Achievement] 🎯 AchievementManager START - Beginning initialization...");
        leaderboardHelper = FirebaseLeaderboardHelper.Instance;
        firebaseManager = FirebaseManager.Instance;
        InitializeAchievements();
        
        // Wait for Firebase sync before refreshing achievements
        StartCoroutine(WaitAndRefreshAchievements());
        
        // TEST MODE: Uncomment below to add test data
        // AddTestAchievementData();
    }

    private System.Collections.IEnumerator WaitAndRefreshAchievements()
    {
        // Wait for Firebase to finish syncing
        float timeout = 5f;
        while (isSyncingFromFirebase && timeout > 0)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }
        
        Debug.Log("[Achievement] ✅ Firebase sync complete, now refreshing achievements...");
        RefreshAchievements();
    }

    /// <summary>
    /// TEST DATA: Add test achievements to verify the system works.
    /// Call this once to populate test data, then comment it out.
    /// </summary>
    public void AddTestAchievementData()
    {
        string playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "TestPlayer";
        Debug.Log($"[Achievement] 🧪 ADDING TEST DATA for {playerName}...");
        
        // TEST: Add 15 stars to lvl1, lvl2, lvl3, lvl4, lvl5 (Stage 1 = 15 stars)
        for (int i = 1; i <= 5; i++)
        {
            PlayerPrefs.SetInt($"Stage0_Lvl{i}_Stars", 3); // 3 stars each
            Debug.Log($"[Achievement] ✅ Test: Added 3 stars to lvl{i}");
        }
        
        // TEST: Mark stage1_complete: achievement as unlocked
        PlayerPrefs.SetInt($"Achievement_stage1_complete:", 1);
        Debug.Log($"[Achievement] ✅ Test: Marked stage1_complete: achievement");
        
        // TEST: Add more stars for game_complete test
        for (int stage = 2; stage <= 4; stage++)
        {
            int startLevel = (stage - 1) * 5 + 1;
            for (int i = 0; i < 5; i++)
            {
                PlayerPrefs.SetInt($"Stage{stage-1}_Lvl{startLevel + i}_Stars", 3);
            }
        }
        
        PlayerPrefs.SetInt($"Achievement_game_complete", 1);
        Debug.Log($"[Achievement] ✅ Test: Added test data for 60 stars + game_complete");
        
        PlayerPrefs.Save();
        
        // Refresh to check achievements
        RefreshAchievements();
    }

    /// <summary>
    /// Clear all test data (run this after testing)
    /// </summary>
    public void ClearTestAchievementData()
    {
        Debug.Log("[Achievement] 🧹 Clearing test data...");
        
        // Clear test stars
        for (int i = 1; i <= 20; i++)
        {
            for (int stage = 0; stage <= 4; stage++)
            {
                PlayerPrefs.DeleteKey($"Stage{stage}_Lvl{i}_Stars");
            }
        }
        
        // Clear test achievements
        PlayerPrefs.DeleteKey("Achievement_stage1_complete:");
        PlayerPrefs.DeleteKey("Achievement_stage2_complete");
        PlayerPrefs.DeleteKey("Achievement_stage3_complete");
        PlayerPrefs.DeleteKey("Achievement_stage4_complete");
        PlayerPrefs.DeleteKey("Achievement_game_complete");
        
        PlayerPrefs.Save();
        Debug.Log("[Achievement] ✅ Test data cleared");
    }

    /// <summary>
    /// TEST FIREBASE: Save achievement to Firebase and read it back to verify
    /// Call this to test Firebase read/write for achievements
    /// </summary>
    public void TestFirebaseAchievementSync()
    {
        string playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "TestPlayer";
        Debug.Log($"[Achievement] 🧪 FIREBASE TEST: Starting achievement sync test for {playerName}...");
        
        if (firebaseManager == null || !firebaseManager.IsInitialized)
        {
            Debug.LogError("[Achievement] ❌ Firebase manager not initialized!");
            return;
        }

        // STEP 1: Write test achievement to Firebase
        Debug.Log("[Achievement] 📝 STEP 1: Writing test achievement to Firebase...");
        var testAchievementData = new Dictionary<string, object>
        {
            { "stage1_complete:", true },
            { "test_timestamp", System.DateTime.UtcNow.ToString("O") }
        };

        firebaseManager.WriteData($"user_achievements/{playerName}", testAchievementData);
        Debug.Log($"[Achievement] ✅ STEP 1 DONE: Achievement write command sent to Firebase");
        
        // STEP 2: Wait a moment then read it back
        StartCoroutine(WaitAndReadAchievements(playerName));
    }

    private System.Collections.IEnumerator WaitAndReadAchievements(string playerName)
    {
        yield return new WaitForSeconds(2f); // Wait for Firebase to process write
        
        Debug.Log("[Achievement] 📖 STEP 2: Reading achievement back from Firebase...");
        firebaseManager.ReadData($"user_achievements/{playerName}", (snapshot) =>
        {
            if (snapshot != null && snapshot.Exists && snapshot.Value is Dictionary<string, object> data)
            {
                Debug.Log($"[Achievement] ✅ STEP 2 DONE: Successfully read from Firebase!");
                Debug.Log($"[Achievement] 📊 Data received ({data.Count} entries):");
                
                foreach (var kvp in data)
                {
                    Debug.Log($"[Achievement]   - {kvp.Key}: {kvp.Value}");
                }
                
                // STEP 3: Verify stage1_complete: is true
                if (data.ContainsKey("stage1_complete:"))
                {
                    bool value = (bool)data["stage1_complete:"];
                    Debug.Log($"[Achievement] ✅ STEP 3 DONE: stage1_complete: = {value} (VERIFIED!)");
                    Debug.Log("[Achievement] ✅✅✅ FIREBASE TEST COMPLETE - All steps successful!");
                }
                else
                {
                    Debug.LogWarning("[Achievement] ❌ STEP 3 FAILED: stage1_complete: not found!");
                }
            }
            else
            {
                Debug.LogError("[Achievement] ❌ Failed to read achievement from Firebase!");
            }
        });
    }

    /// <summary>
    /// Initialize achievements from inspector or generate them programmatically.
    /// Also loads achievement states from Firebase if available.
    /// </summary>
    private void InitializeAchievements()
    {
        if (achievements.Count == 0)
        {
            GenerateDefaultAchievements();
        }

        // Get username from FirebaseAuthManager (current logged-in user)
        string username = "";
        if (FirebaseAuthManager.Instance != null)
        {
            username = FirebaseAuthManager.Instance.GetCurrentUsername();
        }
        
        // Fallback to CurrentUsername in PlayerPrefs if auth manager not available
        if (string.IsNullOrEmpty(username) && PlayerPrefs.HasKey("CurrentUsername"))
        {
            username = PlayerPrefs.GetString("CurrentUsername");
        }
        
        Debug.Log($"[Achievement] 🔄 INITIALIZING achievements for user: '{username}'");
        
        // First load from Firebase to get cross-device sync (most recent)
        if (!string.IsNullOrEmpty(username) && firebaseManager != null && firebaseManager.IsInitialized)
        {
            Debug.Log($"[Achievement] ☁️ Attempting to load achievements from Firebase for {username}...");
            isSyncingFromFirebase = true;
            firebaseManager.ReadData($"user_achievements/{username}", (snap) =>
            {
                if (snap != null && snap.Exists && snap.Value is Dictionary<string, object> dict)
                {
                    Debug.Log($"[Achievement] ✅ Found {dict.Count} achievements in Firebase!");
                    // Load achievement states from Firebase
                    foreach (var kvp in dict)
                    {
                        string achievementId = kvp.Key;
                        bool unlocked = kvp.Value != null && (bool)kvp.Value;
                        achievementStates[achievementId] = unlocked;
                        Debug.Log($"[Achievement] 🔄 Restored from Firebase: {achievementId} = {unlocked}");
                    }
                }
                else
                {
                    Debug.Log($"[Achievement] ℹ️ No achievements found in Firebase for {username} - first time login!");
                }
                isSyncingFromFirebase = false;
            });
        }
        else
        {
            Debug.Log($"[Achievement] ⚠️ Firebase not available for sync (username='{username}', Firebase={firebaseManager?.IsInitialized})");
            isSyncingFromFirebase = false;
        }

        // Load from local PlayerPrefs as fallback/backup
        Debug.Log($"[Achievement] 💾 Loading local achievement states from PlayerPrefs...");
        foreach (var achievement in achievements)
        {
            if (!achievementStates.ContainsKey(achievement.achievementId))
            {
                bool unlocked = PlayerPrefs.GetInt($"Achievement_{achievement.achievementId}", 0) == 1;
                achievementStates[achievement.achievementId] = unlocked;
                if (unlocked)
                    Debug.Log($"[Achievement] ✓ Loaded local: {achievement.achievementId}");
            }
        }

        int unlockedCount = 0;
        foreach (var state in achievementStates.Values)
        {
            if (state) unlockedCount++;
        }
        Debug.Log($"[Achievement] ✨ Initialization complete. Unlocked: {unlockedCount} / {achievements.Count}");
    }

    /// <summary>
    /// Generate default achievements for the game structure (4 stages, 5 levels each).
    /// </summary>
    private void GenerateDefaultAchievements()
    {
        Debug.Log("[Achievement] Generating default achievements...");

        // Stage-based achievements (15 stars each)
        for (int stage = 1; stage <= 4; stage++)
        {
            var stageAch = new Achievement
            {
                achievementId = $"stage{stage}_complete:",
                displayName = $"Stage {stage} Master",
                description = $"Earn all 15 stars in Stage {stage}",
                type = AchievementType.StageComplete,
                requiredStars = 15,
                requiredLevels = new List<string>()
            };

            int startLevel = (stage - 1) * 5 + 1;
            for (int i = 0; i < 5; i++)
            {
                stageAch.requiredLevels.Add($"lvl{startLevel + i}");
            }

            achievements.Add(stageAch);
        }

        // Game complete achievement (60 stars)
        var gameComplete = new Achievement
        {
            achievementId = "game_complete:",
            displayName = "Master of All",
            description = "Earn all 60 stars in the entire game",
            type = AchievementType.GameComplete,
            requiredStars = 60,
            requiredLevels = new List<string>()
        };

        for (int i = 1; i <= 20; i++)
        {
            gameComplete.requiredLevels.Add($"lvl{i}");
        }

        achievements.Add(gameComplete);
    }

    /// <summary>
    /// Check all achievements and unlock those that meet criteria.
    /// Loads from Firebase if available, falls back to local PlayerPrefs.
    /// </summary>
    public void RefreshAchievements()
    {
        // Get username from FirebaseAuthManager (current logged-in user)
        string playerName = "";
        if (FirebaseAuthManager.Instance != null)
        {
            playerName = FirebaseAuthManager.Instance.GetCurrentUsername();
        }
        
        // Fallback to CurrentUsername in PlayerPrefs
        if (string.IsNullOrEmpty(playerName) && PlayerPrefs.HasKey("CurrentUsername"))
        {
            playerName = PlayerPrefs.GetString("CurrentUsername");
        }
        
        if (string.IsNullOrEmpty(playerName))
        {
            playerName = "Unknown";
        }
        
        Debug.Log($"[Achievement] 🔄 Refreshing achievements for {playerName}...");
        Debug.Log($"[Achievement] Current achievement states: {string.Join(", ", achievementStates.Keys)}");

        // Try to load from Firebase first
        if (leaderboardHelper != null && firebaseManager != null && firebaseManager.IsInitialized)
        {
            Debug.Log($"[Achievement] 📡 Loading from Firebase for {playerName}...");
            leaderboardHelper.GetAllCompletion(playerName, (completionData) =>
            {
                // Convert completion data to all stars dictionary
                var allStars = new Dictionary<string, int>();
                if (completionData != null && completionData.ContainsKey("levels"))
                {
                    if (completionData["levels"] is Dictionary<string, object> levelsData)
                    {
                        foreach (var levelEntry in levelsData)
                        {
                            if (levelEntry.Value is Dictionary<string, object> levelData)
                            {
                                if (levelData.ContainsKey("stars") && int.TryParse(levelData["stars"].ToString(), out int stars))
                                {
                                    allStars[levelEntry.Key] = stars;
                                }
                            }
                        }
                    }
                }
                // Also sync achievement states from Firebase
                SyncAchievementStatesFromFirebase(playerName, () =>
                {
                    CheckAchievements(allStars);
                });
            });
        }
        else
        {
            // Fall back to local PlayerPrefs
            var localStars = LoadAllStarsLocally();
            CheckAchievements(localStars);
        }
    }

    /// <summary>
    /// Sync achievement states from Firebase before checking achievements.
    /// This ensures cross-device consistency when user logs in on different device.
    /// </summary>
    private void SyncAchievementStatesFromFirebase(string username, System.Action onComplete)
    {
        if (string.IsNullOrEmpty(username) || firebaseManager == null || !firebaseManager.IsInitialized)
        {
            onComplete?.Invoke();
            return;
        }

        firebaseManager.ReadData($"user_achievements/{username}", (snap) =>
        {
            if (snap != null && snap.Exists && snap.Value is Dictionary<string, object> dict)
            {
                int syncCount = 0;
                foreach (var kvp in dict)
                {
                    string achievementId = kvp.Key;
                    bool unlocked = kvp.Value != null && (bool)kvp.Value;
                    
                    // Update local state
                    achievementStates[achievementId] = unlocked;
                    
                    // Also update PlayerPrefs as backup
                    PlayerPrefs.SetInt($"Achievement_{achievementId}", unlocked ? 1 : 0);
                    syncCount++;
                }
                PlayerPrefs.Save();
                Debug.Log($"[Achievement] ☁️ Synced {syncCount} achievement states from Firebase");
            }
            onComplete?.Invoke();
        });
    }

    /// <summary>
    /// Check all achievements against player's current stars.
    /// </summary>
    private void CheckAchievements(Dictionary<string, int> playerStars)
    {
        Debug.Log($"[Achievement] 🔍 Checking {achievements.Count} achievements against player stars...");
        Debug.Log($"[Achievement] Player has {playerStars.Count} levels with stars: {string.Join(", ", playerStars.Keys)}");
        Debug.Log($"[Achievement] Current achievement states: {string.Join(", ", achievementStates)}");

        foreach (var achievement in achievements)
        {
            bool shouldBeUnlocked = CheckAchievementRequirement(achievement, playerStars);
            bool isCurrentlyUnlocked = achievementStates.ContainsKey(achievement.achievementId) && 
                                      achievementStates[achievement.achievementId];

            Debug.Log($"[Achievement] {achievement.achievementId}: shouldBeUnlocked={shouldBeUnlocked}, isCurrentlyUnlocked={isCurrentlyUnlocked}");

            if (shouldBeUnlocked && !isCurrentlyUnlocked)
            {
                UnlockAchievement(achievement, playerStars);
            }
            else if (shouldBeUnlocked && isCurrentlyUnlocked)
            {
                // Already unlocked, just ensure UI is shown
                if (achievement.unlockedUI != null)
                    achievement.unlockedUI.SetActive(true);
            }
        }
    }

    /// <summary>
    /// Check if an achievement's requirements are met.
    /// </summary>
    private bool CheckAchievementRequirement(Achievement achievement, Dictionary<string, int> playerStars)
    {
        switch (achievement.type)
        {
            case AchievementType.LevelComplete:
                // All 3 stars in single level
                if (achievement.requiredLevels.Count == 1)
                {
                    string levelId = achievement.requiredLevels[0];
                    return playerStars.ContainsKey(levelId) && playerStars[levelId] >= 3;
                }
                break;

            case AchievementType.StageComplete:
            case AchievementType.GameComplete:
            case AchievementType.CustomRequirement:
                // Check total stars across required levels
                int totalStars = 0;
                foreach (var levelId in achievement.requiredLevels)
                {
                    if (playerStars.ContainsKey(levelId))
                        totalStars += playerStars[levelId];
                }
                
                Debug.Log($"[Achievement] {achievement.achievementId}: {totalStars}/{achievement.requiredStars} stars");
                return totalStars >= achievement.requiredStars;
        }

        return false;
    }

    /// <summary>
    /// Unlock an achievement and trigger UI/audio feedback.
    /// Saves to both local PlayerPrefs AND Firebase for cross-device sync.
    /// </summary>
    private void UnlockAchievement(Achievement achievement, Dictionary<string, int> playerStars)
    {
        Debug.Log($"[Achievement] 🎉 UNLOCKED: {achievement.displayName}!");
        
        // Save achievement state LOCALLY
        achievementStates[achievement.achievementId] = true;
        PlayerPrefs.SetInt($"Achievement_{achievement.achievementId}", 1);
        PlayerPrefs.Save();
        Debug.Log($"[Achievement] 💾 Saved locally to PlayerPrefs: {achievement.achievementId}");

        // Save achievement state to FIREBASE for cross-device sync
        // Get username from FirebaseAuthManager (current logged-in user)
        string username = "";
        if (FirebaseAuthManager.Instance != null)
        {
            username = FirebaseAuthManager.Instance.GetCurrentUsername();
        }
        
        // Fallback to CurrentUsername in PlayerPrefs
        if (string.IsNullOrEmpty(username) && PlayerPrefs.HasKey("CurrentUsername"))
        {
            username = PlayerPrefs.GetString("CurrentUsername");
        }
        
        if (!string.IsNullOrEmpty(username) && firebaseManager != null && firebaseManager.IsInitialized)
        {
            // Read current achievements first to merge data (don't overwrite other achievements)
            firebaseManager.ReadData($"user_achievements/{username}", (snapshot) =>
            {
                var allAchievements = new Dictionary<string, object>();
                
                // Load existing achievements
                if (snapshot != null && snapshot.Exists && snapshot.Value is Dictionary<string, object> existing)
                {
                    foreach (var kvp in existing)
                    {
                        allAchievements[kvp.Key] = kvp.Value;
                    }
                    Debug.Log($"[Achievement] 📖 Found {existing.Count} existing achievements in Firebase");
                }
                
                // Add/update current achievement
                allAchievements[achievement.achievementId] = true;
                Debug.Log($"[Achievement] ➕ Adding {achievement.achievementId} to achievement set");
                
                // Write all achievements back (merge, don't replace)
                firebaseManager.WriteData($"user_achievements/{username}", allAchievements);
                Debug.Log($"[Achievement] ☁️ CROSS-DEVICE SYNC: Saved {allAchievements.Count} achievements to Firebase for {username}");
                Debug.Log($"[Achievement] ✅ Achievement will be available when {username} logs in on any device");
            });
        }
        else
        {
            if (string.IsNullOrEmpty(username))
                Debug.LogWarning("[Achievement] ⚠️ Username not found - achievement will only be saved locally");
            else if (firebaseManager == null || !firebaseManager.IsInitialized)
                Debug.LogWarning("[Achievement] ⚠️ Firebase not available - achievement will only be saved locally");
        }

        // Show UI
        if (achievement.unlockedUI != null)
        {
            achievement.unlockedUI.SetActive(true);
            StartCoroutine(ShowAchievementPopup(achievement));
        }

        // Play sound
        if (achievementAudioSource != null && achievement.unlockSound != null)
        {
            achievementAudioSource.PlayOneShot(achievement.unlockSound);
        }

        // Trigger callback
        onAchievementUnlocked?.Invoke(achievement);
    }

    /// <summary>
    /// Show achievement popup notification.
    /// </summary>
    private IEnumerator ShowAchievementPopup(Achievement achievement)
    {
        // Popup is shown immediately
        yield return new WaitForSeconds(3f);
        
        // Keep visible - don't hide automatically
        // You can manually hide or add a close button
        Debug.Log($"[Achievement] {achievement.displayName} popup shown for 3 seconds");
    }

    /// <summary>
    /// Get achievement unlock status.
    /// </summary>
    public bool IsAchievementUnlocked(string achievementId)
    {
        return achievementStates.ContainsKey(achievementId) && achievementStates[achievementId];
    }

    /// <summary>
    /// Get count of unlocked achievements.
    /// </summary>
    public int GetUnlockedAchievementCount()
    {
        int count = 0;
        foreach (var state in achievementStates.Values)
        {
            if (state) count++;
        }
        return count;
    }

    /// <summary>
    /// Get total achievement count.
    /// </summary>
    public int GetTotalAchievementCount()
    {
        return achievements.Count;
    }

    /// <summary>
    /// Register callback for achievement unlocks.
    /// </summary>
    public void OnAchievementUnlocked(System.Action<Achievement> callback)
    {
        onAchievementUnlocked += callback;
    }

    /// <summary>
    /// Get achievement by ID.
    /// </summary>
    public Achievement GetAchievement(string achievementId)
    {
        return achievements.Find(a => a.achievementId == achievementId);
    }

    /// <summary>
    /// Load all stars from local PlayerPrefs (fallback when Firebase unavailable).
    /// </summary>
    private Dictionary<string, int> LoadAllStarsLocally()
    {
        var stars = new Dictionary<string, int>();
        
        // Load all 20 levels' stars
        for (int i = 1; i <= 20; i++)
        {
            string starsKey = $"Stage{i}_Stars";
            int starCount = PlayerPrefs.GetInt(starsKey, 0);
            if (starCount > 0)
            {
                stars[$"lvl{i}"] = starCount;
            }
        }

        return stars;
    }

    /// <summary>
    /// Singleton pattern (optional - for easier access from other scripts).
    /// </summary>
    private static AchievementManager instance;
    public static AchievementManager Instance
    {
        get
        {
            if (instance == null)
                instance = FindObjectOfType<AchievementManager>();
            return instance;
        }
    }

    /// <summary>
    /// PUBLIC API: Call this after saving progress/stars to check and unlock achievements
    /// Usage: AchievementManager.Instance.CheckAndUnlockAchievements();
    /// </summary>
    public void CheckAndUnlockAchievements()
    {
        Debug.Log("[Achievement] 🔔 Public API called: CheckAndUnlockAchievements");
        RefreshAchievements();
    }

    /// <summary>
    /// CROSS-DEVICE VERIFICATION: Check if achievements are properly persisted in Firebase
    /// Call this to verify that achievements saved for current user are in Firebase
    /// Useful for debugging cross-device sync issues
    /// </summary>
    public void VerifyCrossDeviceSync()
    {
        string username = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "";
        
        Debug.Log($"[Achievement] 📋 ====== CROSS-DEVICE SYNC VERIFICATION ======");
        Debug.Log($"[Achievement] 👤 Username: '{username}'");
        Debug.Log($"[Achievement] 💾 Local PlayerPrefs achievements:");
        
        int localCount = 0;
        foreach (var achievement in achievements)
        {
            bool isUnlocked = PlayerPrefs.GetInt($"Achievement_{achievement.achievementId}", 0) == 1;
            if (isUnlocked)
            {
                Debug.Log($"[Achievement]   ✓ {achievement.achievementId}");
                localCount++;
            }
        }
        Debug.Log($"[Achievement]   Total local: {localCount}");
        
        // Check Firebase
        if (!string.IsNullOrEmpty(username) && firebaseManager != null && firebaseManager.IsInitialized)
        {
            Debug.Log($"[Achievement] ☁️  Firebase achievements:");
            firebaseManager.ReadData($"user_achievements/{username}", (snap) =>
            {
                if (snap != null && snap.Exists && snap.Value is Dictionary<string, object> firebaseAchievements)
                {
                    int firebaseCount = 0;
                    foreach (var kvp in firebaseAchievements)
                    {
                        if (kvp.Value is bool isUnlocked && isUnlocked)
                        {
                            Debug.Log($"[Achievement]   ✓ {kvp.Key}");
                            firebaseCount++;
                        }
                    }
                    Debug.Log($"[Achievement]   Total in Firebase: {firebaseCount}");
                    
                    if (localCount == firebaseCount)
                        Debug.Log($"[Achievement] ✅ SYNC OK: Local ({localCount}) = Firebase ({firebaseCount})");
                    else
                        Debug.LogWarning($"[Achievement] ⚠️  SYNC MISMATCH: Local ({localCount}) != Firebase ({firebaseCount})");
                }
                else
                {
                    Debug.LogWarning($"[Achievement] ⚠️  No achievements found in Firebase for {username}");
                }
                Debug.Log($"[Achievement] ====== END VERIFICATION ======");
            });
        }
        else
        {
            Debug.LogWarning($"[Achievement] ⚠️  Firebase not available to verify sync");
            Debug.Log($"[Achievement] ====== END VERIFICATION ======");
        }
    }
}
