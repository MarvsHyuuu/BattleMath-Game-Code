using UnityEngine;
using System;

/// <summary>
/// LoginSecurityManager - Handles failed login attempts, session timeout, and last login tracking
/// Prevents brute force attacks and tracks user activity
/// </summary>
public class LoginSecurityManager : MonoBehaviour
{
    private static LoginSecurityManager instance;
    
    // Failed login attempt tracking
    private const string FAILED_ATTEMPTS_KEY = "FailedLoginAttempts";
    private const string FAILED_ATTEMPTS_TIME_KEY = "FailedLoginAttemptsTime";
    private const int MAX_FAILED_ATTEMPTS = 5;
    private const int LOCKOUT_DURATION_MINUTES = 15;

    // Session timeout tracking
    private const string LAST_ACTIVITY_TIME_KEY = "LastActivityTime";
    private const int SESSION_TIMEOUT_MINUTES = 30;

    // Last login tracking
    private const string LAST_LOGIN_TIME_KEY = "LastLoginTime_{0}"; // {0} = username

    public static LoginSecurityManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("LoginSecurityManager");
                instance = go.AddComponent<LoginSecurityManager>();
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

    /// <summary>
    /// Check if account is locked due to failed login attempts
    /// Returns: (isLocked, remainingMinutes)
    /// </summary>
    public (bool isLocked, int remainingMinutes) CheckLoginLockout()
    {
        if (!PlayerPrefs.HasKey(FAILED_ATTEMPTS_KEY))
            return (false, 0);

        int failedAttempts = PlayerPrefs.GetInt(FAILED_ATTEMPTS_KEY, 0);
        
        if (failedAttempts < MAX_FAILED_ATTEMPTS)
            return (false, 0);

        // Account is locked, check if lockout period expired
        long lockoutTimeStamp = long.Parse(PlayerPrefs.GetString(FAILED_ATTEMPTS_TIME_KEY, "0"));
        long currentTime = System.DateTimeOffset.Now.ToUnixTimeSeconds();
        long elapsedSeconds = currentTime - lockoutTimeStamp;
        int lockoutSeconds = LOCKOUT_DURATION_MINUTES * 60;

        if (elapsedSeconds >= lockoutSeconds)
        {
            // Lockout period expired, reset attempts
            ResetFailedAttempts();
            return (false, 0);
        }

        int remainingSeconds = lockoutSeconds - (int)elapsedSeconds;
        int remainingMinutes = (remainingSeconds + 59) / 60; // Round up

        return (true, remainingMinutes);
    }

