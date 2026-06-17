using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Auto-creates LoginPanel with all UI elements
/// Attach to any GameObject and it will create a complete LoginPanel
/// </summary>
public class LoginPanelSetup : MonoBehaviour
{
    void Start()
    {
        Debug.Log("[LoginPanelSetup] Creating LoginPanel...");
        
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[LoginPanelSetup] ❌ Canvas not found!");
            return;
        }

        Transform canvasTransform = canvas.transform;

        // Check if LoginPanel already exists
        if (canvasTransform.Find("LoginPanel") != null)
        {
            Debug.Log("[LoginPanelSetup] LoginPanel already exists, skipping creation");
            Destroy(gameObject);
            return;
        }

        // Create LoginPanel background
        GameObject loginPanelGO = new GameObject("LoginPanel");
        loginPanelGO.transform.SetParent(canvasTransform, false);
        Image panelImage = loginPanelGO.AddComponent<Image>();
        panelImage.color = new Color(0.15f, 0.08f, 0.05f, 0.95f);  // Medieval dark brown
        
        RectTransform panelRect = loginPanelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // Add LoginUI component
        LoginUI loginUI = loginPanelGO.AddComponent<LoginUI>();

        // Create Title
        CreateTitle(loginPanelGO);
        
        // Create Subtitle
        GameObject subtitleGO = new GameObject("Subtitle");
        subtitleGO.transform.SetParent(loginPanelGO.transform, false);
        TextMeshProUGUI subtitleText = subtitleGO.AddComponent<TextMeshProUGUI>();
        subtitleText.text = "Enter your credentials";
        subtitleText.fontSize = 42;
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.color = new Color(0.2f, 0.9f, 1f, 1f);  // Cyan like MainMenu welcome
        RectTransform subtitleRect = subtitleGO.GetComponent<RectTransform>();
        subtitleRect.anchorMin = new Vector2(0.5f, 0.5f);
        subtitleRect.anchorMax = new Vector2(0.5f, 0.5f);
        subtitleRect.sizeDelta = new Vector2(900, 100);
        subtitleRect.anchoredPosition = new Vector2(0, 250);

        // Create Username Label
        GameObject usernameNameGO = new GameObject("UsernameLabel");
        usernameNameGO.transform.SetParent(loginPanelGO.transform, false);
        TextMeshProUGUI usernameNameText = usernameNameGO.AddComponent<TextMeshProUGUI>();
        usernameNameText.text = "Username:";
        usernameNameText.fontSize = 50;
        usernameNameText.alignment = TextAlignmentOptions.Center;
        usernameNameText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
        RectTransform usernameNameRect = usernameNameGO.GetComponent<RectTransform>();
        usernameNameRect.anchorMin = new Vector2(0.5f, 0.5f);
        usernameNameRect.anchorMax = new Vector2(0.5f, 0.5f);
        usernameNameRect.sizeDelta = new Vector2(920, 70);
        usernameNameRect.anchoredPosition = new Vector2(0, 160);
        
        // Create Username Input
        GameObject usernameGO = CreateInputField(loginPanelGO, "UsernameInput", "Enter username", 70);
        loginUI.usernameInput = usernameGO.GetComponent<TMP_InputField>();

        // Create Password Label
        GameObject passwordNameGO = new GameObject("PasswordLabel");
        passwordNameGO.transform.SetParent(loginPanelGO.transform, false);
        TextMeshProUGUI passwordNameText = passwordNameGO.AddComponent<TextMeshProUGUI>();
        passwordNameText.text = "Password:";
        passwordNameText.fontSize = 50;
        passwordNameText.alignment = TextAlignmentOptions.Center;
        passwordNameText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
        RectTransform passwordNameRect = passwordNameGO.GetComponent<RectTransform>();
        passwordNameRect.anchorMin = new Vector2(0.5f, 0.5f);
        passwordNameRect.anchorMax = new Vector2(0.5f, 0.5f);
        passwordNameRect.sizeDelta = new Vector2(920, 70);
        passwordNameRect.anchoredPosition = new Vector2(0, -60);
        
