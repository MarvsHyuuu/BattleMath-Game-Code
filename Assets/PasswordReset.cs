using System.Collections;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

// Serializable classes for JSON parsing - MUST be defined before main class
[System.Serializable]
public class ResetCodeData
{
    public string key;
    public string code;
    public long expiresAt;
    public bool used;
}

[System.Serializable]
public class UserData
{
    public string key;
    public string username;
}

public class PasswordReset : MonoBehaviour
{
    private string firebaseURL = "https://battlemath-ed6b5-default-rtdb.asia-southeast1.firebasedatabase.app";

    /// <summary>
    /// Validate and reset password using web-generated reset code
    /// Uses REST API instead of SDK to avoid initialization issues
    /// </summary>
    public void ResetPassword(string username, string resetCode, string newPassword, string confirmPassword, TextMeshProUGUI messageText)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(username))
        {
            messageText.text = "Enter username";
            messageText.gameObject.SetActive(true);
            return;
        }

        if (string.IsNullOrWhiteSpace(resetCode))
        {
            messageText.text = "Enter reset code";
            messageText.gameObject.SetActive(true);
            return;
        }

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            messageText.text = "Password must be 6+ characters";
            messageText.gameObject.SetActive(true);
            return;
        }

        if (newPassword != confirmPassword)
        {
            messageText.text = "Passwords don't match";
            messageText.gameObject.SetActive(true);
            return;
        }

        if (!HasNumber(newPassword))
        {
            messageText.text = "Password must have a number";
            messageText.gameObject.SetActive(true);
            return;
        }

        messageText.text = "Resetting...";
        messageText.gameObject.SetActive(true);

        // Start coroutine to verify reset code and update password
        StartCoroutine(PerformPasswordReset(username, resetCode, newPassword, messageText));
    }

    private IEnumerator PerformPasswordReset(string username, string resetCode, string newPassword, TextMeshProUGUI messageText)
    {
        // Step 1: Get all reset codes to find the one matching our code
        string resetCodesURL = firebaseURL + "/passwordResetCodes.json";
        
        using (UnityWebRequest www = UnityWebRequest.Get(resetCodesURL))
        {
            yield return www.SendWebRequest();

            if (www.result != UnityWebRequest.Result.Success)
            {
                messageText.text = "Error checking code";
                Debug.LogError("[PasswordReset] Failed to get reset codes: " + www.error);
                yield break;
            }

            string resetCodesJson = www.downloadHandler.text;
            
            // Find reset code - parse JSON properly
            string codeKey = FindJsonKey(resetCodesJson, "\"code\":\"" + resetCode + "\"");
            
            if (string.IsNullOrEmpty(codeKey))
            {
                messageText.text = "Invalid reset code";
                yield break;
            }

            Debug.Log("[PasswordReset] Found code key: " + codeKey);

            // Extract expiresAt and used status for this specific code
            string codeSection = ExtractJsonSection(resetCodesJson, codeKey);
            if (string.IsNullOrEmpty(codeSection))
            {
                messageText.text = "Invalid reset code";
                yield break;
            }

            bool used = codeSection.Contains("\"used\":true");
            if (used)
            {
                messageText.text = "Code already used";
                yield break;
            }

            long expiresAt = ExtractJsonLong(codeSection, "\"expiresAt\":");
            long currentTime = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (currentTime > expiresAt)
            {
                messageText.text = "Code expired";
                yield break;
            }

            // Step 2: Find user by username
            string usersURL = firebaseURL + "/users.json";
            
            using (UnityWebRequest userWww = UnityWebRequest.Get(usersURL))
            {
                yield return userWww.SendWebRequest();

                if (userWww.result != UnityWebRequest.Result.Success)
                {
                    messageText.text = "Error finding user";
                    yield break;
                }

                string usersJson = userWww.downloadHandler.text;
                string userId = FindJsonKey(usersJson, "\"username\":\"" + username + "\"");
                
                if (string.IsNullOrEmpty(userId))
                {
                    // Try case-insensitive
                    userId = FindJsonKey(usersJson, "\"username\":\"" + username.ToLower() + "\"");
                }

                if (string.IsNullOrEmpty(userId))
                {
                    messageText.text = "Username not found";
                    yield break;
                }

                Debug.Log("[PasswordReset] Found user ID: " + userId);

                // Step 3: Update password
                string hashedPassword = HashPassword(newPassword);
                string updateURL = firebaseURL + "/users/" + userId + "/password.json";
                
                byte[] bodyRaw = Encoding.UTF8.GetBytes("\"" + hashedPassword + "\"");

                using (UnityWebRequest updateWww = UnityWebRequest.Put(updateURL, bodyRaw))
                {
                    updateWww.SetRequestHeader("Content-Type", "application/json");
                    yield return updateWww.SendWebRequest();

                    if (updateWww.result != UnityWebRequest.Result.Success)
                    {
                        messageText.text = "Failed to update password";
                        Debug.LogError("[PasswordReset] Password update failed: " + updateWww.error);
                        yield break;
                    }

                    Debug.Log("[PasswordReset] ✅ Password updated for user: " + userId);

                    // Step 4: Mark code as used
                    string markUsedURL = firebaseURL + "/passwordResetCodes/" + codeKey + "/used.json";
                    byte[] usedBodyRaw = Encoding.UTF8.GetBytes("true");
                    
                    using (UnityWebRequest markWww = UnityWebRequest.Put(markUsedURL, usedBodyRaw))
                    {
                        markWww.SetRequestHeader("Content-Type", "application/json");
                        yield return markWww.SendWebRequest();

                        if (markWww.result == UnityWebRequest.Result.Success)
                        {
                            messageText.text = "Password reset successfully!";
                            messageText.color = new Color(0.2f, 0.9f, 0.2f, 1f); // Green
                            Debug.Log("[PasswordReset] ✅ Code marked as used: " + codeKey);
                        }
                        else
                        {
                            messageText.text = "Error finalizing reset";
                            Debug.LogError("[PasswordReset] Failed to mark code as used: " + markWww.error);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Find the UUID key for a given field in JSON
    /// Example: Find UUID for "code":"ABC123" in {"uuid1":{"code":"ABC123"}}
    /// </summary>
    private string FindJsonKey(string json, string fieldSearch)
    {
        int fieldIndex = json.IndexOf(fieldSearch);
        if (fieldIndex < 0) return null;

        // Go backwards to find the opening quote of the UUID key
        int searchPos = fieldIndex - 1;
        int braceCount = 0;
        int quoteCount = 0;

        // Count backwards to find the opening brace and corresponding UUID
        while (searchPos > 0)
        {
            char c = json[searchPos];
            if (c == '}') braceCount++;
            if (c == '{' && braceCount > 0) braceCount--;
            if (c == '{' && braceCount == 0)
            {
                // Found opening brace for this object, now find the UUID key before it
                int colonPos = searchPos - 1;
                while (colonPos > 0 && json[colonPos] != ':') colonPos--;
                
                // UUID is between two quotes before the colon
                int quoteEnd = colonPos - 1;
                while (quoteEnd > 0 && json[quoteEnd] == ' ') quoteEnd--;
                
                if (json[quoteEnd] == '"')
                {
                    int quoteStart = quoteEnd - 1;
                    while (quoteStart > 0 && json[quoteStart] != '"') quoteStart--;
                    
                    return json.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);
                }
            }
            searchPos--;
        }
        return null;
    }

    /// <summary>
    /// Extract a JSON object section for a given UUID key
    /// </summary>
    private string ExtractJsonSection(string json, string key)
    {
        string keyPattern = "\"" + key + "\":";
        int startIndex = json.IndexOf(keyPattern);
        if (startIndex < 0) return null;

        int startBrace = json.IndexOf("{", startIndex);
        if (startBrace < 0) return null;

        int braceCount = 1;
        int pos = startBrace + 1;

        while (pos < json.Length && braceCount > 0)
        {
            if (json[pos] == '{') braceCount++;
            else if (json[pos] == '}') braceCount--;
            pos++;
        }

        return json.Substring(startBrace, pos - startBrace);
    }

    /// <summary>
    /// Extract a long value from JSON
    /// </summary>
    private long ExtractJsonLong(string json, string fieldName)
    {
        int fieldIndex = json.IndexOf(fieldName);
        if (fieldIndex < 0) return 0;

        int startIndex = fieldIndex + fieldName.Length;
        int endIndex = json.IndexOf(",", startIndex);
        if (endIndex < 0) endIndex = json.IndexOf("}", startIndex);

        string valueStr = json.Substring(startIndex, endIndex - startIndex).Trim();
        if (long.TryParse(valueStr, out long result))
            return result;
        return 0;
    }

    private string HashPassword(string password)
    {
        byte[] saltBytes = Encoding.UTF8.GetBytes("BattleMathSalt2025_2026");
        byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

        using (var sha256 = SHA256.Create())
        {
            byte[] combined = new byte[saltBytes.Length + passwordBytes.Length];
            System.Buffer.BlockCopy(saltBytes, 0, combined, 0, saltBytes.Length);
            System.Buffer.BlockCopy(passwordBytes, 0, combined, saltBytes.Length, passwordBytes.Length);

            byte[] hash = sha256.ComputeHash(combined);
            return System.Convert.ToBase64String(hash);
        }
    }

    private bool HasNumber(string password)
    {
        foreach (char c in password)
            if (char.IsDigit(c))
                return true;
        return false;
    }
}

// Helper class for JSON parsing
[System.Serializable]
public class JsonWrapper
{
    public string[] keys;
}
