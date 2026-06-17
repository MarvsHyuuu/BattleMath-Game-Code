using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class MultiplayerGameManager : NetworkBehaviour
{
    public static MultiplayerGameManager Instance;

    private Dictionary<ulong, float> finishTimes = new Dictionary<ulong, float>();

    public override void OnNetworkSpawn()
    {
        Instance = this;
    }

    public void RegisterFinishTime(ulong clientId, float time)
    {
        if (!finishTimes.ContainsKey(clientId))
            finishTimes.Add(clientId, time);

        // when all players have finished
        if (finishTimes.Count == NetworkManager.Singleton.ConnectedClients.Count)
        {
            BroadcastLeaderboardClientRpc(
                finishTimes.Keys.ToArray(),
                finishTimes.Values.ToArray()
            );
        }
    }

    [ClientRpc]
    private void BroadcastLeaderboardClientRpc(ulong[] ids, float[] times)
    {
        // Convert to a usable list
        List<LeaderboardEntry> entries = new List<LeaderboardEntry>();

        for (int i = 0; i < ids.Length; i++)
            entries.Add(new LeaderboardEntry(ids[i], times[i]));

        // Sort by time
        entries = entries.OrderBy(e => e.time).ToList();

        // Call UI manager on each client
        UILeaderboard.Instance.ShowLeaderboard(entries);
    }
}

public struct LeaderboardEntry
{
    public ulong clientId;
    public float time;

    public LeaderboardEntry(ulong id, float t)
    {
        clientId = id;
        time = t;
    }
}
