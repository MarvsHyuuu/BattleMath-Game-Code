using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Firebase Offline Sync Manager
/// Automatically syncs offline leaderboard data to Firebase when connection is restored.
/// Checks connection status and uploads pending scores.
/// </summary>
public class FirebaseOfflineSyncManager : MonoBehaviour
{
    private static FirebaseOfflineSyncManager _instance;
    
    [System.Serializable]
    private class OfflineScore
    {
        public string levelId;
        public string playerName;
        public float time;
        public long timestamp;
    }

    [System.Serializable]
    private class OfflineAttempt
    {
        public string playerName;
        public int correctAnswers;
        public float totalTime;
        public int questionsAttempted;
        public string timestamp;
        public float accuracy;
        public long queuedAt;
    }

    private List<OfflineScore> pendingScores = new List<OfflineScore>();
    private List<OfflineAttempt> pendingAttempts = new List<OfflineAttempt>();
    private bool isOnline = false;
    private bool isSyncing = false;
    private float connectionCheckInterval = 5f;
    private float lastConnectionCheck = 0f;

    public static FirebaseOfflineSyncManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject obj = new GameObject("FirebaseOfflineSyncManager");
                _instance = obj.AddComponent<FirebaseOfflineSyncManager>();
                DontDestroyOnLoad(obj);
            }
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        LoadPendingScores();
        LoadPendingAttempts();
    }

    private void Start()
    {
        isOnline = CheckInternetConnection();
        if (isOnline)
        {
            Debug.Log("[OfflineSync] ✓ Online - syncing pending scores...");
            SyncPendingScores();
            SyncPendingAttempts();
        }
        else
        {
            Debug.Log("[OfflineSync] ✗ Offline - scores will be synced when online");
        }
    }

    private void Update()
    {
        lastConnectionCheck += Time.deltaTime;

        // Check connection every 5 seconds
        if (lastConnectionCheck >= connectionCheckInterval)
        {
            lastConnectionCheck = 0f;
            bool wasOnline = isOnline;
            isOnline = CheckInternetConnection();

            // Connection restored - sync pending scores
            if (!wasOnline && isOnline && !isSyncing && pendingScores.Count > 0)
            {
                Debug.Log("[OfflineSync] ✓ Connection restored! Syncing pending scores...");
                SyncPendingScores();
            }
            
            // Also sync pending attempts when connection restored
            if (!wasOnline && isOnline && !isSyncing && pendingAttempts.Count > 0)
            {
                Debug.Log("[OfflineSync] ✓ Connection restored! Syncing pending attempts...");
                SyncPendingAttempts();
            }
        }
    }

    /// <summary>
    /// Adds a score to pending sync queue. Saves locally first.
    /// </summary>
    public void QueueScore(string levelId, string playerName, float time)
    {
        OfflineScore score = new OfflineScore
        {
            levelId = levelId,
            playerName = playerName,
            time = time,
            timestamp = System.DateTime.Now.Ticks
        };

        pendingScores.Add(score);
        SavePendingScores();

        Debug.Log($"[OfflineSync] ℹ Queued score: {playerName} in {levelId} ({time}s)");

        // Try to sync immediately if online
        if (isOnline && !isSyncing)
        {
            SyncPendingScores();
        }
    }

    /// <summary>
    /// Queues a time trial attempt for offline sync.
    /// </summary>
    public void QueueAttempt(string playerName, Dictionary<string, object> attemptData)
    {
        OfflineAttempt attempt = new OfflineAttempt
        {
            playerName = playerName,
            correctAnswers = attemptData.ContainsKey("correctAnswers") ? (int)attemptData["correctAnswers"] : 0,
            totalTime = attemptData.ContainsKey("totalTime") ? (float)attemptData["totalTime"] : 0f,
            questionsAttempted = attemptData.ContainsKey("questionsAttempted") ? (int)attemptData["questionsAttempted"] : 0,
            timestamp = attemptData.ContainsKey("timestamp") ? attemptData["timestamp"].ToString() : System.DateTime.UtcNow.ToString("O"),
            accuracy = attemptData.ContainsKey("accuracy") ? (float)attemptData["accuracy"] : 0f,
            queuedAt = System.DateTime.Now.Ticks
        };

        pendingAttempts.Add(attempt);
        SavePendingAttempts();

        Debug.Log($"[OfflineSync] ℹ Queued attempt: {playerName} - {attempt.correctAnswers} correct answers");

        // Try to sync immediately if online
        if (isOnline && !isSyncing)
        {
            SyncPendingAttempts();
        }
    }

    /// <summary>
    /// Syncs all pending attempts to Firebase.
    /// </summary>
    private void SyncPendingAttempts()
    {
        if (isSyncing || pendingAttempts.Count == 0)
            return;

        isSyncing = true;

        FirebaseManager firebaseManager = FirebaseManager.Instance;
        if (!firebaseManager.IsInitialized)
        {
            Debug.LogWarning("[OfflineSync] Firebase not initialized yet. Retrying attempts sync...");
            isSyncing = false;
            StartCoroutine(RetrySync(true));
            return;
        }

        StartCoroutine(SyncAttemptsRoutine(firebaseManager));
    }

    private IEnumerator SyncAttemptsRoutine(FirebaseManager firebaseManager)
    {
        int syncedCount = 0;

        foreach (OfflineAttempt attempt in pendingAttempts)
        {
            string attemptId = attempt.queuedAt.ToString();
            string attemptsPath = $"timetrial/attempts/{attempt.playerName}/{attemptId}";

            Dictionary<string, object> attemptData = new Dictionary<string, object>
            {
                { "playerName", attempt.playerName },
                { "correctAnswers", attempt.correctAnswers },
                { "totalTime", attempt.totalTime },
                { "questionsAttempted", attempt.questionsAttempted },
                { "timestamp", attempt.timestamp },
                { "accuracy", attempt.accuracy }
            };

            try
            {
                firebaseManager.WriteData(attemptsPath, attemptData);
                syncedCount++;
                Debug.Log($"[OfflineSync] ✓ Synced attempt: {attempt.playerName}");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[OfflineSync] ✗ Failed to sync attempt: {attempt.playerName} - {ex.Message}");
            }

            // Wait a bit between uploads
            yield return new WaitForSeconds(0.5f);
        }

        yield return new WaitForSeconds(1f);

        // Remove synced attempts from pending list
        if (syncedCount > 0)
        {
            pendingAttempts.RemoveRange(0, syncedCount);
            SavePendingAttempts();
            Debug.Log($"[OfflineSync] ✓ Successfully synced {syncedCount} attempts!");
        }

        isSyncing = false;
    }

    /// <summary>
    /// Syncs all pending scores to Firebase.
    /// </summary>
    private void SyncPendingScores()
    {
        if (isSyncing || pendingScores.Count == 0)
            return;

        isSyncing = true;

        FirebaseManager firebaseManager = FirebaseManager.Instance;
        if (!firebaseManager.IsInitialized)
        {
            Debug.LogWarning("[OfflineSync] Firebase not initialized yet. Retrying...");
            isSyncing = false;
            StartCoroutine(RetrySync());
            return;
        }

        StartCoroutine(SyncRoutine(firebaseManager));
    }

    private IEnumerator SyncRoutine(FirebaseManager firebaseManager)
    {
        int syncedCount = 0;

        foreach (OfflineScore score in pendingScores)
        {
            // Use FirebaseLeaderboardHelper to submit score
            FirebaseLeaderboardHelper helper = GetComponent<FirebaseLeaderboardHelper>();
            if (helper == null)
            {
                helper = gameObject.AddComponent<FirebaseLeaderboardHelper>();
            }

            helper.SubmitScore(score.levelId, score.playerName, score.time, (success, rank) =>
            {
                if (success)
                {
                    syncedCount++;
                    Debug.Log($"[OfflineSync] ✓ Synced: {score.playerName} in {score.levelId}");
                }
                else
                {
                    Debug.LogWarning($"[OfflineSync] ✗ Failed to sync: {score.playerName} in {score.levelId}");
                }
            });

            // Wait a bit between uploads
            yield return new WaitForSeconds(0.5f);
        }

        yield return new WaitForSeconds(1f);

        // Remove synced scores from pending list
        if (syncedCount > 0)
        {
            pendingScores.RemoveRange(0, syncedCount);
            SavePendingScores();
            Debug.Log($"[OfflineSync] ✓ Successfully synced {syncedCount} scores!");
        }

        isSyncing = false;
    }

    private IEnumerator RetrySync(bool isAttempts = false)
    {
        yield return new WaitForSeconds(3f);
        if (isAttempts)
            SyncPendingAttempts();
        else
            SyncPendingScores();
    }

    /// <summary>
    /// Checks if internet connection is available.
    /// </summary>
    private bool CheckInternetConnection()
    {
        return Application.internetReachability != NetworkReachability.NotReachable;
    }

    /// <summary>
    /// Saves pending scores to PlayerPrefs for persistence.
    /// </summary>
    private void SavePendingScores()
    {
        string json = JsonUtility.ToJson(new ScoreList { scores = pendingScores });
        PlayerPrefs.SetString("PendingScores", json);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Loads pending scores from PlayerPrefs.
    /// </summary>
    private void LoadPendingScores()
    {
        if (PlayerPrefs.HasKey("PendingScores"))
        {
            try
            {
                string json = PlayerPrefs.GetString("PendingScores");
                ScoreList scoreList = JsonUtility.FromJson<ScoreList>(json);
                pendingScores = scoreList.scores;
                Debug.Log($"[OfflineSync] Loaded {pendingScores.Count} pending scores from local storage");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[OfflineSync] Error loading pending scores: {e.Message}");
                pendingScores = new List<OfflineScore>();
            }
        }
    }

    /// <summary>
    /// Clears all pending scores (call after successful sync).
    /// </summary>
    public void ClearPendingScores()
    {
        pendingScores.Clear();
        PlayerPrefs.DeleteKey("PendingScores");
        PlayerPrefs.Save();
        Debug.Log("[OfflineSync] Cleared all pending scores");
    }

    /// <summary>
    /// Saves pending attempts to PlayerPrefs for persistence.
    /// </summary>
    private void SavePendingAttempts()
    {
        string json = JsonUtility.ToJson(new AttemptList { attempts = pendingAttempts });
        PlayerPrefs.SetString("PendingAttempts", json);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Loads pending attempts from PlayerPrefs.
    /// </summary>
    private void LoadPendingAttempts()
    {
        if (PlayerPrefs.HasKey("PendingAttempts"))
        {
            try
            {
                string json = PlayerPrefs.GetString("PendingAttempts");
                AttemptList attemptList = JsonUtility.FromJson<AttemptList>(json);
                pendingAttempts = attemptList.attempts;
                Debug.Log($"[OfflineSync] Loaded {pendingAttempts.Count} pending attempts from local storage");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[OfflineSync] Error loading pending attempts: {e.Message}");
                pendingAttempts = new List<OfflineAttempt>();
            }
        }
    }

    /// <summary>
    /// Clears all pending attempts (call after successful sync).
    /// </summary>
    public void ClearPendingAttempts()
    {
        pendingAttempts.Clear();
        PlayerPrefs.DeleteKey("PendingAttempts");
        PlayerPrefs.Save();
        Debug.Log("[OfflineSync] Cleared all pending attempts");
    }

    // Wrapper class for JSON serialization
    [System.Serializable]
    private class ScoreList
    {
        public List<OfflineScore> scores = new List<OfflineScore>();
    }

    [System.Serializable]
    private class AttemptList
    {
        public List<OfflineAttempt> attempts = new List<OfflineAttempt>();
    }
}
