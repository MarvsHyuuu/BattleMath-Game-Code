using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Auto-setup MainMenu with Login/Signup panels
/// Attach this to ANY GameObject in MainMenu scene and it will auto-wire everything
/// </summary>
public class MainMenuAutoSetup : MonoBehaviour
{
    void Start()
    {
        Debug.Log("[MainMenuAutoSetup] Starting auto-setup...");
        
        // Wait for FirebaseAuthManager to initialize and load session
        FirebaseAuthManager authManager = FirebaseAuthManager.Instance;
        
        // Check if user has a saved session (from previous login)
        bool hasSavedSession = PlayerPrefs.HasKey("CurrentUsername");
        bool isLoggedIn = authManager != null && !string.IsNullOrEmpty(authManager.GetCurrentUsername());
        
        if (isLoggedIn || hasSavedSession)
        {
            Debug.Log($"[MainMenuAutoSetup] ✅ User already logged in - skipping all panel setup");
            return;
        }
        
        // Setup Signup Scene if needed
        SignupSceneSetup signupSetup = GetComponent<SignupSceneSetup>();
        if (signupSetup == null)
            signupSetup = gameObject.AddComponent<SignupSceneSetup>();
        signupSetup.SetupSignupScene();
        
        // Ensure FirebaseAuthManager exists
        if (FirebaseAuthManager.Instance == null)
        {
            Debug.Log("[MainMenuAutoSetup] Creating FirebaseAuthManager...");
            GameObject authManagerGO = new GameObject("FirebaseAuthManager");
            authManagerGO.AddComponent<FirebaseAuthManager>();
        }
        
        // Find Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[MainMenuAutoSetup] ❌ Canvas not found in scene!");
            return;
        }

        Transform canvasTransform = canvas.transform;

