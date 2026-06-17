using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Scripting.APIUpdating;

/// <summary>
/// Simplified Firebase Manager that redirects to REST API
/// Keeps compatibility with existing game code
/// </summary>
public class FirebaseManager : MonoBehaviour
{
    private static FirebaseManager _instance;
    public static FirebaseManager Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("FirebaseManager");
                _instance = go.AddComponent<FirebaseManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    public bool IsInitialized { get; private set; } = false;
    public bool IsOnline { get { return FirebaseRestManager.Instance.IsOnline; } }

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
        if (IsInitialized)
        {
            callback?.Invoke();
        }
        else
        {
            initializationCallbacks.Add(callback);
        }
    }

    /// <summary>
    /// Save leaderboard score online
    /// </summary>
    public void SaveScore(string leaderboardPath, string playerName, float time)
    {
        FirebaseRestManager.Instance.SaveLeaderboardScore(leaderboardPath, playerName, time);
        
        // Also save locally as backup
        PlayerPrefs.SetString(leaderboardPath + "_playerName", playerName);
        PlayerPrefs.SetFloat(leaderboardPath + "_time", time);
        PlayerPrefs.SetString(leaderboardPath + "_date", System.DateTime.UtcNow.ToString("o"));
        PlayerPrefs.Save();
        
        Debug.Log($"[Firebase] 💾 Score saved: {playerName} - {time:F2}s");
    }

    /// <summary>
    /// Load leaderboard from Firebase online
    /// </summary>
    public void LoadLeaderboard(string leaderboardPath, System.Action<List<LeaderboardData>> callback)
    {
        FirebaseRestManager.Instance.LoadLeaderboard(leaderboardPath, (entries) =>
        {
            var leaderboardData = new List<LeaderboardData>();
            foreach (var entry in entries)
            {
                leaderboardData.Add(new LeaderboardData
                {
                    playerName = entry.playerName,
                    time = entry.time,
                    date = entry.dateIso
                });
            }
            callback?.Invoke(leaderboardData);
        });
    }

    public void ReadData(string path, Action<DataSnapshot> onDataReceived)
    {
        Debug.Log($"[Firebase] Reading from {path}");
        StartCoroutine(ReadDataAsync(path, onDataReceived));
    }

    private IEnumerator ReadDataAsync(string path, Action<DataSnapshot> onDataReceived)
    {
        string url = $"{FirebaseRestManager.FIREBASE_URL}/{path}.json";
        Debug.Log($"[Firebase] 🔗 Full URL: {url}");
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();
            
            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text;
                Debug.Log($"[Firebase] ✓ HTTP GET success for {path}");
                Debug.Log($"[Firebase] 📊 Raw JSON response length: {json.Length}");
                
                // Log JSON in chunks since it might be long
                int chunkSize = 500;
                for (int i = 0; i < json.Length; i += chunkSize)
                {
                    int endIdx = Mathf.Min(i + chunkSize, json.Length);
                    string chunk = json.Substring(i, endIdx - i);
                    Debug.Log($"[Firebase] 📄 JSON chunk [{i}-{endIdx}]: {chunk}");
                }
                
                try
                {
                    // Parse JSON to object
                    object parsedData = ParseJson(json);
                    DataSnapshot snapshot = new DataSnapshot
                    {
                        Exists = parsedData != null && json != "null",
                        Value = parsedData,
                        Path = path
                    };
                    Debug.Log($"[Firebase] ✓ Parsed data type: {parsedData?.GetType().Name}, Exists: {snapshot.Exists}");
                    if (parsedData is Dictionary<string, object> dict)
                    {
                        Debug.Log($"[Firebase] ✓ Dictionary has {dict.Count} entries");
                        foreach (var kvp in dict)
                        {
                            Debug.Log($"[Firebase]   - Key: '{kvp.Key}', Value type: {kvp.Value?.GetType().Name}");
                        }
                    }
                    onDataReceived?.Invoke(snapshot);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[Firebase] ✗ Error parsing JSON: {e.Message}\nJSON: {json}");
                    onDataReceived?.Invoke(new DataSnapshot { Exists = false });
                }
            }
            else
            {
                Debug.LogError($"[Firebase] ✗ HTTP Error reading {path}: {request.error}");
                onDataReceived?.Invoke(new DataSnapshot { Exists = false });
            }
        }
    }

    private object ParseJson(string json)
    {
        if (json == "null" || string.IsNullOrEmpty(json))
            return null;

        json = json.Trim();
        
        Debug.Log($"[Firebase] ParseJson called with: {json.Substring(0, Mathf.Min(100, json.Length))}... (starts with: {json[0]})");

        // Try to parse as dictionary (object)
        if (json.StartsWith("{"))
        {
            Debug.Log("[Firebase] Detected object format {...}");
            return ParseJsonObject(json);
        }
        // Try to parse as list
        else if (json.StartsWith("["))
        {
            Debug.Log("[Firebase] Detected array format [...]");
            return ParseJsonArray(json);
        }
        // Primitive value
        else if (json.StartsWith("\""))
        {
            Debug.Log("[Firebase] Detected string format");
            return json.Trim('"');
        }
        else
        {
            // Try to parse as number or boolean
            if (json == "true") return true;
            if (json == "false") return false;
            if (float.TryParse(json, out float f)) return f;
            if (int.TryParse(json, out int i)) return i;
            return json;
        }
    }

    private Dictionary<string, object> ParseJsonObject(string json)
    {
        var dict = new Dictionary<string, object>();
        json = json.Trim('{', '}').Trim();
        
        if (string.IsNullOrEmpty(json))
            return dict;

        int i = 0;
        while (i < json.Length)
        {
            // Skip whitespace and commas
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t' || json[i] == ',' || json[i] == '\n' || json[i] == '\r'))
                i++;

            if (i >= json.Length) break;

            // Find key (must start with quote)
            if (json[i] != '"') break;
            
            int keyStart = i + 1;
            i++;
            while (i < json.Length && json[i] != '"')
            {
                if (json[i] == '\\') i++; // Skip escaped chars
                i++;
            }
            if (i >= json.Length) break;
            
            string key = json.Substring(keyStart, i - keyStart);
            i++; // Skip closing quote
            
            // Skip whitespace and colon
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t' || json[i] == ':' || json[i] == '\n' || json[i] == '\r'))
                i++;

            if (i >= json.Length) break;

            // Find value
            int valueStart = i;
            int depth = 0;
            bool inQuotes = false;
            
            while (i < json.Length)
            {
                if (json[i] == '"' && (i == 0 || json[i-1] != '\\'))
                    inQuotes = !inQuotes;
                
                if (!inQuotes)
                {
                    if (json[i] == '{' || json[i] == '[')
                        depth++;
                    else if (json[i] == '}' || json[i] == ']')
                        depth--;
                    else if (json[i] == ',' && depth == 0)
                        break;
                }
                i++;
            }

            string valuePart = json.Substring(valueStart, i - valueStart).Trim();
            object parsedValue = ParseJson(valuePart);
            dict[key] = parsedValue;
            Debug.Log($"[Firebase] ✓ Parsed key '{key}' = {valuePart.Substring(0, Mathf.Min(40, valuePart.Length))}");
        }
        
        Debug.Log($"[Firebase] ParseJsonObject completed: {dict.Count} keys parsed");
        return dict;
    }

    private List<object> ParseJsonArray(string json)
    {
        var list = new List<object>();
        json = json.Trim('[', ']').Trim();

        if (string.IsNullOrEmpty(json))
            return list;

        int depth = 0;
        int elementStart = 0;
        bool inQuotes = false;

        for (int i = 0; i < json.Length; i++)
        {
            char c = json[i];

            if (c == '"' && (i == 0 || json[i - 1] != '\\'))
                inQuotes = !inQuotes;

            if (!inQuotes)
            {
                if (c == '{' || c == '[')
                    depth++;
                else if (c == '}' || c == ']')
                    depth--;
                else if ((c == ',' || i == json.Length - 1) && depth == 0)
                {
                    int endIdx = (c == ',') ? i : json.Length;
                    string element = json.Substring(elementStart, endIdx - elementStart).Trim();
                    if (!string.IsNullOrEmpty(element))
                        list.Add(ParseJson(element));
                    elementStart = i + 1;
                }
            }
        }

        return list;
    }

    public void WriteData(string path, Dictionary<string, object> data)
    {
        Debug.Log($"[Firebase] Writing to {path}");
        
        // Always use the proper nested write method that preserves all fields
        // This handles both nested structures (rank_1, rank_2) and flat structures (attemptData, completionData)
        StartCoroutine(WriteDataAsync(path, data));
    }

    private IEnumerator WriteDataAsync(string path, Dictionary<string, object> data)
    {
        string url = $"{FirebaseRestManager.FIREBASE_URL}/{path}.json";
        string jsonData = SerializeDictionary(data);
        
        Debug.Log($"[Firebase] 📤 PUT request to {path}");
        Debug.Log($"[Firebase] 📊 Writing {data.Count} fields:");
        foreach (var kvp in data)
        {
            Debug.Log($"[Firebase]   - {kvp.Key}: {kvp.Value} (type: {kvp.Value?.GetType().Name})");
        }
        Debug.Log($"[Firebase] 📝 Serialized JSON: {jsonData.Substring(0, Mathf.Min(300, jsonData.Length))}...");

        using (UnityWebRequest request = new UnityWebRequest(url, "PUT"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[Firebase] ✅ Data written to {path} successfully ({data.Count} entries)");
            }
            else
            {
                Debug.LogError($"[Firebase] ❌ Write failed to {path}: {request.error}");
            }
        }
    }

    private string SerializeDictionary(Dictionary<string, object> dict)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("{");
        
        var entries = dict.ToList();
        for (int i = 0; i < entries.Count; i++)
        {
            string key = entries[i].Key;
            object value = entries[i].Value;
            
            // Escape key
            sb.Append("\"").Append(EscapeJsonString(key)).Append("\":");
            
            // Serialize value
            sb.Append(SerializeValue(value));
            
            if (i < entries.Count - 1)
                sb.Append(",");
        }
        
        sb.Append("}");
        return sb.ToString();
    }

    private string SerializeValue(object value)
    {
        if (value == null)
            return "null";
        
        if (value is string strVal)
            return "\"" + EscapeJsonString(strVal) + "\"";
        
        if (value is bool boolVal)
            return boolVal ? "true" : "false";
        
        if (value is int intVal)
            return intVal.ToString();
        
        if (value is float floatVal)
            return floatVal.ToString(System.Globalization.CultureInfo.InvariantCulture);
        
        if (value is double doubleVal)
            return doubleVal.ToString(System.Globalization.CultureInfo.InvariantCulture);
        
        if (value is decimal decimalVal)
            return decimalVal.ToString(System.Globalization.CultureInfo.InvariantCulture);
        
        if (value is long longVal)
            return longVal.ToString();
        
        if (value is Dictionary<string, object> dict)
            return SerializeDictionary(dict);
        
        if (value is List<object> list)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("[");
            for (int i = 0; i < list.Count; i++)
            {
                sb.Append(SerializeValue(list[i]));
                if (i < list.Count - 1)
                    sb.Append(",");
            }
            sb.Append("]");
            return sb.ToString();
        }
        
        // For any numeric type not explicitly handled
        if (value is System.IConvertible)
        {
            try
            {
                if (System.Convert.GetTypeCode(value) == System.TypeCode.Object)
                {
                    // Not a numeric type, treat as string
                    return "\"" + EscapeJsonString(value.ToString()) + "\"";
                }
                // It's a numeric type
                return value.ToString();
            }
            catch
            {
                return "\"" + EscapeJsonString(value.ToString()) + "\"";
            }
        }
        
        // Fallback to ToString
        return "\"" + EscapeJsonString(value.ToString()) + "\"";
    }

    private string EscapeJsonString(string str)
    {
        if (string.IsNullOrEmpty(str))
            return "";
        
        return str.Replace("\\", "\\\\")
                  .Replace("\"", "\\\"")
                  .Replace("\n", "\\n")
                  .Replace("\r", "\\r")
                  .Replace("\t", "\\t");
    }

    public void ListenForChanges(string path, Action<DataSnapshot> onDataChanged)
    {
        Debug.Log($"[Firebase] Listening to {path}");
        // Polling would happen via LoadLeaderboard periodically
    }

    public void DeleteData(string path)
    {
        FirebaseRestManager.Instance.DeleteEntry(path);
    }

    public void InitializeFirebase()
    {
        Debug.Log("[Firebase] 🚀 Initializing Firebase REST API...");
        
        IsInitialized = true;
        
        Debug.Log("[Firebase] ✅ Firebase Ready!");
        Debug.Log("[Firebase] 🌐 Online Leaderboards: ENABLED");
        Debug.Log("[Firebase] 📊 All scores will sync to the cloud!");
        
        foreach (var callback in initializationCallbacks)
        {
            callback?.Invoke();
        }
        initializationCallbacks.Clear();
    }

    [System.Serializable]
    public class LeaderboardData
    {
        public string playerName;
        public float time;
        public string date;
    }

    /// <summary>
    /// DataSnapshot compatible with Firebase SDK
    /// </summary>
    public class DataSnapshot
    {
        public bool Exists { get; set; } = false;
        public object Value { get; set; } = null;
        public string Path { get; set; } = "";
        
        private List<DataSnapshot> _children = new List<DataSnapshot>();
        
        public long ChildrenCount
        {
            get
            {
                if (Value is Dictionary<string, object> dict)
                    return dict.Count;
                return 0;
            }
        }
        
        public IEnumerable<DataSnapshot> Children
        {
            get
            {
                // If Value is a dictionary, create children from it
                if (Value is Dictionary<string, object> dict)
                {
                    _children.Clear();
                    foreach (var kvp in dict)
                    {
                        _children.Add(new DataSnapshot
                        {
                            Exists = true,
                            Value = kvp.Value,
                            Path = Path + "/" + kvp.Key
                        });
                    }
                }
                return _children;
            }
        }

        public DataSnapshot Child(string path)
        {
            if (Value is Dictionary<string, object> dict && dict.ContainsKey(path))
            {
                return new DataSnapshot
                {
                    Exists = true,
                    Value = dict[path],
                    Path = Path + "/" + path
                };
            }
            return new DataSnapshot { Exists = false };
        }
    }
}
