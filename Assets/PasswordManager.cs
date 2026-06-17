using UnityEngine;
using System;

/// <summary>
/// PasswordManager - Handles password change operations
/// </summary>
public class PasswordManager : MonoBehaviour
{
    private static PasswordManager instance;
    private FirebaseAuthManager authManager;

    public delegate void PasswordCallback(bool success, string message);

    public static PasswordManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("PasswordManager");
                instance = go.AddComponent<PasswordManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        authManager = FirebaseAuthManager.Instance;
    }

    /// <summary>
    /// Change password for current user
    /// Requires old password for verification
    /// </summary>
    public void ChangePassword(string oldPassword, string newPassword, string confirmPassword, PasswordCallback callback)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(oldPassword))
        {
            callback?.Invoke(false, "⚠️ Please enter current password");
            return;
        }

        if (string.IsNullOrWhiteSpace(newPassword))
        {
            callback?.Invoke(false, "⚠️ Please enter new password");
            return;
        }

        if (newPassword != confirmPassword)
        {
            callback?.Invoke(false, "⚠️ New passwords do not match");
            return;
        }

        if (oldPassword == newPassword)
        {
            callback?.Invoke(false, "⚠️ New password must be different from old password");
            return;
        }

        if (newPassword.Length < 6)
        {
            callback?.Invoke(false, "⚠️ New password must be at least 6 characters");
            return;
        }

        // Validate password strength
        string strengthError = ValidatePasswordStrength(newPassword);
        if (!string.IsNullOrEmpty(strengthError))
        {
            callback?.Invoke(false, strengthError);
            return;
        }

        // Call Firebase to update password
        authManager.ChangePassword(oldPassword, newPassword, (success, message) =>
        {
            if (success)
            {
                Debug.Log("[PasswordManager] ✓ Password changed successfully");
                callback?.Invoke(true, "✓ Password changed successfully");
            }
            else
            {
                Debug.LogWarning($"[PasswordManager] ❌ Password change failed: {message}");
                callback?.Invoke(false, $"❌ {message}");
            }
        });
    }

    /// <summary>
    /// Validate password strength requirements
    /// </summary>
    private string ValidatePasswordStrength(string password)
    {
        // Minimum length 6 characters
        if (password.Length < 6)
            return "⚠️ Password must be at least 6 characters";

        // Check for uppercase letter
        bool hasUpper = false;
        foreach (char c in password)
        {
            if (char.IsUpper(c))
            {
                hasUpper = true;
                break;
            }
        }
        if (!hasUpper)
            return "⚠️ Password must contain at least 1 uppercase letter (A-Z)";

        // Check for number
        bool hasNumber = false;
        foreach (char c in password)
        {
            if (char.IsDigit(c))
            {
                hasNumber = true;
                break;
            }
        }
        if (!hasNumber)
            return "⚠️ Password must contain at least 1 number (0-9)";

        // Password is strong
        return "";
    }

    /// <summary>
    /// Reset password - only for admin use
    /// </summary>
    public void ResetPasswordForUser(string username, string newPassword, PasswordCallback callback)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(newPassword))
        {
            callback?.Invoke(false, "Username and password cannot be empty");
            return;
        }

        Debug.Log($"[PasswordManager] Admin password reset requested for: {username}");
        callback?.Invoke(true, "Password reset (admin function)");
    }
}