        // Find or create LoginPanel
        GameObject loginPanelGO = canvasTransform.Find("LoginPanel")?.gameObject;
        if (loginPanelGO == null)
        {
            Debug.Log("[MainMenuAutoSetup] Creating LoginPanel with UI...");
            loginPanelGO = new GameObject("LoginPanel");
            loginPanelGO.SetActive(false); // Start inactive - MainMenuUI will control visibility
            loginPanelGO.transform.SetParent(canvasTransform, false);
            Image img = loginPanelGO.AddComponent<Image>();
            img.color = new Color(0.15f, 0.08f, 0.05f, 0.95f);  // Medieval dark brown
            RectTransform rect = loginPanelGO.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            
            // Add LoginUI component
            LoginUI loginUI = loginPanelGO.AddComponent<LoginUI>();
            
            // Create Title
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(loginPanelGO.transform, false);
            TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.text = "LOGIN";
            titleText.fontSize = 120;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(1f, 0.85f, 0.1f, 1f);
            RectTransform titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.sizeDelta = new Vector2(900, 160);
            titleRect.anchoredPosition = new Vector2(0, 380);
            
            // Create Subtitle
            GameObject subtitleGO = new GameObject("Subtitle");
            subtitleGO.transform.SetParent(loginPanelGO.transform, false);
            TextMeshProUGUI subtitleText = subtitleGO.AddComponent<TextMeshProUGUI>();
            subtitleText.text = "Enter your credentials";
            subtitleText.fontSize = 56;
            subtitleText.alignment = TextAlignmentOptions.Center;
            subtitleText.color = new Color(0.2f, 0.9f, 1f, 1f);  // Cyan like MainMenu
            RectTransform subtitleRect = subtitleGO.GetComponent<RectTransform>();
            subtitleRect.anchorMin = new Vector2(0.5f, 0.5f);
            subtitleRect.anchorMax = new Vector2(0.5f, 0.5f);
            subtitleRect.sizeDelta = new Vector2(900, 100);
            subtitleRect.anchoredPosition = new Vector2(0, 280);
            
            // Create Username Label
            GameObject usernameNameGO = new GameObject("UsernameLabel");
            usernameNameGO.transform.SetParent(loginPanelGO.transform, false);
            TextMeshProUGUI usernameNameText = usernameNameGO.AddComponent<TextMeshProUGUI>();
            usernameNameText.text = "Username:";
            usernameNameText.fontSize = 70;
            usernameNameText.alignment = TextAlignmentOptions.Center;
            usernameNameText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
            RectTransform usernameNameRect = usernameNameGO.GetComponent<RectTransform>();
            usernameNameRect.anchorMin = new Vector2(0.5f, 0.5f);
            usernameNameRect.anchorMax = new Vector2(0.5f, 0.5f);
            usernameNameRect.sizeDelta = new Vector2(920, 70);
            usernameNameRect.anchoredPosition = new Vector2(0, 190);
            
            // Create Username Input
            GameObject usernameGO = CreateInputField(loginPanelGO, "UsernameInput", "Enter username", 40);
            TMP_InputField usernameInput = usernameGO.GetComponent<TMP_InputField>();
            loginUI.usernameInput = usernameInput;
            
            // Create Password Label
            GameObject passwordNameGO = new GameObject("PasswordLabel");
            passwordNameGO.transform.SetParent(loginPanelGO.transform, false);
            TextMeshProUGUI passwordNameText = passwordNameGO.AddComponent<TextMeshProUGUI>();
            passwordNameText.text = "Password:";
            passwordNameText.fontSize = 70;
            passwordNameText.alignment = TextAlignmentOptions.Center;
            passwordNameText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
            RectTransform passwordNameRect = passwordNameGO.GetComponent<RectTransform>();
            passwordNameRect.anchorMin = new Vector2(0.5f, 0.5f);
            passwordNameRect.anchorMax = new Vector2(0.5f, 0.5f);
            passwordNameRect.sizeDelta = new Vector2(920, 70);
            passwordNameRect.anchoredPosition = new Vector2(0, -100);
            
            // Create Password Input
            GameObject passwordGO = CreateInputField(loginPanelGO, "PasswordInput", "Enter password", -230);
            TMP_InputField passwordInput = passwordGO.GetComponent<TMP_InputField>();
            passwordInput.inputType = TMP_InputField.InputType.Password;
            loginUI.passwordInput = passwordInput;
            
            // Create Login Button
            GameObject loginBtnGO = CreateButton(loginPanelGO, "LoginButton", "LOGIN", -400, new Color(0.1f, 0.6f, 0.2f, 1f));
            Button loginBtn = loginBtnGO.GetComponent<Button>();
            loginUI.loginButton = loginBtn;
            
            // Create Signup Button
            GameObject signupBtnGO = CreateButton(loginPanelGO, "SignupButton", "NEW PLAYER", -580, new Color(0.15f, 0.45f, 0.7f, 1f));
            Button signupBtn = signupBtnGO.GetComponent<Button>();
            loginUI.signupButton = signupBtn;

            // Create Forgot Password Button
            GameObject forgotBtnGO = CreateButton(loginPanelGO, "ForgotPasswordButton", "FORGOT PASSWORD?", -750, new Color(0.7f, 0.15f, 0.15f, 1f));
            Button forgotBtn = forgotBtnGO.GetComponent<Button>();
            loginUI.forgotPasswordButton = forgotBtn;
            
            // Store reference to be updated after SignupPanel is created
            // (will be assigned in MainMenuUI setup below)
            
            // Create Message Text
            GameObject messageGO = new GameObject("MessageText");
            messageGO.transform.SetParent(loginPanelGO.transform, false);
            TextMeshProUGUI messageText = messageGO.AddComponent<TextMeshProUGUI>();
            messageText.text = "";
            messageText.fontSize = 70;
            messageText.alignment = TextAlignmentOptions.Center;
            messageText.color = new Color(1f, 0.2f, 0.2f, 1f);
            messageText.fontStyle = FontStyles.Bold;
            RectTransform messageRect = messageGO.GetComponent<RectTransform>();
            messageRect.anchorMin = new Vector2(0.5f, 0.5f);
            messageRect.anchorMax = new Vector2(0.5f, 0.5f);
            messageRect.sizeDelta = new Vector2(900, 160);
            messageRect.anchoredPosition = new Vector2(0, -720);
            loginUI.messageText = messageText;
        }

