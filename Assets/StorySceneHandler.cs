using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Story Scene Handler - Works with Story1-5, shows each ONCE per session
/// Attach this script to each story scene (Story1, Story2, Story3, Story4, Story5)
/// IMPORTANT: Scene name MUST be exactly "Story1", "Story2", etc. to auto-detect which story is playing
/// </summary>
public class StorySceneHandler : MonoBehaviour
{
    [Header("Story Settings")]
    [SerializeField] private int storyNumber = 0;  // 0 = auto-detect from scene name, 1-5 = manual override
    [SerializeField] private string nextSceneName = "selectstage"; // Where to go after story
    [SerializeField] private float storyDurationSeconds = 45f; // Approximate: ~9 sentences × 5 sec each = 45 sec (adjust based on actual content)

    [Header("Skip Button (optional)")]
    [SerializeField] private UnityEngine.UI.Button skipButton;

    private const string SESSION_LOGIN_TIME_KEY = "SessionLoginTime";
    private string SESSION_STORY_KEY;  // Will be set after storyNumber is determined
    private int detectedStoryNumber = 0;
    private string currentPlayerName = "";

    private void Start()
    {
        // Get current player name for account-specific story flags
        currentPlayerName = PlayerPrefs.GetString("CurrentUsername", "");
        if (string.IsNullOrEmpty(currentPlayerName))
            currentPlayerName = PlayerPrefs.GetString("PlayerName", "Unknown");

        // Auto-detect story number from scene name if not manually set
        if (storyNumber <= 0)
        {
            string sceneName = SceneManager.GetActiveScene().name;
            Debug.Log($"[StorySceneHandler] Auto-detecting story number from scene name: {sceneName}");
            
            if (sceneName.StartsWith("Story"))
            {
                string numberStr = sceneName.Substring(5);  // Extract number after "Story"
                if (int.TryParse(numberStr, out int parsedNumber) && parsedNumber >= 1 && parsedNumber <= 5)
                {
                    detectedStoryNumber = parsedNumber;
                    Debug.Log($"[StorySceneHandler] ✓ Auto-detected Story {detectedStoryNumber}");
                }
                else
                {
                    Debug.LogError($"[StorySceneHandler] ❌ Could not parse story number from '{sceneName}'. Using fallback storyNumber={storyNumber}");
                    detectedStoryNumber = Mathf.Max(storyNumber, 1);
                }
            }
            else
            {
                Debug.LogWarning($"[StorySceneHandler] Scene '{sceneName}' doesn't match 'StoryX' pattern. Using fallback storyNumber={storyNumber}");
                detectedStoryNumber = Mathf.Max(storyNumber, 1);
            }
        }
        else
        {
            detectedStoryNumber = storyNumber;
            Debug.Log($"[StorySceneHandler] Using manually set storyNumber: {detectedStoryNumber}");
        }

        // Include player name for account-specific flags: "Carl_SessionStory1Watched"
        SESSION_STORY_KEY = $"{currentPlayerName}_SessionStory{detectedStoryNumber}Watched";
        Debug.Log($"[StorySceneHandler] Story{detectedStoryNumber} scene started - Player: {currentPlayerName} - using key: {SESSION_STORY_KEY}");

        // Initialize session (reset all story flags if new day)
        InitializeSession();

        // Check if THIS story should be skipped BEFORE marking as watched (in case of reload)
        if (ShouldSkipStory())
        {
            Debug.Log($"[StorySceneHandler] ⏭️ SKIPPING Story{detectedStoryNumber} - Already watched today. Going to {nextSceneName}");
            SkipToNextScene();
            return;
        }

        // Mark this story as watched AFTER confirming it should play
        PlayerPrefs.SetInt(SESSION_STORY_KEY, 1);
        PlayerPrefs.Save();
        Debug.Log($"[StorySceneHandler] ✅ MARKED AS WATCHED: {SESSION_STORY_KEY} = 1 (Account: {currentPlayerName})");

        Debug.Log($"[StorySceneHandler] ▶️ Playing Story{detectedStoryNumber} normally");

        // Story will play - set up auto-advance timer
        Invoke(nameof(OnStoryComplete), storyDurationSeconds);

        // Optional: Add skip button listener
        if (skipButton != null)
        {
            skipButton.onClick.AddListener(OnSkipButtonClicked);
            Debug.Log($"[StorySceneHandler] ✅ Skip button listener attached for Story{detectedStoryNumber}");
        }
    }

    private void InitializeSession()
    {
        // Check if this is a new day/session
        string currentDate = System.DateTime.Now.ToString("yyyy-MM-dd");
        // Use account-specific session key: "Carl_SessionLoginTime"
        string sessionTimeKey = $"{currentPlayerName}_SessionLoginTime";
        string lastLoginDate = PlayerPrefs.GetString(sessionTimeKey, "");

        if (lastLoginDate != currentDate)
        {
            // New day for THIS player - reset all story flags for this account
            Debug.Log($"[StorySceneHandler] 📅 NEW DAY DETECTED for {currentPlayerName} - Resetting story flags");
            for (int i = 1; i <= 5; i++)
            {
                string keyToDelete = $"{currentPlayerName}_SessionStory{i}Watched";
                PlayerPrefs.DeleteKey(keyToDelete);
                Debug.Log($"[StorySceneHandler]   ✓ Cleared {keyToDelete}");
            }
            PlayerPrefs.SetString(sessionTimeKey, currentDate);
            PlayerPrefs.Save();
            Debug.Log("[StorySceneHandler] ✅ All story flags reset for new day");
        }
        else
        {
            Debug.Log($"[StorySceneHandler] 🔄 SAME DAY for {currentPlayerName} - Story flags preserved");
        }
    }

    private bool ShouldSkipStory()
    {
        // Check if THIS story was already watched this session
        int storyFlag = PlayerPrefs.GetInt(SESSION_STORY_KEY, 0);
        
        Debug.Log($"[StorySceneHandler] Checking {SESSION_STORY_KEY}: {storyFlag}");
        
        if (storyFlag == 1)
        {
            Debug.Log($"[StorySceneHandler] Story{detectedStoryNumber} flag is 1 - already watched today");
            return true;
        }

        Debug.Log($"[StorySceneHandler] Story{detectedStoryNumber} flag is 0 - should play");
        return false;
    }

    private void OnStoryComplete()
    {
        Debug.Log($"[StorySceneHandler] 🎬 Story{detectedStoryNumber} completed naturally");
        MarkStoryAsWatched();
        SkipToNextScene();
    }

    private void OnSkipButtonClicked()
    {
        Debug.Log($"[StorySceneHandler] ⏭️ Skip button clicked by player on Story{detectedStoryNumber}");
        MarkStoryAsWatched();
        SkipToNextScene();
    }

    private void MarkStoryAsWatched()
    {
        // Mark THIS story as watched so it won't play again today
        PlayerPrefs.SetInt(SESSION_STORY_KEY, 1);
        PlayerPrefs.Save();
        Debug.Log($"[StorySceneHandler] ✅ Story{detectedStoryNumber} marked as watched with key: {SESSION_STORY_KEY}");
        
        // Verify it was saved
        int verifyFlag = PlayerPrefs.GetInt(SESSION_STORY_KEY, -1);
        Debug.Log($"[StorySceneHandler] ✓ Verification: {SESSION_STORY_KEY} = {verifyFlag}");
    }

    private void SkipToNextScene()
    {
        Debug.Log($"[StorySceneHandler] Loading next scene: {nextSceneName}");
        SceneManager.LoadScene(nextSceneName);
    }
}

