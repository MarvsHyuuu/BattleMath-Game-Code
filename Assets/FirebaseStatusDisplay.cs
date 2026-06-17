using UnityEngine;

/// <summary>
/// Quick Firebase Status Display
/// Add this to any GameObject to see Firebase status in-game
/// </summary>
public class FirebaseStatusDisplay : MonoBehaviour
{
    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 400, 150));
        
        GUILayout.Box("Firebase Status", GUILayout.ExpandWidth(true));
        
        var fm = FirebaseManager.Instance;
        
        GUILayout.Label($"IsInitialized: {fm.IsInitialized}", GUILayout.Height(30));
        GUILayout.Label($"IsOnline: {fm.IsOnline}", GUILayout.Height(30));
        
        // Color code based on status
        if (fm.IsInitialized && fm.IsOnline)
        {
            GUILayout.Label("Status: ✅ ONLINE", GUILayout.Height(30));
        }
        else
        {
            GUILayout.Label("Status: ❌ OFFLINE (Using Local Storage)", GUILayout.Height(30));
        }
        
        GUILayout.EndArea();
    }
}
