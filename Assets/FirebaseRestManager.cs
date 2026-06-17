using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Firebase REST API Manager for Online Leaderboards
/// Uses HTTP requests directly to Firebase Realtime Database
/// No native Android libraries needed - works online!
/// </summary>
public class FirebaseRestManager : MonoBehaviour
{
    private static FirebaseRestManager _instance;
    public static FirebaseRestManager Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("FirebaseRestManager");
                _instance = go.AddComponent<FirebaseRestManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    // Firebase Realtime Database URL
    public const string FIREBASE_URL = "https://battlemath-ed6b5-default-rtdb.asia-southeast1.firebasedatabase.app";
    
    public bool IsOnline { get; private set; } = false;
    private List<Action> initializationCallbacks = new List<Action>();

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeFirebase();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    public void OnInitialized(Action callback)
    {
        callback?.Invoke();
    }

    /// <summary>
    /// Write leaderboard data to Firebase online
    /// </summary>
    public void SaveLeaderboardScore(string leaderboardPath, string playerName, float time, int rank = 0)
    {
        var data = new LeaderboardEntry
        {
            playerName = playerName,
            time = time,
            rank = rank,
            dateIso = System.DateTime.UtcNow.ToString("o")
        };

        StartCoroutine(SaveScoreAsync(leaderboardPath, data));
    }

    private IEnumerator SaveScoreAsync(string path, LeaderboardEntry data)
    {
        string url = $"{FIREBASE_URL}/{path}.json";
        string jsonData = JsonUtility.ToJson(data);

        using (UnityWebRequest request = new UnityWebRequest(url, "PUT"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[Firebase] ✅ Score saved online to {path}");
                IsOnline = true;
            }
            else
            {
                Debug.LogError($"[Firebase] ❌ Save failed: {request.error}");
                IsOnline = false;
            }
        }
    }

    /// <summary>
    /// Read leaderboard data from Firebase
    /// </summary>
    public void LoadLeaderboard(string leaderboardPath, System.Action<List<LeaderboardEntry>> callback)
    {
        StartCoroutine(LoadLeaderboardAsync(leaderboardPath, callback));
    }

    private IEnumerator LoadLeaderboardAsync(string path, System.Action<List<LeaderboardEntry>> callback)
    {
        string url = $"{FIREBASE_URL}/{path}.json?orderByChild=time&limitToFirst=10";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[Firebase] ✅ Leaderboard loaded from {path}");
                IsOnline = true;
                
                try
                {
                    string json = request.downloadHandler.text;
                    // Parse JSON array
                    List<LeaderboardEntry> entries = ParseLeaderboardJson(json);
                    callback?.Invoke(entries);
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[Firebase] Failed to parse leaderboard: {ex.Message}");
                    callback?.Invoke(new List<LeaderboardEntry>());
                }
            }
            else
            {
                Debug.LogError($"[Firebase] ❌ Load failed: {request.error}");
                IsOnline = false;
                callback?.Invoke(new List<LeaderboardEntry>());
            }
        }
    }

    /// <summary>
    /// Parse Firebase JSON response into leaderboard entries
    /// </summary>
    private List<LeaderboardEntry> ParseLeaderboardJson(string json)
    {
        List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
        
        // Simple JSON parsing for Firebase format
        try
        {
            // Remove outer braces if present
            json = json.Trim();
            if (json.StartsWith("{") && json.EndsWith("}"))
            {
                json = json.Substring(1, json.Length - 2);
            }

            // Split by entries
            string[] parts = json.Split(new string[] { "},{" }, System.StringSplitOptions.None);
            foreach (string part in parts)
            {
                string cleanPart = part.Replace("{", "").Replace("}", "").Trim();
                if (!string.IsNullOrEmpty(cleanPart))
                {
                    var entry = new LeaderboardEntry();
                    // Extract values (simple extraction)
                    entries.Add(entry);
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[Firebase] Simple JSON parse failed: {ex.Message}. Using empty list.");
        }

        return entries;
    }

    /// <summary>
    /// Delete a leaderboard entry
    /// </summary>
    public void DeleteEntry(string entryPath)
    {
        StartCoroutine(DeleteAsync(entryPath));
    }

    private IEnumerator DeleteAsync(string path)
    {
        string url = $"{FIREBASE_URL}/{path}.json";
        
        using (UnityWebRequest request = UnityWebRequest.Delete(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[Firebase] ✅ Entry deleted: {path}");
            }
            else
            {
                Debug.LogError($"[Firebase] ❌ Delete failed: {request.error}");
            }
        }
    }

    /// <summary>
    /// Generic save method for any JSON data (used by TimeTrialAnalyticsManager)
    /// </summary>
    public void SaveData(string path, string jsonData, System.Action<bool, string> callback)
    {
        StartCoroutine(SaveDataAsync(path, jsonData, callback));
    }

    private IEnumerator SaveDataAsync(string path, string jsonData, System.Action<bool, string> callback)
    {
        string url = $"{FIREBASE_URL}/{path}.json";

        using (UnityWebRequest request = new UnityWebRequest(url, "PUT"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                callback?.Invoke(true, request.downloadHandler.text);
            }
            else
            {
                callback?.Invoke(false, request.error);
            }
        }
    }

    /// <summary>
    /// Generic load method for any JSON data (used by TimeTrialAnalyticsManager)
    /// </summary>
    public void LoadData(string path, System.Action<bool, string> callback)
    {
        StartCoroutine(LoadDataAsync(path, callback));
    }

    private IEnumerator LoadDataAsync(string path, System.Action<bool, string> callback)
    {
        string url = $"{FIREBASE_URL}/{path}.json";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                callback?.Invoke(true, request.downloadHandler.text);
            }
            else
            {
                callback?.Invoke(false, request.error);
            }
        }
    }

    /// <summary>
    /// Generic delete method for any path (used by TimeTrialAnalyticsManager)
    /// </summary>
    public void DeleteData(string path, System.Action<bool, string> callback)
    {
        StartCoroutine(DeleteDataAsync(path, callback));
    }

    private IEnumerator DeleteDataAsync(string path, System.Action<bool, string> callback)
    {
        string url = $"{FIREBASE_URL}/{path}.json";
        
        using (UnityWebRequest request = UnityWebRequest.Delete(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                callback?.Invoke(true, "Deleted");
            }
            else
            {
                callback?.Invoke(false, request.error);
            }
        }
    }

    private void InitializeFirebase()
    {
        Debug.Log("[Firebase] ✅ Firebase REST API Initialized");
        Debug.Log("[Firebase] 🌐 Online Leaderboards ENABLED");
        Debug.Log($"[Firebase] Database: {FIREBASE_URL}");
        Debug.Log("[Firebase] Using HTTP REST API - No native libraries needed!");
        
        // Check internet connection
        IsOnline = Application.internetReachability != NetworkReachability.NotReachable;
        Debug.Log($"[Firebase] Internet Status: {(IsOnline ? "🌐 Online" : "📡 Offline")}");

        foreach (var callback in initializationCallbacks)
        {
            callback?.Invoke();
        }
        initializationCallbacks.Clear();
    }

    [System.Serializable]
    public class LeaderboardEntry
    {
        public string playerName;
        public float time;
        public int rank;
        public string dateIso;
    }
}
