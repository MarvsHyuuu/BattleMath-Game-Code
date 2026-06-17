using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Firebase;
using Firebase.Database;

public class FirebaseAuthManager : MonoBehaviour
{
    public static FirebaseAuthManager Instance { get; private set; }

    private FirebaseManager firebaseManager;
    private DatabaseReference databaseRef;

    // Current logged-in user
    private string currentUserId = "";
    private string currentUsername = "";
    private bool isTeacher = false;

    // User data structure
    [System.Serializable]
    public class UserData
    {
        public string username;
        public string fullName;
        public string password;
        public bool isTeacher;
        public long createdAt;
    }

    // Callback delegates
    public delegate void AuthCallback(bool success, string message);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize Firebase managers
        firebaseManager = FirebaseManager.Instance;
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            try
            {
                databaseRef = FirebaseDatabase.DefaultInstance.RootReference;
                Debug.Log("[FirebaseAuthManager] ✓ Initialized with Firebase ready");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FirebaseAuthManager] ⚠ Could not initialize databaseRef in Awake: {ex.Message}");
                // databaseRef will be lazily initialized on first use
            }
        }
        else
        {
            Debug.LogWarning("[FirebaseAuthManager] Firebase not initialized yet - will lazy-load on first use");
        }

        // Load persisted session
        LoadSession();
    }

    /// <summary>
    /// Wait for Firebase to be fully initialized (handles timing issues in builds)
    /// </summary>
    private IEnumerator WaitForFirebaseInitialization()
    {
        float timeout = 3f; // Only wait 3 seconds since we'll use REST API
        float elapsed = 0f;

        while (databaseRef == null && elapsed < timeout)
        {
            if (elapsed == 0 || elapsed % 1 == 0) // Attempt every 1 second
            {
                Debug.Log($"[FirebaseAuthManager] ⏳ Attempting Firebase SDK initialization...");
                try
                {
                    databaseRef = FirebaseDatabase.DefaultInstance.RootReference;
                    if (databaseRef != null)
                    {
                        Debug.Log("[FirebaseAuthManager] ✅ Firebase SDK initialized successfully");
                        yield break;
                    }
                }
                catch (Exception ex)
                {
                    Debug.Log($"[FirebaseAuthManager] ⚠ Firebase SDK not available: {ex.Message}");
                    // SDK not available, will fall back to REST API
                }
            }

            elapsed += 0.1f;
            yield return new WaitForSeconds(0.1f);
        }

        Debug.LogWarning("[FirebaseAuthManager] ⚠ Firebase SDK unavailable, using REST API instead");
    }

    /// <summary>
    /// Sign up a new user (student or teacher)
    /// </summary>
    public void SignUp(string username, string fullName, string password, bool isTeacherAccount, AuthCallback callback)
    {
        StartCoroutine(SignUpCoroutine(username, fullName, password, isTeacherAccount, callback));
    }

    private IEnumerator SignUpCoroutine(string username, string fullName, string password, bool isTeacherAccount, AuthCallback callback)
    {
        Debug.Log($"[FirebaseAuthManager] SignUp called for: {username}");
        
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            Debug.Log("[FirebaseAuthManager] Username or password is empty");
            callback?.Invoke(false, "Username and password cannot be empty");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            Debug.Log("[FirebaseAuthManager] Full name is empty");
            callback?.Invoke(false, "Full name cannot be empty");
            yield break;
        }

        if (username.Length < 3)
        {
            Debug.Log("[FirebaseAuthManager] Username too short");
            callback?.Invoke(false, "Username must be at least 3 characters");
            yield break;
        }

        if (password.Length < 4)
        {
            Debug.Log("[FirebaseAuthManager] Password too short");
            callback?.Invoke(false, "Password must be at least 4 characters");
            yield break;
        }

        // Validate password strength
        string passwordValidation = ValidatePasswordStrength(password);
        if (!string.IsNullOrEmpty(passwordValidation))
        {
            Debug.Log($"[FirebaseAuthManager] Password validation failed: {passwordValidation}");
            callback?.Invoke(false, passwordValidation);
            yield break;
        }

        // CRITICAL: Wait for Firebase to be available (will use REST API if SDK unavailable)
        yield return StartCoroutine(WaitForFirebaseInitialization());

        Debug.Log("[FirebaseAuthManager] Checking if username exists...");
        Debug.Log($"[FirebaseAuthManager] databaseRef is: {(databaseRef != null ? "✅ Valid (SDK)" : "❌ NULL - will use REST API")}");
        
        // Perform signup logic in separate coroutine to handle try-catch
        // This will use SDK if available, REST API if not
        yield return StartCoroutine(PerformSignupCheck(username, fullName, password, isTeacherAccount, callback));
    }

    private IEnumerator PerformSignupCheck(string username, string fullName, string password, bool isTeacherAccount, AuthCallback callback)
    {
        // If Firebase SDK is available, use it. Otherwise fall back to REST API.
        if (databaseRef != null)
        {
            // Check if username already exists using SDK
            var usernameCheckTask = databaseRef.Child("users").OrderByChild("username").EqualTo(username).GetValueAsync();
            Debug.Log("[FirebaseAuthManager] GetValueAsync called successfully");
            
            // Wait for task to complete
            while (!usernameCheckTask.IsCompleted)
            {
                yield return new WaitForSeconds(0.1f);
            }

            if (usernameCheckTask.IsFaulted)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ Error checking username: " + usernameCheckTask.Exception);
                callback?.Invoke(false, "Error checking username availability");
                yield break;
            }

            Debug.Log("[FirebaseAuthManager] Username check completed. Processing...");
            
            DataSnapshot snapshot = null;
            try
            {
                snapshot = usernameCheckTask.Result;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FirebaseAuthManager] ❌ Exception getting snapshot: {ex.Message}");
                callback?.Invoke(false, $"Error: {ex.Message}");
                yield break;
            }
            
            if (snapshot == null)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ Snapshot is null!");
                callback?.Invoke(false, "Database connection error");
                yield break;
            }
            
            Debug.Log($"[FirebaseAuthManager] Username exists check: {snapshot.ChildrenCount} results");
            if (snapshot.ChildrenCount > 0)
            {
                Debug.Log("[FirebaseAuthManager] Username already exists");
                callback?.Invoke(false, "Username already exists");
                yield break;
            }

            Debug.Log("[FirebaseAuthManager] Username is available, checking full name...");
            // Username is available, check if full name is unique too
            var fullNameTask = databaseRef.Child("users").OrderByChild("fullName").EqualTo(fullName).GetValueAsync();
            
            // Wait for task to complete
            while (!fullNameTask.IsCompleted)
            {
                yield return new WaitForSeconds(0.1f);
            }

            if (fullNameTask.IsFaulted)
            {
                Debug.LogWarning("[FirebaseAuthManager] ⚠ Could not check full name uniqueness: " + fullNameTask.Exception);
                // Continue anyway - full name doesn't have to be unique
            }
            else
            {
                DataSnapshot fnSnapshot = null;
                try
                {
                    fnSnapshot = fullNameTask.Result;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[FirebaseAuthManager] ❌ Exception getting full name snapshot: {ex.Message}");
                }
                
                // STRICT: Reject if ANY account already has this full name
                if (fnSnapshot != null && fnSnapshot.ChildrenCount > 0)
                {
                    Debug.LogError($"[FirebaseAuthManager] ❌ Full name '{fullName}' is already in use by {fnSnapshot.ChildrenCount} account(s) - MUST be unique");
                    callback?.Invoke(false, "Full name already in use - please use a different full name");
                    yield break;
                }
            }
            
            Debug.Log("[FirebaseAuthManager] Creating account now...");
            // Proceed with account creation via SDK
            yield return StartCoroutine(CreateAccountCoroutine(username, fullName, password, isTeacherAccount, callback));
        }
        else
        {
            // Fall back to REST API
            Debug.Log("[FirebaseAuthManager] Using REST API for account creation (SDK unavailable)");
            
            // Check if username exists via REST
            bool usernameExists = false;
            yield return StartCoroutine(CheckUsernameExistsViaREST(username, (exists) => usernameExists = exists));
            
            if (usernameExists)
            {
                Debug.Log("[FirebaseAuthManager] Username already exists");
                callback?.Invoke(false, "Username already exists");
                yield break;
            }

            // Check if full name already exists via REST (STRICT: no duplicates allowed)
            bool fullNameExists = false;
            yield return StartCoroutine(CheckFullNameExistsViaREST(fullName, (exists) => fullNameExists = exists));
            
            if (fullNameExists)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ Full name already exists - MUST be unique");
                callback?.Invoke(false, "Full name already in use - please use a different full name");
                yield break;
            }

            Debug.Log("[FirebaseAuthManager] Username and full name are available, creating account via REST API...");
            string userId = System.Guid.NewGuid().ToString();
            yield return StartCoroutine(CreateAccountViaREST(userId, username, fullName, password, isTeacherAccount, callback));
        }
    }

    /// <summary>
    /// Create account after username validation passes
    /// </summary>
    private IEnumerator CreateAccountCoroutine(string username, string fullName, string password, bool isTeacherAccount, AuthCallback callback)
    {
        Debug.Log("[FirebaseAuthManager] CreateAccountCoroutine started");
        // Username is available, create account
        string userId = System.Guid.NewGuid().ToString();
        
        // Convert UserData to Dictionary for Firebase
        Dictionary<string, object> userData = new Dictionary<string, object>
        {
            { "username", username },
            { "fullName", fullName },
            { "password", HashPassword(password) },
            { "isTeacher", isTeacherAccount },
            { "createdAt", System.DateTimeOffset.Now.ToUnixTimeSeconds() }
        };

        Debug.Log($"[FirebaseAuthManager] Setting user data for userId: {userId}");
        
        var setTask = databaseRef.Child("users").Child(userId).SetValueAsync(userData);
        Debug.Log("[FirebaseAuthManager] SetValueAsync called successfully");
        
        // Wait for task to complete
        while (!setTask.IsCompleted)
        {
            yield return new WaitForSeconds(0.1f);
        }

        try
        {
            Debug.Log("[FirebaseAuthManager] SetValue task completed");
            if (setTask.IsFaulted)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ Error creating account: " + setTask.Exception);
                callback?.Invoke(false, "Error creating account: " + setTask.Exception);
                yield break;
            }

            if (setTask.IsCompleted)
            {
                string accountType = isTeacherAccount ? "teacher" : "student";
                Debug.Log($"[FirebaseAuthManager] ✓ Account created: {username} ({accountType}) - UserId: {userId}");
                
                currentUserId = userId;
                currentUsername = username;
                isTeacher = isTeacherAccount;
                SaveSession();
                
                // Set PlayerPrefs for compatibility
                PlayerPrefs.SetString("PlayerName", username);
                PlayerPrefs.Save();
                
                Debug.Log("[FirebaseAuthManager] Invoking callback with success=true");
                callback?.Invoke(true, "Account created successfully");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[FirebaseAuthManager] Exception during SetValueAsync: " + ex);
            callback?.Invoke(false, "Error: " + ex.Message);
        }
    }

    private void CreateAccountWithUniqueUsername(string username, string fullName, string password, bool isTeacherAccount, AuthCallback callback)
    {
        Debug.Log("[FirebaseAuthManager] CreateAccountWithUniqueUsername called");
        // Username is available, create account
        string userId = System.Guid.NewGuid().ToString();
        
        // Convert UserData to Dictionary for Firebase
        Dictionary<string, object> userData = new Dictionary<string, object>
        {
            { "username", username },
            { "fullName", fullName },
            { "password", HashPassword(password) },
            { "isTeacher", isTeacherAccount },
            { "createdAt", System.DateTimeOffset.Now.ToUnixTimeSeconds() }
        };

        Debug.Log($"[FirebaseAuthManager] Setting user data for userId: {userId}");
        try
        {
            var setTask = databaseRef.Child("users").Child(userId).SetValueAsync(userData);
            Debug.Log("[FirebaseAuthManager] SetValueAsync called successfully");
            
            setTask.ContinueWith(task =>
            {
                Debug.Log("[FirebaseAuthManager] SetValue task completed");
                if (task.IsFaulted)
                {
                    Debug.LogError("[FirebaseAuthManager] ❌ Error creating account: " + task.Exception);
                    UnityMainThreadDispatcher.Instance().Enqueue(() => callback?.Invoke(false, "Error creating account: " + task.Exception));
                    return;
                }

                if (task.IsCompleted)
                {
                    string accountType = isTeacherAccount ? "teacher" : "student";
                    Debug.Log($"[FirebaseAuthManager] ✓ Account created: {username} ({accountType}) - UserId: {userId}");
                    
                    UnityMainThreadDispatcher.Instance().Enqueue(() =>
                    {
                        currentUserId = userId;
                        currentUsername = username;
                        isTeacher = isTeacherAccount;
                        SaveSession();
                        
                        // Set PlayerPrefs for compatibility
                        PlayerPrefs.SetString("PlayerName", username);
                        PlayerPrefs.Save();
                        
                        Debug.Log("[FirebaseAuthManager] Invoking callback with success=true");
                        callback?.Invoke(true, "Account created successfully");
                    });
                }
            });
        }
        catch (Exception ex)
        {
            Debug.LogError("[FirebaseAuthManager] Exception during SetValueAsync: " + ex);
            UnityMainThreadDispatcher.Instance().Enqueue(() => callback?.Invoke(false, "Error: " + ex.Message));
        }
    }

    /// <summary>
    /// Verify database integrity - check for duplicate usernames and orphaned data
    /// Call this occasionally to audit the database
    /// </summary>
    public void VerifyDatabaseIntegrity(System.Action<bool, string> callback)
    {
        databaseRef.Child("users").GetValueAsync().ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ Error verifying database: " + task.Exception);
                callback?.Invoke(false, "Database verification failed");
                return;
            }

            if (task.IsCompleted)
            {
                DataSnapshot snapshot = task.Result;
                Dictionary<string, int> usernameCounts = new Dictionary<string, int>();
                int totalUsers = 0;
                int orphanedRecords = 0;
                List<string> duplicateUsernames = new List<string>();

                foreach (var child in snapshot.Children)
                {
                    totalUsers++;
                    var userData = child.Value as Dictionary<string, object>;

                    if (userData == null || !userData.ContainsKey("username"))
                    {
                        orphanedRecords++;
                        Debug.LogWarning($"[Integrity] ⚠ Orphaned record found: {child.Key}");
                        continue;
                    }

                    string username = userData["username"].ToString();

                    if (!usernameCounts.ContainsKey(username))
                        usernameCounts[username] = 0;

                    usernameCounts[username]++;

                    if (usernameCounts[username] > 1 && !duplicateUsernames.Contains(username))
                    {
                        duplicateUsernames.Add(username);
                    }
                }

                // Report results
                string report = $"[Database Integrity Report]\n" +
                    $"Total Users: {totalUsers}\n" +
                    $"Orphaned Records: {orphanedRecords}\n" +
                    $"Duplicate Usernames: {duplicateUsernames.Count}";

                if (duplicateUsernames.Count > 0)
                {
                    report += "\nDuplicate usernames: " + string.Join(", ", duplicateUsernames);
                    Debug.LogError(report);
                    callback?.Invoke(false, report);
                }
                else
                {
                    report += "\n✓ No duplicate usernames found";
                    Debug.Log(report);
                    callback?.Invoke(true, report);
                }
            }
        });
    }

    /// <summary>
    /// Login with username and password
    /// </summary>
    public void Login(string username, string password, AuthCallback callback)
    {
        StartCoroutine(LoginCoroutine(username, password, callback));
    }

    private IEnumerator LoginCoroutine(string username, string password, AuthCallback callback)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            callback?.Invoke(false, "Username and password cannot be empty");
            yield break;
        }

        // CRITICAL: Wait for Firebase to be available (will use REST API if SDK unavailable)
        yield return StartCoroutine(WaitForFirebaseInitialization());

        Debug.Log("[FirebaseAuthManager] Attempting login...");
        Debug.Log($"[FirebaseAuthManager] databaseRef is: {(databaseRef != null ? "✅ Valid (SDK)" : "❌ NULL - will use REST API")}");

        // Attempt login via SDK if available, or REST API if not
        if (databaseRef != null)
        {
            // Find user by username using SDK
            var loginTask = databaseRef.Child("users").OrderByChild("username").EqualTo(username).GetValueAsync();
            
            // Wait for task to complete
            while (!loginTask.IsCompleted)
            {
                yield return new WaitForSeconds(0.1f);
            }

            if (loginTask.IsFaulted)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ Error during login: " + loginTask.Exception);
                callback?.Invoke(false, "Error during login");
                yield break;
            }

            DataSnapshot snapshot = loginTask.Result;
            if (snapshot.ChildrenCount == 0)
            {
                Debug.LogWarning("[FirebaseAuthManager] ⚠ Username not found: " + username);
                callback?.Invoke(false, "Username not found");
                yield break;
            }

            // Get the first user found and handle in separate coroutine to avoid try-catch with yield
            yield return StartCoroutine(PerformLogin(snapshot, username, password, callback));
        }
        else
        {
            // Fall back to REST API for login
            Debug.Log("[FirebaseAuthManager] Using REST API for login (SDK unavailable)");
            yield return StartCoroutine(LoginViaREST(username, password, callback));
        }
    }

    private IEnumerator PerformLogin(DataSnapshot snapshot, string username, string password, AuthCallback callback)
    {
        foreach (var child in snapshot.Children)
        {
            string userId = child.Key;
            var userData = child.Value as Dictionary<string, object>;
            
            if (userData == null)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ User data is null for: " + username);
                callback?.Invoke(false, "Error reading user data");
                yield break;
            }
            
            try
            {
                string storedUsername = userData["username"].ToString();
                string storedPassword = userData["password"].ToString();
                bool storedIsTeacher = bool.Parse(userData["isTeacher"].ToString());

                // Verify password
                if (VerifyPassword(password, storedPassword))
                {
                    currentUserId = userId;
                    currentUsername = storedUsername;
                    isTeacher = storedIsTeacher;
                    SaveSession();
                    
                    // Set PlayerPrefs for compatibility
                    PlayerPrefs.SetString("PlayerName", storedUsername);
                    PlayerPrefs.Save();
                    
                    // Load progress from Firebase for this user
                    if (ProgressManager.Instance != null)
                    {
                        ProgressManager.Instance.LoadProgressFromFirebase();
                    }
                    
                    string accountType = storedIsTeacher ? "teacher" : "student";
                    Debug.Log($"[FirebaseAuthManager] ✓ Login successful: {storedUsername} ({accountType})");
                    callback?.Invoke(true, "Login successful");
                }
                else
                {
                    Debug.LogWarning($"[FirebaseAuthManager] ⚠ Invalid password for user: {username}");
                    callback?.Invoke(false, "Invalid password");
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ Error parsing user data: " + e.Message);
                callback?.Invoke(false, "Error during login");
            }
            
            yield break;
        }
    }

    /// <summary>
    /// Logout current user and clear all cached game data
    /// </summary>
    public void Logout()
    {
        // Save the current username BEFORE clearing it (needed for clearing story session keys)
        string logoutUsername = PlayerPrefs.GetString("CurrentUsername", "");
        if (string.IsNullOrEmpty(logoutUsername))
        {
            logoutUsername = PlayerPrefs.GetString("PlayerName", "");
        }
        
        currentUserId = "";
        currentUsername = "";
        isTeacher = false;
        
        // Clear session
        PlayerPrefs.DeleteKey("CurrentUserId");
        PlayerPrefs.DeleteKey("CurrentUsername");
        PlayerPrefs.DeleteKey("IsTeacher");
        
        // Clear all cached game data BEFORE saving (pass username so we can clear story keys)
        ClearAllGameCache(logoutUsername);
        
        PlayerPrefs.Save();
        
        Debug.Log("[FirebaseAuthManager] ✓ Logged out and cleared game cache");
    }

    /// <summary>
    /// Clear all locally cached game data (stars, unlocks, achievements, etc.)
    /// This prevents previous account's data from showing after logout
    /// </summary>
    private void ClearAllGameCache(string logoutUsername = "")
    {
        Debug.Log("[FirebaseAuthManager] 🧹 Starting comprehensive cache clear for logout...");
        
        // Use passed username, or try to get from PlayerPrefs
        string currentUsername = logoutUsername;
        if (string.IsNullOrEmpty(currentUsername))
        {
            currentUsername = PlayerPrefs.GetString("CurrentUsername", "");
            if (string.IsNullOrEmpty(currentUsername))
            {
                currentUsername = PlayerPrefs.GetString("PlayerName", "");
            }
        }
        
        int clearCount = 0;
        
        // Clear ALL stage-related keys (1-20 to cover all levels)
        Debug.Log("[FirebaseAuthManager]   🎯 Clearing all STARS and LEVEL PROGRESSION...");
        for (int stage = 0; stage <= 20; stage++)
        {
            // Stage stars (try all variations)
            if (PlayerPrefs.HasKey($"Stage{stage}_Stars")) { PlayerPrefs.DeleteKey($"Stage{stage}_Stars"); clearCount++; }
            if (PlayerPrefs.HasKey($"Stage{stage}_Complete")) { PlayerPrefs.DeleteKey($"Stage{stage}_Complete"); clearCount++; }
            if (PlayerPrefs.HasKey($"Stage{stage}_Stars_Lvl{stage}")) { PlayerPrefs.DeleteKey($"Stage{stage}_Stars_Lvl{stage}"); clearCount++; }
            
            // Level-specific stars (clear all 20 levels per stage)
            for (int level = 1; level <= 20; level++)
            {
                if (PlayerPrefs.HasKey($"Stage{stage}_Lvl{level}_Stars")) { PlayerPrefs.DeleteKey($"Stage{stage}_Lvl{level}_Stars"); clearCount++; }
                if (PlayerPrefs.HasKey($"Stage{stage}_lvl{level}_Stars")) { PlayerPrefs.DeleteKey($"Stage{stage}_lvl{level}_Stars"); clearCount++; }
                if (PlayerPrefs.HasKey($"Stage{level}_Stars")) { PlayerPrefs.DeleteKey($"Stage{level}_Stars"); clearCount++; }
            }
            
            // Boss stars
            if (PlayerPrefs.HasKey($"Stage{stage}_Boss_Stars")) { PlayerPrefs.DeleteKey($"Stage{stage}_Boss_Stars"); clearCount++; }
        }
        
        // Clear unlock keys (expanded range to cover all levels)
        Debug.Log("[FirebaseAuthManager]   🔓 Clearing all UNLOCKED LEVELS and STAGES...");
        for (int i = 1; i <= 25; i++)
        {
            if (PlayerPrefs.HasKey($"Unlocked_Stage{i}")) { PlayerPrefs.DeleteKey($"Unlocked_Stage{i}"); clearCount++; }
            if (PlayerPrefs.HasKey($"Unlocked_B{i}")) { PlayerPrefs.DeleteKey($"Unlocked_B{i}"); clearCount++; }
        }
        
        // Clear achievement keys (comprehensive list)
        Debug.Log("[FirebaseAuthManager]   🏆 Clearing all ACHIEVEMENTS...");
        string[] achievementIds = new string[]
        {
            "stage1_complete", "stage2_complete", "stage3_complete", "stage4_complete", "stage5_complete",
            "stage6_complete", "stage7_complete", "stage8_complete", "stage9_complete", "stage10_complete",
            "game_complete", "no_damage", "speedrun", "perfect_score", "first_win",
            "all_perfect", "boss_rush", "time_attack", "flawless", "completionist"
        };
        
        foreach (string achievementId in achievementIds)
        {
            if (PlayerPrefs.HasKey($"Achievement_{achievementId}")) 
            { 
                PlayerPrefs.DeleteKey($"Achievement_{achievementId}"); 
                clearCount++; 
            }
        }
        
        // Clear story session keys for the current account (so story plays on next login)
        if (!string.IsNullOrEmpty(currentUsername))
        {
            for (int i = 1; i <= 5; i++)
            {
                string storyKey = $"{currentUsername}_SessionStory{i}Watched";
                PlayerPrefs.DeleteKey(storyKey);
                Debug.Log($"[FirebaseAuthManager]   ✓ Cleared story key: {storyKey}");
            }
        }
        
        // Clear leaderboard cache keys (both local cache and any stored values)
        for (int i = 1; i <= 20; i++)
        {
            PlayerPrefs.DeleteKey($"LeaderboardName_Boss{i}_0");
            PlayerPrefs.DeleteKey($"LeaderboardName_Boss{i}_1");
            PlayerPrefs.DeleteKey($"LeaderboardName_Boss{i}_2");
            PlayerPrefs.DeleteKey($"LeaderboardTime_Boss{i}_0");
            PlayerPrefs.DeleteKey($"LeaderboardTime_Boss{i}_1");
            PlayerPrefs.DeleteKey($"LeaderboardTime_Boss{i}_2");
        }
        
        // Clear time trial leaderboard caches
        for (int i = 0; i <= 5; i++)
        {
            PlayerPrefs.DeleteKey($"LeaderboardName_TimeTrial_Stage{i}_0");
            PlayerPrefs.DeleteKey($"LeaderboardTime_TimeTrial_Stage{i}_0");
        }
        
        // Clear offline sync caches
        PlayerPrefs.DeleteKey("PendingScores");
        PlayerPrefs.DeleteKey("PendingAttempts");
        
        // Clear login security data (failed attempts, activity time)
        PlayerPrefs.DeleteKey("FailedLoginAttempts");
        PlayerPrefs.DeleteKey("FailedLoginAttemptsTime");
        PlayerPrefs.DeleteKey("LastActivityTime");
        
        // Clear last login time for all accounts (if there was tracking by username)
        if (!string.IsNullOrEmpty(currentUsername))
        {
            PlayerPrefs.DeleteKey($"LastLoginTime_{currentUsername}");
        }
        
        // Clear any player name/username variations
        PlayerPrefs.DeleteKey("PlayerName");
        PlayerPrefs.DeleteKey("CurrentFullName");
        
        // Clear cached questions (expanded to cover all levels)
        for (int stage = 0; stage <= 20; stage++)
        {
            for (int level = 1; level <= 20; level++)
            {
                PlayerPrefs.DeleteKey($"CachedQuestions_Stage{stage}_Lvl{level}");
                PlayerPrefs.DeleteKey($"CachedQuestionsVersion_Stage{stage}_Lvl{level}");
            }
        }
        
        // Clear any other general game progress keys
        PlayerPrefs.DeleteKey("TotalStars");
        PlayerPrefs.DeleteKey("GamesPlayed");
        PlayerPrefs.DeleteKey("HighScore");
        PlayerPrefs.DeleteKey("CurrentSessionLoginTime");
        
        PlayerPrefs.Save();
        Debug.Log($"[FirebaseAuthManager] ✅ COMPLETE: Cleared {clearCount}+ cache entries - All STARS, UNLOCKS, and ACHIEVEMENTS removed for fresh start!");
    }

    /// <summary>
    /// Change password for currently logged-in user
    /// </summary>
    public void ChangePassword(string oldPassword, string newPassword, AuthCallback callback)
    {
        if (string.IsNullOrWhiteSpace(currentUserId))
        {
            callback?.Invoke(false, "No user logged in");
            return;
        }

        // Verify old password is correct
        databaseRef.Child("users").Child(currentUserId).GetValueAsync().ContinueWith(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError("[FirebaseAuthManager] ❌ Error changing password: " + task.Exception);
                callback?.Invoke(false, "Error changing password");
                return;
            }

            if (task.IsCompleted)
            {
                DataSnapshot snapshot = task.Result;
                var userData = snapshot.Value as Dictionary<string, object>;

                if (userData == null)
                {
                    callback?.Invoke(false, "User not found");
                    return;
                }

                string storedPasswordHash = userData["password"].ToString();

                // Verify old password
                if (!VerifyPassword(oldPassword, storedPasswordHash))
                {
                    Debug.LogWarning("[FirebaseAuthManager] ⚠ Incorrect old password");
                    callback?.Invoke(false, "Current password is incorrect");
                    return;
                }

                // Old password verified, update to new password
                string newPasswordHash = HashPassword(newPassword);
                databaseRef.Child("users").Child(currentUserId).Child("password").SetValueAsync(newPasswordHash).ContinueWith(updateTask =>
                {
                    if (updateTask.IsFaulted)
                    {
                        Debug.LogError("[FirebaseAuthManager] ❌ Error updating password: " + updateTask.Exception);
                        callback?.Invoke(false, "Error updating password");
                        return;
                    }

                    if (updateTask.IsCompleted)
                    {
                        Debug.Log("[FirebaseAuthManager] ✓ Password changed successfully");
                        callback?.Invoke(true, "Password changed successfully");
                    }
                });
            }
        });
    }

    /// <summary>
    /// Get current logged-in username
    /// </summary>
    public string GetCurrentUsername()
    {
        return currentUsername;
    }

    /// <summary>
    /// Get current logged-in user's full name from database
    /// </summary>
    public void GetCurrentUserFullName(System.Action<string> callback)
    {
        if (string.IsNullOrEmpty(currentUserId))
        {
            callback?.Invoke("");
            return;
        }

        databaseRef.Child("users").Child(currentUserId).Child("fullName").GetValueAsync().ContinueWith(task =>
        {
            if (task.IsCompleted && task.Result.Value != null)
            {
                string fullName = task.Result.Value.ToString();
                callback?.Invoke(fullName);
            }
            else
            {
                callback?.Invoke(currentUsername); // Fallback to username if fullName not found
            }
        });
    }

    /// <summary>
    /// Get full name by username (queries users by username field)
    /// </summary>
    public void GetFullNameByUsername(string username, System.Action<string> callback)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            Debug.LogWarning("[FirebaseAuthManager] GetFullNameByUsername: username is empty");
            callback?.Invoke(username);
            return;
        }

        // Check if Firebase SDK is initialized
        if (databaseRef != null)
        {
            try
            {
                Debug.Log($"[FirebaseAuthManager] GetFullNameByUsername: Querying SDK for '{username}'");
                // Query users by username
                var task = databaseRef.Child("users").OrderByChild("username").EqualTo(username).GetValueAsync();
                
                task.ContinueWith(t =>
                {
                    try
                    {
                        if (t.IsCompleted && !t.IsFaulted && t.Result != null && t.Result.Exists)
                        {
                            DataSnapshot snapshot = t.Result;
                            foreach (var child in snapshot.Children)
                            {
                                var userData = child.Value as Dictionary<string, object>;
                                if (userData != null && userData.ContainsKey("fullName"))
                                {
                                    string fullName = userData["fullName"].ToString();
                                    Debug.Log($"[FirebaseAuthManager] ✓ SDK found full name for '{username}': '{fullName}'");
                                    callback?.Invoke(fullName);
                                    return;
                                }
                            }
                        }
                        
                        // Not found via SDK, return username as fallback
                        Debug.LogWarning($"[FirebaseAuthManager] ⚠ SDK: Could not find full name for '{username}', using username as fallback");
                        callback?.Invoke(username);
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[FirebaseAuthManager] ❌ Error in SDK GetFullNameByUsername callback: {ex.Message}");
                        callback?.Invoke(username);
                    }
                });
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FirebaseAuthManager] ⚠ SDK exception, falling back to REST: {ex.Message}");
                // Fall back to REST API
                StartCoroutine(GetFullNameByUsernameViaREST(username, callback));
            }
        }
        else
        {
            // Firebase SDK not available, use REST API
            Debug.Log($"[FirebaseAuthManager] GetFullNameByUsername: Firebase SDK unavailable, using REST API for '{username}'");
            StartCoroutine(GetFullNameByUsernameViaREST(username, callback));
        }
    }

    /// <summary>
    /// Get full name by username via REST API (fallback for SDK unavailable)
    /// </summary>
    public IEnumerator GetFullNameByUsernameViaREST(string username, System.Action<string> callback)
    {
        string url = $"{FIREBASE_URL}/users.json?orderBy=\"username\"&equalTo=\"{username}\"";
        
        using (UnityEngine.Networking.UnityWebRequest request = UnityEngine.Networking.UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            try
            {
                if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    string response = request.downloadHandler.text;
                    
                    // Parse JSON to find fullName
                    if (response != "null" && response != "{}")
                    {
                        // Simple JSON parsing - look for "fullName" field
                        int fullNameIndex = response.IndexOf("\"fullName\"");
                        if (fullNameIndex != -1)
                        {
                            int colonIndex = response.IndexOf(":", fullNameIndex);
                            int quoteStart = response.IndexOf("\"", colonIndex);
                            int quoteEnd = response.IndexOf("\"", quoteStart + 1);
                            
                            if (quoteStart != -1 && quoteEnd != -1 && quoteEnd > quoteStart + 1)
                            {
                                string fullName = response.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);
                                Debug.Log($"[FirebaseAuthManager] ✓ REST API found full name for '{username}': '{fullName}'");
                                callback?.Invoke(fullName);
                                yield break;
                            }
                        }
                    }
                    
                    Debug.LogWarning($"[FirebaseAuthManager] ⚠ REST API: Could not find full name for '{username}'");
                    callback?.Invoke(username);
                }
                else
                {
                    Debug.LogError($"[FirebaseAuthManager] REST API Error: {request.error}");
                    callback?.Invoke(username);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[FirebaseAuthManager] ❌ Exception in GetFullNameByUsernameViaREST: {ex.Message}");
                callback?.Invoke(username);
            }
        }
    }

    /// <summary>
    /// Get current logged-in user ID
    /// </summary>
    public string GetCurrentUserId()
    {
        return currentUserId;
    }

    /// <summary>
    /// Check if currently logged in
    /// </summary>
    public bool IsLoggedIn()
    {
        return !string.IsNullOrEmpty(currentUserId) && !string.IsNullOrEmpty(currentUsername);
    }

    /// <summary>
    /// Check if current user is teacher
    /// </summary>
    public bool IsTeacherAccount()
    {
        return isTeacher && IsLoggedIn();
    }

    /// <summary>
    /// Save session to PlayerPrefs for persistence
    /// </summary>
    private void SaveSession()
    {
        PlayerPrefs.SetString("CurrentUserId", currentUserId);
        PlayerPrefs.SetString("CurrentUsername", currentUsername);
        // Note: CurrentFullName should be set separately in LoginViaREST/CreateAccount methods
        // since we may not have it readily available in all contexts
        PlayerPrefs.SetInt("IsTeacher", isTeacher ? 1 : 0);
        PlayerPrefs.Save();
        
        Debug.Log($"[FirebaseAuthManager] 💾 Session saved: {currentUsername}");
    }

    /// <summary>
    /// Load persisted session from PlayerPrefs
    /// </summary>
    private void LoadSession()
    {
        if (PlayerPrefs.HasKey("CurrentUserId") && PlayerPrefs.HasKey("CurrentUsername"))
        {
            currentUserId = PlayerPrefs.GetString("CurrentUserId");
            currentUsername = PlayerPrefs.GetString("CurrentUsername");
            isTeacher = PlayerPrefs.GetInt("IsTeacher", 0) == 1;
            
            Debug.Log($"[FirebaseAuthManager] 📥 Session restored: {currentUsername} (ID: {currentUserId})");
            Debug.Log($"[FirebaseAuthManager] ✅ GetCurrentUsername() will return: '{GetCurrentUsername()}'");
        }
        else
        {
            Debug.Log($"[FirebaseAuthManager] ℹ No saved session found");
        }
    }

    // ============================================
    // REST API Methods (fallback when SDK unavailable)
    // ============================================

    private const string FIREBASE_URL = "https://battlemath-ed6b5-default-rtdb.asia-southeast1.firebasedatabase.app";

    private IEnumerator CheckUsernameExistsViaREST(string username, System.Action<bool> callback)
    {
        string url = $"{FIREBASE_URL}/users.json?orderBy=\"username\"&equalTo=\"{username}\"";
        
        using (UnityEngine.Networking.UnityWebRequest request = UnityEngine.Networking.UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                string response = request.downloadHandler.text;
                bool exists = !response.Contains("null") && response != "{}";
                callback?.Invoke(exists);
            }
            else
            {
                Debug.LogError($"[FirebaseAuthManager] REST API Error: {request.error}");
                callback?.Invoke(false); // Assume doesn't exist on error
            }
        }
    }

    private IEnumerator CheckFullNameExistsViaREST(string fullName, System.Action<bool> callback)
    {
        string url = $"{FIREBASE_URL}/users.json?orderBy=\"fullName\"&equalTo=\"{fullName}\"";
        
        using (UnityEngine.Networking.UnityWebRequest request = UnityEngine.Networking.UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                string response = request.downloadHandler.text;
                bool exists = !response.Contains("null") && response != "{}";
                Debug.Log($"[FirebaseAuthManager] ℹ CheckFullNameExistsViaREST: fullName='{fullName}', exists={exists}");
                callback?.Invoke(exists);
            }
            else
            {
                Debug.LogError($"[FirebaseAuthManager] REST API Error checking full name: {request.error}");
                callback?.Invoke(false); // Assume doesn't exist on error
            }
        }
    }

    private IEnumerator CreateAccountViaREST(string userId, string username, string fullName, string password, bool isTeacher, AuthCallback callback)
    {
        string url = $"{FIREBASE_URL}/users/{userId}.json";
        
        // Create a serializable user data object
        var userDataObj = new UserDataForRest
        {
            username = username,
            fullName = fullName,
            password = HashPassword(password),
            isTeacher = isTeacher,
            createdAt = System.DateTimeOffset.Now.ToUnixTimeSeconds()
        };

        string jsonData = JsonUtility.ToJson(userDataObj);
        
        using (UnityEngine.Networking.UnityWebRequest request = new UnityEngine.Networking.UnityWebRequest(url, "PUT"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                currentUserId = userId;
                currentUsername = username;
                this.isTeacher = isTeacher;
                SaveSession();
                PlayerPrefs.SetString("PlayerName", username);
                PlayerPrefs.SetString("CurrentFullName", fullName);
                PlayerPrefs.Save();
                
                Debug.Log($"[FirebaseAuthManager] ✓ Account created via REST: {username}");
                callback?.Invoke(true, "Account created successfully");
            }
            else
            {
                Debug.LogError($"[FirebaseAuthManager] REST API Error: {request.error}");
                callback?.Invoke(false, "Failed to create account");
            }
        }
    }

    private IEnumerator LoginViaREST(string username, string password, AuthCallback callback)
    {
        string url = $"{FIREBASE_URL}/users.json?orderBy=\"username\"&equalTo=\"{username}\"";
        Debug.Log($"[FirebaseAuthManager] LoginViaREST URL: {url}");
        
        using (UnityEngine.Networking.UnityWebRequest request = UnityEngine.Networking.UnityWebRequest.Get(url))
        {
            request.timeout = 10; // Increase timeout to 10 seconds
            Debug.Log($"[FirebaseAuthManager] Sending REST request to: {url}");
            yield return request.SendWebRequest();

            if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                string response = request.downloadHandler.text;
                Debug.Log($"[FirebaseAuthManager] REST response: {response}");
                
                if (response == "{}" || response.Contains("null"))
                {
                    callback?.Invoke(false, "Username not found");
                    yield break;
                }

                // Parse the response to get user data
                try
                {
                    // Response is a JSON object with user IDs as keys
                    // We need to extract the first user's data
                    string storedPassword = "";
                    string storedUsername = "";
                    bool storedIsTeacher = false;
                    string userId = "";
                    
                    // Simple JSON parsing for the stored password
                    int passwordIndex = response.IndexOf("\"password\"");
                    if (passwordIndex != -1)
                    {
                        int colonIndex = response.IndexOf(":", passwordIndex);
                        int quoteStart = response.IndexOf("\"", colonIndex);
                        int quoteEnd = response.IndexOf("\"", quoteStart + 1);
                        if (quoteStart != -1 && quoteEnd != -1)
                        {
                            storedPassword = response.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);
                        }
                    }
                    
                    // Extract userId from response JSON
                    int userIdStart = response.IndexOf("\"");
                    int userIdEnd = response.IndexOf("\"", userIdStart + 1);
                    if (userIdStart == -1 || userIdEnd == -1 || userIdStart == userIdEnd)
                    {
                        callback?.Invoke(false, "Login error: Invalid response format");
                        yield break;
                    }
                    userId = response.Substring(userIdStart + 1, userIdEnd - userIdStart - 1);

                    // Extract fullName
                    int fullNameIndex = response.IndexOf("\"fullName\"");
                    if (fullNameIndex != -1)
                    {
                        int colonIndex = response.IndexOf(":", fullNameIndex);
                        int quoteStart = response.IndexOf("\"", colonIndex);
                        int quoteEnd = response.IndexOf("\"", quoteStart + 1);
                        if (quoteStart != -1 && quoteEnd != -1)
                        {
                            storedUsername = response.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);
                        }
                    }

                    // Extract isTeacher
                    int isTeacherIndex = response.IndexOf("\"isTeacher\"");
                    if (isTeacherIndex != -1)
                    {
                        int colonIndex = response.IndexOf(":", isTeacherIndex);
                        string remainder = response.Substring(colonIndex + 1);
                        storedIsTeacher = remainder.StartsWith("true");
                    }

                    // Compare hashed passwords
                    string incomingHash = HashPassword(password);
                    Debug.Log($"[FirebaseAuthManager] Incoming hash: {incomingHash}");
                    Debug.Log($"[FirebaseAuthManager] Stored hash: {storedPassword}");
                    
                    if (!string.IsNullOrEmpty(storedPassword) && storedPassword == incomingHash)
                    {
                        Debug.Log($"[FirebaseAuthManager] ✓ Login successful via REST: {username}");
                        
                        // Save session to PlayerPrefs
                        PlayerPrefs.SetString("CurrentUserId", userId);
                        PlayerPrefs.SetString("CurrentUsername", username);
                        PlayerPrefs.SetString("CurrentFullName", storedUsername);
                        PlayerPrefs.SetInt("IsTeacher", storedIsTeacher ? 1 : 0);
                        PlayerPrefs.Save();
                        
                        Debug.Log($"[FirebaseAuthManager] ✓ Session saved - UserId: {userId}, Username: {username}");
                        
                        callback?.Invoke(true, "Login successful");
                    }
                    else
                    {
                        callback?.Invoke(false, "Invalid password");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[FirebaseAuthManager] Error parsing login response: {ex.Message}");
                    callback?.Invoke(false, "Login error");
                }
            }
            else
            {
                Debug.LogError($"[FirebaseAuthManager] REST API Error: {request.error}");
                callback?.Invoke(false, "Login failed");
            }
        }
    }

    [System.Serializable]
    private class UserDataForRest
    {
        public string username;
        public string fullName;
        public string password;
        public bool isTeacher;
        public long createdAt;
    }

    /// <summary>
    /// Simple password hashing (for basic security)
    /// In production, use proper bcrypt or similar
    /// </summary>
    private string HashPassword(string password)
    {
        // Use SHA256 for better security than Base64
        byte[] saltBytes = System.Text.Encoding.UTF8.GetBytes("BattleMathSalt2025_" + System.DateTime.Now.Year);
        byte[] passwordBytes = System.Text.Encoding.UTF8.GetBytes(password);
        
        using (var sha256 = System.Security.Cryptography.SHA256.Create())
        {
            byte[] combined = new byte[saltBytes.Length + passwordBytes.Length];
            System.Buffer.BlockCopy(saltBytes, 0, combined, 0, saltBytes.Length);
            System.Buffer.BlockCopy(passwordBytes, 0, combined, saltBytes.Length, passwordBytes.Length);
            
            byte[] hash = sha256.ComputeHash(combined);
            return System.Convert.ToBase64String(hash);
        }
    }

    /// <summary>
    /// Verify password against hash
    /// </summary>
    private bool VerifyPassword(string password, string hash)
    {
        string computedHash = HashPassword(password);
        return computedHash == hash;
    }

    /// <summary>
    /// Validate password strength requirements
    /// </summary>
    private string ValidatePasswordStrength(string password)
    {
        // Minimum length 4 characters
        if (password.Length < 4)
            return "Password must be at least 4 characters";

        // Password is strong
        return "";
    }
}
