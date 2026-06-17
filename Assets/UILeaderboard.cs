using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class UILeaderboard : MonoBehaviour
{
    public static UILeaderboard Instance;

    public TMP_Text leaderboardText;

    private void Awake()
    {
        Instance = this;
    }

    public void ShowLeaderboard(List<LeaderboardEntry> entries)
    {
        leaderboardText.text = "RESULTS:\n";

        int rank = 1;
        foreach (var e in entries)
        {
            leaderboardText.text += $"{rank}. Player {e.clientId} - {e.time:F2}s\n";
            rank++;
        }
    }
}
