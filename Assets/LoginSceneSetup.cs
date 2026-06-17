using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class LoginSceneSetup : MonoBehaviour
{
    [ContextMenu("Setup Login Scene")]
    public void SetupLoginScene()
    {
        // Find or create Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGO = new GameObject("Canvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<GraphicRaycaster>();
            
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); // Mobile resolution
        }

        Transform canvasTransform = canvas.transform;
        
        // Create Background with gradient effect (dark blue to darker)
        GameObject bgGO = new GameObject("Background");
        bgGO.transform.SetParent(canvasTransform, false);
        Image bgImage = bgGO.AddComponent<Image>();
        bgImage.color = new Color(0.08f, 0.08f, 0.15f, 1f);
        bgImage.raycastTarget = true; // For interaction
        RectTransform bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Create decorative top banner
        GameObject bannerGO = new GameObject("TopBanner");
        bannerGO.transform.SetParent(canvasTransform, false);
        Image bannerImage = bannerGO.AddComponent<Image>();
        bannerImage.color = new Color(0.1f, 0.25f, 0.4f, 0.9f); // Darker blue
        bannerImage.raycastTarget = false; // Not interactive
        RectTransform bannerRect = bannerGO.GetComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0, 1);
        bannerRect.anchorMax = new Vector2(1, 1);
        bannerRect.sizeDelta = new Vector2(0, 150);
        bannerRect.anchoredPosition = new Vector2(0, 0);

        // Add decorative stars at top banner
        GameObject topStarsGO = new GameObject("TopStars");
        topStarsGO.transform.SetParent(bannerGO.transform, false);
        TextMeshProUGUI topStars = topStarsGO.AddComponent<TextMeshProUGUI>();
        topStars.text = "* * * * *";
        topStars.fontSize = 40;
        topStars.alignment = TextAlignmentOptions.Center;
        topStars.color = new Color(1f, 0.95f, 0.2f, 1f); // Golden
        RectTransform topStarsRect = topStarsGO.GetComponent<RectTransform>();
        topStarsRect.anchorMin = Vector2.zero;
        topStarsRect.anchorMax = Vector2.one;
        topStarsRect.offsetMin = Vector2.zero;
        topStarsRect.offsetMax = Vector2.zero;

        // Create decorative bottom banner
        GameObject botBannerGO = new GameObject("BottomBanner");
        botBannerGO.transform.SetParent(canvasTransform, false);
        Image botBannerImage = botBannerGO.AddComponent<Image>();
        botBannerImage.color = new Color(0.1f, 0.25f, 0.4f, 0.9f); // Darker blue
        botBannerImage.raycastTarget = false; // Not interactive
        RectTransform botBannerRect = botBannerGO.GetComponent<RectTransform>();
        botBannerRect.anchorMin = new Vector2(0, 0);
        botBannerRect.anchorMax = new Vector2(1, 0);
        botBannerRect.sizeDelta = new Vector2(0, 150);
        botBannerRect.anchoredPosition = new Vector2(0, 0);

        // Add decorative monsters at bottom banner
        GameObject botStarsGO = new GameObject("BottomStars");
        botStarsGO.transform.SetParent(botBannerGO.transform, false);
        TextMeshProUGUI botStars = botStarsGO.AddComponent<TextMeshProUGUI>();
        botStars.text = "o_o o_o o_o o_o o_o";
        botStars.fontSize = 40;
        botStars.alignment = TextAlignmentOptions.Center;
        botStars.color = Color.white;
        RectTransform botStarsRect = botStarsGO.GetComponent<RectTransform>();
        botStarsRect.anchorMin = Vector2.zero;
        botStarsRect.anchorMax = Vector2.one;
        botStarsRect.offsetMin = Vector2.zero;
        botStarsRect.offsetMax = Vector2.zero;

        // Create Main Panel (Mobile optimized)
        GameObject panelGO = new GameObject("LoginPanel");
        panelGO.transform.SetParent(canvasTransform, false);
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0.12f, 0.15f, 0.25f, 0.95f); // Deep navy
        panelImage.raycastTarget = true; // Panel is interactive
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(900, 1200); // Mobile width with padding
        panelRect.anchoredPosition = Vector2.zero;

        // Add glowing border effect to panel
        Outline panelOutline = panelGO.AddComponent<Outline>();
        panelOutline.effectColor = new Color(1f, 0.8f, 0f, 0.6f); // Golden glow
        panelOutline.effectDistance = new Vector2(3, 3);

        // Create Title with game theme
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "BATTLEMATH";
        titleText.fontSize = 70;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden color
        titleText.fontStyle = FontStyles.Bold;
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1);
        titleRect.anchorMax = new Vector2(0.5f, 1);
        titleRect.sizeDelta = new Vector2(800, 120);
        titleRect.anchoredPosition = new Vector2(0, -100);

        // Add golden glow outline to title
        Outline titleOutline = titleGO.AddComponent<Outline>();
        titleOutline.effectColor = new Color(1f, 0.5f, 0f, 0.8f); // Orange glow
        titleOutline.effectDistance = new Vector2(4, 4);

        // Create Tagline
        GameObject taglineGO = new GameObject("Tagline");
        taglineGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI taglineText = taglineGO.AddComponent<TextMeshProUGUI>();
        taglineText.text = "Math Battle: Solve and Win!";
        taglineText.fontSize = 36;
        taglineText.alignment = TextAlignmentOptions.Center;
        taglineText.color = new Color(0.2f, 0.9f, 1f, 1f); // Cyan
        taglineText.fontStyle = FontStyles.Bold;
        RectTransform taglineRect = taglineGO.GetComponent<RectTransform>();
        taglineRect.anchorMin = new Vector2(0.5f, 1);
        taglineRect.anchorMax = new Vector2(0.5f, 1);
        taglineRect.sizeDelta = new Vector2(800, 60);
        taglineRect.anchoredPosition = new Vector2(0, -170);

        // Create Username Label with icon
        GameObject usernameLabelGO = new GameObject("UsernameLabel");
        usernameLabelGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI usernameLabel = usernameLabelGO.AddComponent<TextMeshProUGUI>();
        usernameLabel.text = "Username";
        usernameLabel.fontSize = 32;
        usernameLabel.alignment = TextAlignmentOptions.MidlineLeft;
        usernameLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        RectTransform usernameLabelRect = usernameLabelGO.GetComponent<RectTransform>();
        usernameLabelRect.anchorMin = new Vector2(0.5f, 1);
        usernameLabelRect.anchorMax = new Vector2(0.5f, 1);
        usernameLabelRect.sizeDelta = new Vector2(800, 60);
        usernameLabelRect.anchoredPosition = new Vector2(0, -280);

        // Create Username Input
        GameObject usernameGO = new GameObject("UsernameInput");
        usernameGO.transform.SetParent(panelGO.transform, false);
        Image usernameImage = usernameGO.AddComponent<Image>();
        usernameImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        usernameImage.raycastTarget = true; // Interactive input field
        TMP_InputField usernameInput = usernameGO.AddComponent<TMP_InputField>();
        usernameInput.textViewport = usernameGO.GetComponent<RectTransform>();
        RectTransform usernameRect = usernameGO.GetComponent<RectTransform>();
        usernameRect.anchorMin = new Vector2(0.5f, 1);
        usernameRect.anchorMax = new Vector2(0.5f, 1);
        usernameRect.sizeDelta = new Vector2(800, 100);
        usernameRect.anchoredPosition = new Vector2(0, -400);
        
        // Add glow outline to username field
        Outline usernameOutline = usernameGO.AddComponent<Outline>();
        usernameOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f); // Cyan glow
        usernameOutline.effectDistance = new Vector2(2, 2);
        
        // Add text child with proper centering
        GameObject usernameTextGO = new GameObject("Text");
        usernameTextGO.transform.SetParent(usernameGO.transform, false);
        TextMeshProUGUI usernameTextMesh = usernameTextGO.AddComponent<TextMeshProUGUI>();
        usernameTextMesh.text = "Enter username";
        usernameTextMesh.fontSize = 36;
        usernameTextMesh.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        usernameTextMesh.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform usernameTextRect = usernameTextGO.GetComponent<RectTransform>();
        usernameTextRect.anchorMin = Vector2.zero;
        usernameTextRect.anchorMax = Vector2.one;
        usernameTextRect.offsetMin = new Vector2(30, 0);
        usernameTextRect.offsetMax = new Vector2(-30, 0);
        usernameInput.textComponent = usernameTextMesh;
        usernameInput.textViewport = usernameRect;

        // Create Password Label with icon
        GameObject passLabelGO = new GameObject("PasswordLabel");
        passLabelGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI passLabel = passLabelGO.AddComponent<TextMeshProUGUI>();
        passLabel.text = "Password";
        passLabel.fontSize = 32;
        passLabel.alignment = TextAlignmentOptions.MidlineLeft;
        passLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        RectTransform passLabelRect = passLabelGO.GetComponent<RectTransform>();
        passLabelRect.anchorMin = new Vector2(0.5f, 1);
        passLabelRect.anchorMax = new Vector2(0.5f, 1);
        passLabelRect.sizeDelta = new Vector2(800, 60);
        passLabelRect.anchoredPosition = new Vector2(0, -530);

        // Create Password Input
        GameObject passwordGO = new GameObject("PasswordInput");
        passwordGO.transform.SetParent(panelGO.transform, false);
        Image passwordImage = passwordGO.AddComponent<Image>();
        passwordImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        passwordImage.raycastTarget = true; // Interactive input field
        TMP_InputField passwordInput = passwordGO.AddComponent<TMP_InputField>();
        passwordInput.inputType = TMP_InputField.InputType.Password;
        passwordInput.textViewport = passwordGO.GetComponent<RectTransform>();
        RectTransform passwordRect = passwordGO.GetComponent<RectTransform>();
        passwordRect.anchorMin = new Vector2(0.5f, 1);
        passwordRect.anchorMax = new Vector2(0.5f, 1);
        passwordRect.sizeDelta = new Vector2(800, 100);
        passwordRect.anchoredPosition = new Vector2(0, -650);

        // Add glow outline to password field
        Outline passwordOutline = passwordGO.AddComponent<Outline>();
        passwordOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f); // Cyan glow
        passwordOutline.effectDistance = new Vector2(2, 2);

        // Add text child to password with proper centering
        GameObject passTextGO = new GameObject("Text");
        passTextGO.transform.SetParent(passwordGO.transform, false);
        TextMeshProUGUI passTextMesh = passTextGO.AddComponent<TextMeshProUGUI>();
        passTextMesh.text = "Enter password";
        passTextMesh.fontSize = 36;
        passTextMesh.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        passTextMesh.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform passTextRect = passTextGO.GetComponent<RectTransform>();
        passTextRect.anchorMin = Vector2.zero;
        passTextRect.anchorMax = Vector2.one;
        passTextRect.offsetMin = new Vector2(30, 0);
        passTextRect.offsetMax = new Vector2(-30, 0);
        passwordInput.textComponent = passTextMesh;
        passwordInput.textViewport = passwordRect;

        // Create Message Text
        GameObject messageGO = new GameObject("MessageText");
        messageGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI messageText = messageGO.AddComponent<TextMeshProUGUI>();
        messageText.text = "";
        messageText.fontSize = 28;
        messageText.alignment = TextAlignmentOptions.Center;
        messageText.color = new Color(1f, 0.4f, 0.4f, 1f); // Red error color
        RectTransform messageRect = messageGO.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0.5f, 1);
        messageRect.anchorMax = new Vector2(0.5f, 1);
        messageRect.sizeDelta = new Vector2(800, 80);
        messageRect.anchoredPosition = new Vector2(0, -780);
        messageGO.SetActive(false);

        // Create Login Button (Touch friendly size) - ENTER BATTLE theme
        GameObject loginBtnGO = new GameObject("LoginButton");
        loginBtnGO.transform.SetParent(panelGO.transform, false);
        Image loginBtnImage = loginBtnGO.AddComponent<Image>();
        loginBtnImage.color = new Color(0.1f, 0.6f, 0.2f, 1f); // Green
        loginBtnImage.raycastTarget = true; // Button is interactive
        Button loginBtn = loginBtnGO.AddComponent<Button>();
        loginBtn.targetGraphic = loginBtnImage;
        RectTransform loginBtnRect = loginBtnGO.GetComponent<RectTransform>();
        loginBtnRect.anchorMin = new Vector2(0.5f, 0);
        loginBtnRect.anchorMax = new Vector2(0.5f, 0);
        loginBtnRect.sizeDelta = new Vector2(350, 120);
        loginBtnRect.anchoredPosition = new Vector2(-220, 250);

        // Add green glow to login button
        Outline loginOutline = loginBtnGO.AddComponent<Outline>();
        loginOutline.effectColor = new Color(0.3f, 1f, 0.3f, 0.6f); // Green glow
        loginOutline.effectDistance = new Vector2(3, 3);

        GameObject loginTextGO = new GameObject("Text");
        loginTextGO.transform.SetParent(loginBtnGO.transform, false);
        TextMeshProUGUI loginBtnText = loginTextGO.AddComponent<TextMeshProUGUI>();
        loginBtnText.text = "PLAY NOW";
        loginBtnText.fontSize = 38;
        loginBtnText.alignment = TextAlignmentOptions.Center;
        loginBtnText.color = Color.white;
        loginBtnText.fontStyle = FontStyles.Bold;
        RectTransform loginTextRect = loginTextGO.GetComponent<RectTransform>();
        loginTextRect.anchorMin = Vector2.zero;
        loginTextRect.anchorMax = Vector2.one;
        loginTextRect.offsetMin = Vector2.zero;
        loginTextRect.offsetMax = Vector2.zero;

        // Create Signup Button - JOIN ARENA theme
        GameObject signupBtnGO = new GameObject("SignupButton");
        signupBtnGO.transform.SetParent(panelGO.transform, false);
        Image signupBtnImage = signupBtnGO.AddComponent<Image>();
        signupBtnImage.color = new Color(0.15f, 0.45f, 0.7f, 1f); // Blue
        signupBtnImage.raycastTarget = true; // Button is interactive
        Button signupBtn = signupBtnGO.AddComponent<Button>();
        signupBtn.targetGraphic = signupBtnImage;
        RectTransform signupBtnRect = signupBtnGO.GetComponent<RectTransform>();
        signupBtnRect.anchorMin = new Vector2(0.5f, 0);
        signupBtnRect.anchorMax = new Vector2(0.5f, 0);
        signupBtnRect.sizeDelta = new Vector2(350, 120);
        signupBtnRect.anchoredPosition = new Vector2(220, 250);

        // Add blue glow to signup button
        Outline signupOutline = signupBtnGO.AddComponent<Outline>();
        signupOutline.effectColor = new Color(0.3f, 0.8f, 1f, 0.6f); // Cyan glow
        signupOutline.effectDistance = new Vector2(3, 3);

        GameObject signupTextGO = new GameObject("Text");
        signupTextGO.transform.SetParent(signupBtnGO.transform, false);
        TextMeshProUGUI signupBtnText = signupTextGO.AddComponent<TextMeshProUGUI>();
        signupBtnText.text = "NEW PLAYER";
        signupBtnText.fontSize = 38;
        signupBtnText.alignment = TextAlignmentOptions.Center;
        signupBtnText.color = Color.white;
        signupBtnText.fontStyle = FontStyles.Bold;
        RectTransform signupTextRect = signupTextGO.GetComponent<RectTransform>();
        signupTextRect.anchorMin = Vector2.zero;
        signupTextRect.anchorMax = Vector2.one;
        signupTextRect.offsetMin = Vector2.zero;
        signupTextRect.offsetMax = Vector2.zero;

        // Create Loading Panel
        GameObject loadingPanelGO = new GameObject("LoadingPanel");
        loadingPanelGO.transform.SetParent(canvasTransform, false);
        Image loadingImage = loadingPanelGO.AddComponent<Image>();
        loadingImage.color = new Color(0, 0, 0, 0.5f);
        loadingImage.raycastTarget = true; // Blocks interaction while loading
        RectTransform loadingRect = loadingPanelGO.GetComponent<RectTransform>();
        loadingRect.anchorMin = Vector2.zero;
        loadingRect.anchorMax = Vector2.one;
        loadingRect.offsetMin = Vector2.zero;
        loadingRect.offsetMax = Vector2.zero;
        loadingPanelGO.SetActive(false);

        // Assign to LoginUI script
        LoginUI loginUI = canvas.GetComponent<LoginUI>();
        if (loginUI == null)
            loginUI = canvas.gameObject.AddComponent<LoginUI>();

        loginUI.usernameInput = usernameInput;
        loginUI.passwordInput = passwordInput;
        loginUI.messageText = messageText;
        loginUI.loadingPanel = loadingPanelGO;
        loginUI.loginButton = loginBtn;
        loginUI.signupButton = signupBtn;

        Debug.Log("✅ Login scene setup complete!");
    }
}