    /// <summary>
    /// Record a failed login attempt
    /// </summary>
    public void RecordFailedLoginAttempt()
    {
        int attempts = PlayerPrefs.GetInt(FAILED_ATTEMPTS_KEY, 0) + 1;
        PlayerPrefs.SetInt(FAILED_ATTEMPTS_KEY, attempts);
        
        if (attempts >= MAX_FAILED_ATTEMPTS)
        {
            // Lock the account
            long currentTime = System.DateTimeOffset.Now.ToUnixTimeSeconds();
            PlayerPrefs.SetString(FAILED_ATTEMPTS_TIME_KEY, currentTime.ToString());
            Debug.LogWarning($"[LoginSecurityManager] ⚠ Account locked after {attempts} failed attempts");
        }
        else
        {
            Debug.LogWarning($"[LoginSecurityManager] ⚠ Failed login attempt {attempts}/{MAX_FAILED_ATTEMPTS}");
        }
        
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Reset failed login attempts (call after successful login)
    /// </summary>
    public void ResetFailedAttempts()
    {
        PlayerPrefs.DeleteKey(FAILED_ATTEMPTS_KEY);
        PlayerPrefs.DeleteKey(FAILED_ATTEMPTS_TIME_KEY);
        PlayerPrefs.Save();
        Debug.Log("[LoginSecurityManager] ✓ Failed login attempts reset");
    }

    /// <summary>
    /// Record last login time for this username
    /// </summary>
    public void RecordLastLogin(string username)
    {
        string key = string.Format(LAST_LOGIN_TIME_KEY, username);
        long currentTime = System.DateTimeOffset.Now.ToUnixTimeSeconds();
        PlayerPrefs.SetString(key, currentTime.ToString());
        PlayerPrefs.Save();
        Debug.Log($"[LoginSecurityManager] ✓ Last login recorded for {username}");
    }

    /// <summary>
    /// Get last login time for username
    /// Returns formatted string like "Today at 3:45 PM" or "Yesterday at 2:30 PM"
    /// </summary>
    public string GetLastLoginInfo(string username)
    {
        string key = string.Format(LAST_LOGIN_TIME_KEY, username);
        
        if (!PlayerPrefs.HasKey(key))
            return "First login";

        long timestamp = long.Parse(PlayerPrefs.GetString(key, "0"));
        DateTime loginTime = System.DateTimeOffset.FromUnixTimeSeconds(timestamp).DateTime;
        DateTime now = System.DateTime.Now;

        // Format based on when it was
        if (loginTime.Date == now.Date)
        {
            return $"Today at {loginTime:h:mm tt}";
        }
        else if (loginTime.Date == now.AddDays(-1).Date)
        {
            return $"Yesterday at {loginTime:h:mm tt}";
        }
        else
        {
            return $"{loginTime:MMM d, yyyy 'at' h:mm tt}";
        }
    }

    /// <summary>
    /// Update last activity time (call when user interacts with the game)
    /// </summary>
    public void UpdateActivityTime()
    {
        long currentTime = System.DateTimeOffset.Now.ToUnixTimeSeconds();
        PlayerPrefs.SetString(LAST_ACTIVITY_TIME_KEY, currentTime.ToString());
    }

    /// <summary>
    /// Check if session has timed out
    /// Returns: (hasTimedOut, minutesElapsed)
    /// </summary>
    public (bool hasTimedOut, int minutesElapsed) CheckSessionTimeout()
    {
        if (!PlayerPrefs.HasKey(LAST_ACTIVITY_TIME_KEY))
        {
            UpdateActivityTime();
            return (false, 0);
        }

        long lastActivityTime = long.Parse(PlayerPrefs.GetString(LAST_ACTIVITY_TIME_KEY, "0"));
        long currentTime = System.DateTimeOffset.Now.ToUnixTimeSeconds();
        long elapsedSeconds = currentTime - lastActivityTime;
        int elapsedMinutes = (int)(elapsedSeconds / 60);

        if (elapsedMinutes >= SESSION_TIMEOUT_MINUTES)
        {
            Debug.LogWarning($"[LoginSecurityManager] ⚠ Session timeout: {elapsedMinutes} minutes idle");
            return (true, elapsedMinutes);
        }

        return (false, elapsedMinutes);
    }

    /// <summary>
    /// Reset session timeout (user is still active)
    /// </summary>
    public void ResetSessionTimeout()
    {
        UpdateActivityTime();
    }

    /// <summary>
    /// Clear all security data (call on logout)
    /// </summary>
    public void ClearSecurityData()
    {
        PlayerPrefs.DeleteKey(FAILED_ATTEMPTS_KEY);
        PlayerPrefs.DeleteKey(FAILED_ATTEMPTS_TIME_KEY);
        PlayerPrefs.DeleteKey(LAST_ACTIVITY_TIME_KEY);
        PlayerPrefs.Save();
        Debug.Log("[LoginSecurityManager] ✓ Security data cleared");
    }

    /// <summary>
    /// Get full security report for debugging
    /// </summary>
    public string GetSecurityReport()
    {
        int failedAttempts = PlayerPrefs.GetInt(FAILED_ATTEMPTS_KEY, 0);
        long lastActivityTime = long.Parse(PlayerPrefs.GetString(LAST_ACTIVITY_TIME_KEY, "0"));
        long currentTime = System.DateTimeOffset.Now.ToUnixTimeSeconds();
        long idleSeconds = currentTime - lastActivityTime;

        string report = $"[Security Report]\n" +
            $"Failed Attempts: {failedAttempts}/{MAX_FAILED_ATTEMPTS}\n" +
            $"Idle Time: {idleSeconds / 60} minutes\n" +
            $"Session Timeout: {SESSION_TIMEOUT_MINUTES} minutes";

        return report;
    }
}
