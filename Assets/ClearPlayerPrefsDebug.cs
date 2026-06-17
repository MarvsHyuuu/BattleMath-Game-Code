using UnityEngine;

/// <summary>
/// DEBUG ONLY: Clears PlayerPrefs on startup for testing
/// Remove this script after testing is complete
/// </summary>
public class ClearPlayerPrefsDebug : MonoBehaviour
{
    void Awake()
    {
        // DISABLED: This was clearing session data right after login
        // Debug.Log("[ClearPlayerPrefsDebug] 🧹 Clearing all PlayerPrefs for fresh test...");
        // PlayerPrefs.DeleteAll();
        // PlayerPrefs.Save();
        // Debug.Log("[ClearPlayerPrefsDebug] ✓ PlayerPrefs cleared!");
    }
}
