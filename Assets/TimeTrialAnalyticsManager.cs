using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Firebase.Database;

/// <summary>
/// Manages Time Trial attempt data and analytics tracking
/// Stores detailed attempt information for weekly assessment
/// Supports teacher reset functionality
/// </summary>
public class TimeTrialAnalyticsManager : MonoBehaviour
{
    [System.Serializable]
    public class AttemptData
    {
        public string attemptId;           // Unique ID for each attempt
        public long timestamp;             // Unix timestamp when attempt was made
        public string date;                // Human readable date (YYYY-MM-DD)
        public string time;                // Human readable time (HH:MM:SS)
        public int questionsAnswered;      // Total questions attempted
        public int correctAnswers;         // Number of correct answers
        public float accuracy;             // Percentage: (correctAnswers / questionsAnswered) * 100
        public float duration;             // Time spent (seconds)
        public float timePerQuestion;      // Average time per question
        public int lives;                  // Remaining lives at end
        public int score;                  // Final score
    }

    [System.Serializable]
    public class WeeklyStats
    {
        public string weekStartDate;       // Week start date (YYYY-MM-DD, Monday)
        public string weekEndDate;         // Week end date (YYYY-MM-DD, Sunday)
        public int totalAttempts;
        public float averageAccuracy;
        public float bestAccuracy;
        public float worstAccuracy;
        public float totalTimeSpent;
        public int totalQuestionsAnswered;
        public int totalCorrectAnswers;
        public float averageTimePerQuestion;
        public long weekStartTimestamp;
        public long weekEndTimestamp;
        public bool resetByTeacher;        // Flag if teacher reset this week
        public string resetByTeacherId;    // ID of teacher who reset
        public long resetTimestamp;        // When the reset occurred
    }

    [System.Serializable]
    public class PlayerTimeTrialAnalytics
    {
        public string playerId;
        public string playerName;
        public List<AttemptData> attempts = new List<AttemptData>();
        public WeeklyStats currentWeekStats;
        public List<WeeklyStats> weeklyHistory = new List<WeeklyStats>();
        public long lastUpdated;
    }

