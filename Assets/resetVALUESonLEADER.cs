using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChangeTMPTexts : MonoBehaviour
{
    public Button triggerButton;       // Assign your button
    public TMP_Text[] tmpTexts;        // Assign ANY number of TMP texts here

    private string finalText = "unkonown\t00:00:00\t\t1";

    void Start()
    {
        triggerButton.onClick.AddListener(UpdateAllTexts);
    }

    void UpdateAllTexts()
    {
        foreach (TMP_Text t in tmpTexts)
        {
            t.text = finalText;
        }
    }
}
