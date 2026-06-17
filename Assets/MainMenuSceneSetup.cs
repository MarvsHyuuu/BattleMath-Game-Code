using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class MainMenuSceneSetup : MonoBehaviour
{
    [ContextMenu("Setup Main Menu Scene")]
    public void SetupMainMenuScene()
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
            scaler.referenceResolution = new Vector2(1080, 1920);
        }

        Transform canvasTransform = canvas.transform;

        // Create Background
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

        // Create Main Panel
        GameObject panelGO = new GameObject("MainPanel");
        panelGO.transform.SetParent(canvasTransform, false);
        Image panelImage = panelGO.AddComponent<Image>();
        panelImage.color = new Color(0.12f, 0.15f, 0.25f, 0.95f);
        panelImage.raycastTarget = true;
        RectTransform panelRect = panelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(900, 1200);
        panelRect.anchoredPosition = Vector2.zero;

        // Add glow outline
        Outline panelOutline = panelGO.AddComponent<Outline>();
        panelOutline.effectColor = new Color(1f, 0.8f, 0f, 0.6f);
        panelOutline.effectDistance = new Vector2(3, 3);

        // Create Title
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "BATTLEMATH";
        titleText.fontSize = 70;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.85f, 0.1f, 1f);
        titleText.fontStyle = FontStyles.Bold;
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1);
        titleRect.anchorMax = new Vector2(0.5f, 1);
        titleRect.sizeDelta = new Vector2(800, 120);
        titleRect.anchoredPosition = new Vector2(0, -100);

        Outline titleOutline = titleGO.AddComponent<Outline>();
        titleOutline.effectColor = new Color(1f, 0.5f, 0f, 0.8f);
        titleOutline.effectDistance = new Vector2(4, 4);

        // Create Welcome Text
        GameObject welcomeGO = new GameObject("WelcomeText");
        welcomeGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI welcomeText = welcomeGO.AddComponent<TextMeshProUGUI>();
        welcomeText.text = "Welcome, Player!";
        welcomeText.fontSize = 40;
        welcomeText.alignment = TextAlignmentOptions.Center;
        welcomeText.color = new Color(0.2f, 0.9f, 1f, 1f);
        RectTransform welcomeRect = welcomeGO.GetComponent<RectTransform>();
        welcomeRect.anchorMin = new Vector2(0.5f, 1);
        welcomeRect.anchorMax = new Vector2(0.5f, 1);
        welcomeRect.sizeDelta = new Vector2(800, 80);
        welcomeRect.anchoredPosition = new Vector2(0, -240);

        // Create User Type Text
        GameObject userTypeGO = new GameObject("UserTypeText");
        userTypeGO.transform.SetParent(panelGO.transform, false);
        TextMeshProUGUI userTypeText = userTypeGO.AddComponent<TextMeshProUGUI>();
        userTypeText.text = "Student Account";
        userTypeText.fontSize = 28;
        userTypeText.alignment = TextAlignmentOptions.Center;
        userTypeText.color = new Color(1f, 0.85f, 0.1f, 1f);
        RectTransform userTypeRect = userTypeGO.GetComponent<RectTransform>();
        userTypeRect.anchorMin = new Vector2(0.5f, 1);
        userTypeRect.anchorMax = new Vector2(0.5f, 1);
        userTypeRect.sizeDelta = new Vector2(800, 60);
        userTypeRect.anchoredPosition = new Vector2(0, -320);

        // Create Play Button
        GameObject playBtnGO = new GameObject("PlayButton");
        playBtnGO.transform.SetParent(panelGO.transform, false);
        Image playBtnImage = playBtnGO.AddComponent<Image>();
        playBtnImage.color = new Color(0.1f, 0.6f, 0.2f, 1f);
        playBtnImage.raycastTarget = true;
        Button playBtn = playBtnGO.AddComponent<Button>();
        playBtn.targetGraphic = playBtnImage;
        RectTransform playBtnRect = playBtnGO.GetComponent<RectTransform>();
        playBtnRect.anchorMin = new Vector2(0.5f, 0);
        playBtnRect.anchorMax = new Vector2(0.5f, 0);
        playBtnRect.sizeDelta = new Vector2(360, 120);
        playBtnRect.anchoredPosition = new Vector2(0, 300);

        Outline playOutline = playBtnGO.AddComponent<Outline>();
        playOutline.effectColor = new Color(0.3f, 1f, 0.3f, 0.6f);
        playOutline.effectDistance = new Vector2(3, 3);

        GameObject playTextGO = new GameObject("Text");
        playTextGO.transform.SetParent(playBtnGO.transform, false);
        TextMeshProUGUI playBtnText = playTextGO.AddComponent<TextMeshProUGUI>();
        playBtnText.text = "START PLAYING";
        playBtnText.fontSize = 40;
        playBtnText.alignment = TextAlignmentOptions.Center;
        playBtnText.color = Color.white;
        playBtnText.fontStyle = FontStyles.Bold;
        RectTransform playTextRect = playTextGO.GetComponent<RectTransform>();
        playTextRect.anchorMin = Vector2.zero;
        playTextRect.anchorMax = Vector2.one;
        playTextRect.offsetMin = Vector2.zero;
        playTextRect.offsetMax = Vector2.zero;

        // Create Leaderboard Button
        GameObject leaderBtnGO = new GameObject("LeaderboardButton");
        leaderBtnGO.transform.SetParent(panelGO.transform, false);
        Image leaderBtnImage = leaderBtnGO.AddComponent<Image>();
        leaderBtnImage.color = new Color(0.15f, 0.45f, 0.7f, 1f);
        leaderBtnImage.raycastTarget = true;
        Button leaderBtn = leaderBtnGO.AddComponent<Button>();
        leaderBtn.targetGraphic = leaderBtnImage;
        RectTransform leaderBtnRect = leaderBtnGO.GetComponent<RectTransform>();
        leaderBtnRect.anchorMin = new Vector2(0.5f, 0);
        leaderBtnRect.anchorMax = new Vector2(0.5f, 0);
        leaderBtnRect.sizeDelta = new Vector2(360, 100);
        leaderBtnRect.anchoredPosition = new Vector2(0, 170);

        Outline leaderOutline = leaderBtnGO.AddComponent<Outline>();
        leaderOutline.effectColor = new Color(0.3f, 0.8f, 1f, 0.6f);
        leaderOutline.effectDistance = new Vector2(3, 3);

        GameObject leaderTextGO = new GameObject("Text");
        leaderTextGO.transform.SetParent(leaderBtnGO.transform, false);
        TextMeshProUGUI leaderBtnText = leaderTextGO.AddComponent<TextMeshProUGUI>();
        leaderBtnText.text = "LEADERBOARD";
        leaderBtnText.fontSize = 36;
        leaderBtnText.alignment = TextAlignmentOptions.Center;
        leaderBtnText.color = Color.white;
        leaderBtnText.fontStyle = FontStyles.Bold;
        RectTransform leaderTextRect = leaderTextGO.GetComponent<RectTransform>();
        leaderTextRect.anchorMin = Vector2.zero;
        leaderTextRect.anchorMax = Vector2.one;
        leaderTextRect.offsetMin = Vector2.zero;
        leaderTextRect.offsetMax = Vector2.zero;

        // Create Logout Button
        GameObject logoutBtnGO = new GameObject("LogoutButton");
        logoutBtnGO.transform.SetParent(panelGO.transform, false);
        Image logoutBtnImage = logoutBtnGO.AddComponent<Image>();
        logoutBtnImage.color = new Color(0.6f, 0.2f, 0.1f, 1f);
        logoutBtnImage.raycastTarget = true;
        Button logoutBtn = logoutBtnGO.AddComponent<Button>();
        logoutBtn.targetGraphic = logoutBtnImage;
        RectTransform logoutBtnRect = logoutBtnGO.GetComponent<RectTransform>();
        logoutBtnRect.anchorMin = new Vector2(0.5f, 0);
        logoutBtnRect.anchorMax = new Vector2(0.5f, 0);
        logoutBtnRect.sizeDelta = new Vector2(360, 100);
        logoutBtnRect.anchoredPosition = new Vector2(0, 40);

        Outline logoutOutline = logoutBtnGO.AddComponent<Outline>();
        logoutOutline.effectColor = new Color(1f, 0.4f, 0.3f, 0.6f);
        logoutOutline.effectDistance = new Vector2(3, 3);

        GameObject logoutTextGO = new GameObject("Text");
        logoutTextGO.transform.SetParent(logoutBtnGO.transform, false);
        TextMeshProUGUI logoutBtnText = logoutTextGO.AddComponent<TextMeshProUGUI>();
        logoutBtnText.text = "LOGOUT";
        logoutBtnText.fontSize = 36;
        logoutBtnText.alignment = TextAlignmentOptions.Center;
        logoutBtnText.color = Color.white;
        logoutBtnText.fontStyle = FontStyles.Bold;
        RectTransform logoutTextRect = logoutTextGO.GetComponent<RectTransform>();
        logoutTextRect.anchorMin = Vector2.zero;
        logoutTextRect.anchorMax = Vector2.one;
        logoutTextRect.offsetMin = Vector2.zero;
        logoutTextRect.offsetMax = Vector2.zero;

        // Create LoginPanel if it doesn't exist
        GameObject loginPanelGO = canvasTransform.Find("LoginPanel")?.gameObject;
        if (loginPanelGO == null)
        {
            loginPanelGO = new GameObject("LoginPanel");
            loginPanelGO.transform.SetParent(canvasTransform, false);
            Image loginPanelImage = loginPanelGO.AddComponent<Image>();
            loginPanelImage.color = new Color(0.12f, 0.15f, 0.25f, 1f);
            RectTransform loginPanelRect = loginPanelGO.GetComponent<RectTransform>();
            loginPanelRect.anchorMin = Vector2.zero;
            loginPanelRect.anchorMax = Vector2.one;
            loginPanelRect.offsetMin = Vector2.zero;
            loginPanelRect.offsetMax = Vector2.zero;
            
            // Add LoginUI component to LoginPanel
            LoginUI loginUI = loginPanelGO.AddComponent<LoginUI>();
            Debug.Log("[MainMenuSceneSetup] ✅ Created LoginPanel with LoginUI");
        }

        // Create SignupPanel if it doesn't exist
        GameObject signupPanelGO = canvasTransform.Find("SignupPanel")?.gameObject;
        if (signupPanelGO == null)
        {
            signupPanelGO = new GameObject("SignupPanel");
            signupPanelGO.transform.SetParent(canvasTransform, false);
            Image signupPanelImage = signupPanelGO.AddComponent<Image>();
            signupPanelImage.color = new Color(0.12f, 0.15f, 0.25f, 1f);
            RectTransform signupPanelRect = signupPanelGO.GetComponent<RectTransform>();
            signupPanelRect.anchorMin = Vector2.zero;
            signupPanelRect.anchorMax = Vector2.one;
            signupPanelRect.offsetMin = Vector2.zero;
            signupPanelRect.offsetMax = Vector2.zero;
            
            // Add SignupUI component to SignupPanel
            SignupUI signupUI = signupPanelGO.AddComponent<SignupUI>();
            Debug.Log("[MainMenuSceneSetup] ✅ Created SignupPanel with SignupUI");
        }

        // Assign to MainMenuUI script
        MainMenuUI mainMenuUI = canvas.GetComponent<MainMenuUI>();
        if (mainMenuUI == null)
            mainMenuUI = canvas.gameObject.AddComponent<MainMenuUI>();

        mainMenuUI.welcomeText = welcomeText;
        mainMenuUI.userTypeText = userTypeText;
        mainMenuUI.playButton = playBtn;
        mainMenuUI.leaderboardButton = leaderBtn;
        mainMenuUI.logoutButton = logoutBtn;
        
        // Assign LoginPanel and SignupPanel to MainMenuUI
        mainMenuUI.loginPanel = loginPanelGO;
        mainMenuUI.signupPanel = signupPanelGO;
        mainMenuUI.mainMenuPanel = panelGO;  // The main menu panel
        
        Debug.Log("✅ Main Menu scene setup complete!");
    }
}
