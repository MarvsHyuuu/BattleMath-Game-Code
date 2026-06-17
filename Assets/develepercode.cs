using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class develepercode : MonoBehaviour
{
    [Header("Unlock Stage Buttons")]
    public Button unlockStage1Button;
    public Button unlockStage2Button;
    public Button unlockStage3Button;
    public Button unlockStage4Button;

    [Header("Unlock All Stars Buttons")]
    public Button unlockAllStage1StarsButton;
    public Button unlockAllStage2StarsButton;
    public Button unlockAllStage3StarsButton;
    public Button unlockAllStage4StarsButton;

    void Start()
    {
        // Setup unlock stage buttons
        if (unlockStage1Button != null)
            unlockStage1Button.onClick.AddListener(UnlockStage1);

        if (unlockStage2Button != null)
            unlockStage2Button.onClick.AddListener(UnlockStage2);

        if (unlockStage3Button != null)
            unlockStage3Button.onClick.AddListener(UnlockStage3);

        if (unlockStage4Button != null)
            unlockStage4Button.onClick.AddListener(UnlockStage4);

        // Setup unlock all stars buttons
        if (unlockAllStage1StarsButton != null)
            unlockAllStage1StarsButton.onClick.AddListener(UnlockAllStage1Stars);

        if (unlockAllStage2StarsButton != null)
            unlockAllStage2StarsButton.onClick.AddListener(UnlockAllStage2Stars);

        if (unlockAllStage3StarsButton != null)
            unlockAllStage3StarsButton.onClick.AddListener(UnlockAllStage3Stars);

        if (unlockAllStage4StarsButton != null)
            unlockAllStage4StarsButton.onClick.AddListener(UnlockAllStage4Stars);
    }

    void UnlockStage1()
    {
        // Unlock all 5 buttons in Stage 1 (B1-B5)
        PlayerPrefs.SetInt("Unlocked_B1", 1);
        PlayerPrefs.SetInt("Unlocked_B2", 1);
        PlayerPrefs.SetInt("Unlocked_B3", 1);
        PlayerPrefs.SetInt("Unlocked_B4", 1);
        PlayerPrefs.SetInt("Unlocked_B5", 1);
        PlayerPrefs.Save();
        Debug.Log("All 5 buttons in Stage 1 (B1-B5) Unlocked!");
    }

    void UnlockStage2()
    {
        PlayerPrefs.SetInt("Unlocked_Stage2", 1);
        // Unlock all 5 buttons in Stage 2 (B6-B10)
        PlayerPrefs.SetInt("Unlocked_B6", 1);
        PlayerPrefs.SetInt("Unlocked_B7", 1);
        PlayerPrefs.SetInt("Unlocked_B8", 1);
        PlayerPrefs.SetInt("Unlocked_B9", 1);
        PlayerPrefs.SetInt("Unlocked_B10", 1);
        PlayerPrefs.Save();
        Debug.Log("Stage 2 and all 5 buttons (B6-B10) Unlocked!");
    }

    void UnlockStage3()
    {
        PlayerPrefs.SetInt("Unlocked_Stage3", 1);
        // Unlock all 5 buttons in Stage 3 (B11-B15)
        PlayerPrefs.SetInt("Unlocked_B11", 1);
        PlayerPrefs.SetInt("Unlocked_B12", 1);
        PlayerPrefs.SetInt("Unlocked_B13", 1);
        PlayerPrefs.SetInt("Unlocked_B14", 1);
        PlayerPrefs.SetInt("Unlocked_B15", 1);
        PlayerPrefs.Save();
        Debug.Log("Stage 3 and all 5 buttons (B11-B15) Unlocked!");
    }

    void UnlockStage4()
    {
        PlayerPrefs.SetInt("Unlocked_Stage4", 1);
        // Unlock all 5 buttons in Stage 4 (B16-B20)
        PlayerPrefs.SetInt("Unlocked_B16", 1);
        PlayerPrefs.SetInt("Unlocked_B17", 1);
        PlayerPrefs.SetInt("Unlocked_B18", 1);
        PlayerPrefs.SetInt("Unlocked_B19", 1);
        PlayerPrefs.SetInt("Unlocked_B20", 1);
        PlayerPrefs.Save();
        Debug.Log("Stage 4 and all 5 buttons (B16-B20) Unlocked!");
    }

    void UnlockAllStage1Stars()
    {
        // Stage 1: B1-B5 (Stage1_Stars to Stage5_Stars)
        PlayerPrefs.SetInt("Stage1_Stars", 3);
        PlayerPrefs.SetInt("Stage2_Stars", 3);
        PlayerPrefs.SetInt("Stage3_Stars", 3);
        PlayerPrefs.SetInt("Stage4_Stars", 3);
        PlayerPrefs.SetInt("Stage5_Stars", 3);
        PlayerPrefs.Save();
        Debug.Log("All Stage 1 Stars Unlocked (15 stars)!");
    }

    void UnlockAllStage2Stars()
    {
        // Stage 2: B6-B10 (Stage6_Stars to Stage10_Stars)
        PlayerPrefs.SetInt("Stage6_Stars", 3);
        PlayerPrefs.SetInt("Stage7_Stars", 3);
        PlayerPrefs.SetInt("Stage8_Stars", 3);
        PlayerPrefs.SetInt("Stage9_Stars", 3);
        PlayerPrefs.SetInt("Stage10_Stars", 3);
        PlayerPrefs.Save();
        Debug.Log("All Stage 2 Stars Unlocked (15 stars)!");
    }

    void UnlockAllStage3Stars()
    {
        // Stage 3: B11-B15 (Stage11_Stars to Stage15_Stars)
        PlayerPrefs.SetInt("Stage11_Stars", 3);
        PlayerPrefs.SetInt("Stage12_Stars", 3);
        PlayerPrefs.SetInt("Stage13_Stars", 3);
        PlayerPrefs.SetInt("Stage14_Stars", 3);
        PlayerPrefs.SetInt("Stage15_Stars", 3);
        PlayerPrefs.Save();
        Debug.Log("All Stage 3 Stars Unlocked (15 stars)!");
    }

    void UnlockAllStage4Stars()
    {
        // Stage 4: B16-B20 (Stage16_Stars to Stage20_Stars)
        PlayerPrefs.SetInt("Stage16_Stars", 3);
        PlayerPrefs.SetInt("Stage17_Stars", 3);
        PlayerPrefs.SetInt("Stage18_Stars", 3);
        PlayerPrefs.SetInt("Stage19_Stars", 3);
        PlayerPrefs.SetInt("Stage20_Stars", 3);
        PlayerPrefs.Save();
        Debug.Log("All Stage 4 Stars Unlocked (15 stars)!");
    }
}
