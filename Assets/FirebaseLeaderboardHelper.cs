using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Firebase Leaderboard Helper
/// Stores ALL rankings in Firebase, displays TOP 10 in app
/// Properly sorts by (stars DESC, time ASC) - stars-first ranking
/// </summary>
public class FirebaseLeaderboardHelper : MonoBehaviour
{
    [System.Serializable]
    public class LeaderboardEntry
    {
        public string playerName;
        public int stars;
        public float time;
        public string date;
        public int rank;

        public LeaderboardEntry(string name = "", int starCount = 0, float t = 0, string dateStr = null)
        {
            playerName = name;
            stars = starCount;
            time = t;
            date = dateStr ?? System.DateTime.Now.ToString("O");
            rank = 0;
        }
    }
    
    private FirebaseManager firebaseManager;
    private Dictionary<string, List<LeaderboardEntry>> cachedLeaderboards = 
        new Dictionary<string, List<LeaderboardEntry>>();

    private static FirebaseLeaderboardHelper instance;
    public static FirebaseLeaderboardHelper Instance
    {
        get
        {
            if (instance == null)
                instance = FindObjectOfType<FirebaseLeaderboardHelper>();
            return instance;
        }
    }

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else if (instance != this)
            Destroy(gameObject);

        firebaseManager = FirebaseManager.Instance;
    }

    private void Start()
    {
        firebaseManager = FirebaseManager.Instance;
    }

    private void EnsureFirebaseManager()
    {
        if (firebaseManager == null)
            firebaseManager = FirebaseManager.Instance;
    }

    /// <summary>
    /// SUBMIT SCORE - Stores ALL entries in Firebase, returns TOP 10 for display
    /// Properly sorts by (stars DESC, time ASC) - stars-first ranking
    /// </summary>
    public void SubmitScoreWithProgress(
        string levelId,
        string playerName,
        float time,
        int stars,
        System.Action<bool, int> onComplete,
        int stage = 1)
    {
        Debug.Log($"[LeaderboardHelper] SubmitScoreWithProgress: {playerName}, {time}s, {stars}⭐");

        if (firebaseManager == null)
        {
            Debug.LogError("[LeaderboardHelper] FirebaseManager not initialized!");
            onComplete?.Invoke(false, -1);
            return;
        }

        string leaderboardPath = $"leaderboards/stage{stage}/{levelId}";
        Debug.Log($"[LeaderboardHelper] Reading from: {leaderboardPath}");

        // STEP 1: Read ALL current entries from Firebase
        firebaseManager.ReadData(leaderboardPath, (snapshot) =>
        {
            try
            {
                Dictionary<string, LeaderboardEntry> allEntries = new Dictionary<string, LeaderboardEntry>();

                // Parse existing entries - handle BOTH old and new formats
                if (snapshot != null && snapshot.Exists && snapshot.Value is Dictionary<string, object> data)
                {
                    // Check if this is NEW format (playerName as keys) or OLD format (flat player object)
                    if (data.ContainsKey("playerName") && data["playerName"] is string && data.ContainsKey("time"))
                    {
                        // OLD FORMAT: single player object
                        string existingPlayerName = data["playerName"].ToString();
                        LeaderboardEntry existingEntry = new LeaderboardEntry
                        {
                            playerName = existingPlayerName,
                            stars = data.ContainsKey("stars") ? int.Parse(data["stars"].ToString()) : 0,
                            time = data.ContainsKey("time") ? float.Parse(data["time"].ToString()) : 999999,
                            date = data.ContainsKey("date") ? data["date"].ToString() : 
                                   data.ContainsKey("dateIso") ? data["dateIso"].ToString() : System.DateTime.Now.ToString("O")
                        };
                        allEntries[existingPlayerName] = existingEntry;
                    }
                    else
                    {
                        // NEW FORMAT: playerName as keys, nested objects as values (OR ranking format rank_1, rank_2...)
                        foreach (var entry in data)
                        {
                            string entryPlayerName = entry.Key;
                            var entryData = entry.Value as Dictionary<string, object>;

                            if (entryData != null && entryData.ContainsKey("stars"))
                            {
                                // Extract playerName from either the key (old new format) or from the data (ranking format)
                                if (entryData.ContainsKey("playerName"))
                                {
                                    entryPlayerName = entryData["playerName"].ToString();
                                }
                                
                                LeaderboardEntry leaderboardEntry = new LeaderboardEntry
                                {
                                    playerName = entryPlayerName,
                                    stars = int.Parse(entryData["stars"].ToString()),
                                    time = float.Parse(entryData.ContainsKey("time") ? entryData["time"].ToString() : "999999"),
                                    date = entryData.ContainsKey("date") ? entryData["date"].ToString() : System.DateTime.Now.ToString("O")
                                };
                                allEntries[entryPlayerName] = leaderboardEntry;
                            }
                        }
                    }
                }

                Debug.Log($"[LeaderboardHelper] ✓ Read {allEntries.Count} existing entries");

                // STEP 2: Add or update player's score
                LeaderboardEntry newEntry = new LeaderboardEntry
                {
                    playerName = playerName,
                    stars = stars,
                    time = time,
                    date = System.DateTime.Now.ToString("O")
                };

                // If player already exists, compare scores (only update if better)
                if (allEntries.ContainsKey(playerName))
                {
                    LeaderboardEntry existing = allEntries[playerName];
                    
                    // Better = more stars, OR same stars but less time
                    // If new score is worse (fewer stars), don't update - keep the best score
                    bool isBetter = (stars > existing.stars) || 
                                    (stars == existing.stars && time < existing.time);

                    if (isBetter)
                    {
                        Debug.Log($"[LeaderboardHelper] ✅ LEADERBOARD UPDATE: {playerName}: {existing.stars}⭐/{existing.time:F1}s → {stars}⭐/{time:F1}s");
                        allEntries[playerName] = newEntry;
                    }
                    else
                    {
                        if (stars < existing.stars)
                        {
                            Debug.Log($"[LeaderboardHelper] 🛡️ LEADERBOARD PROTECTED: {playerName} - keeping best {existing.stars}⭐ (this attempt: {stars}⭐)");
                        }
                        else if (time >= existing.time)
                        {
                            Debug.Log($"[LeaderboardHelper] 🛡️ LEADERBOARD PROTECTED: {playerName} - keeping best time {existing.time:F1}s (this attempt: {time:F1}s)");
                        }
                        
                        // IMPORTANT: Still save the attempt for analytics, even if leaderboard isn't updated
                        Debug.Log($"[LeaderboardHelper] 📊 Leaderboard not updated, but recording attempt for student progression analytics...");
                        SaveLevelCompletion(playerName, levelId, stars, stage, time);
                        
                        // Return without updating leaderboard
                        onComplete?.Invoke(true, -1);
                        return;
                    }
                }
                else
                {
                    Debug.Log($"[LeaderboardHelper] ✓ Adding new entry: {playerName} - {stars}⭐ - {time:F1}s");
                    allEntries[playerName] = newEntry;
                }

                // STEP 3: Sort ALL entries by (stars DESC, time ASC)
                List<LeaderboardEntry> sortedEntries = allEntries.Values
                    .OrderByDescending(e => e.stars)           // Primary: More stars = higher rank
                    .ThenBy(e => e.time)                       // Secondary: Less time = higher rank
                    .ToList();

                Debug.Log($"[LeaderboardHelper] Sorted {sortedEntries.Count} total entries:");
                for (int i = 0; i < Mathf.Min(sortedEntries.Count, 15); i++)
                {
                    Debug.Log($"[LeaderboardHelper]   #{i + 1}: {sortedEntries[i].playerName} - {sortedEntries[i].stars}⭐ - {sortedEntries[i].time}s");
                }

                // STEP 4: Find player's new rank
                int playerNewRank = -1;
                for (int i = 0; i < sortedEntries.Count; i++)
                {
                    if (sortedEntries[i].playerName == playerName)
                    {
                        playerNewRank = i + 1;
                        break;
                    }
                }

                Debug.Log($"[LeaderboardHelper] ✓ {playerName} new rank: #{playerNewRank}");

                // STEP 5: Write ENTIRE leaderboard back to Firebase (ALL entries, not just top 10)
                // Build data structure - use NEW format (player names as keys)
                // Filter out invalid entries (time < 0 AND stars < 0) - these are incomplete/corrupted entries
                // Allow time=0 for time trial mode (where time isn't tracked, only correct answers matter)
                Dictionary<string, object> leaderboardData = new Dictionary<string, object>();
                // Store with ranking positions (rank_1, rank_2, rank_3...) so Firebase stores in ranking order
                // This makes web dashboard and leaderboard display faster (data already sorted)
                int rank = 1;
                foreach (var entry in sortedEntries)
                {
                    // Skip invalid entries - only write valid scores
                    // Valid = stars > 0 (even if time=0, which is normal for time trial mode)
                    // Invalid = stars <= 0 OR time < 0 (corrupted timestamp)
                    if (entry.stars <= 0 || entry.time < 0)
                    {
                        Debug.LogWarning($"[LeaderboardHelper] ⚠ Skipping invalid entry: {entry.playerName} (time={entry.time}s, stars={entry.stars}⭐)");
                        continue;
                    }
                    
                    var entryData = new Dictionary<string, object>
                    {
                        { "rank", rank },
                        { "playerName", entry.playerName },
                        { "stars", entry.stars },
                        { "time", entry.time },
                        { "date", entry.date }
                    };
                    leaderboardData[$"rank_{rank}"] = entryData;
                    Debug.Log($"[LeaderboardHelper] Rank #{rank}: {entry.playerName} = {entry.stars}⭐, {entry.time}s, date={entry.date}");
                    rank++;
                }

                // Log the complete data structure before write
                StringBuilder dataLog = new StringBuilder($"[LeaderboardHelper] Complete leaderboard to write ({leaderboardData.Count} valid entries in ranking order):\n");
                int displayRank = 1;
                foreach (var kvp in leaderboardData.OrderBy(x => x.Key))
                {
                    if (kvp.Value is Dictionary<string, object> entryData)
                    {
                        dataLog.Append($"  #{displayRank}. {entryData["playerName"]}: {entryData["stars"]}⭐, {entryData["time"]}s (date: {entryData["date"]})\n");
                        displayRank++;
                    }
                }
                Debug.Log(dataLog.ToString());

                Debug.Log($"[LeaderboardHelper] About to write {leaderboardData.Count} entries with ranking keys (rank_1, rank_2, etc.) to {leaderboardPath}");
                firebaseManager.WriteData(leaderboardPath, leaderboardData);
                Debug.Log($"[LeaderboardHelper] ✓ WriteData completed. Leaderboard stored in ranking order with {leaderboardData.Count} entries");

                // Save level completion with time tracking for analytics
                SaveLevelCompletion(playerName, levelId, stars, stage, time);
                
                // Callback with success and rank
                onComplete?.Invoke(true, playerNewRank);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LeaderboardHelper] Error in SubmitScoreWithProgress: {ex.Message}\n{ex.StackTrace}");
                onComplete?.Invoke(false, -1);
            }
        });
    }

    /// <summary>
    /// BACKWARD COMPATIBILITY: Old SubmitScore method - calls SubmitScoreWithProgress
    /// Kept for compatibility with existing code
    /// </summary>
    public void SubmitScore(string levelId, string playerName, float time, System.Action<bool, int> onComplete, int stage = 1)
    {
        SubmitScoreWithProgress(levelId, playerName, time, 0, onComplete, stage);
    }

    /// <summary>
    /// GET LEADERBOARD - Returns TOP 10 entries only for display
    /// But Firebase stores ALL entries (unlimited)
    /// </summary>
    public void GetLeaderboard(string levelId, System.Action<List<LeaderboardEntry>> onComplete, int stage = 1)
    {
        if (firebaseManager == null)
        {
            Debug.LogError("[LeaderboardHelper] FirebaseManager not initialized!");
            onComplete?.Invoke(new List<LeaderboardEntry>());
            return;
        }

        string leaderboardPath = $"leaderboards/stage{stage}/{levelId}";
        Debug.Log($"[LeaderboardHelper] GetLeaderboard: Reading from {leaderboardPath}");

        firebaseManager.ReadData(leaderboardPath, (snapshot) =>
        {
            try
            {
                List<LeaderboardEntry> allEntries = new List<LeaderboardEntry>();

                // Parse ALL entries from Firebase
                if (snapshot != null && snapshot.Exists && snapshot.Value is Dictionary<string, object> data)
                {
                    // Check if this is NEW RANKING format (rank_1, rank_2...) or OLD formats
                    // NEW RANKING format: {"rank_1": {playerName, stars, time, date}, "rank_2": {...}}
                    // OLD NEW format: {"playerName1": {stars, time, date}, "playerName2": {...}}
                    // OLD format: {playerName: "Juan", stars: 3, time: 10, date: "..."}
                    
                    bool isRankingFormat = data.ContainsKey("rank_1");
                    bool isNewFormat = false;
                    
                    if (isRankingFormat)
                    {
                        Debug.Log($"[LeaderboardHelper] Detected RANKING format (rank_1, rank_2, ... - already sorted in Firebase)");
                    }
                    else if (data.ContainsKey("playerName") && data["playerName"] is string)
                    {
                        // This is OLD format - single player object
                        Debug.Log($"[LeaderboardHelper] Detected OLD format (single player object)");
                        isNewFormat = false;
                    }
                    else
                    {
                        // Likely OLD NEW format - check if values are objects
                        bool hasObjectValues = false;
                        foreach (var kvp in data)
                        {
                            if (kvp.Value is Dictionary<string, object> nestedObj)
                            {
                                if (nestedObj.ContainsKey("stars") || nestedObj.ContainsKey("time"))
                                {
                                    hasObjectValues = true;
                                    break;
                                }
                            }
                        }
                        isNewFormat = hasObjectValues;
                        Debug.Log($"[LeaderboardHelper] Detected {(isNewFormat ? "OLD NEW" : "OLD")} format based on value types");
                    }
                    
                    if (isRankingFormat)
                    {
                        // RANKING FORMAT: rank_1, rank_2, rank_3... (already in correct order in Firebase)
                        // This is most efficient - just read in order
                        foreach (var entry in data.OrderBy(x => x.Key))  // Ensure order even if Firebase doesn't maintain it
                        {
                            var rankData = entry.Value as Dictionary<string, object>;
                            if (rankData != null && rankData.ContainsKey("playerName"))
                            {
                                LeaderboardEntry leaderboardEntry = new LeaderboardEntry
                                {
                                    playerName = rankData["playerName"].ToString(),
                                    stars = int.Parse(rankData.ContainsKey("stars") ? rankData["stars"].ToString() : "0"),
                                    time = float.Parse(rankData.ContainsKey("time") ? rankData["time"].ToString() : "999999"),
                                    date = rankData.ContainsKey("date") ? rankData["date"].ToString() : System.DateTime.Now.ToString("O")
                                };
                                allEntries.Add(leaderboardEntry);
                                Debug.Log($"[LeaderboardHelper] Read ranking entry: {entry.Key} = {leaderboardEntry.playerName}");
                            }
                        }
                    }
                    else if (isNewFormat)
                    {
                        // OLD NEW FORMAT: playerName as keys, nested objects as values
                        foreach (var entry in data)
                        {
                            string playerName = entry.Key;
                            var playerData = entry.Value as Dictionary<string, object>;

                            if (playerData != null)
                            {
                                LeaderboardEntry leaderboardEntry = new LeaderboardEntry
                                {
                                    playerName = playerName,
                                    stars = int.Parse(playerData.ContainsKey("stars") ? playerData["stars"].ToString() : "0"),
                                    time = float.Parse(playerData.ContainsKey("time") ? playerData["time"].ToString() : "999999"),
                                    date = playerData.ContainsKey("date") ? playerData["date"].ToString() : System.DateTime.Now.ToString("O")
                                };
                                allEntries.Add(leaderboardEntry);
                            }
                        }
                    }
                    else
                    {
                        // OLD FORMAT: single player object with playerName field
                        if (data.ContainsKey("playerName"))
                        {
                            string playerName = data["playerName"].ToString();
                            int stars = data.ContainsKey("stars") ? int.Parse(data["stars"].ToString()) : 0;
                            float time = data.ContainsKey("time") ? float.Parse(data["time"].ToString()) : 999999;
                            string date = data.ContainsKey("date") ? data["date"].ToString() : 
                                          data.ContainsKey("dateIso") ? data["dateIso"].ToString() : System.DateTime.Now.ToString("O");
                            
                            LeaderboardEntry leaderboardEntry = new LeaderboardEntry
                            {
                                playerName = playerName,
                                stars = stars,
                                time = time,
                                date = date
                            };
                            allEntries.Add(leaderboardEntry);
                        }
                    }
                }

                Debug.Log($"[LeaderboardHelper] ✓ Read {allEntries.Count} TOTAL entries from Firebase");

                // SORT by (stars DESC, time ASC)
                List<LeaderboardEntry> sortedEntries = allEntries
                    .OrderByDescending(e => e.stars)           // Primary: more stars = higher rank
                    .ThenBy(e => e.time)                       // Secondary: less time = higher rank
                    .ToList();

                Debug.Log($"[LeaderboardHelper] Sorted {sortedEntries.Count} entries:");
                for (int i = 0; i < Mathf.Min(sortedEntries.Count, 15); i++)
                {
                    Debug.Log($"[LeaderboardHelper]   #{i + 1}: {sortedEntries[i].playerName} - {sortedEntries[i].stars}⭐ - {sortedEntries[i].time}s");
                }

                // RETURN TOP 10 ONLY for display
                List<LeaderboardEntry> top10 = sortedEntries.Take(10).ToList();
                Debug.Log($"[LeaderboardHelper] ✓ Returning top {top10.Count} entries for display");

                onComplete?.Invoke(top10);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LeaderboardHelper] Error in GetLeaderboard: {ex.Message}\n{ex.StackTrace}");
                onComplete?.Invoke(new List<LeaderboardEntry>());
            }
        });
    }

    /// <summary>
    /// Save level completion data including when the level was completed.
    /// IMPORTANT: This method has TWO separate responsibilities:
    /// 1. LEADERBOARD: Keep track of BEST score only (highest stars, fastest time)
    /// 2. ATTEMPTS: Record EVERY single attempt for analytics (student progression tracking)
    /// 
    /// The completion summary shows BEST achievement (stars never go down).
    /// The attempts history shows ALL plays (for analytics and learning progress).
    /// </summary>
    public void SaveLevelCompletion(string playerName, string levelId, int stars, int stage = 1, float timeSpent = 0f)
    {
        if (firebaseManager == null) return;

        Debug.Log($"[LeaderboardHelper] ═══════════════════════════════════════════════════════");
        Debug.Log($"[LeaderboardHelper] SAVING LEVEL COMPLETION");
        Debug.Log($"[LeaderboardHelper] Player: {playerName}, Level: {levelId}");
        Debug.Log($"[LeaderboardHelper] This attempt: {stars}⭐ in {timeSpent:F1}s");
        Debug.Log($"[LeaderboardHelper] ═══════════════════════════════════════════════════════");

        string safeName = SanitizeKey(playerName);
        string completionPath = $"user_progress/{safeName}/completion/levels/{levelId}";
        string attemptsPath = $"user_progress/{safeName}/attempts/{levelId}";
        
        // Read existing data to get best stars and attempt count
        firebaseManager.ReadData(completionPath, (snapshot) =>
        {
            int attemptCount = 1;
            int bestStars = stars; // Default to current attempt's stars
            
            if (snapshot.Exists && snapshot.Value is Dictionary<string, object> existing)
            {
                // Get existing attempt count
                if (existing.ContainsKey("attempts") && int.TryParse(existing["attempts"].ToString(), out int count))
                {
                    attemptCount = count + 1;
                }
                
                // IMPORTANT: Keep the BEST (highest) stars, don't overwrite with worse score
                if (existing.ContainsKey("stars") && int.TryParse(existing["stars"].ToString(), out int existingStars))
                {
                    bestStars = Mathf.Max(existingStars, stars); // Keep the higher star count
                    
                    if (stars < existingStars)
                    {
                        Debug.Log($"[LeaderboardHelper] ⭐ BEST SCORE PROTECTION: Keeping {existingStars}⭐ (this attempt only got {stars}⭐)");
                    }
                    else if (stars > existingStars)
                    {
                        Debug.Log($"[LeaderboardHelper] 🎉 NEW PERSONAL BEST: Improved from {existingStars}⭐ to {stars}⭐!");
                    }
                    else
                    {
                        Debug.Log($"[LeaderboardHelper] 📊 SAME PERFORMANCE: {stars}⭐ (matching best)");
                    }
                }
            }

            // ========== PART 1: SAVE COMPLETION SUMMARY (Best Score Only) ==========
            var completionData = new Dictionary<string, object>
            {
                { "stars", bestStars },                    // ← BEST stars (protected)
                { "lastAttemptStars", stars },             // ← What THIS attempt earned
                { "completedAt", System.DateTime.Now.ToString("O") },
                { "attempts", attemptCount },               // ← Total attempts count
                { "lastTimeSpent", timeSpent }              // ← Time for this attempt
            };
            Debug.Log($"[LeaderboardHelper] 💾 SAVING COMPLETION (best score summary):");
            Debug.Log($"[LeaderboardHelper]    - Best stars: {bestStars}⭐ (protected, never decreases)");
            Debug.Log($"[LeaderboardHelper]    - This attempt: {stars}⭐");
            Debug.Log($"[LeaderboardHelper]    - Total attempts: {attemptCount}");
            Debug.Log($"[LeaderboardHelper]    - Time spent: {timeSpent:F1}s");
            firebaseManager.WriteData(completionPath, completionData);

            // ========== PART 2: SAVE ATTEMPT RECORD (Every Play) ==========
            string attemptKey = $"attempt_{attemptCount}_{System.DateTime.Now.Ticks}";
            var attemptData = new Dictionary<string, object>
            {
                { "attemptNumber", attemptCount },         // ← Which attempt #
                { "stars", stars },                        // ← Actual stars earned this time
                { "timeSpent", timeSpent },                // ← Actual time taken this time
                { "timestamp", System.DateTime.Now.ToString("O") },
                { "levelId", levelId }
            };
            Debug.Log($"[LeaderboardHelper] 📈 SAVING ATTEMPT #{attemptCount} (for analytics & progress tracking):");
            Debug.Log($"[LeaderboardHelper]    - Attempt #: {attemptCount}");
            Debug.Log($"[LeaderboardHelper]    - Stars earned: {stars}⭐");
            Debug.Log($"[LeaderboardHelper]    - Time taken: {timeSpent:F1}s");
            Debug.Log($"[LeaderboardHelper]    - Path: {attemptsPath}/{attemptKey}");
            firebaseManager.WriteData($"{attemptsPath}/{attemptKey}", attemptData);

            Debug.Log($"[LeaderboardHelper] ✅ COMPLETE: Best={bestStars}⭐, Attempt #{attemptCount}");
            Debug.Log($"[LeaderboardHelper] ═══════════════════════════════════════════════════════");
        });
    }

    /// <summary>
    /// Save stage completion info
    /// </summary>
    public void SaveStageCompletion(string playerName, int stage, int totalStars)
    {
        if (firebaseManager == null) return;

        string safeName = SanitizeKey(playerName);
        string path = $"user_progress/{safeName}/completion/stages/stage{stage}";
        Dictionary<string, object> data = new Dictionary<string, object>
        {
            { "completedAt", System.DateTime.Now.ToString("O") },
            { "totalStars", totalStars }
        };

        firebaseManager.WriteData(path, data);
        Debug.Log($"[LeaderboardHelper] ✓ Saved stage completion: {playerName}/stage{stage} - {totalStars} total stars");
    }

    /// <summary>
    /// Get user's best stars for a specific level
    /// </summary>
    public void GetUserStars(string playerName, string levelId, System.Action<int> onComplete, int stage = 1)
    {
        if (firebaseManager == null)
        {
            onComplete?.Invoke(0);
            return;
        }

        string leaderboardPath = $"leaderboards/stage{stage}/{levelId}";

        firebaseManager.ReadData(leaderboardPath, (snapshot) =>
        {
            try
            {
                if (snapshot != null && snapshot.Exists)
                {
                    var playerData = snapshot.Child(playerName);
                    if (playerData.Exists)
                    {
                        var data = playerData.Value as Dictionary<string, object>;
                        if (data != null && data.ContainsKey("stars"))
                        {
                            int stars = int.Parse(data["stars"].ToString());
                            Debug.Log($"[LeaderboardHelper] ✓ {playerName} has {stars}⭐ for {levelId}");
                            onComplete?.Invoke(stars);
                            return;
                        }
                    }
                }

                Debug.Log($"[LeaderboardHelper] {playerName} not found in leaderboard for {levelId}");
                onComplete?.Invoke(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LeaderboardHelper] Error in GetUserStars: {ex.Message}");
                onComplete?.Invoke(0);
            }
        });
    }

    /// <summary>
    /// Clear entire leaderboard (admin only)
    /// </summary>
    public void ClearLeaderboard(string levelId)
    {
        if (firebaseManager == null) return;

        firebaseManager.DeleteData($"leaderboards/{levelId}");
        Debug.Log($"[LeaderboardHelper] ✓ Cleared leaderboard for {levelId}");
    }

    /// <summary>
    /// Get all completion data for a player (levels and stages completed with stars).
    /// </summary>
    public void GetAllCompletion(string playerName, System.Action<Dictionary<string, object>> onReceived)
    {
        EnsureFirebaseManager();
        #if FIREBASE_INSTALLED
        if (!firebaseManager.IsInitialized)
        {
            Debug.LogWarning("[Completion] Firebase not initialized. Cannot retrieve completions.");
            onReceived?.Invoke(null);
            return;
        }

        string safeName = SanitizeKey(playerName);
        string path = $"user_progress/{safeName}/completion";
        
        firebaseManager.ReadData(path, (snapshot) =>
        {
            if (snapshot.Exists && snapshot.Value is Dictionary<string, object> completionData)
            {
                Debug.Log($"[Completion] Retrieved all completion data for {playerName}");
                onReceived?.Invoke(completionData);
            }
            else
            {
                Debug.LogWarning($"[Completion] No completion data found for {playerName}");
                onReceived?.Invoke(null);
            }
        });
        #else
        onReceived?.Invoke(null);
        #endif
    }

    private string SanitizeKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return "unknown";
        // Firebase keys cannot contain . # $ [ ]
        return key.Replace(".", "_").Replace("#", "_").Replace("$", "_").Replace("[", "_").Replace("]", "_");
    }
}