        // Create Password Input
        GameObject passwordGO = CreateInputField(loginPanelGO, "PasswordInput", "Enter password", -150);
        TMP_InputField passwordInput = passwordGO.GetComponent<TMP_InputField>();
        passwordInput.inputType = TMP_InputField.InputType.Password;
        loginUI.passwordInput = passwordInput;

        // Create Login Button
        GameObject loginBtnGO = CreateButton(loginPanelGO, "LoginButton", "LOGIN", -320, new Color(0.1f, 0.6f, 0.2f, 1f));
        loginUI.loginButton = loginBtnGO.GetComponent<Button>();

        // Create Signup Button
        GameObject signupBtnGO = CreateButton(loginPanelGO, "SignupButton", "NEW PLAYER", -480, new Color(0.15f, 0.45f, 0.7f, 1f));
        loginUI.signupButton = signupBtnGO.GetComponent<Button>();

        // Create Message Text
        GameObject messageGO = new GameObject("MessageText");
        messageGO.transform.SetParent(loginPanelGO.transform, false);
        TextMeshProUGUI messageText = messageGO.AddComponent<TextMeshProUGUI>();
        messageText.text = "";
        messageText.fontSize = 48;
        messageText.alignment = TextAlignmentOptions.Center;
        messageText.color = new Color(1f, 0.2f, 0.2f, 1f);
        RectTransform messageRect = messageGO.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0.5f, 0.5f);
        messageRect.anchorMax = new Vector2(0.5f, 0.5f);
        messageRect.sizeDelta = new Vector2(800, 120);
        messageRect.anchoredPosition = new Vector2(0, -640);
        loginUI.messageText = messageText;

        Debug.Log("[LoginPanelSetup] ✅ LoginPanel created successfully!");
        Destroy(gameObject);
    }

    private void CreateTitle(GameObject parent)
    {
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(parent.transform, false);
        TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "LOGIN";
        titleText.fontSize = 100;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Game gold color
        
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.sizeDelta = new Vector2(900, 160);
        titleRect.anchoredPosition = new Vector2(0, 330);
    }

    private GameObject CreateInputField(GameObject parent, string name, string placeholder, float yPos)
    {
        GameObject inputGO = new GameObject(name);
        inputGO.transform.SetParent(parent.transform, false);
        
        Image bgImage = inputGO.AddComponent<Image>();
        bgImage.color = new Color(0.12f, 0.1f, 0.08f, 1f);  // Medieval dark stone
        
        RectTransform rect = inputGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(920, 140);
        rect.anchoredPosition = new Vector2(0, yPos);
        
        // Create text component
        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(inputGO.transform, false);
        TextMeshProUGUI textComponent = textGO.AddComponent<TextMeshProUGUI>();
        textComponent.text = "";
        textComponent.fontSize = 80;
        textComponent.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
        textComponent.alignment = TextAlignmentOptions.Left;
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(30, 0);
        textRect.offsetMax = new Vector2(-30, 0);
        
        // Create placeholder component
        GameObject placeholderGO = new GameObject("Placeholder");
        placeholderGO.transform.SetParent(inputGO.transform, false);
        TextMeshProUGUI placeholderComponent = placeholderGO.AddComponent<TextMeshProUGUI>();
        placeholderComponent.text = placeholder;
        placeholderComponent.fontSize = 80;
        placeholderComponent.color = new Color(0.8f, 0.7f, 0.4f, 0.5f);  // Medieval gold faded
        placeholderComponent.alignment = TextAlignmentOptions.Left;
        
        RectTransform placeholderRect = placeholderGO.GetComponent<RectTransform>();
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = new Vector2(30, 0);
        placeholderRect.offsetMax = new Vector2(-30, 0);
        
        // Setup InputField
        TMP_InputField inputField = inputGO.AddComponent<TMP_InputField>();
        inputField.textComponent = textComponent;
        inputField.placeholder = placeholderComponent;
        
        return inputGO;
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
        else  // Blue SIGNUP button
            outline.effectColor = new Color(0.3f, 0.8f, 1f, 0.6f);
        outline.effectDistance = new Vector2(3, 3);
        
        RectTransform rect = btnGO.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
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
        
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        return btnGO;
    }
}
