using UnityEngine;
using TMPro;

public class PlayerTimeDisplayTwoSame : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_Text text1;   // First TMP_Text to assign
    public TMP_Text text2;   // Second TMP_Text to assign

    [Header("Level Info")]
    public int levelNumber = 1;   // Level number to display

    private const string PlayerNameKey = "PlayerName";
    private const string TotalTimeKey = "Level1_TotalTime";

    void Start()
    {
        UpdateDisplay();
    }

    public void UpdateDisplay()
    {
        // Get player name
        string playerName = "N/A";
        if (PlayerPrefs.HasKey(PlayerNameKey))
            playerName = PlayerPrefs.GetString(PlayerNameKey);

        // Get total time saved as float
        string totalTimeStr = "00:00:00";
        if (PlayerPrefs.HasKey(TotalTimeKey))
        {
            float totalTime = PlayerPrefs.GetFloat(TotalTimeKey);
            totalTimeStr = SecondsToHHMMSS(totalTime);
        }

        // Format line: PlayerName      TotalTime      LevelNumber
        string displayLine = $"{playerName}\t\t{totalTimeStr}\t\t{levelNumber}";

        // Assign to both TMP_Texts
        if (text1 != null) text1.text = displayLine;
        if (text2 != null) text2.text = displayLine;
    }

    private string SecondsToHHMMSS(float seconds)
    {
        int h = (int)(seconds / 3600);
        int m = (int)((seconds % 3600) / 60);
        int s = (int)(seconds % 60);

        return string.Format("{0:00}:{1:00}:{2:00}", h, m, s);
    }
}
