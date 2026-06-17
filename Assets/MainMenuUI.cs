using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    [Header("Buttons")]
    public Button playButton;
    public Button leaderboardButton;
    public Button settingsButton;
    public Button logoutButton;
    public Button loginSignupButton;

    [Header("Display")]
    public TextMeshProUGUI welcomeText;
    public TextMeshProUGUI userTypeText;

    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject signupPanel;
    public GameObject mainMenuPanel;

    [Header("Navigation")]
    public string storySceneName = "Story1";
    public string loginSceneName = "Login";

    private FirebaseAuthManager authManager;
    private LoginUI loginUI;
    private SignupUI signupUI;

    void Start()
    {
        Debug.Log("[MainMenuUI] ⚙️ START CALLED");
        
        // Wait a frame for FirebaseAuthManager to initialize
        StartCoroutine(InitializeDelayed());
    }

    private System.Collections.IEnumerator InitializeDelayed()
    {
        // Wait for Firebase to initialize
        int retries = 0;
        while (FirebaseAuthManager.Instance == null && retries < 50)
        {
            yield return new WaitForSeconds(0.1f);
            retries++;
        }

        // If still null, try to create it
        if (FirebaseAuthManager.Instance == null)
        {
            Debug.Log("[MainMenuUI] Creating FirebaseAuthManager instance...");
            GameObject authManagerObj = new GameObject("FirebaseAuthManager");
            authManagerObj.AddComponent<FirebaseAuthManager>();
            yield return new WaitForSeconds(0.5f);
        }

        // Initialize
        authManager = FirebaseAuthManager.Instance;
        Debug.Log($"[MainMenuUI] FirebaseAuthManager: {(authManager != null ? "✅ Found" : "❌ NULL")}");

        if (authManager == null)
        {
            Debug.LogError("[MainMenuUI] ❌ FirebaseAuthManager failed to initialize!");
            yield break;
        }

        Debug.Log($"[MainMenuUI] loginPanel assigned: {(loginPanel != null ? "✅" : "❌")}, signupPanel assigned: {(signupPanel != null ? "✅" : "❌")}");

        // If panels not assigned, try to find them in the scene (they may be created dynamically)
        if (loginPanel == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
                loginPanel = canvas.transform.Find("LoginPanel")?.gameObject;
        }
        if (signupPanel == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
                signupPanel = canvas.transform.Find("SignupPanel")?.gameObject;
        }

        Debug.Log($"[MainMenuUI] After search - loginPanel: {(loginPanel != null ? "✅" : "❌")}, signupPanel: {(signupPanel != null ? "✅" : "❌")}");

        // Wait for panels to be created by MainMenuAutoSetup (if not found yet)
        retries = 0;
        while ((loginPanel == null || signupPanel == null) && retries < 100)
        {
            yield return new WaitForSeconds(0.05f);
            
            if (loginPanel == null)
            {
                Canvas canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                    loginPanel = canvas.transform.Find("LoginPanel")?.gameObject;
            }
            if (signupPanel == null)
            {
                Canvas canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                    signupPanel = canvas.transform.Find("SignupPanel")?.gameObject;
            }
            
            retries++;
        }

        Debug.Log($"[MainMenuUI] After waiting - loginPanel: {(loginPanel != null ? "✅" : "❌")}, signupPanel: {(signupPanel != null ? "✅" : "❌")}");

        // Get UI components
        if (loginUI == null && loginPanel != null)
            loginUI = loginPanel.GetComponent<LoginUI>();
        if (signupUI == null && signupPanel != null)
            signupUI = signupPanel.GetComponent<SignupUI>();

        // If panels still not found, it's okay - they may be created dynamically
        if (loginPanel == null || signupPanel == null)
        {
            Debug.LogWarning("[MainMenuUI] ⚠ Panels not found yet, will continue anyway");
        }

        Debug.Log("[MainMenuUI] ✅ Both panels found, hiding all...");
        
        // Hide all panels initially (with null checks)
        if (loginPanel != null)
            loginPanel.SetActive(false);
        if (signupPanel != null)
            signupPanel.SetActive(false);
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        // If not logged in, show login panel
        bool isLoggedIn = authManager.IsLoggedIn();
        Debug.Log($"[MainMenuUI] User IsLoggedIn: {isLoggedIn}");
        
        if (!isLoggedIn)
        {
            Debug.Log("[MainMenuUI] ✅ Not logged in, SHOWING LOGIN PANEL");
            if (loginPanel != null)
                loginPanel.SetActive(true);
        }
        else
        {
            Debug.Log("[MainMenuUI] User already logged in, showing main menu");
            // User is logged in, show main menu
            if (mainMenuPanel != null)
                mainMenuPanel.SetActive(true);
            SetupUI();
        }
    }

    void SetupUI()
    {
        // Display welcome message
        string username = authManager.GetCurrentUsername();
        bool isTeacher = authManager.IsTeacherAccount();

        if (welcomeText != null)
            welcomeText.text = $"Welcome, {username}!";

        if (userTypeText != null)
            userTypeText.text = isTeacher ? "Teacher Account" : "Student Account";

        // Setup buttons
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayPressed);

        if (leaderboardButton != null)
            leaderboardButton.onClick.AddListener(OnLeaderboardPressed);

        if (settingsButton != null)
            settingsButton.onClick.AddListener(OnSettingsPressed);

        if (logoutButton != null)
            logoutButton.onClick.AddListener(OnLogoutPressed);

        Debug.Log("[MainMenuUI] Setup Complete");
    }

    void OnPlayPressed()
    {
        Debug.Log("[MainMenuUI] Starting game...");
        SceneManager.LoadScene(storySceneName);
    }

    void OnLeaderboardPressed()
    {
        Debug.Log("[MainMenuUI] Opening leaderboard");
        // TODO: Implement leaderboard UI
    }

    void OnSettingsPressed()
    {
        Debug.Log("[MainMenuUI] Opening settings");
        // TODO: Implement settings UI
    }

    void OnLogoutPressed()
    {
        Debug.Log("[MainMenuUI] Logging out...");
        authManager.Logout();
        ShowLoginPanel();
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);
    }

    public void ShowLoginPanel()
    {
        Debug.Log("[MainMenuUI] Showing login panel");
        if (loginUI != null)
            loginUI.ShowLoginPanel();
        else if (loginPanel != null)
            loginPanel.SetActive(true);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);
    }

    public void OnLoginSignupClicked()
    {
        Debug.Log("[MainMenuUI] Opening login/signup");
        ShowLoginPanel();
    }

    public void RefreshMainMenu()
    {
        Debug.Log("[MainMenuUI] Refreshing after login");
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);
        if (loginPanel != null)
            loginPanel.SetActive(false);
        if (signupPanel != null)
            signupPanel.SetActive(false);
        
        // Update display with new user info
        SetupUI();
    }
}
