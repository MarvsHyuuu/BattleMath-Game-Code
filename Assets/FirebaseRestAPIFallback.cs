using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Firebase REST API Fallback - Works without Firebase SDK
/// Uses Firebase Realtime Database REST API directly via HTTP
/// This approach bypasses the problematic Firebase.LogUtil initialization
/// </summary>
public class FirebaseRestAPIFallback : MonoBehaviour
{
    private string databaseUrl = "https://battlemath-ed6b5-default-rtdb.asia-southeast1.firebasedatabase.app";

    public void WriteLeaderboardEntry(string levelId, int rank, float time, string playerName, Action<bool> onComplete)
    {
        if (!Application.internetReachability.Equals(NetworkReachability.NotReachable))
        {
            StartCoroutine(WriteToFirebaseRest(levelId, rank, time, playerName, onComplete));
        }
        else
        {
            Debug.LogWarning("[FirebaseRest] No internet - saving locally");
            onComplete?.Invoke(false);
        }
    }

    private IEnumerator WriteToFirebaseRest(string levelId, int rank, float time, string playerName, Action<bool> onComplete)
    {
        string path = $"leaderboards/{levelId}/{rank}.json";
        string url = databaseUrl + "/" + path;

        var data = new Dictionary<string, object>
        {
            { "playerName", playerName },
            { "time", time },
            { "rank", rank },
            { "dateIso", System.DateTime.UtcNow.ToString("o") }
        };

        string jsonData = JsonUtility.ToJson(new SerializableDict(data));

        using (UnityWebRequest request = UnityWebRequest.Put(url, jsonData))
        {
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;
            
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[FirebaseRest] ✅ Data written to {path}");
                onComplete?.Invoke(true);
            }
            else
            {
                Debug.LogError($"[FirebaseRest] ❌ Write failed: {request.error}");
                onComplete?.Invoke(false);
            }
        }
    }

    public void ReadLeaderboard(string levelId, Action<List<LeaderboardEntry>> onComplete)
    {
        if (!Application.internetReachability.Equals(NetworkReachability.NotReachable))
        {
            StartCoroutine(ReadFromFirebaseRest(levelId, onComplete));
        }
        else
        {
            Debug.LogWarning("[FirebaseRest] No internet - reading locally");
            onComplete?.Invoke(new List<LeaderboardEntry>());
        }
    }

    private IEnumerator ReadFromFirebaseRest(string levelId, Action<List<LeaderboardEntry>> onComplete)
    {
        string path = $"leaderboards/{levelId}.json";
        string url = databaseUrl + "/" + path + "?print=pretty";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 10;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                // Parse JSON response
                string json = request.downloadHandler.text;
                Debug.Log($"[FirebaseRest] ✅ Read leaderboard: {json}");
                // TODO: Parse and return list
                onComplete?.Invoke(new List<LeaderboardEntry>());
            }
            else
            {
                Debug.LogError($"[FirebaseRest] ❌ Read failed: {request.error}");
                onComplete?.Invoke(new List<LeaderboardEntry>());
            }
        }
    }

    [System.Serializable]
    public class LeaderboardEntry
    {
        public string playerName;
        public float time;
        public int rank;
        public string dateIso;
    }

    [System.Serializable]
    public class SerializableDict
    {
        public string playerName;
        public float time;
        public int rank;
        public string dateIso;

        public SerializableDict(Dictionary<string, object> data)
        {
            if (data.ContainsKey("playerName"))
                playerName = (string)data["playerName"];
            if (data.ContainsKey("time"))
                time = (float)data["time"];
            if (data.ContainsKey("rank"))
                rank = (int)data["rank"];
            if (data.ContainsKey("dateIso"))
                dateIso = (string)data["dateIso"];
        }
    }
}
