using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Non-Blocking Firebase Diagnostic
/// Logs everything but doesn't interfere with game
/// </summary>
public class FirebaseComprehensiveDiagnostic : MonoBehaviour
{
    private bool showUI = false;
    private Vector2 scrollPosition = Vector2.zero;
    private string diagnosticOutput = "";

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
        Debug.Log("\n" + new string('=', 80));
        Debug.Log("FIREBASE DIAGNOSTIC STARTING - Check logs below");
        Debug.Log(new string('=', 80) + "\n");
        
        StartCoroutine(RunFullDiagnostics());
    }

    private IEnumerator RunFullDiagnostics()
    {
        LogMessage("\n--- SYSTEM INFORMATION ---");
        LogMessage($"Platform: {Application.platform}");
        LogMessage($"Unity Version: {Application.unityVersion}");
        LogMessage($"Device Model: {SystemInfo.deviceModel}");

#if UNITY_ANDROID
        LogMessage("✅ Targeting Android");
#else
        LogMessage("❌ Not targeting Android");
#endif

        LogMessage("\n--- SCRIPTING DEFINE SYMBOLS ---");
#if FIREBASE_INSTALLED
        LogMessage("✅ FIREBASE_INSTALLED symbol DEFINED");
#else
        LogMessage("❌ FIREBASE_INSTALLED symbol NOT DEFINED");
#endif

        LogMessage("\n--- NETWORK STATUS ---");
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            LogMessage("❌ NO INTERNET CONNECTION");
        }
        else if (Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork)
        {
            LogMessage("✅ Connected via Mobile Data");
        }
        else if (Application.internetReachability == NetworkReachability.ReachableViaLocalAreaNetwork)
        {
            LogMessage("✅ Connected via WiFi");
        }

        LogMessage("\n--- FIREBASE MANAGER STATUS ---");
        yield return new WaitForSeconds(1);
        
        var fm = FirebaseManager.Instance;
        LogMessage($"IsInitialized: {fm.IsInitialized}");
        LogMessage($"IsOnline: {fm.IsOnline}");

        LogMessage("\n--- DIAGNOSTIC COMPLETE ---");
        LogMessage("Check console for full details");
        LogMessage("Press 'D' to toggle this overlay");
    }

    private void LogMessage(string message)
    {
        Debug.Log("[DIAGNOSTIC] " + message);
        diagnosticOutput += message + "\n";
    }

    private void Update()
    {
        // Press 'D' to toggle UI visibility
        if (Input.GetKeyDown(KeyCode.D))
        {
            showUI = !showUI;
        }
    }

    private void OnGUI()
    {
        if (!showUI) return;

        // Semi-transparent background
        GUI.backgroundColor = new Color(0, 0, 0, 0.7f);
        GUILayout.BeginArea(new Rect(10, 10, Screen.width - 20, Screen.height - 20));
        
        GUILayout.Box("Firebase Diagnostic (Press D to hide)");
        
        scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Height(Screen.height - 80));
        GUILayout.TextArea(diagnosticOutput, GUILayout.ExpandHeight(true));
        GUILayout.EndScrollView();
        
        if (GUILayout.Button("Close (or press D)", GUILayout.Height(40)))
        {
            showUI = false;
        }
        
        GUILayout.EndArea();
    }
}

