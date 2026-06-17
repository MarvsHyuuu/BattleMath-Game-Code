using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SignupUI : MonoBehaviour
{
    [Header("Input Fields")]
    public TMP_InputField usernameInput;
    public TMP_InputField fullNameInput;
    public TMP_InputField passwordInput;
    public TMP_InputField confirmPasswordInput;

    [Header("Buttons")]
    public Button signupButton;
    public Button backButton;

    [Header("UI Elements")]
    public TMP_Text messageText;

    [Header("Navigation")]
    public string loginSceneName = "Login";
    public string mainMenuSceneName = "MainMenu";

    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject signupPanel;
    public MainMenuUI mainMenuUI;

    private FirebaseAuthManager authManager;
    private bool isSigningUp = false;

    void Start()
    {
        // Initialize UnityMainThreadDispatcher first (needed for Firebase callbacks from background threads)
        UnityMainThreadDispatcher.Instance();
        
        // Initialize
        authManager = FirebaseAuthManager.Instance;

        if (authManager == null)
        {
            Debug.LogError("[SignupUI] ❌ FirebaseAuthManager not found!");
            ShowMessage("Error: Auth system not initialized", true);
            return;
        }

        // If signup panel not assigned, find it in hierarchy
        if (signupPanel == null)
            signupPanel = gameObject;

        // Find login panel
        if (loginPanel == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
                loginPanel = canvas.transform.Find("LoginPanel")?.gameObject;
        }

        // Find MainMenuUI if not assigned
        if (mainMenuUI == null)
            mainMenuUI = GetComponentInParent<MainMenuUI>();
        
        // If still not found, search in scene
        if (mainMenuUI == null)
            mainMenuUI = FindObjectOfType<MainMenuUI>();

        Debug.Log($"[SignupUI] Setup: signupPanel={signupPanel != null}, loginPanel={loginPanel != null}");

        // Setup UI
        SetupUI();
    }

    void SetupUI()
    {
        // Clear fields
        if (usernameInput != null)
            usernameInput.text = "";
        if (fullNameInput != null)
            fullNameInput.text = "";
        if (passwordInput != null)
            passwordInput.text = "";
        if (confirmPasswordInput != null)
            confirmPasswordInput.text = "";

        ShowMessage("", false);

        // Setup buttons
        if (signupButton != null)
        {
            signupButton.onClick.RemoveAllListeners();
            signupButton.onClick.AddListener(OnSignupPressed);
        }
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(OnBackPressed);
        }

        // Allow Enter key to signup
        if (confirmPasswordInput != null)
        {
            confirmPasswordInput.onSubmit.AddListener((value) => OnSignupPressed());
        }

        Debug.Log("[SignupUI] ✓ UI Setup Complete");
    }

    void OnSignupPressed()
    {
        if (isSigningUp) return;

        string username = usernameInput != null ? usernameInput.text.Trim() : "";
        string fullName = fullNameInput != null ? fullNameInput.text.Trim() : "";
        string password = passwordInput != null ? passwordInput.text : "";
        string confirmPassword = confirmPasswordInput != null ? confirmPasswordInput.text : "";

        // Validation
        if (string.IsNullOrWhiteSpace(username))
        {
            ShowMessage("⚠️ Please enter username", true);
            return;
        }

        if (username.Length < 3)
        {
            ShowMessage("⚠️ Username must be at least 3 characters", true);
            return;
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            ShowMessage("⚠️ Please enter full name", true);
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ShowMessage("⚠️ Please enter password", true);
            return;
        }

        if (password.Length < 4)
        {
            ShowMessage("⚠️ Password must be at least 4 characters", true);
            return;
        }

        if (password != confirmPassword)
        {
            ShowMessage("⚠️ Passwords do not match", true);
            return;
        }

        // Disable buttons
        isSigningUp = true;
        signupButton.interactable = false;
        backButton.interactable = false;
        ShowMessage("Creating account...", false);

        Debug.Log($"[SignupUI] Attempting signup for: {username} - {fullName}");
        Debug.Log($"[SignupUI] Auth manager ready: {authManager != null}");

        // Attempt signup (students only)
        authManager.SignUp(username, fullName, password, false, (success, message) =>
        {
            Debug.Log($"[SignupUI] Callback received! Success: {success}, Message: {message}");
            
            // Build status message based on Firebase result
            string statusMessage = "";
            bool isError = false;
            
            if (success)
            {
                statusMessage = $"[ACCOUNT CREATED]\n\nWelcome {username}!";
                isError = false;
                Debug.Log("[SignupUI] ✓ Signup successful!");
            }
            else
            {
                isError = true;
                // Show specific error based on Firebase response
                if (message.Contains("already exists"))
                {
                    statusMessage = $"⚠ Username '{username}' already exists!\n\nPlease choose a different username.";
                }
                else if (message.Contains("Full name") || message.Contains("already in use"))
                {
                    statusMessage = $"⚠ Full name '{fullName}' already exists!\n\nPlease use your actual full name.";
                }
                else if (message.Contains("Password"))
                {
                    statusMessage = $"⚠ {message}";
                }
                else
                {
                    statusMessage = $"⚠ Error: {message}";
                }
                Debug.Log($"[SignupUI] Error message: {statusMessage}");
            }
            
            // Use StartCoroutine to run on main thread
            StartCoroutine(HandleSignupResult(success, statusMessage, isError, username));
        });
    }
    
    IEnumerator HandleSignupResult(bool success, string message, bool isError, string username)
    {
        yield return null; // Wait one frame to ensure main thread
        
        isSigningUp = false;
        signupButton.interactable = true;
        backButton.interactable = true;
        
        // Show result message
        ShowMessage(message, isError);
        Debug.Log($"[SignupUI] Message displayed: {message}");
        
        if (success)
        {
            // Return to login after delay
            yield return new WaitForSeconds(2f);
            
            // Execute back button logic to return to login
            OnBackPressed();
            
            Debug.Log("[SignupUI] Returned to login panel");
        }
        else
        {
            // Keep error message visible for user to read
            Debug.Log("[SignupUI] Error displayed, waiting for user action");
        }
    }

    IEnumerator ReturnToLoginPanel(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (signupPanel != null)
            signupPanel.SetActive(false);
        if (loginPanel != null)
            loginPanel.SetActive(true);
    }

    void OnBackPressed()
    {
        Debug.Log("[SignupUI] Going back to MainMenu");
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void ShowSignupPanel()
    {
        if (signupPanel != null)
            signupPanel.SetActive(true);
        usernameInput.text = "";
        fullNameInput.text = "";
        passwordInput.text = "";
        confirmPasswordInput.text = "";
        ShowMessage("", false);
    }

    public void HideSignupPanel()
    {
        if (signupPanel != null)
            signupPanel.SetActive(false);
    }

    void ShowMessage(string message, bool isError)
    {
        // Auto-find messageText if not assigned
        if (messageText == null)
        {
            messageText = GetComponentInChildren<TMP_Text>();
            if (messageText == null)
            {
                Debug.LogWarning("[SignupUI] ⚠ messageText not found! Message won't display: " + message);
                return;
            }
        }

        messageText.text = message;
        messageText.color = isError ? new Color(1f, 0.2f, 0.2f, 1f) : new Color(0.2f, 0.8f, 0.2f, 1f); // Better red/green
        messageText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        Debug.Log($"[SignupUI] Message: {message}");
    }

    IEnumerator ReturnToMainMenu(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (mainMenuUI != null)
            mainMenuUI.RefreshMainMenu();
        else
            HideSignupPanel();
    }
}