        // Find or create SignupPanel
        GameObject signupPanelGO = canvasTransform.Find("SignupPanel")?.gameObject;
        if (signupPanelGO == null)
        {
            Debug.Log("[MainMenuAutoSetup] Creating SignupPanel with UI...");
            signupPanelGO = new GameObject("SignupPanel");
            signupPanelGO.SetActive(false); // Start inactive - MainMenuUI will control visibility
            signupPanelGO.transform.SetParent(canvasTransform, false);
            Image signupImg = signupPanelGO.AddComponent<Image>();
            signupImg.color = new Color(0.15f, 0.08f, 0.05f, 0.95f);  // Medieval dark brown
            RectTransform signupRect = signupPanelGO.GetComponent<RectTransform>();
            signupRect.anchorMin = Vector2.zero;
            signupRect.anchorMax = Vector2.one;
            signupRect.offsetMin = Vector2.zero;
            signupRect.offsetMax = Vector2.zero;
            
            // Add SignupUI component
            SignupUI signupUI = signupPanelGO.AddComponent<SignupUI>();
            
            // Create Title
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(signupPanelGO.transform, false);
            TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.text = "SIGNUP";
            titleText.fontSize = 120;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(1f, 0.85f, 0.1f, 1f);
            RectTransform titleRect = titleGO.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 0.5f);
            titleRect.anchorMax = new Vector2(0.5f, 0.5f);
            titleRect.sizeDelta = new Vector2(900, 160);
            titleRect.anchoredPosition = new Vector2(0, 380);
            
            // Create Subtitle
            GameObject subtitleGO = new GameObject("Subtitle");
            subtitleGO.transform.SetParent(signupPanelGO.transform, false);
            TextMeshProUGUI subtitleText = subtitleGO.AddComponent<TextMeshProUGUI>();
            subtitleText.text = "Create your account";
            subtitleText.fontSize = 56;
            subtitleText.alignment = TextAlignmentOptions.Center;
            subtitleText.color = new Color(0.2f, 0.9f, 1f, 1f);
            RectTransform subtitleRect = subtitleGO.GetComponent<RectTransform>();
            subtitleRect.anchorMin = new Vector2(0.5f, 0.5f);
            subtitleRect.anchorMax = new Vector2(0.5f, 0.5f);
            subtitleRect.sizeDelta = new Vector2(900, 100);
            subtitleRect.anchoredPosition = new Vector2(0, 280);
            
            // Create Username Label & Input
            CreateSignupLabelAndInput(signupPanelGO, "Username:", "Enter username", 190, 40, out TMP_InputField usernameInput);
            signupUI.usernameInput = usernameInput;
            
            // Create Full Name Label & Input
            CreateSignupLabelAndInput(signupPanelGO, "Full Name:", "Enter full name", -70, -170, out TMP_InputField fullNameInput);
            signupUI.fullNameInput = fullNameInput;
            
            // Create Password Label & Input
            CreateSignupLabelAndInput(signupPanelGO, "Password:", "Enter password", -300, -400, out TMP_InputField passwordInput);
            passwordInput.inputType = TMP_InputField.InputType.Password;
            signupUI.passwordInput = passwordInput;
            
            // Create Confirm Password Label & Input
            CreateSignupLabelAndInput(signupPanelGO, "Confirm Password:", "Confirm password", -530, -630, out TMP_InputField confirmPassInput);
            confirmPassInput.inputType = TMP_InputField.InputType.Password;
            signupUI.confirmPasswordInput = confirmPassInput;
            
            // Create Signup Button
            GameObject signupBtnGO = CreateButton(signupPanelGO, "SignupButton", "CREATE ACCOUNT", -700, new Color(0.1f, 0.6f, 0.2f, 1f));
            signupUI.signupButton = signupBtnGO.GetComponent<Button>();
            
