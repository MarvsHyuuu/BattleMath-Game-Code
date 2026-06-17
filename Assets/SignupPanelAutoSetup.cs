using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Auto-creates SignupPanel with all UI elements
/// Attach to any GameObject and it will create a complete SignupPanel
/// </summary>
public class SignupPanelAutoSetup : MonoBehaviour
{
    void Start()
    {
        Debug.Log("[SignupPanelAutoSetup] Creating SignupPanel...");
        
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[SignupPanelAutoSetup] ❌ Canvas not found!");
            return;
        }

        Transform canvasTransform = canvas.transform;

        // Check if SignupPanel already exists
        if (canvasTransform.Find("SignupPanel") != null)
        {
            Debug.Log("[SignupPanelAutoSetup] SignupPanel already exists, skipping creation");
            Destroy(gameObject);
            return;
        }

        // Create SignupPanel background
        GameObject signupPanelGO = new GameObject("SignupPanel");
        signupPanelGO.transform.SetParent(canvasTransform, false);
        Image panelImage = signupPanelGO.AddComponent<Image>();
        panelImage.color = new Color(0.15f, 0.08f, 0.05f, 0.95f);  // Medieval dark brown
        
        RectTransform panelRect = signupPanelGO.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        // Add SignupUI component
        SignupUI signupUI = signupPanelGO.AddComponent<SignupUI>();

        // Create Title
        CreateTitle(signupPanelGO);
        
        // Create Subtitle
        GameObject subtitleGO = new GameObject("Subtitle");
        subtitleGO.transform.SetParent(signupPanelGO.transform, false);
        TextMeshProUGUI subtitleText = subtitleGO.AddComponent<TextMeshProUGUI>();
        subtitleText.text = "Create your account";
        subtitleText.fontSize = 42;
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.color = new Color(0.2f, 0.9f, 1f, 1f);  // Cyan
        RectTransform subtitleRect = subtitleGO.GetComponent<RectTransform>();
        subtitleRect.anchorMin = new Vector2(0.5f, 0.5f);
        subtitleRect.anchorMax = new Vector2(0.5f, 0.5f);
        subtitleRect.sizeDelta = new Vector2(900, 100);
        subtitleRect.anchoredPosition = new Vector2(0, 230);

        // Create Username Label
        GameObject usernameNameGO = new GameObject("UsernameLabel");
        usernameNameGO.transform.SetParent(signupPanelGO.transform, false);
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
        GameObject usernameGO = CreateInputField(signupPanelGO, "UsernameInput", "Enter username", 70);
        signupUI.usernameInput = usernameGO.GetComponent<TMP_InputField>();

        // Create Full Name Label
        GameObject fullNameLabelGO = new GameObject("FullNameLabel");
        fullNameLabelGO.transform.SetParent(signupPanelGO.transform, false);
        TextMeshProUGUI fullNameLabelText = fullNameLabelGO.AddComponent<TextMeshProUGUI>();
        fullNameLabelText.text = "Full Name:";
        fullNameLabelText.fontSize = 50;
        fullNameLabelText.alignment = TextAlignmentOptions.Center;
        fullNameLabelText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
        RectTransform fullNameLabelRect = fullNameLabelGO.GetComponent<RectTransform>();
        fullNameLabelRect.anchorMin = new Vector2(0.5f, 0.5f);
        fullNameLabelRect.anchorMax = new Vector2(0.5f, 0.5f);
        fullNameLabelRect.sizeDelta = new Vector2(920, 70);
        fullNameLabelRect.anchoredPosition = new Vector2(0, -10);

        // Create Full Name Input
        GameObject fullNameGO = CreateInputField(signupPanelGO, "FullNameInput", "Enter full name", -100);
        signupUI.fullNameInput = fullNameGO.GetComponent<TMP_InputField>();

