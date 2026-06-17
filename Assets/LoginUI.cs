using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LoginUI : MonoBehaviour
{
    [Header("Input Fields")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;

    [Header("Buttons")]
    public Button loginButton;
    public Button signupButton;
    public Button forgotPasswordButton;
    public Button exitButton;

    [Header("UI Elements")]
    public TMP_Text messageText;
    public GameObject loadingPanel;

    [Header("Navigation")]
    public string signupSceneName = "Signup";
    public string mainMenuSceneName = "MainMenu";

    [Header("Panels")]
    public GameObject signupPanel;
    public GameObject loginPanel;
    public GameObject resetPanel;
    public MainMenuUI mainMenuUI;

    private FirebaseAuthManager authManager;
    private bool isLoggingIn = false;

    void Start()
    {
        // Initialize
        authManager = FirebaseAuthManager.Instance;

        if (authManager == null)
        {
            Debug.LogError("[LoginUI] ❌ FirebaseAuthManager not found!");
            ShowMessage("Error: Auth system not initialized", true);
            return;
        }

        // If login panel not assigned, find it in hierarchy
        if (loginPanel == null)
            loginPanel = gameObject;

        // Find MainMenuUI if not assigned
        if (mainMenuUI == null)
            mainMenuUI = GetComponentInParent<MainMenuUI>();
        
        // If still not found, search in scene
        if (mainMenuUI == null)
            mainMenuUI = FindObjectOfType<MainMenuUI>();
        // Setup UI
        SetupUI();
    }

    void SetupUI()
    {
        // Find resetPanel if not assigned
        if (resetPanel == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
                resetPanel = canvas.transform.Find("PasswordResetPanel")?.gameObject;
        }

        // Clear fields
        if (usernameInput != null)
            usernameInput.text = "";
        if (passwordInput != null)
            passwordInput.text = "";

        ShowMessage("", false);
        HideLoading();

        // Setup buttons
        if (loginButton != null)
            loginButton.onClick.AddListener(OnLoginPressed);
        if (signupButton != null)
            signupButton.onClick.AddListener(OnSignupPressed);
        if (forgotPasswordButton != null)
            forgotPasswordButton.onClick.AddListener(OnForgotPasswordPressed);
        if (exitButton != null)
            exitButton.onClick.AddListener(OnExitPressed);

        // Allow Enter key to login
        if (passwordInput != null)
        {
            passwordInput.onSubmit.AddListener((value) =>
            {
                if (!isLoggingIn)
                    OnLoginPressed();
            });
        }

        Debug.Log("[LoginUI] ✓ UI Setup Complete");
    }

    void OnLoginPressed()
    {
        if (isLoggingIn) return;

        string username = usernameInput != null ? usernameInput.text.Trim() : "";
        string password = passwordInput != null ? passwordInput.text : "";

        if (string.IsNullOrWhiteSpace(username))
        {
            ShowMessage("⚠️ Please enter username", true);
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ShowMessage("⚠️ Please enter password", true);
            return;
        }

        // Check if account is locked due to failed attempts
        var (isLocked, remainingMinutes) = LoginSecurityManager.Instance.CheckLoginLockout();
        if (isLocked)
        {
            ShowMessage($"⚠️ Too many failed attempts!\nPlease try again in {remainingMinutes} minute(s)", true);
            return;
        }

        // Disable buttons and show loading
        isLoggingIn = true;
        loginButton.interactable = false;
        signupButton.interactable = false;
        ShowLoading();
        ShowMessage("Logging in...", false);

        Debug.Log($"[LoginUI] Attempting login for: {username}");

        // Attempt login
        authManager.Login(username, password, (success, message) =>
        {
            Debug.Log($"[LoginUI] Login callback received - Success: {success}, Message: {message}");
            
            isLoggingIn = false;
            loginButton.interactable = true;
            signupButton.interactable = true;
            HideLoading();

            if (success)
            {
                Debug.Log($"[LoginUI] ✓ Login successful!");
                
                // Record successful login
                LoginSecurityManager.Instance.ResetFailedAttempts();
                LoginSecurityManager.Instance.RecordLastLogin(username);
                LoginSecurityManager.Instance.ResetSessionTimeout();
                
                ShowMessage($"✓ Welcome {username}!", false);
                
                // Hide login panel and show main menu after brief delay
                StartCoroutine(ReturnToMainMenu(1f));
            }
            else
            {
                Debug.LogWarning($"[LoginUI] ❌ Login failed: {message}");
                Debug.Log("[LoginUI] === ENTERING ERROR HANDLING BLOCK ===");
                
                // Record failed login attempt
                LoginSecurityManager.Instance.RecordFailedLoginAttempt();
                
                Debug.Log($"[LoginUI] Building error message for: {message}");
                
                // Provide more helpful error messages
                string displayMessage = message;
                
                // Check the error message and provide user-friendly warnings
                if (message.Contains("Username not found") || message.Contains("not found"))
                {
                    displayMessage = $"❌ USERNAME NOT FOUND\n\nUsername '{username}' does not exist in the system.\n\nPlease check the spelling or create a new account.";
                    Debug.Log("[LoginUI] Set message: USERNAME NOT FOUND");
                }
                else if (message.Contains("Invalid password") || (message.Contains("password") && !message.Contains("empty")))
                {
                    displayMessage = $"❌ INCORRECT PASSWORD\n\nThe password you entered is wrong.\n\nPlease try again or use 'Forgot Password?' to reset.";
                    Debug.Log("[LoginUI] Set message: INCORRECT PASSWORD");
                }
                else if (message.Contains("cannot be empty"))
                {
                    displayMessage = $"❌ Missing Information\n\n{message}";
                    Debug.Log("[LoginUI] Set message: MISSING INFORMATION");
                }
                else
                {
                    // Generic error fallback
                    displayMessage = $"❌ Login Failed\n\n{message}";
                    Debug.Log("[LoginUI] Set message: GENERIC ERROR");
                }
                
                Debug.Log($"[LoginUI] About to display message. messageText is null: {messageText == null}");
                Debug.Log($"[LoginUI] Displaying error message: {displayMessage}");
                ShowMessage(displayMessage, true);
                Debug.Log($"[LoginUI] After ShowMessage call");
            }
        });

        // Add 10-second timeout for login response
        StartCoroutine(LoginTimeoutCheck());
    }

    // Timeout check for login - if no response after 5 seconds, show warning
    IEnumerator LoginTimeoutCheck()
    {
        float startTime = Time.time;
        yield return new WaitForSeconds(5f);
        
        // Only show timeout if login is still in progress
        if (isLoggingIn)
        {
            Debug.LogWarning("[LoginUI] ⚠ Login timeout - no response from server after 5 seconds");
            isLoggingIn = false;
            loginButton.interactable = true;
            signupButton.interactable = true;
            HideLoading();
            ShowMessage("⚠ Server not responding.\n\nPlease check your internet connection and try again.", true);
        }
    }

    void OnSignupPressed()
    {
        Debug.Log("[LoginUI] Going to signup panel");
        if (loginPanel != null)
            loginPanel.SetActive(false);
        if (signupPanel != null)
            signupPanel.SetActive(true);
    }

    void OnForgotPasswordPressed()
    {
        Debug.Log("[LoginUI] Going to password reset panel");
        if (loginPanel != null)
            loginPanel.SetActive(false);
        if (resetPanel != null)
            resetPanel.SetActive(true);
    }

    void OnExitPressed()
    {
        Debug.Log("[LoginUI] Returning to main menu");
        if (loginPanel != null)
            loginPanel.SetActive(false);
    }

    public void ShowLoginPanel()
    {
        if (loginPanel != null)
            loginPanel.SetActive(true);
        usernameInput.text = "";
        passwordInput.text = "";
        ShowMessage("", false);
        HideLoading();
    }

    public void HideLoginPanel()
    {
        if (loginPanel != null)
            loginPanel.SetActive(false);
    }

    void ShowMessage(string message, bool isError)
    {
        Debug.Log($"[LoginUI] === ShowMessage called === Message: {message}, isError: {isError}");
        
        // Auto-find messageText if not assigned
        if (messageText == null)
        {
            Debug.Log("[LoginUI] messageText is null, attempting to find it...");
            messageText = GetComponentInChildren<TMP_Text>();
            if (messageText == null)
            {
                Debug.LogWarning("[LoginUI] ⚠ messageText not found! Message won't display: " + message);
                return;
            }
            Debug.Log("[LoginUI] ✓ messageText found via GetComponentInChildren");
        }

        Debug.Log("[LoginUI] Setting messageText.text = " + message);
        messageText.text = message;
        
        Debug.Log($"[LoginUI] Setting color isError={isError}");
        messageText.color = isError ? new Color(1f, 0.2f, 0.2f, 1f) : new Color(0.2f, 0.8f, 0.2f, 1f); // Better red/green
        
        Debug.Log($"[LoginUI] Setting gameObject.SetActive(!string.IsNullOrEmpty(message))");
        messageText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        
        Debug.Log($"[LoginUI] ✓ ShowMessage complete. Text visible: {!string.IsNullOrEmpty(message)}");
        Debug.Log($"[LoginUI] Message: {message}");
    }

    void ShowLoading()
    {
        if (loadingPanel != null)
            loadingPanel.SetActive(true);
    }

    void HideLoading()
    {
        if (loadingPanel != null)
            loadingPanel.SetActive(false);
    }

    IEnumerator ReturnToMainMenu(float delay)
    {
        yield return new WaitForSeconds(delay);
        Debug.Log("[LoginUI] Loading main menu scene: " + mainMenuSceneName);
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