            // Create Back Button
            GameObject backBtnGO = CreateButton(signupPanelGO, "BackButton", "BACK", -860, new Color(0.15f, 0.45f, 0.7f, 1f));
            signupUI.backButton = backBtnGO.GetComponent<Button>();
            
            // Create Message Text
            GameObject signupMessageGO = new GameObject("MessageText");
            signupMessageGO.transform.SetParent(signupPanelGO.transform, false);
            TextMeshProUGUI signupMessageText = signupMessageGO.AddComponent<TextMeshProUGUI>();
            signupMessageText.text = "";
            signupMessageText.fontSize = 70;
            signupMessageText.alignment = TextAlignmentOptions.Center;
            signupMessageText.color = new Color(1f, 0.2f, 0.2f, 1f);
            signupMessageText.fontStyle = FontStyles.Bold;
            RectTransform signupMessageRect = signupMessageGO.GetComponent<RectTransform>();
            signupMessageRect.anchorMin = new Vector2(0.5f, 0.5f);
            signupMessageRect.anchorMax = new Vector2(0.5f, 0.5f);
            signupMessageRect.sizeDelta = new Vector2(900, 160);
            signupMessageRect.anchoredPosition = new Vector2(0, -950);
            signupUI.messageText = signupMessageText;
        }

        // Find or create MainMenuUI on Canvas
        MainMenuUI mainMenuUI = canvas.GetComponent<MainMenuUI>();
        if (mainMenuUI == null)
        {
            Debug.Log("[MainMenuAutoSetup] Adding MainMenuUI to Canvas...");
            mainMenuUI = canvas.gameObject.AddComponent<MainMenuUI>();
        }

        // Assign panels to MainMenuUI
        mainMenuUI.loginPanel = loginPanelGO;
        mainMenuUI.signupPanel = signupPanelGO;
        
        // Get LoginUI from LoginPanel and assign signupPanel reference
        LoginUI loginUIComponent = loginPanelGO.GetComponent<LoginUI>();
        if (loginUIComponent != null)
        {
            loginUIComponent.signupPanel = signupPanelGO;
            Debug.Log("[MainMenuAutoSetup] ✓ Assigned signupPanel to LoginUI");
        }
        
        // Get SignupUI from SignupPanel and assign loginPanel reference
        SignupUI signupUIComponent = signupPanelGO.GetComponent<SignupUI>();
        if (signupUIComponent != null)
        {
            signupUIComponent.loginPanel = loginPanelGO;
            Debug.Log("[MainMenuAutoSetup] ✓ Assigned loginPanel to SignupUI");
        }
        
        Debug.Log("[MainMenuAutoSetup] ✅ Auto-setup complete!");
        Debug.Log($"[MainMenuAutoSetup] LoginPanel: {(mainMenuUI.loginPanel != null ? "✅" : "❌")}");
        Debug.Log($"[MainMenuAutoSetup] SignupPanel: {(mainMenuUI.signupPanel != null ? "✅" : "❌")}");
        
        // Self-destruct after setup
        Destroy(this.gameObject);
    }

    private GameObject CreateInputField(GameObject parent, string name, string placeholder, float yPos)
    {
        GameObject inputGO = new GameObject(name);
        inputGO.transform.SetParent(parent.transform, false);
        
        Image bgImage = inputGO.AddComponent<Image>();
        bgImage.color = new Color(0.12f, 0.1f, 0.08f, 1f);  // Medieval dark stone
        
        RectTransform rect = inputGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);  // Center
        rect.anchorMax = new Vector2(0.5f, 0.5f);  // Center
        rect.sizeDelta = new Vector2(920, 140);
        rect.anchoredPosition = new Vector2(0, yPos);
        
        // Create text display component
        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(inputGO.transform, false);
        TextMeshProUGUI textComponent = textGO.AddComponent<TextMeshProUGUI>();
        textComponent.text = "";
        textComponent.fontSize = 100;
        textComponent.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
        textComponent.alignment = TextAlignmentOptions.Left;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(20, 0);
        textRect.offsetMax = new Vector2(-20, 0);
        
        // Create placeholder component
        GameObject placeholderGO = new GameObject("Placeholder");
        placeholderGO.transform.SetParent(inputGO.transform, false);
        TextMeshProUGUI placeholderComponent = placeholderGO.AddComponent<TextMeshProUGUI>();
        placeholderComponent.text = placeholder;
        placeholderComponent.fontSize = 100;
        placeholderComponent.color = new Color(0.8f, 0.7f, 0.4f, 0.5f);  // Medieval gold faded
        placeholderComponent.alignment = TextAlignmentOptions.Left;
        
        RectTransform placeholderRect = placeholderGO.GetComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = new Vector2(20, 0);
        placeholderRect.offsetMax = new Vector2(-20, 0);
        
        // Setup InputField
        TMP_InputField inputField = inputGO.AddComponent<TMP_InputField>();
        inputField.textComponent = textComponent;
        inputField.placeholder = placeholderComponent;
        inputField.onDeselect.AddListener((value) => { });
        
        Debug.Log($"[MainMenuAutoSetup] Created {name} at Y={yPos}");
        
        return inputGO;
    }

    private void CreateSignupLabelAndInput(GameObject parent, string labelText, string placeholder, float labelY, float inputY, out TMP_InputField inputField)
    {
        // Create Label
        GameObject labelGO = new GameObject(labelText.Replace(":", "Label"));
        labelGO.transform.SetParent(parent.transform, false);
        TextMeshProUGUI labelTMP = labelGO.AddComponent<TextMeshProUGUI>();
        labelTMP.text = labelText;
        labelTMP.fontSize = 70;
        labelTMP.alignment = TextAlignmentOptions.Center;
        labelTMP.color = new Color(1f, 0.85f, 0.1f, 1f);
        RectTransform labelRect = labelGO.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.sizeDelta = new Vector2(920, 70);
        labelRect.anchoredPosition = new Vector2(0, labelY);
        
        // Create Input Field
        GameObject inputGO = CreateInputField(parent, labelText.Replace(":", "Input"), placeholder, inputY);
        inputField = inputGO.GetComponent<TMP_InputField>();
    }

    private GameObject CreateButton(GameObject parent, string name, string label, float yPos, Color color)
    {
        GameObject btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent.transform, false);
        
        Image btnImage = btnGO.AddComponent<Image>();
        btnImage.color = color;
        btnImage.raycastTarget = true;
        
        Button btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = btnImage;
        
        // Add outline matching MainMenu style
        Outline outline = btnGO.AddComponent<Outline>();
        if (color == new Color(0.1f, 0.6f, 0.2f, 1f))  // Green LOGIN button
            outline.effectColor = new Color(0.3f, 1f, 0.3f, 0.6f);
        else if (color == new Color(0.7f, 0.15f, 0.15f, 1f))  // Red FORGOT PASSWORD button
            outline.effectColor = new Color(1f, 0.3f, 0.3f, 0.6f);
        else  // Blue SIGNUP button
            outline.effectColor = new Color(0.3f, 0.8f, 1f, 0.6f);
        outline.effectDistance = new Vector2(3, 3);
        
        RectTransform rect = btnGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);  // Center
        rect.anchorMax = new Vector2(0.5f, 0.5f);  // Center
        rect.sizeDelta = new Vector2(820, 140);
        rect.anchoredPosition = new Vector2(0, yPos);
        
        // Create text
        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(btnGO.transform, false);
        TextMeshProUGUI textComponent = textGO.AddComponent<TextMeshProUGUI>();
        textComponent.text = label;
        textComponent.fontSize = 80;
        textComponent.alignment = TextAlignmentOptions.Center;
        textComponent.color = Color.white;
        textComponent.fontStyle = FontStyles.Bold;
        textComponent.fontStyle = FontStyles.Bold;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        return btnGO;
    }
}