        // Create Password Label
        GameObject passwordNameGO = new GameObject("PasswordLabel");
        passwordNameGO.transform.SetParent(signupPanelGO.transform, false);
        TextMeshProUGUI passwordNameText = passwordNameGO.AddComponent<TextMeshProUGUI>();
        passwordNameText.text = "Password:";
        passwordNameText.fontSize = 50;
        passwordNameText.alignment = TextAlignmentOptions.Center;
        passwordNameText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
        RectTransform passwordNameRect = passwordNameGO.GetComponent<RectTransform>();
        passwordNameRect.anchorMin = new Vector2(0.5f, 0.5f);
        passwordNameRect.anchorMax = new Vector2(0.5f, 0.5f);
        passwordNameRect.sizeDelta = new Vector2(920, 70);
        passwordNameRect.anchoredPosition = new Vector2(0, -180);
        
        // Create Password Input
        GameObject passwordGO = CreateInputField(signupPanelGO, "PasswordInput", "Enter password", -270);
        TMP_InputField passwordInput = passwordGO.GetComponent<TMP_InputField>();
        passwordInput.inputType = TMP_InputField.InputType.Password;
        signupUI.passwordInput = passwordInput;

        // Create Confirm Password Label
        GameObject confirmPassLabelGO = new GameObject("ConfirmPasswordLabel");
        confirmPassLabelGO.transform.SetParent(signupPanelGO.transform, false);
        TextMeshProUGUI confirmPassLabelText = confirmPassLabelGO.AddComponent<TextMeshProUGUI>();
        confirmPassLabelText.text = "Confirm Password:";
        confirmPassLabelText.fontSize = 50;
        confirmPassLabelText.alignment = TextAlignmentOptions.Center;
        confirmPassLabelText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
        RectTransform confirmPassLabelRect = confirmPassLabelGO.GetComponent<RectTransform>();
        confirmPassLabelRect.anchorMin = new Vector2(0.5f, 0.5f);
        confirmPassLabelRect.anchorMax = new Vector2(0.5f, 0.5f);
        confirmPassLabelRect.sizeDelta = new Vector2(920, 70);
        confirmPassLabelRect.anchoredPosition = new Vector2(0, -350);

        // Create Confirm Password Input
        GameObject confirmPassGO = CreateInputField(signupPanelGO, "ConfirmPasswordInput", "Confirm password", -440);
        TMP_InputField confirmPassInput = confirmPassGO.GetComponent<TMP_InputField>();
        confirmPassInput.inputType = TMP_InputField.InputType.Password;
        signupUI.confirmPasswordInput = confirmPassInput;

        // Create Signup Button
        GameObject signupBtnGO = CreateButton(signupPanelGO, "SignupButton", "CREATE ACCOUNT", -640, new Color(0.1f, 0.6f, 0.2f, 1f));
        signupUI.signupButton = signupBtnGO.GetComponent<Button>();

        // Create Back Button
        GameObject backBtnGO = CreateButton(signupPanelGO, "BackButton", "BACK", -800, new Color(0.15f, 0.45f, 0.7f, 1f));
        signupUI.backButton = backBtnGO.GetComponent<Button>();

        // Create Message Text
        GameObject messageGO = new GameObject("MessageText");
        messageGO.transform.SetParent(signupPanelGO.transform, false);
        TextMeshProUGUI messageText = messageGO.AddComponent<TextMeshProUGUI>();
        messageText.text = "";
        messageText.fontSize = 48;
        messageText.alignment = TextAlignmentOptions.Center;
        messageText.color = new Color(1f, 0.2f, 0.2f, 1f);
        RectTransform messageRect = messageGO.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(0.5f, 0.5f);
        messageRect.anchorMax = new Vector2(0.5f, 0.5f);
        messageRect.sizeDelta = new Vector2(800, 120);
        messageRect.anchoredPosition = new Vector2(0, -920);
        signupUI.messageText = messageText;

        Debug.Log("[SignupPanelAutoSetup] ✅ SignupPanel created successfully!");
        Destroy(gameObject);
    }

    private void CreateTitle(GameObject parent)
    {
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(parent.transform, false);
        TextMeshProUGUI titleText = titleGO.AddComponent<TextMeshProUGUI>();
        titleText.text = "SIGNUP";
        titleText.fontSize = 100;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.85f, 0.1f, 1f);  // Medieval gold
        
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
        
        // Create text display component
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
        if (color == new Color(0.1f, 0.6f, 0.2f, 1f))  // Green button
            outline.effectColor = new Color(0.3f, 1f, 0.3f, 0.6f);
        else  // Blue button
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
