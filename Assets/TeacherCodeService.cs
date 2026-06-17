using System;
using System.Collections.Generic;
using UnityEngine;
using Firebase.Database;

/// <summary>
/// Manages teacher invite codes in Firebase
/// Handles creation, validation, and tracking of codes
/// </summary>
public class TeacherCodeService : MonoBehaviour
{
    public static TeacherCodeService Instance { get; private set; }
    private DatabaseReference codeRef;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeFirebase();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void InitializeFirebase()
    {
        try
        {
            codeRef = FirebaseDatabase.DefaultInstance.GetReference("teacherInviteCodes");
            Debug.Log("[TeacherCodeService] ✓ Firebase initialized");
        }
        catch (Exception e)
        {
            Debug.LogError($"[TeacherCodeService] ❌ Firebase init failed: {e.Message}");
        }
    }

    /// <summary>
    /// Validate teacher invite code - CHECK IF CODE EXISTS AND IS ACTIVE
    /// </summary>
    public void ValidateCode(string code, Action<bool, string> callback)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            callback?.Invoke(false, "Code cannot be empty");
            return;
        }

        code = code.ToUpper().Trim();
        
        codeRef.Child(code).GetValueAsync().ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"[TeacherCodeService] ❌ Firebase error: {task.Exception}");
                callback?.Invoke(false, "Database error");
                return;
            }

            if (!task.IsCompleted)
                return;

            DataSnapshot snapshot = task.Result;
            
            if (!snapshot.Exists)
            {
                Debug.LogWarning($"[TeacherCodeService] Code not found: {code}");
                callback?.Invoke(false, "Invalid code");
                return;
            }

            // Check if code is active
            if (snapshot.Child("isActive").Value is bool isActive && !isActive)
            {
                Debug.LogWarning($"[TeacherCodeService] Code inactive: {code}");
                callback?.Invoke(false, "Code has been deactivated");
                return;
            }

            // Check if code already used
            if (snapshot.Child("usedBy").Exists && !string.IsNullOrEmpty(snapshot.Child("usedBy").Value.ToString()))
            {
                Debug.LogWarning($"[TeacherCodeService] Code already used: {code}");
                callback?.Invoke(false, "Code already used");
                return;
            }

            Debug.Log($"[TeacherCodeService] ✓ Code valid: {code}");
            callback?.Invoke(true, "Valid code");
        });
    }

    /// <summary>
    /// Mark code as used by a teacher
    /// </summary>
    public void MarkCodeAsUsed(string code, string teacherId, Action<bool> callback)
    {
        code = code.ToUpper().Trim();
        
        Dictionary<string, object> updates = new Dictionary<string, object>
        {
            { "usedBy", teacherId },
            { "usedAt", DateTime.Now.ToString("O") }
        };

        codeRef.Child(code).UpdateChildrenAsync(updates).ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"[TeacherCodeService] ❌ Failed to mark code used: {task.Exception}");
                callback?.Invoke(false);
                return;
            }

            Debug.Log($"[TeacherCodeService] ✓ Code marked used: {code} by {teacherId}");
            callback?.Invoke(true);
        });
    }

    /// <summary>
    /// Generate random code for Editor tool
    /// Format: TEACH-YYYY-XXXXX (e.g., TEACH-2025-ABC123)
    /// </summary>
    public static string GenerateNewCode()
    {
        string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        string randomPart = "";
        
        System.Random rnd = new System.Random();
        for (int i = 0; i < 6; i++)
        {
            randomPart += chars[rnd.Next(chars.Length)];
        }

        int year = DateTime.Now.Year;
        return $"TEACH-{year}-{randomPart}";
    }

    /// <summary>
    /// Create new code in Firebase (for Editor tool)
    /// </summary>
    public void CreateNewCode(string customCode = null, Action<bool, string> callback = null)
    {
        string code = customCode ?? GenerateNewCode();
        code = code.ToUpper().Trim();

        Dictionary<string, object> codeData = new Dictionary<string, object>
        {
            { "code", code },
            { "isActive", true },
            { "createdAt", DateTime.Now.ToString("O") },
            { "usedBy", "" },
            { "usedAt", "" }
        };

        codeRef.Child(code).SetValueAsync(codeData).ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"[TeacherCodeService] ❌ Failed to create code: {task.Exception}");
                callback?.Invoke(false, $"Error: {task.Exception?.Message}");
                return;
            }

            Debug.Log($"[TeacherCodeService] ✓ Code created: {code}");
            callback?.Invoke(true, code);
        });
    }

    /// <summary>
    /// Deactivate a code (prevent future use)
    /// </summary>
    public void DeactivateCode(string code, Action<bool> callback = null)
    {
        code = code.ToUpper().Trim();
        
        codeRef.Child(code).Child("isActive").SetValueAsync(false).ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"[TeacherCodeService] ❌ Failed to deactivate: {task.Exception}");
                callback?.Invoke(false);
                return;
            }

            Debug.Log($"[TeacherCodeService] ✓ Code deactivated: {code}");
            callback?.Invoke(true);
        });
    }

    /// <summary>
    /// Get all active codes (for Editor tool display)
    /// </summary>
    public void GetAllActiveCodes(Action<List<TeacherCodeData>> callback)
    {
        codeRef.GetValueAsync().ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError($"[TeacherCodeService] ❌ Failed to fetch codes: {task.Exception}");
                callback?.Invoke(new List<TeacherCodeData>());
                return;
            }

            List<TeacherCodeData> codes = new List<TeacherCodeData>();
            DataSnapshot snapshot = task.Result;

            foreach (DataSnapshot child in snapshot.Children)
            {
                try
                {
                    // Only add active codes
                    bool isActive = (bool)(child.Child("isActive").Value ?? false);
                    if (!isActive)
                        continue;

                    var data = new TeacherCodeData
                    {
                        code = child.Child("code").Value?.ToString() ?? "",
                        isActive = isActive,
                        createdAt = child.Child("createdAt").Value?.ToString() ?? "",
                        usedBy = child.Child("usedBy").Value?.ToString() ?? "",
                        usedAt = child.Child("usedAt").Value?.ToString() ?? ""
                    };
                    codes.Add(data);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[TeacherCodeService] Error parsing code: {e.Message}");
                }
            }

            callback?.Invoke(codes);
        });
    }
}

/// <summary>
/// Data class for teacher invite code
/// </summary>
[System.Serializable]
public class TeacherCodeData
{
    public string code;
    public bool isActive;
    public string createdAt;
    public string usedBy;
    public string usedAt;

    public bool IsUsed => !string.IsNullOrEmpty(usedBy);
}