    private static TimeTrialAnalyticsManager _instance;
    public static TimeTrialAnalyticsManager Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("TimeTrialAnalyticsManager");
                _instance = go.AddComponent<TimeTrialAnalyticsManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private string currentPlayerId;
    private FirebaseManager firebaseManager;
    private FirebaseRestManager restManager;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        firebaseManager = FirebaseManager.Instance;
        restManager = FirebaseRestManager.Instance;
    }

    /// <summary>
    /// Record a new attempt to Firebase
    /// </summary>
    public void RecordAttempt(
        string playerId,
        string playerName,
        int questionsAnswered,
        int correctAnswers,
        float duration,
        int lives,
        int score
    )
    {
        currentPlayerId = playerId;

        AttemptData attempt = new AttemptData
        {
            attemptId = System.Guid.NewGuid().ToString(),
            timestamp = GetCurrentUnixTimestamp(),
            date = System.DateTime.Now.ToString("yyyy-MM-dd"),
            time = System.DateTime.Now.ToString("HH:mm:ss"),
            questionsAnswered = questionsAnswered,
            correctAnswers = correctAnswers,
            accuracy = questionsAnswered > 0 ? (correctAnswers / (float)questionsAnswered) * 100f : 0f,
            duration = duration,
            timePerQuestion = questionsAnswered > 0 ? duration / questionsAnswered : 0f,
            lives = lives,
            score = score
        };

        // Build Firebase path - use attemptId as unique key to avoid space issues in player names
        // Player name is stored in the JSON data itself
        string path = $"timetrial/attempts/{attempt.attemptId}";

        // Save to Firebase
        SaveAttemptToFirebase(path, attempt, playerName);

        // Update current week stats
        UpdateWeeklyStats(playerId, playerName, attempt);

        Debug.Log($"[TimeTrialAnalytics] Attempt recorded: {playerId} - Accuracy: {attempt.accuracy:F2}%");
    }

    private void SaveAttemptToFirebase(string path, AttemptData attempt, string playerName)
    {
        // Convert to JSON and add playerName
        string json = JsonUtility.ToJson(attempt);
        
        // Add playerName to JSON (insert before closing brace)
        if (json.EndsWith("}"))
        {
            json = json.TrimEnd('}');
            json += $",\"playerName\":\"{playerName}\"" + "}";
        }

        // Initialize restManager if not already done
        if (restManager == null)
        {
            restManager = FirebaseRestManager.Instance;
            Debug.Log("[TimeTrialAnalytics] ⚠️ Lazy-initialized restManager");
        }

        // Save using REST API
        if (restManager != null)
        {
            Debug.Log($"[TimeTrialAnalytics] 📤 Saving attempt to Firebase path: {path}");
            restManager.SaveData(path, json, (success, result) =>
            {
                if (success)
                {
                    Debug.Log("[TimeTrialAnalytics] ✅ Attempt saved to Firebase");
                }
                else
                {
                    Debug.LogError("[TimeTrialAnalytics] ❌ Failed to save attempt: " + result);
                }
            });
        }
        else
        {
            Debug.LogError("[TimeTrialAnalytics] ❌ restManager is NULL - cannot save attempt!");
        }
    }

    /// <summary>
    /// Update weekly statistics for the player
    /// </summary>
    private void UpdateWeeklyStats(string playerId, string playerName, AttemptData newAttempt)
    {
        string weekKey = GetCurrentWeekKey();
        string path = $"leaderboards/timetrial/weekly/{playerId}/{weekKey}";

        // Load current week stats
        LoadWeeklyStats(playerId, weekKey, (stats) =>
        {
            if (stats == null)
            {
                // Create new weekly stats
                stats = new WeeklyStats
                {
                    weekStartDate = GetWeekStartDate(),
                    weekEndDate = GetWeekEndDate(),
                    weekStartTimestamp = GetWeekStartTimestamp(),
                    weekEndTimestamp = GetWeekEndTimestamp(),
                    totalAttempts = 0,
                    averageAccuracy = 0f,
                    bestAccuracy = 0f,
                    worstAccuracy = 100f,
                    totalTimeSpent = 0f,
                    totalQuestionsAnswered = 0,
                    totalCorrectAnswers = 0,
                    averageTimePerQuestion = 0f,
                    resetByTeacher = false
                };
            }

            // Update stats with new attempt
            stats.totalAttempts++;
            stats.totalQuestionsAnswered += newAttempt.questionsAnswered;
            stats.totalCorrectAnswers += newAttempt.correctAnswers;
            stats.totalTimeSpent += newAttempt.duration;

            // Recalculate averages
            stats.averageAccuracy = stats.totalQuestionsAnswered > 0
                ? (stats.totalCorrectAnswers / (float)stats.totalQuestionsAnswered) * 100f
                : 0f;

            stats.averageTimePerQuestion = stats.totalQuestionsAnswered > 0
                ? stats.totalTimeSpent / stats.totalQuestionsAnswered
                : 0f;

            // Track best and worst
            if (newAttempt.accuracy > stats.bestAccuracy)
                stats.bestAccuracy = newAttempt.accuracy;
            if (newAttempt.accuracy < stats.worstAccuracy)
                stats.worstAccuracy = newAttempt.accuracy;

            // Save updated stats
            string json = JsonUtility.ToJson(stats);
            if (restManager != null)
            {
                restManager.SaveData(path, json, (success, result) =>
                {
                    if (success)
                    {
                        Debug.Log($"[TimeTrialAnalytics] ✅ Weekly stats updated for week: {weekKey}");
                    }
                });
            }
        });
    }

    /// <summary>
    /// Load weekly stats from Firebase
    /// </summary>
    private void LoadWeeklyStats(string playerId, string weekKey, System.Action<WeeklyStats> callback)
    {
        string path = $"leaderboards/timetrial/weekly/{playerId}/{weekKey}";

        if (restManager != null)
        {
            restManager.LoadData(path, (success, result) =>
            {
                if (success && !string.IsNullOrEmpty(result))
                {
                    try
                    {
                        WeeklyStats stats = JsonUtility.FromJson<WeeklyStats>(result);
                        callback?.Invoke(stats);
                    }
                    catch
                    {
                        callback?.Invoke(null);
                    }
                }
                else
                {
                    callback?.Invoke(null);
                }
            });
        }
    }

    /// <summary>
    /// Get all attempts for a player (for web dashboard only)
    /// </summary>
    public void LoadAllAttempts(string playerId, System.Action<List<AttemptData>> callback)
    {
        string path = $"timetrial/attempts/{playerId}";

        if (restManager != null)
        {
            restManager.LoadData(path, (success, result) =>
            {
                List<AttemptData> attempts = new List<AttemptData>();

                if (success && !string.IsNullOrEmpty(result))
                {
                    try
                    {
                        // Parse JSON array of attempts
                        string json = "{\"attempts\":" + result + "}";
                        AttemptsWrapper wrapper = JsonUtility.FromJson<AttemptsWrapper>(json);
                        if (wrapper.attempts != null)
                        {
                            attempts = new List<AttemptData>(wrapper.attempts);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError("[TimeTrialAnalytics] Error parsing attempts: " + ex.Message);
                    }
                }

                callback?.Invoke(attempts);
            });
        }
    }

    /// <summary>
    /// Get weekly stats for a specific week (INTERNAL USE ONLY)
    /// </summary>
    private void LoadWeeklyStatsForWeek(string playerId, string weekKey, System.Action<WeeklyStats> callback)
    {
        LoadWeeklyStats(playerId, weekKey, callback);
    }

    /// <summary>
    /// Reset weekly data for a player (called from web dashboard)
    /// </summary>
    public void ResetWeeklyData(string playerId, string teacherId, System.Action<bool> callback)
    {
        string currentWeekKey = GetCurrentWeekKey();
        string path = $"leaderboards/timetrial/weekly/{playerId}/{currentWeekKey}";

        // Archive the current week stats first
        LoadWeeklyStats(playerId, currentWeekKey, (stats) =>
        {
            if (stats != null)
            {
                // Mark as reset by teacher
                stats.resetByTeacher = true;
                stats.resetByTeacherId = teacherId;
                stats.resetTimestamp = GetCurrentUnixTimestamp();

                // Save to history - follows existing leaderboard structure
                string historyPath = $"leaderboards/timetrial/weeklyHistory/{playerId}/{currentWeekKey}";
                string json = JsonUtility.ToJson(stats);

                if (restManager != null)
                {
                    restManager.SaveData(historyPath, json, (success1, result1) =>
                    {
                        if (success1)
                        {
                            // Now delete the current week stats to reset
                            restManager.DeleteData(path, (success2, result2) =>
                            {
                                callback?.Invoke(success2);
                                Debug.Log($"[TimeTrialAnalytics] 🔄 Weekly data reset for player: {playerId}");
                            });
                        }
                        else
                        {
                            callback?.Invoke(false);
                        }
                    });
                }
            }
        });
    }

    /// <summary>
    /// Load all weekly stats for a player (for web dashboard only)
    /// </summary>
    public void LoadAllWeeklyStats(string playerId, System.Action<List<WeeklyStats>> callback)
    {
        string path = $"leaderboards/timetrial/weekly/{playerId}";

        if (restManager != null)
        {
            restManager.LoadData(path, (success, result) =>
            {
                List<WeeklyStats> stats = new List<WeeklyStats>();

                if (success && !string.IsNullOrEmpty(result))
                {
                    try
                    {
                        string json = "{\"weeks\":" + result + "}";
                        WeeklyStatsWrapper wrapper = JsonUtility.FromJson<WeeklyStatsWrapper>(json);
                        if (wrapper.weeks != null)
                        {
                            stats = new List<WeeklyStats>(wrapper.weeks);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError("[TimeTrialAnalytics] Error parsing weekly stats: " + ex.Message);
                    }
                }

                callback?.Invoke(stats);
            });
        }
    }

    /// <summary>
    /// Export attempt data as CSV (for web dashboard use)
    /// </summary>
    public string ExportAttemptsAsCSV(List<AttemptData> attempts)
    {
        string csv = "AttempptID,Date,Time,Questions,Correct,Accuracy(%),Duration(s),TimePerQ,Lives,Score\n";

        foreach (var attempt in attempts)
        {
            csv += $"{attempt.attemptId},{attempt.date},{attempt.time},{attempt.questionsAnswered}," +
                   $"{attempt.correctAnswers},{attempt.accuracy:F2},{attempt.duration:F2}," +
                   $"{attempt.timePerQuestion:F2},{attempt.lives},{attempt.score}\n";
        }

        return csv;
    }

    /// <summary>
    /// Export weekly stats as CSV (for web dashboard use)
    /// </summary>
    public string ExportWeeklyStatsAsCSV(List<WeeklyStats> weeklyStats)
    {
        string csv = "Week,StartDate,EndDate,Attempts,AvgAccuracy(%),BestAccuracy(%),WorstAccuracy(%)," +
                     "TotalTime(s),Questions,Correct,TimePerQ(s),ResetByTeacher\n";

        foreach (var week in weeklyStats)
        {
            csv += $"{week.weekStartDate}_{week.weekEndDate},{week.weekStartDate},{week.weekEndDate}," +
                   $"{week.totalAttempts},{week.averageAccuracy:F2},{week.bestAccuracy:F2}," +
                   $"{week.worstAccuracy:F2},{week.totalTimeSpent:F2},{week.totalQuestionsAnswered}," +
                   $"{week.totalCorrectAnswers},{week.averageTimePerQuestion:F2}," +
                   $"{(week.resetByTeacher ? "Yes" : "No")}\n";
        }

        return csv;
    }

    // ==================== Helper Methods ====================

    private long GetCurrentUnixTimestamp()
    {
        return (long)(System.DateTime.UtcNow - new System.DateTime(1970, 1, 1)).TotalSeconds;
    }

    private string GetCurrentWeekKey()
    {
        // Returns week key in format: "2026_W01" (year_weeknumber)
        System.DateTime now = System.DateTime.Now;
        System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.CurrentCulture;
        int weekNum = ci.Calendar.GetWeekOfYear(now, 
            System.Globalization.CalendarWeekRule.FirstDay, 
            System.DayOfWeek.Monday);
        return $"{now.Year}_W{weekNum:D2}";
    }

    private string GetWeekStartDate()
    {
        System.DateTime now = System.DateTime.Now;
        int dayOfWeek = (int)now.DayOfWeek;
        System.DateTime weekStart = now.AddDays(-(dayOfWeek == 0 ? 6 : dayOfWeek - 1));
        return weekStart.ToString("yyyy-MM-dd");
    }

    private string GetWeekEndDate()
    {
        System.DateTime now = System.DateTime.Now;
        int dayOfWeek = (int)now.DayOfWeek;
        System.DateTime weekStart = now.AddDays(-(dayOfWeek == 0 ? 6 : dayOfWeek - 1));
        System.DateTime weekEnd = weekStart.AddDays(6);
        return weekEnd.ToString("yyyy-MM-dd");
    }

    private long GetWeekStartTimestamp()
    {
        System.DateTime now = System.DateTime.Now;
        int dayOfWeek = (int)now.DayOfWeek;
        System.DateTime weekStart = now.AddDays(-(dayOfWeek == 0 ? 6 : dayOfWeek - 1)).Date;
        return (long)(weekStart - new System.DateTime(1970, 1, 1)).TotalSeconds;
    }

    private long GetWeekEndTimestamp()
    {
        System.DateTime now = System.DateTime.Now;
        int dayOfWeek = (int)now.DayOfWeek;
        System.DateTime weekStart = now.AddDays(-(dayOfWeek == 0 ? 6 : dayOfWeek - 1)).Date;
        System.DateTime weekEnd = weekStart.AddDays(6).AddSeconds(86399); // 23:59:59
        return (long)(weekEnd - new System.DateTime(1970, 1, 1)).TotalSeconds;
    }

    // Wrapper classes for JSON serialization
    [System.Serializable]
    private class AttemptsWrapper
    {
        public AttemptData[] attempts;
    }

    [System.Serializable]
    private class WeeklyStatsWrapper
    {
        public WeeklyStats[] weeks;
    }
}
