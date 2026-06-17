using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Player Progress Manager
/// Manages player progression data including completed levels, stages, and stars.
/// Syncs data between Firebase and local storage for cross-device consistency.
/// </summary>
public class PlayerProgressManager : MonoBehaviour
{
    [System.Serializable]
    public class PlayerProgress
    {
        public string playerName;
        public int totalStarsEarned;
        public int totalLevelsCompleted;
        public int totalStagesCompleted;
        public List<string> completedLevels;
        public List<int> completedStages;
        public Dictionary<string, int> levelStars;  // levelId -> stars
        public DateTime lastProgressUpdate;

        public PlayerProgress()
        {
            completedLevels = new List<string>();
            completedStages = new List<int>();
            levelStars = new Dictionary<string, int>();
            lastProgressUpdate = DateTime.UtcNow;
        }

        /// <summary>
        /// Get formatted progress string for UI display.
        /// </summary>
        public string GetProgressString()
        {
            return $"★ {totalStarsEarned}/60 | Levels: {totalLevelsCompleted}/20 | Stages: {totalStagesCompleted}/4";
        }
    }

    private FirebaseLeaderboardHelper leaderboardHelper;
    private PlayerProgress currentProgress;
    private string currentPlayerName;

    private static PlayerProgressManager instance;
    public static PlayerProgressManager Instance
    {
        get
        {
            if (instance == null)
                instance = FindObjectOfType<PlayerProgressManager>();
            return instance;
        }
    }

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else if (instance != this)
            Destroy(gameObject);
    }

    private void Start()
    {
        leaderboardHelper = FirebaseLeaderboardHelper.Instance;
    }

    /// <summary>
    /// Load player progress from Firebase (or local fallback).
    /// This should be called when player logs in or switches accounts.
    /// </summary>
    public void LoadPlayerProgress(string playerName, System.Action<PlayerProgress> onLoaded)
    {
        // Try to initialize helper if not already done
        if (leaderboardHelper == null)
        {
            leaderboardHelper = FirebaseLeaderboardHelper.Instance;
            Debug.Log("[Progress] Attempting to initialize FirebaseLeaderboardHelper...");
            
            // If still null, create it dynamically
            if (leaderboardHelper == null)
            {
                Debug.LogWarning("[Progress] FirebaseLeaderboardHelper not found in scene, creating dynamically...");
                GameObject helperGO = new GameObject("FirebaseLeaderboardHelper");
                leaderboardHelper = helperGO.AddComponent<FirebaseLeaderboardHelper>();
                Debug.Log("[Progress] ✓ Created FirebaseLeaderboardHelper dynamically");
            }
        }

        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[Progress] Failed to initialize leaderboard helper, falling back to local storage");
            LoadPlayerProgressLocally(playerName, onLoaded);
            return;
        }

        // Use full name for progress lookup, not username
        // If passed a username, try to get the full name from PlayerPrefs
        string fullName = playerName;
        string storedFullName = PlayerPrefs.GetString("CurrentFullName", "");
        if (!string.IsNullOrEmpty(storedFullName) && storedFullName != playerName)
        {
            fullName = storedFullName;
            Debug.Log($"[Progress] Using full name '{fullName}' instead of username '{playerName}' for progress lookup");
        }

        currentPlayerName = playerName;
        Debug.Log($"[Progress] Loading progress for {playerName} (full name: {fullName}) from Firebase...");

        // Load all user stars and completion data in one call
        leaderboardHelper.GetAllCompletion(fullName, (completionData) =>
        {
            // Convert completion data to all stars dictionary
            var allStars = new Dictionary<string, int>();
            var completedLevels = new List<string>();
            var completedStages = new List<int>();
            
            if (completionData != null)
            {
                // Parse levels data
                if (completionData.ContainsKey("levels"))
                {
                    var levelsData = completionData["levels"] as Dictionary<string, object>;
                    if (levelsData != null)
                    {
                        foreach (var levelEntry in levelsData)
                        {
                            if (levelEntry.Value is Dictionary<string, object> levelData)
                            {
                                if (levelData.ContainsKey("stars") && int.TryParse(levelData["stars"].ToString(), out int stars))
                                {
                                    allStars[levelEntry.Key] = stars;
                                }
                                if (levelData.ContainsKey("completed") && bool.TryParse(levelData["completed"].ToString(), out bool completed) && completed)
                                {
                                    completedLevels.Add(levelEntry.Key);
                                }
                            }
                        }
                    }
                }
                
                // Parse stages data
                if (completionData.ContainsKey("stages"))
                {
                    var stagesData = completionData["stages"] as Dictionary<string, object>;
                    if (stagesData != null)
                    {
                        foreach (var stageEntry in stagesData)
                        {
                            if (stageEntry.Value is Dictionary<string, object> stageData)
                            {
                                if (stageEntry.Key.StartsWith("stage") && int.TryParse(stageEntry.Key.Substring(5), out int stageNum))
                                {
                                    if (stageData.ContainsKey("completed") && bool.TryParse(stageData["completed"].ToString(), out bool completed) && completed)
                                    {
                                        completedStages.Add(stageNum);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // Build progress object
            var progress = new PlayerProgress
            {
                playerName = playerName,
                completedLevels = completedLevels ?? new List<string>(),
                completedStages = completedStages ?? new List<int>(),
                levelStars = allStars ?? new Dictionary<string, int>(),
                lastProgressUpdate = DateTime.UtcNow
            };

            // Calculate totals
            progress.totalLevelsCompleted = progress.completedLevels.Count;
            progress.totalStagesCompleted = progress.completedStages.Count;
            progress.totalStarsEarned = 0;
            foreach (var stars in progress.levelStars.Values)
            {
                progress.totalStarsEarned += stars;
            }

            currentProgress = progress;
            
            // Save progress back to PlayerPrefs for UI display
            // Firebase progress uses level keys (lvl1, lvl2, etc.), but UI expects Stage keys (Stage1_Stars, Stage2_Stars, etc.)
            SaveProgressToPlayerPrefs(progress);
            
            Debug.Log($"[Progress] ✓ Loaded progress for {playerName}:");
            Debug.Log($"  - Total Stars: {progress.totalStarsEarned}");
            Debug.Log($"  - Levels Completed: {progress.totalLevelsCompleted}");
            Debug.Log($"  - Stages Completed: {progress.totalStagesCompleted}");
            
            onLoaded?.Invoke(progress);
        });
    }

    /// <summary>
    /// Load player progress from local storage (fallback when offline).
    /// </summary>
    private void LoadPlayerProgressLocally(string playerName, System.Action<PlayerProgress> onLoaded)
    {
        Debug.Log($"[Progress] Loading progress for {playerName} from local storage (offline)...");

        var progress = new PlayerProgress { playerName = playerName };

        // Load all stars from PlayerPrefs
        for (int i = 1; i <= 20; i++)
        {
            string starsKey = $"Stage{i}_Stars";
            int stars = PlayerPrefs.GetInt(starsKey, 0);
            if (stars > 0)
            {
                string levelId = $"lvl{i}";
                progress.levelStars[levelId] = stars;
                progress.completedLevels.Add(levelId);
                progress.totalStarsEarned += stars;
            }
        }

        // Load stage completions
        for (int stage = 1; stage <= 4; stage++)
        {
            int stageStartLevel = (stage - 1) * 5 + 1;
            int stageTotalStars = 0;

            for (int i = 0; i < 5; i++)
            {
                stageTotalStars += PlayerPrefs.GetInt($"Stage{stageStartLevel + i}_Stars", 0);
            }

            if (stageTotalStars >= 15)
            {
                progress.completedStages.Add(stage);
            }
        }

        progress.totalLevelsCompleted = progress.completedLevels.Count;
        progress.totalStagesCompleted = progress.completedStages.Count;

        currentProgress = progress;

        Debug.Log($"[Progress] ✓ Loaded local progress for {playerName}:");
        Debug.Log($"  - Total Stars: {progress.totalStarsEarned}");
        Debug.Log($"  - Levels Completed: {progress.totalLevelsCompleted}");
        Debug.Log($"  - Stages Completed: {progress.totalStagesCompleted}");

        onLoaded?.Invoke(progress);
    }

    /// <summary>
    /// Get current player progress (cached in memory).
    /// </summary>
    public PlayerProgress GetCurrentProgress()
    {
        return currentProgress;
    }

    /// <summary>
    /// Check if a specific level is completed.
    /// </summary>
    public bool IsLevelCompleted(string levelId)
    {
        return currentProgress != null && currentProgress.completedLevels.Contains(levelId);
    }

    /// <summary>
    /// Check if a specific stage is completed.
    /// </summary>
    public bool IsStageCompleted(int stage)
    {
        return currentProgress != null && currentProgress.completedStages.Contains(stage);
    }

    /// <summary>
    /// Get stars earned in a specific level.
    /// </summary>
    public int GetLevelStars(string levelId)
    {
        if (currentProgress == null || !currentProgress.levelStars.ContainsKey(levelId))
            return 0;
        return currentProgress.levelStars[levelId];
    }

    /// <summary>
    /// Get progress percentage for a stage (total stars earned / 15).
    /// </summary>
    public float GetStageProgress(int stage)
    {
        if (currentProgress == null) return 0f;

        int stageStartLevel = (stage - 1) * 5 + 1;
        int stageTotalStars = 0;

        for (int i = 0; i < 5; i++)
        {
            string levelId = $"lvl{stageStartLevel + i}";
            if (currentProgress.levelStars.ContainsKey(levelId))
                stageTotalStars += currentProgress.levelStars[levelId];
        }

        return (float)stageTotalStars / 15f;
    }

    /// <summary>
    /// Get progress percentage for entire game (total stars / 60).
    /// </summary>
    public float GetGameProgress()
    {
        if (currentProgress == null) return 0f;
        return (float)currentProgress.totalStarsEarned / 60f;
    }

    /// <summary>
    /// Get completion percentage for entire game.
    /// </summary>
    public float GetCompletionPercentage()
    {
        if (currentProgress == null) return 0f;
        return (currentProgress.totalLevelsCompleted / 20f) * 100f;
    }

    /// <summary>
    /// Refresh progress from Firebase (when rejoining level screens, etc).
    /// </summary>
    public void RefreshProgress(System.Action onRefreshed = null)
    {
        if (string.IsNullOrEmpty(currentPlayerName))
        {
            Debug.LogWarning("[Progress] No player loaded, cannot refresh");
            onRefreshed?.Invoke();
            return;
        }

        LoadPlayerProgress(currentPlayerName, (_) =>
        {
            onRefreshed?.Invoke();
        });
    }

    /// <summary>
    /// Get formatted progress string for UI display.
    /// </summary>
    public string GetProgressString()
    {
        if (currentProgress == null)
            return "No progress loaded";

        return $"★ {currentProgress.totalStarsEarned}/60 | Levels: {currentProgress.totalLevelsCompleted}/20 | Stages: {currentProgress.totalStagesCompleted}/4";
    }

    /// <summary>
    /// Save loaded Firebase progress back to PlayerPrefs for UI display.
    /// Converts Firebase level keys (lvl1, lvl2, etc.) to Stage keys (Stage1_Stars, Stage2_Stars, etc.)
    /// </summary>
    private void SaveProgressToPlayerPrefs(PlayerProgress progress)
    {
        if (progress == null || progress.levelStars == null) return;

        // Map Firebase level keys to Stage keys for UI display
        // Firebase: lvl1-lvl5 → UI: Stage1_Stars through Stage5_Stars
        // Firebase: lvl6-lvl10 → UI: Stage6_Stars through Stage10_Stars
        // Firebase: lvl11-lvl15 → UI: Stage11_Stars through Stage15_Stars
        // Firebase: lvl16-lvl20 → UI: Stage16_Stars through Stage20_Stars
        
        for (int i = 1; i <= 20; i++)
        {
            string levelId = $"lvl{i}";
            int stars = 0;
            
            if (progress.levelStars.ContainsKey(levelId))
            {
                stars = progress.levelStars[levelId];
            }
            
            // Simple mapping: lvlN → StageN_Stars
            string stageKey = $"Stage{i}_Stars";
            
            PlayerPrefs.SetInt(stageKey, stars);
            if (stars > 0)
                Debug.Log($"[Progress] Saved {stageKey} = {stars}⭐");
        }
        
        // ✅ CRITICAL FIX: Reconstruct unlock keys based on completed levels
        // When syncing from Firebase, unlock keys (Unlocked_B1, Unlocked_B2, etc.) are not in Firebase
        // We must recreate them based on which levels/stages are completed
        ReconstructUnlockKeys(progress);
        
        PlayerPrefs.Save(); // Ensure changes are persisted
    }

    /// <summary>
    /// Reconstruct unlock keys (Unlocked_B1, Unlocked_B2, etc.) from completed levels.
    /// Called when loading progress from Firebase to restore level unlock status.
    /// Uses levelStars dictionary (which has actual data) instead of completedLevels (which may be empty).
    /// </summary>
    private void ReconstructUnlockKeys(PlayerProgress progress)
    {
        if (progress == null) return;

        Debug.Log("[Progress] ⭐ Reconstructing level unlock keys from Firebase progress...");
        Debug.Log($"[Progress] DEBUG: progress.levelStars = {(progress.levelStars == null ? "NULL" : progress.levelStars.Count + " entries")}");

        // Always unlock lvl1 (B1) - first level is always available
        PlayerPrefs.SetInt("Unlocked_B1", 1);

        // Reconstruct all level unlocks based on levels with stars
        if (progress.levelStars != null && progress.levelStars.Count > 0)
        {
            Debug.Log($"[Progress] DEBUG: Entering foreach loop with {progress.levelStars.Count} entries");
            foreach (string levelId in progress.levelStars.Keys)
            {
                // Map lvl1 → B1, lvl2 → B2, ..., lvl20 → B20
                if (levelId.StartsWith("lvl") && int.TryParse(levelId.Substring(3), out int levelNum))
                {
                    int stars = progress.levelStars[levelId];
                    if (stars > 0)  // Only unlock if level has at least 1 star
                    {
                        // Completing a level unlocks the NEXT level
                        int nextLevelNum = levelNum + 1;
                        if (nextLevelNum <= 20)
                        {
                            string unlockKey = $"Unlocked_B{nextLevelNum}";
                            PlayerPrefs.SetInt(unlockKey, 1);
                            Debug.Log($"[Progress] ✅ Reconstructed: {unlockKey} = 1 (from {levelId} with {stars}⭐)");
                        }
                    }
                }
            }
        }

        // Reconstruct stage unlocks based on all levels completed in stage
        Debug.Log("[Progress] DEBUG: Starting stage unlock reconstruction...");
        for (int stage = 1; stage <= 4; stage++)
        {
            int stageLevelStart = (stage - 1) * 5 + 1;  // Stage 1: 1, Stage 2: 6, Stage 3: 11
            int stageLevelEnd = stage * 5;               // Stage 1: 5, Stage 2: 10, Stage 3: 15
            int completedLevelsInStage = 0;
            int totalStarsInStage = 0;

            Debug.Log($"[Progress] DEBUG: Checking Stage {stage} (lvl{stageLevelStart}-{stageLevelEnd})");

            // Check if all levels in this stage have at least 1 star (completed)
            for (int levelNum = stageLevelStart; levelNum <= stageLevelEnd; levelNum++)
            {
                string levelId = $"lvl{levelNum}";
                if (progress.levelStars != null && progress.levelStars.ContainsKey(levelId))
                {
                    int stars = progress.levelStars[levelId];
                    if (stars >= 1)
                    {
                        completedLevelsInStage++;
                    }
                    totalStarsInStage += stars;
                    Debug.Log($"[Progress] DEBUG:   {levelId}: {stars}⭐");
                }
            }

            // If all 5 levels in stage are completed (have at least 1 star), unlock next stage
            if (completedLevelsInStage == 5)
            {
                int nextStage = stage + 1;
                string stageUnlockKey = $"Unlocked_Stage{nextStage}";
                PlayerPrefs.SetInt(stageUnlockKey, 1);
                Debug.Log($"[Progress] ✅ Reconstructed: {stageUnlockKey} = 1 (All 5 levels in Stage {stage} completed with {totalStarsInStage}⭐)");
            }
            else
            {
                Debug.Log($"[Progress] Stage {stage}: {completedLevelsInStage}/5 levels completed ({totalStarsInStage}⭐ total)");
            }
        }

        Debug.Log("[Progress] ✅ Level unlock reconstruction complete!");
    }
}

