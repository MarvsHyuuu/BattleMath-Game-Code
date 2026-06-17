using UnityEngine;
using UnityEngine.UI;

public class stage2lock : MonoBehaviour
{
    public Button stage1Button;
    public Button stage2Button;
    public Button stage3Button;
    public Button stage4Button;

    public float dimAlpha = 0.5f;

    void Start()
    {
        // Stage 1 is always unlocked
        EnableButton(stage1Button, true);

        // Stage 2–4 check PlayerPrefs
        EnableButton(stage2Button, PlayerPrefs.GetInt("Stage2Unlocked", 0) == 1);
        EnableButton(stage3Button, PlayerPrefs.GetInt("Stage3Unlocked", 0) == 1);
        EnableButton(stage4Button, PlayerPrefs.GetInt("Stage4Unlocked", 0) == 1);
    }

    void EnableButton(Button button, bool enabled)
    {
        button.interactable = enabled;

        Image img = button.GetComponent<Image>();
        if (img != null)
        {
            Color c = img.color;
            c.a = enabled ? 1f : dimAlpha;
            img.color = c;
        }

        // Optional: dim text too
        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            Color c = text.color;
            c.a = enabled ? 1f : dimAlpha;
            text.color = c;
        }
    }
}
