using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SignupSceneSetup : MonoBehaviour
{
    [ContextMenu("Setup Signup Scene")]
    public void SetupSignupScene()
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
        
        // DELETE OLD PANELS FIRST (so we can recreate with new settings)
        Transform oldSignupPanel = canvasTransform.Find("SignupPanel");
        if (oldSignupPanel != null)
        {
            DestroyImmediate(oldSignupPanel.gameObject);
            Debug.Log("[SignupSceneSetup] Deleted old SignupPanel");
        }
        
        Transform oldResetPanel = canvasTransform.Find("PasswordResetPanel");
        if (oldResetPanel != null)
        {
            DestroyImmediate(oldResetPanel.gameObject);
            Debug.Log("[SignupSceneSetup] Deleted old PasswordResetPanel");
        }
        
        // Create Background with dark blue
        GameObject bgGO = new GameObject("Background");
        bgGO.transform.SetParent(canvasTransform, false);
        Image bgImage = bgGO.AddComponent<Image>();
        bgImage.color = new Color(0.08f, 0.08f, 0.15f, 1f);
        bgImage.raycastTarget = true;
        RectTransform bgRect = bgGO.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // Create decorative top banner
        GameObject bannerGO = new GameObject("TopBanner");
        bannerGO.transform.SetParent(canvasTransform, false);
        Image bannerImage = bannerGO.AddComponent<Image>();
        bannerImage.color = new Color(0.1f, 0.25f, 0.4f, 0.9f);
        bannerImage.raycastTarget = false;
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
        botBannerImage.color = new Color(0.1f, 0.25f, 0.4f, 0.9f);
        botBannerImage.raycastTarget = false;
        RectTransform botBannerRect = botBannerGO.GetComponent<RectTransform>();
        botBannerRect.anchorMin = new Vector2(0, 0);
        botBannerRect.anchorMax = new Vector2(1, 0);
        botBannerRect.sizeDelta = new Vector2(0, 150);
        botBannerRect.anchoredPosition = new Vector2(0, 0);

        // Add decorative dice at bottom banner (math themed)
        GameObject botDiceGO = new GameObject("BottomDice");
        botDiceGO.transform.SetParent(botBannerGO.transform, false);
        TextMeshProUGUI botDice = botDiceGO.AddComponent<TextMeshProUGUI>();
        botDice.text = "# # # # #";
        botDice.fontSize = 40;
        botDice.alignment = TextAlignmentOptions.Center;
        botDice.color = new Color(1f, 0.95f, 0.2f, 1f); // Golden
        RectTransform botDiceRect = botDiceGO.GetComponent<RectTransform>();
        botDiceRect.anchorMin = Vector2.zero;
        botDiceRect.anchorMax = Vector2.one;
        botDiceRect.offsetMin = Vector2.zero;
        botDiceRect.offsetMax = Vector2.zero;

        // Create Main Panel (Mobile optimized)
        GameObject panelGO = new GameObject("SignupPanel");
        panelGO.transform.SetParent(canvasTransform, false);
        panelGO.SetActive(false); // Start hidden - will be shown when user clicks signup
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0.12f, 0.15f, 0.25f, 0.95f); // Deep navy
        panelImage.raycastTarget = true;
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(900, 1800); // Mobile with spacing between fields
        panelRect.anchoredPosition = Vector2.zero;

        // Add glowing golden border to panel
        Outline panelOutline = panelGO.AddComponent<Outline>();
        panelOutline.effectColor = new Color(1f, 0.8f, 0f, 0.6f);
        panelOutline.effectDistance = new Vector2(3, 3);

        // Create Title with game theme
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "JOIN BATTLEMATH";
        titleText.fontSize = 60;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        titleText.fontStyle = FontStyles.Bold;
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1);
        titleRect.anchorMax = new Vector2(0.5f, 1);
        titleRect.sizeDelta = new Vector2(800, 100);
        titleRect.anchoredPosition = new Vector2(0, -80);

        // Add golden glow to title
        Outline titleOutline = titleGO.AddComponent<Outline>();
        titleOutline.effectColor = new Color(1f, 0.5f, 0f, 0.8f);
        titleOutline.effectDistance = new Vector2(4, 4);

        // Create Account Type Display
        GameObject accountTypeGO = new GameObject("AccountTypeText");
        accountTypeGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI accountTypeText = accountTypeGO.AddComponent<TextMeshProUGUI>();
        accountTypeText.text = "Student";
        accountTypeText.fontSize = 28;
        accountTypeText.alignment = TextAlignmentOptions.Center;
        accountTypeText.color = new Color(0.2f, 0.9f, 1f, 1f); // Cyan
        accountTypeText.fontStyle = FontStyles.Bold;
        RectTransform accountTypeRect = accountTypeGO.GetComponent<RectTransform>();
        accountTypeRect.anchorMin = new Vector2(0.5f, 1);
        accountTypeRect.anchorMax = new Vector2(0.5f, 1);
        accountTypeRect.sizeDelta = new Vector2(800, 50);
        accountTypeRect.anchoredPosition = new Vector2(0, -200);

        // Create Full Name Label
        GameObject fullNameLabelGO = new GameObject("FullNameLabel");
        fullNameLabelGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI fullNameLabel = fullNameLabelGO.AddComponent<TextMeshProUGUI>();
        fullNameLabel.text = "Full Name:";
        fullNameLabel.fontSize = 40;
        fullNameLabel.alignment = TextAlignmentOptions.Left;
        fullNameLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        fullNameLabel.fontStyle = FontStyles.Bold;
        RectTransform fullNameLabelRect = fullNameLabelGO.GetComponent<RectTransform>();
        fullNameLabelRect.anchorMin = new Vector2(0.5f, 1);
        fullNameLabelRect.anchorMax = new Vector2(0.5f, 1);
        fullNameLabelRect.sizeDelta = new Vector2(800, 50);
        fullNameLabelRect.anchoredPosition = new Vector2(0, -280);

        // Create Full Name Input
        GameObject fullNameGO = new GameObject("FullNameInput");
        fullNameGO.transform.SetParent(panelGO.transform, false);
        Image fullNameImage = fullNameGO.AddComponent<Image>();
        fullNameImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        fullNameImage.raycastTarget = true;
        TMP_InputField fullNameInput = fullNameGO.AddComponent<TMP_InputField>();
        fullNameInput.textViewport = fullNameGO.GetComponent<RectTransform>();
        RectTransform fullNameRect = fullNameGO.GetComponent<RectTransform>();
        fullNameRect.anchorMin = new Vector2(0.5f, 1);
        fullNameRect.anchorMax = new Vector2(0.5f, 1);
        fullNameRect.sizeDelta = new Vector2(800, 100);
        fullNameRect.anchoredPosition = new Vector2(0, -370);

        // Add cyan glow to full name field
        Outline fullNameOutline = fullNameGO.AddComponent<Outline>();
        fullNameOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f);
        fullNameOutline.effectDistance = new Vector2(2, 2);

        GameObject fullNameTextGO = new GameObject("Text");
        fullNameTextGO.transform.SetParent(fullNameGO.transform, false);
        TextMeshProUGUI fullNameTextMesh = fullNameTextGO.AddComponent<TextMeshProUGUI>();
        fullNameTextMesh.text = "Enter full name";
        fullNameTextMesh.fontSize = 36;
        fullNameTextMesh.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        fullNameTextMesh.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform fullNameTextRect = fullNameTextGO.GetComponent<RectTransform>();
        fullNameTextRect.anchorMin = Vector2.zero;
        fullNameTextRect.anchorMax = Vector2.one;
        fullNameTextRect.offsetMin = new Vector2(30, 0);
        fullNameTextRect.offsetMax = new Vector2(-30, 0);
        fullNameInput.textComponent = fullNameTextMesh;

        // Create Username Label
        GameObject usernameLabelGO = new GameObject("UsernameLabel");
        usernameLabelGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI usernameLabel = usernameLabelGO.AddComponent<TextMeshProUGUI>();
        usernameLabel.text = "Username:";
        usernameLabel.fontSize = 40;
        usernameLabel.alignment = TextAlignmentOptions.Left;
        usernameLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        usernameLabel.fontStyle = FontStyles.Bold;
        RectTransform usernameLabelRect = usernameLabelGO.GetComponent<RectTransform>();
        usernameLabelRect.anchorMin = new Vector2(0.5f, 1);
        usernameLabelRect.anchorMax = new Vector2(0.5f, 1);
        usernameLabelRect.sizeDelta = new Vector2(800, 50);
        usernameLabelRect.anchoredPosition = new Vector2(0, -470);

        // Create Username Input
        GameObject usernameGO = new GameObject("UsernameInput");
        usernameGO.transform.SetParent(panelGO.transform, false);
        Image usernameImage = usernameGO.AddComponent<Image>();
        usernameImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        usernameImage.raycastTarget = true;
        TMP_InputField usernameInput = usernameGO.AddComponent<TMP_InputField>();
        usernameInput.textViewport = usernameGO.GetComponent<RectTransform>();
        RectTransform usernameRect = usernameGO.GetComponent<RectTransform>();
        usernameRect.anchorMin = new Vector2(0.5f, 1);
        usernameRect.anchorMax = new Vector2(0.5f, 1);
        usernameRect.sizeDelta = new Vector2(800, 100);
        usernameRect.anchoredPosition = new Vector2(0, -560);

        // Add cyan glow to username field
        Outline usernameOutline = usernameGO.AddComponent<Outline>();
        usernameOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f);
        usernameOutline.effectDistance = new Vector2(2, 2);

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

        // Create Password Label
        GameObject passwordLabelGO = new GameObject("PasswordLabel");
        passwordLabelGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI passwordLabel = passwordLabelGO.AddComponent<TextMeshProUGUI>();
        passwordLabel.text = "Password:";
        passwordLabel.fontSize = 40;
        passwordLabel.alignment = TextAlignmentOptions.Left;
        passwordLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        passwordLabel.fontStyle = FontStyles.Bold;
        RectTransform passwordLabelRect = passwordLabelGO.GetComponent<RectTransform>();
        passwordLabelRect.anchorMin = new Vector2(0.5f, 1);
        passwordLabelRect.anchorMax = new Vector2(0.5f, 1);
        passwordLabelRect.sizeDelta = new Vector2(800, 50);
        passwordLabelRect.anchoredPosition = new Vector2(0, -650);

        // Create Password Input
        GameObject passwordGO = new GameObject("PasswordInput");
        passwordGO.transform.SetParent(panelGO.transform, false);
        Image passwordImage = passwordGO.AddComponent<Image>();
        passwordImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        passwordImage.raycastTarget = true;
        TMP_InputField passwordInput = passwordGO.AddComponent<TMP_InputField>();
        passwordInput.inputType = TMP_InputField.InputType.Password;
        passwordInput.textViewport = passwordGO.GetComponent<RectTransform>();
        RectTransform passwordRect = passwordGO.GetComponent<RectTransform>();
        passwordRect.anchorMin = new Vector2(0.5f, 1);
        passwordRect.anchorMax = new Vector2(0.5f, 1);
        passwordRect.sizeDelta = new Vector2(800, 100);
        passwordRect.anchoredPosition = new Vector2(0, -740);

        // Add cyan glow to password field
        Outline passwordOutline = passwordGO.AddComponent<Outline>();
        passwordOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f);
        passwordOutline.effectDistance = new Vector2(2, 2);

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

        // Create Confirm Password Label
        GameObject confirmLabelGO = new GameObject("ConfirmPasswordLabel");
        confirmLabelGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI confirmLabel = confirmLabelGO.AddComponent<TextMeshProUGUI>();
        confirmLabel.text = "Confirm Password:";
        confirmLabel.fontSize = 40;
        confirmLabel.alignment = TextAlignmentOptions.Left;
        confirmLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        confirmLabel.fontStyle = FontStyles.Bold;
        RectTransform confirmLabelRect = confirmLabelGO.GetComponent<RectTransform>();
        confirmLabelRect.anchorMin = new Vector2(0.5f, 1);
        confirmLabelRect.anchorMax = new Vector2(0.5f, 1);
        confirmLabelRect.sizeDelta = new Vector2(800, 50);
        confirmLabelRect.anchoredPosition = new Vector2(0, -830);

        // Create Confirm Password Input
        GameObject confirmGO = new GameObject("ConfirmPasswordInput");
        confirmGO.transform.SetParent(panelGO.transform, false);
        Image confirmImage = confirmGO.AddComponent<Image>();
        confirmImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        confirmImage.raycastTarget = true;
        TMP_InputField confirmInput = confirmGO.AddComponent<TMP_InputField>();
        confirmInput.inputType = TMP_InputField.InputType.Password;
        confirmInput.textViewport = confirmGO.GetComponent<RectTransform>();
        RectTransform confirmRect = confirmGO.GetComponent<RectTransform>();
        confirmRect.anchorMin = new Vector2(0.5f, 1);
        confirmRect.anchorMax = new Vector2(0.5f, 1);
        confirmRect.sizeDelta = new Vector2(800, 100);
        confirmRect.anchoredPosition = new Vector2(0, -920);

        // Add cyan glow to confirm field
        Outline confirmOutline = confirmGO.AddComponent<Outline>();
        confirmOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f);
        confirmOutline.effectDistance = new Vector2(2, 2);

        GameObject confirmTextGO = new GameObject("Text");
        confirmTextGO.transform.SetParent(confirmGO.transform, false);
        TextMeshProUGUI confirmTextMesh = confirmTextGO.AddComponent<TextMeshProUGUI>();
        confirmTextMesh.text = "Confirm password";
        confirmTextMesh.fontSize = 36;
        confirmTextMesh.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        confirmTextMesh.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform confirmTextRect = confirmTextGO.GetComponent<RectTransform>();
        confirmTextRect.anchorMin = Vector2.zero;
        confirmTextRect.anchorMax = Vector2.one;
        confirmTextRect.offsetMin = new Vector2(30, 0);
        confirmTextRect.offsetMax = new Vector2(-30, 0);
        confirmInput.textComponent = confirmTextMesh;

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
        messageRect.anchoredPosition = new Vector2(0, -1020);
        messageGO.SetActive(false);

        // Create Signup Button - JOIN BATTLE theme
        GameObject signupBtnGO = new GameObject("SignupButton");
        signupBtnGO.transform.SetParent(panelGO.transform, false);
        Image signupBtnImage = signupBtnGO.AddComponent<Image>();
        signupBtnImage.color = new Color(0.1f, 0.6f, 0.2f, 1f); // Green
        signupBtnImage.raycastTarget = true;
        Button signupBtn = signupBtnGO.AddComponent<Button>();
        signupBtn.targetGraphic = signupBtnImage;
        RectTransform signupBtnRect = signupBtnGO.GetComponent<RectTransform>();
        signupBtnRect.anchorMin = new Vector2(0.5f, 0);
        signupBtnRect.anchorMax = new Vector2(0.5f, 0);
        signupBtnRect.sizeDelta = new Vector2(350, 120);
        signupBtnRect.anchoredPosition = new Vector2(-220, 20);

        // Add green glow to signup button
        Outline signupOutline = signupBtnGO.AddComponent<Outline>();
        signupOutline.effectColor = new Color(0.3f, 1f, 0.3f, 0.6f);
        signupOutline.effectDistance = new Vector2(3, 3);

        GameObject signupTextGO = new GameObject("Text");
        signupTextGO.transform.SetParent(signupBtnGO.transform, false);
        TextMeshProUGUI signupBtnText = signupTextGO.AddComponent<TextMeshProUGUI>();
        signupBtnText.text = "CREATE ACCOUNT";
        signupBtnText.fontSize = 36;
        signupBtnText.alignment = TextAlignmentOptions.Center;
        signupBtnText.color = Color.white;
        signupBtnText.fontStyle = FontStyles.Bold;
        RectTransform signupTextRect = signupTextGO.GetComponent<RectTransform>();
        signupTextRect.anchorMin = Vector2.zero;
        signupTextRect.anchorMax = Vector2.one;
        signupTextRect.offsetMin = Vector2.zero;
        signupTextRect.offsetMax = Vector2.zero;

        // Create Back Button
        GameObject backBtnGO = new GameObject("BackButton");
        backBtnGO.transform.SetParent(panelGO.transform, false);
        Image backBtnImage = backBtnGO.AddComponent<Image>();
        backBtnImage.color = new Color(0.15f, 0.45f, 0.7f, 1f); // Blue
        backBtnImage.raycastTarget = true;
        Button backBtn = backBtnGO.AddComponent<Button>();
        backBtn.targetGraphic = backBtnImage;
        RectTransform backBtnRect = backBtnGO.GetComponent<RectTransform>();
        backBtnRect.anchorMin = new Vector2(0.5f, 0);
        backBtnRect.anchorMax = new Vector2(0.5f, 0);
        backBtnRect.sizeDelta = new Vector2(350, 120);
        backBtnRect.anchoredPosition = new Vector2(220, 20);

        // Add blue glow to back button
        Outline backOutline = backBtnGO.AddComponent<Outline>();
        backOutline.effectColor = new Color(0.3f, 0.8f, 1f, 0.6f);
        backOutline.effectDistance = new Vector2(3, 3);

        GameObject backTextGO = new GameObject("Text");
        backTextGO.transform.SetParent(backBtnGO.transform, false);
        TextMeshProUGUI backBtnText = backTextGO.AddComponent<TextMeshProUGUI>();
        backBtnText.text = "GO BACK";
        backBtnText.fontSize = 36;
        backBtnText.alignment = TextAlignmentOptions.Center;
        backBtnText.color = Color.white;
        backBtnText.fontStyle = FontStyles.Bold;
        RectTransform backTextRect = backTextGO.GetComponent<RectTransform>();
        backTextRect.anchorMin = Vector2.zero;
        backTextRect.anchorMax = Vector2.one;
        backTextRect.offsetMin = Vector2.zero;
        backTextRect.offsetMax = Vector2.zero;

        // Assign to SignupUI script
        SignupUI signupUI = canvas.GetComponent<SignupUI>();
        if (signupUI == null)
            signupUI = canvas.gameObject.AddComponent<SignupUI>();

        signupUI.fullNameInput = fullNameInput;
        signupUI.usernameInput = usernameInput;
        signupUI.passwordInput = passwordInput;
        signupUI.confirmPasswordInput = confirmInput;
        signupUI.messageText = messageText;
        signupUI.signupButton = signupBtn;
        signupUI.backButton = backBtn;

        // ===== CREATE PASSWORD RESET PANEL =====
        GameObject resetPanelGO = new GameObject("PasswordResetPanel");
        resetPanelGO.transform.SetParent(canvasTransform, false);
        resetPanelGO.SetActive(false); // Start hidden
        Image resetPanelImage = resetPanelGO.AddComponent<Image>();
        resetPanelImage.color = new Color(0.12f, 0.15f, 0.25f, 0.95f); // Deep navy
        resetPanelImage.raycastTarget = true;
        RectTransform resetPanelRect = resetPanelGO.GetComponent<RectTransform>();
        resetPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        resetPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        resetPanelRect.sizeDelta = new Vector2(900, 1300); // Mobile with extra height
        resetPanelRect.anchoredPosition = Vector2.zero;

        // Add glowing golden border to reset panel
        Outline resetPanelOutline = resetPanelGO.AddComponent<Outline>();
        resetPanelOutline.effectColor = new Color(1f, 0.8f, 0f, 0.6f);
        resetPanelOutline.effectDistance = new Vector2(3, 3);

        // Reset Panel Title
        GameObject resetTitleGO = new GameObject("Title");
        resetTitleGO.transform.SetParent(resetPanelGO.transform, false);
        TextMeshProUGUI resetTitle = resetTitleGO.AddComponent<TextMeshProUGUI>();
        resetTitle.text = "RESET PASSWORD";
        resetTitle.fontSize = 60;
        resetTitle.alignment = TextAlignmentOptions.Center;
        resetTitle.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        resetTitle.fontStyle = FontStyles.Bold;
        RectTransform resetTitleRect = resetTitleGO.GetComponent<RectTransform>();
        resetTitleRect.anchorMin = new Vector2(0.5f, 1);
        resetTitleRect.anchorMax = new Vector2(0.5f, 1);
        resetTitleRect.sizeDelta = new Vector2(800, 100);
        resetTitleRect.anchoredPosition = new Vector2(0, -80);

        // Add golden glow to title
        Outline resetTitleOutline = resetTitleGO.AddComponent<Outline>();
        resetTitleOutline.effectColor = new Color(1f, 0.5f, 0f, 0.8f);
        resetTitleOutline.effectDistance = new Vector2(4, 4);

        // Reset - Username Label
        GameObject resetUsernameLabelGO = new GameObject("UsernameLabel");
        resetUsernameLabelGO.transform.SetParent(resetPanelGO.transform, false);
        TextMeshProUGUI resetUsernameLabel = resetUsernameLabelGO.AddComponent<TextMeshProUGUI>();
        resetUsernameLabel.text = "Username:";
        resetUsernameLabel.fontSize = 40;
        resetUsernameLabel.alignment = TextAlignmentOptions.Left;
        resetUsernameLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        resetUsernameLabel.fontStyle = FontStyles.Bold;
        RectTransform resetUsernameLabelRect = resetUsernameLabelGO.GetComponent<RectTransform>();
        resetUsernameLabelRect.anchorMin = new Vector2(0.5f, 1);
        resetUsernameLabelRect.anchorMax = new Vector2(0.5f, 1);
        resetUsernameLabelRect.sizeDelta = new Vector2(800, 50);
        resetUsernameLabelRect.anchoredPosition = new Vector2(0, -250);

        // Reset - Username Input
        GameObject resetUsernameGO = new GameObject("UsernameInput");
        resetUsernameGO.transform.SetParent(resetPanelGO.transform, false);
        Image resetUsernameImage = resetUsernameGO.AddComponent<Image>();
        resetUsernameImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        resetUsernameImage.raycastTarget = true;
        TMP_InputField resetUsernameInput = resetUsernameGO.AddComponent<TMP_InputField>();
        resetUsernameInput.textViewport = resetUsernameGO.GetComponent<RectTransform>();
        RectTransform resetUsernameRect = resetUsernameGO.GetComponent<RectTransform>();
        resetUsernameRect.anchorMin = new Vector2(0.5f, 1);
        resetUsernameRect.anchorMax = new Vector2(0.5f, 1);
        resetUsernameRect.sizeDelta = new Vector2(800, 100);
        resetUsernameRect.anchoredPosition = new Vector2(0, -320);

        // Add cyan glow to username field
        Outline resetUsernameOutline = resetUsernameGO.AddComponent<Outline>();
        resetUsernameOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f);
        resetUsernameOutline.effectDistance = new Vector2(2, 2);

        GameObject resetUserTextGO = new GameObject("Text");
        resetUserTextGO.transform.SetParent(resetUsernameGO.transform, false);
        TextMeshProUGUI resetUserTextMesh = resetUserTextGO.AddComponent<TextMeshProUGUI>();
        resetUserTextMesh.text = "Enter username";
        resetUserTextMesh.fontSize = 36;
        resetUserTextMesh.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        resetUserTextMesh.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform resetUserTextRect = resetUserTextGO.GetComponent<RectTransform>();
        resetUserTextRect.anchorMin = Vector2.zero;
        resetUserTextRect.anchorMax = Vector2.one;
        resetUserTextRect.offsetMin = new Vector2(30, 0);
        resetUserTextRect.offsetMax = new Vector2(-30, 0);
        resetUsernameInput.textComponent = resetUserTextMesh;

        // Reset - Reset Code Label
        GameObject resetCodeLabelGO = new GameObject("ResetCodeLabel");
        resetCodeLabelGO.transform.SetParent(resetPanelGO.transform, false);
        TextMeshProUGUI resetCodeLabel = resetCodeLabelGO.AddComponent<TextMeshProUGUI>();
        resetCodeLabel.text = "Reset Code:";
        resetCodeLabel.fontSize = 40;
        resetCodeLabel.alignment = TextAlignmentOptions.Left;
        resetCodeLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        resetCodeLabel.fontStyle = FontStyles.Bold;
        RectTransform resetCodeLabelRect = resetCodeLabelGO.GetComponent<RectTransform>();
        resetCodeLabelRect.anchorMin = new Vector2(0.5f, 1);
        resetCodeLabelRect.anchorMax = new Vector2(0.5f, 1);
        resetCodeLabelRect.sizeDelta = new Vector2(800, 50);
        resetCodeLabelRect.anchoredPosition = new Vector2(0, -400);

        // Reset - Reset Code Input
        GameObject resetCodeGO = new GameObject("ResetCodeInput");
        resetCodeGO.transform.SetParent(resetPanelGO.transform, false);
        Image resetCodeImage = resetCodeGO.AddComponent<Image>();
        resetCodeImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        resetCodeImage.raycastTarget = true;
        TMP_InputField resetCodeInput = resetCodeGO.AddComponent<TMP_InputField>();
        resetCodeInput.textViewport = resetCodeGO.GetComponent<RectTransform>();
        RectTransform resetCodeRect = resetCodeGO.GetComponent<RectTransform>();
        resetCodeRect.anchorMin = new Vector2(0.5f, 1);
        resetCodeRect.anchorMax = new Vector2(0.5f, 1);
        resetCodeRect.sizeDelta = new Vector2(800, 100);
        resetCodeRect.anchoredPosition = new Vector2(0, -470);

        // Add cyan glow to reset code field
        Outline resetCodeOutline = resetCodeGO.AddComponent<Outline>();
        resetCodeOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f);
        resetCodeOutline.effectDistance = new Vector2(2, 2);

        GameObject resetCodeTextGO = new GameObject("Text");
        resetCodeTextGO.transform.SetParent(resetCodeGO.transform, false);
        TextMeshProUGUI resetCodeTextMesh = resetCodeTextGO.AddComponent<TextMeshProUGUI>();
        resetCodeTextMesh.text = "Enter reset code";
        resetCodeTextMesh.fontSize = 36;
        resetCodeTextMesh.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        resetCodeTextMesh.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform resetCodeTextRect = resetCodeTextGO.GetComponent<RectTransform>();
        resetCodeTextRect.anchorMin = Vector2.zero;
        resetCodeTextRect.anchorMax = Vector2.one;
        resetCodeTextRect.offsetMin = new Vector2(30, 0);
        resetCodeTextRect.offsetMax = new Vector2(-30, 0);
        resetCodeInput.textComponent = resetCodeTextMesh;

        // Reset - New Password Label
        GameObject resetNewPassLabelGO = new GameObject("NewPasswordLabel");
        resetNewPassLabelGO.transform.SetParent(resetPanelGO.transform, false);
        TextMeshProUGUI resetNewPassLabel = resetNewPassLabelGO.AddComponent<TextMeshProUGUI>();
        resetNewPassLabel.text = "New Password:";
        resetNewPassLabel.fontSize = 40;
        resetNewPassLabel.alignment = TextAlignmentOptions.Left;
        resetNewPassLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        resetNewPassLabel.fontStyle = FontStyles.Bold;
        RectTransform resetNewPassLabelRect = resetNewPassLabelGO.GetComponent<RectTransform>();
        resetNewPassLabelRect.anchorMin = new Vector2(0.5f, 1);
        resetNewPassLabelRect.anchorMax = new Vector2(0.5f, 1);
        resetNewPassLabelRect.sizeDelta = new Vector2(800, 50);
        resetNewPassLabelRect.anchoredPosition = new Vector2(0, -540);

        // Reset - New Password Input
        GameObject resetNewPassGO = new GameObject("NewPasswordInput");
        resetNewPassGO.transform.SetParent(resetPanelGO.transform, false);
        Image resetNewPassImage = resetNewPassGO.AddComponent<Image>();
        resetNewPassImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        resetNewPassImage.raycastTarget = true;
        TMP_InputField resetNewPassInput = resetNewPassGO.AddComponent<TMP_InputField>();
        resetNewPassInput.inputType = TMP_InputField.InputType.Password;
        resetNewPassInput.textViewport = resetNewPassGO.GetComponent<RectTransform>();
        RectTransform resetNewPassRect = resetNewPassGO.GetComponent<RectTransform>();
        resetNewPassRect.anchorMin = new Vector2(0.5f, 1);
        resetNewPassRect.anchorMax = new Vector2(0.5f, 1);
        resetNewPassRect.sizeDelta = new Vector2(800, 100);
        resetNewPassRect.anchoredPosition = new Vector2(0, -620);

        // Add cyan glow to new password field
        Outline resetNewPassOutline = resetNewPassGO.AddComponent<Outline>();
        resetNewPassOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f);
        resetNewPassOutline.effectDistance = new Vector2(2, 2);

        GameObject resetNewPassTextGO = new GameObject("Text");
        resetNewPassTextGO.transform.SetParent(resetNewPassGO.transform, false);
        TextMeshProUGUI resetNewPassTextMesh = resetNewPassTextGO.AddComponent<TextMeshProUGUI>();
        resetNewPassTextMesh.text = "New password";
        resetNewPassTextMesh.fontSize = 36;
        resetNewPassTextMesh.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        resetNewPassTextMesh.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform resetNewPassTextRect = resetNewPassTextGO.GetComponent<RectTransform>();
        resetNewPassTextRect.anchorMin = Vector2.zero;
        resetNewPassTextRect.anchorMax = Vector2.one;
        resetNewPassTextRect.offsetMin = new Vector2(30, 0);
        resetNewPassTextRect.offsetMax = new Vector2(-30, 0);
        resetNewPassInput.textComponent = resetNewPassTextMesh;

        // Reset - Confirm Password Label
        GameObject resetConfirmPassLabelGO = new GameObject("ConfirmPasswordLabel");
        resetConfirmPassLabelGO.transform.SetParent(resetPanelGO.transform, false);
        TextMeshProUGUI resetConfirmPassLabel = resetConfirmPassLabelGO.AddComponent<TextMeshProUGUI>();
        resetConfirmPassLabel.text = "Confirm Password:";
        resetConfirmPassLabel.fontSize = 40;
        resetConfirmPassLabel.alignment = TextAlignmentOptions.Left;
        resetConfirmPassLabel.color = new Color(1f, 0.85f, 0.1f, 1f); // Golden
        resetConfirmPassLabel.fontStyle = FontStyles.Bold;
        RectTransform resetConfirmPassLabelRect = resetConfirmPassLabelGO.GetComponent<RectTransform>();
        resetConfirmPassLabelRect.anchorMin = new Vector2(0.5f, 1);
        resetConfirmPassLabelRect.anchorMax = new Vector2(0.5f, 1);
        resetConfirmPassLabelRect.sizeDelta = new Vector2(800, 50);
        resetConfirmPassLabelRect.anchoredPosition = new Vector2(0, -690);

        // Reset - Confirm Password Input
        GameObject resetConfirmPassGO = new GameObject("ConfirmPasswordInput");
        resetConfirmPassGO.transform.SetParent(resetPanelGO.transform, false);
        Image resetConfirmPassImage = resetConfirmPassGO.AddComponent<Image>();
        resetConfirmPassImage.color = new Color(0.2f, 0.25f, 0.35f, 1f); // Dark blue
        resetConfirmPassImage.raycastTarget = true;
        TMP_InputField resetConfirmPassInput = resetConfirmPassGO.AddComponent<TMP_InputField>();
        resetConfirmPassInput.inputType = TMP_InputField.InputType.Password;
        resetConfirmPassInput.textViewport = resetConfirmPassGO.GetComponent<RectTransform>();
        RectTransform resetConfirmPassRect = resetConfirmPassGO.GetComponent<RectTransform>();
        resetConfirmPassRect.anchorMin = new Vector2(0.5f, 1);
        resetConfirmPassRect.anchorMax = new Vector2(0.5f, 1);
        resetConfirmPassRect.sizeDelta = new Vector2(800, 100);
        resetConfirmPassRect.anchoredPosition = new Vector2(0, -770);

        // Add cyan glow to confirm password field
        Outline resetConfirmPassOutline = resetConfirmPassGO.AddComponent<Outline>();
        resetConfirmPassOutline.effectColor = new Color(0.2f, 0.9f, 1f, 0.4f);
        resetConfirmPassOutline.effectDistance = new Vector2(2, 2);

        GameObject resetConfirmPassTextGO = new GameObject("Text");
        resetConfirmPassTextGO.transform.SetParent(resetConfirmPassGO.transform, false);
        TextMeshProUGUI resetConfirmPassTextMesh = resetConfirmPassTextGO.AddComponent<TextMeshProUGUI>();
        resetConfirmPassTextMesh.text = "Confirm password";
        resetConfirmPassTextMesh.fontSize = 36;
        resetConfirmPassTextMesh.color = new Color(0.7f, 0.7f, 0.7f, 1f);
        resetConfirmPassTextMesh.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform resetConfirmPassTextRect = resetConfirmPassTextGO.GetComponent<RectTransform>();
        resetConfirmPassTextRect.anchorMin = Vector2.zero;
        resetConfirmPassTextRect.anchorMax = Vector2.one;
        resetConfirmPassTextRect.offsetMin = new Vector2(30, 0);
        resetConfirmPassTextRect.offsetMax = new Vector2(-30, 0);
        resetConfirmPassInput.textComponent = resetConfirmPassTextMesh;

        // Reset - Message Text
        GameObject resetMessageGO = new GameObject("MessageText");
        resetMessageGO.transform.SetParent(resetPanelGO.transform, false);
        TextMeshProUGUI resetMessageText = resetMessageGO.AddComponent<TextMeshProUGUI>();
        resetMessageText.text = "";
        resetMessageText.fontSize = 28;
        resetMessageText.alignment = TextAlignmentOptions.Center;
        resetMessageText.color = new Color(1f, 0.4f, 0.4f, 1f); // Red error color
        RectTransform resetMessageRect = resetMessageGO.GetComponent<RectTransform>();
        resetMessageRect.anchorMin = new Vector2(0.5f, 1);
        resetMessageRect.anchorMax = new Vector2(0.5f, 1);
        resetMessageRect.sizeDelta = new Vector2(800, 80);
        resetMessageRect.anchoredPosition = new Vector2(0, -890);
        resetMessageGO.SetActive(false);

        // Reset - Reset Button
        GameObject resetBtnGO = new GameObject("ResetButton");
        resetBtnGO.transform.SetParent(resetPanelGO.transform, false);
        Image resetBtnImage = resetBtnGO.AddComponent<Image>();
        resetBtnImage.color = new Color(0.1f, 0.6f, 0.2f, 1f); // Green
        resetBtnImage.raycastTarget = true;
        Button resetBtn = resetBtnGO.AddComponent<Button>();
        resetBtn.targetGraphic = resetBtnImage;
        RectTransform resetBtnRect = resetBtnGO.GetComponent<RectTransform>();
        resetBtnRect.anchorMin = new Vector2(0.5f, 0);
        resetBtnRect.anchorMax = new Vector2(0.5f, 0);
        resetBtnRect.sizeDelta = new Vector2(350, 120);
        resetBtnRect.anchoredPosition = new Vector2(-220, 80);

        // Add green glow to reset button
        Outline resetBtnOutline = resetBtnGO.AddComponent<Outline>();
        resetBtnOutline.effectColor = new Color(0.3f, 1f, 0.3f, 0.6f);
        resetBtnOutline.effectDistance = new Vector2(3, 3);

        GameObject resetBtnTextGO = new GameObject("Text");
        resetBtnTextGO.transform.SetParent(resetBtnGO.transform, false);
        TextMeshProUGUI resetBtnText = resetBtnTextGO.AddComponent<TextMeshProUGUI>();
        resetBtnText.text = "RESET PASSWORD";
        resetBtnText.fontSize = 32;
        resetBtnText.alignment = TextAlignmentOptions.Center;
        resetBtnText.color = Color.white;
        resetBtnText.fontStyle = FontStyles.Bold;
        RectTransform resetBtnTextRect = resetBtnTextGO.GetComponent<RectTransform>();
        resetBtnTextRect.anchorMin = Vector2.zero;
        resetBtnTextRect.anchorMax = Vector2.one;
        resetBtnTextRect.offsetMin = Vector2.zero;
        resetBtnTextRect.offsetMax = Vector2.zero;

        // Reset - Back Button
        GameObject resetBackBtnGO = new GameObject("BackButton");
        resetBackBtnGO.transform.SetParent(resetPanelGO.transform, false);
        Image resetBackBtnImage = resetBackBtnGO.AddComponent<Image>();
        resetBackBtnImage.color = new Color(0.15f, 0.45f, 0.7f, 1f); // Blue
        resetBackBtnImage.raycastTarget = true;
        Button resetBackBtn = resetBackBtnGO.AddComponent<Button>();
        resetBackBtn.targetGraphic = resetBackBtnImage;
        RectTransform resetBackBtnRect = resetBackBtnGO.GetComponent<RectTransform>();
        resetBackBtnRect.anchorMin = new Vector2(0.5f, 0);
        resetBackBtnRect.anchorMax = new Vector2(0.5f, 0);
        resetBackBtnRect.sizeDelta = new Vector2(350, 120);
        resetBackBtnRect.anchoredPosition = new Vector2(220, 80);

        // Add blue glow to back button
        Outline resetBackBtnOutline = resetBackBtnGO.AddComponent<Outline>();
        resetBackBtnOutline.effectColor = new Color(0.3f, 0.8f, 1f, 0.6f);
        resetBackBtnOutline.effectDistance = new Vector2(3, 3);

        GameObject resetBackBtnTextGO = new GameObject("Text");
        resetBackBtnTextGO.transform.SetParent(resetBackBtnGO.transform, false);
        TextMeshProUGUI resetBackBtnText = resetBackBtnTextGO.AddComponent<TextMeshProUGUI>();
        resetBackBtnText.text = "GO BACK";
        resetBackBtnText.fontSize = 36;
        resetBackBtnText.alignment = TextAlignmentOptions.Center;
        resetBackBtnText.color = Color.white;
        resetBackBtnText.fontStyle = FontStyles.Bold;
        RectTransform resetBackBtnTextRect = resetBackBtnTextGO.GetComponent<RectTransform>();
        resetBackBtnTextRect.anchorMin = Vector2.zero;
        resetBackBtnTextRect.anchorMax = Vector2.one;
        resetBackBtnTextRect.offsetMin = Vector2.zero;
        resetBackBtnTextRect.offsetMax = Vector2.zero;

        // Add password reset handler
        PasswordReset passwordReset = canvas.GetComponent<PasswordReset>();
        if (passwordReset == null)
            passwordReset = canvas.gameObject.AddComponent<PasswordReset>();

        // Wire up reset button to password reset
        resetBtn.onClick.AddListener(() =>
        {
            passwordReset.ResetPassword(
                resetUsernameInput.text,
                resetCodeInput.text,
                resetNewPassInput.text,
                resetConfirmPassInput.text,
                resetMessageText
            );
        });

        // Wire up back button to show login panel and hide reset panel
        resetBackBtn.onClick.AddListener(() =>
        {
            resetPanelGO.SetActive(false);
            // Show the login panel by finding it
            Transform loginPanel = canvasTransform.Find("LoginPanel");
            if (loginPanel != null)
                loginPanel.gameObject.SetActive(true);
        });

        Debug.Log("✅ Signup scene setup complete!");
    }
}
