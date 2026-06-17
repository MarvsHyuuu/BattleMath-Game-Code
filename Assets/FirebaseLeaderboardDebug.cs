using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Debug script to test Firebase leaderboard save/load cycle
/// Attach to a GameObject in a test scene to verify the flow works
/// </summary>
public class FirebaseLeaderboardDebug : MonoBehaviour
{
    private FirebaseLeaderboardHelper leaderboardHelper;

    void Start()
    {
        // Initialize the leaderboard helper
        leaderboardHelper = gameObject.AddComponent<FirebaseLeaderboardHelper>();
        
        Debug.Log("========== FIREBASE LEADERBOARD DEBUG TEST START ==========");
        Debug.Log("[Debug] Waiting 2 seconds for Firebase to initialize...");
        
        StartCoroutine(RunTest());
    }

    IEnumerator RunTest()
    {
        yield return new WaitForSeconds(2f);
        
        // Step 1: Submit a test score
        Debug.Log("\n[Test] STEP 1: Submitting test score...");
        leaderboardHelper.SubmitScore("lvl_test", "TestPlayer123", 45.5f, (success, rank) =>
        {
            Debug.Log($"[Test] Score submitted: success={success}, rank={rank}");
        });
        
        yield return new WaitForSeconds(2f);
        
        // Step 2: Load the leaderboard
        Debug.Log("\n[Test] STEP 2: Loading leaderboard...");
        leaderboardHelper.GetLeaderboard("lvl_test", (entries) =>
        {
            if (entries == null)
            {
                Debug.LogError("[Test] ❌ FAIL: Entries list is NULL!");
                return;
            }
            
            Debug.Log($"[Test] ✅ SUCCESS: Loaded {entries.Count} entries");
            
            foreach (var entry in entries)
            {
                Debug.Log($"[Test]   {entry.rank}. {entry.playerName} - {entry.time}s");
            }
            
            if (entries.Count > 0)
            {
                Debug.Log("\n========== FIREBASE LEADERBOARD DEBUG TEST PASSED ==========");
            }
            else
            {
                Debug.LogError("\n========== FIREBASE LEADERBOARD DEBUG TEST FAILED - NO DATA ==========");
            }
        });
    }
}
