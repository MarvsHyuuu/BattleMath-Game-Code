using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Play Button Handler - Shows story once per session, then skips to stage select on subsequent plays
/// Attach this script to the Play button in the Main Menu scene
/// </summary>
public class PlayButtonHandler : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string storySceneName = "Story1";
    [SerializeField] private string stageSelectSceneName = "selectstage";

    private const string SESSION_LOGIN_TIME_KEY = "SessionLoginTime";
    private const string SESSION_STORY_BASE_KEY = "SessionStory";  // Will become SessionStory1Watched, SessionStory2Watched, etc.
    private const int STORY_NUMBER = 1;  // Which story to load (Story1)

    private string SESSION_STORY_KEY => $"{SESSION_STORY_BASE_KEY}{STORY_NUMBER}Watched";  // Match StorySceneHandler pattern

    private void Start()
    {
        // Initialize session when button is first loaded
        InitializeSession();

        // Get the button component
        Button playButton = GetComponent<Button>();
        if (playButton == null)
        {
            Debug.LogError("[PlayButtonHandler] ❌ Button component not found! Please attach this script to a Button GameObject");
            return;
        }

        // FORCE: Clear ALL existing listeners first
        Debug.Log("[PlayButtonHandler] 🧹 Clearing all existing button listeners...");
        playButton.onClick.RemoveAllListeners();

        // Add ONLY our listener
        playButton.onClick.AddListener(OnPlayButtonClicked);
        Debug.Log("[PlayButtonHandler] ✅ Play button listener attached (all others removed)");

        // Log initial state
        LogSessionState();
    }

    private void InitializeSession()
    {
        // Check if this is a new session (by checking login date)
        string currentDate = System.DateTime.Now.ToString("yyyy-MM-dd");
        string lastLoginDate = PlayerPrefs.GetString(SESSION_LOGIN_TIME_KEY, "");

        Debug.Log($"[PlayButtonHandler] 📅 Session check - Today: {currentDate}, Last login: {lastLoginDate}");

        if (lastLoginDate != currentDate)
        {
            // New day/session - reset all story flags (Story1-5)
            Debug.Log("[PlayButtonHandler] 📅 NEW SESSION DETECTED - Resetting all story flags");
            for (int i = 1; i <= 5; i++)
            {
                PlayerPrefs.DeleteKey($"SessionStory{i}Watched");
            }
            PlayerPrefs.SetString(SESSION_LOGIN_TIME_KEY, currentDate);
            PlayerPrefs.Save();
            Debug.Log("[PlayButtonHandler] ✅ Story flags reset for new session");
        }
        else
        {
            Debug.Log("[PlayButtonHandler] 🔄 SAME SESSION - Story flags preserved");
        }
    }

    private void OnPlayButtonClicked()
    {
        Debug.Log("[PlayButtonHandler] 🎮 PLAY BUTTON CLICKED");

        // Check if story has been watched this session
        int storyFlag = PlayerPrefs.GetInt(SESSION_STORY_KEY, 0);
        Debug.Log($"[PlayButtonHandler] 📊 Checking story flag: {SESSION_STORY_KEY} = {storyFlag}");

        if (storyFlag == 0)
        {
            // Story NOT watched yet - SHOW IT
            Debug.Log("[PlayButtonHandler] ▶️ SHOWING STORY (First time this session)");
            PlayerPrefs.SetInt(SESSION_STORY_KEY, 1);  // Mark as watched
            PlayerPrefs.Save();
            Debug.Log($"[PlayButtonHandler] ✓ Pre-marked story as watched for next time");
            SceneManager.LoadScene(storySceneName);
        }
        else
        {
            // Story already watched - SKIP IT
            Debug.Log("[PlayButtonHandler] ⏭️ SKIPPING STORY (Already watched) → Going to Stage Select");
            SceneManager.LoadScene(stageSelectSceneName);
        }
    }

    private void LogSessionState()
    {
        string currentDate = System.DateTime.Now.ToString("yyyy-MM-dd");
        string lastLogin = PlayerPrefs.GetString(SESSION_LOGIN_TIME_KEY, "Never");
        int storyFlag = PlayerPrefs.GetInt(SESSION_STORY_KEY, 0);

        Debug.Log($"[PlayButtonHandler] 📊 SESSION STATE:");
        Debug.Log($"  - Today's date: {currentDate}");
        Debug.Log($"  - Last login: {lastLogin}");
        Debug.Log($"  - Story {STORY_NUMBER} watched this session: {(storyFlag == 1 ? "YES" : "NO")}");
    }

    /// <summary>
    /// CONTEXT MENU: Use this to force reset the button if it's still not responding
    /// Right-click the object with this script and select "Reset Play Button"
    /// </summary>
    [ContextMenu("Reset Play Button")]
    public void ForceResetButton()
    {
        Debug.Log("[PlayButtonHandler] 🔧 FORCE RESET - Clearing and re-attaching listener");
        Button playButton = GetComponent<Button>();
        if (playButton != null)
        {
            playButton.onClick.RemoveAllListeners();
            playButton.onClick.AddListener(OnPlayButtonClicked);
            Debug.Log("[PlayButtonHandler] ✅ Button forcefully reset and ready!");
        }
    }
}
