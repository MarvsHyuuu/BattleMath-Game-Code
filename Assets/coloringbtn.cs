using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class UIButtonRainbowCycle : MonoBehaviour
{
    [Header("Assign Buttons (1–15)")]
    public Button button1;
    public Button button2;
    public Button button3;
    public Button button4;
    public Button button5;
    public Button button6;
    public Button button7;
    public Button button8;
    public Button button9;
    public Button button10;
    public Button button11;
    public Button button12;
    public Button button13;
    public Button button14;
    public Button button15;
    public Button button16;

    [Header("Speed Settings (seconds per full rainbow loop)")]
    [Range(0.1f, 10f)] public float cycleSpeed = 3f;

    void Start()
    {
        ApplyToButton(button1);
        ApplyToButton(button2);
        ApplyToButton(button3);
        ApplyToButton(button4);
        ApplyToButton(button5);
        ApplyToButton(button6);
        ApplyToButton(button7);
        ApplyToButton(button8);
        ApplyToButton(button9);
        ApplyToButton(button10);
        ApplyToButton(button11);
        ApplyToButton(button12);
        ApplyToButton(button13);
        ApplyToButton(button14);
        ApplyToButton(button15);
        ApplyToButton(button16);
    }

    void ApplyToButton(Button btn)
    {
        if (btn == null) return;

        // Disable default transition so our colors show correctly
        btn.transition = Selectable.Transition.None;

        // Start the rainbow animation
        StartCoroutine(RainbowLoop(btn));
    }

    IEnumerator RainbowLoop(Button btn)
    {
        Image img = btn.image;
        if (img == null) yield break;

        float hue = Random.value; // start at a random color

        while (true)
        {
            hue += Time.deltaTime / cycleSpeed;
            if (hue > 1f) hue -= 1f;

            Color color = Color.HSVToRGB(hue, 1f, 1f);
            img.color = color;

            yield return null;
        }
    }
}
