using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Lightweight on-screen Firebase runtime debugger.
/// Shows FirebaseManager status and writes a small status file to persistentDataPath so you can retrieve it from the device.
/// Auto-creates itself at runtime if not present.
/// </summary>
public class FirebaseRuntimeDebugger : MonoBehaviour
{
    private string status = "(not checked)";
    private string details = "";
    private float lastCheck = 0f;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        CheckOnce();
    }

    void CheckOnce()
    {
        try
        {
            var fm = FirebaseManager.Instance;
            status = $"IsInitialized={fm.IsInitialized}  IsOnline={fm.IsOnline}";
            details = DateTime.UtcNow.ToString("o") + " - Checked FirebaseManager state.";
        }
        catch (Exception ex)
        {
            status = "Exception while checking FirebaseManager";
            details = ex.ToString();
        }

        // Append runtime packaging manifest (if present) for diagnostics
        try
        {
            string manifestPath = Path.Combine(Application.streamingAssetsPath, "firebase_package_manifest.txt");
            string manifestContents = null;
            if (File.Exists(manifestPath))
            {
                manifestContents = File.ReadAllText(manifestPath);
            }
            else
            {
                // On some platforms StreamingAssets is inside a compressed path; attempt to read via UnityWebRequest
                // We'll do a lightweight attempt that may fail silently.
                manifestContents = null;
            }

            if (!string.IsNullOrEmpty(manifestContents))
            {
                details += "\nPackaged files:\n" + manifestContents;
            }
        }
        catch (Exception) { }

        SaveStatusToFile();
        lastCheck = Time.time;
    }

    void SaveStatusToFile()
    {
        try
        {
            string path = Path.Combine(Application.persistentDataPath, "firebase_status.txt");
            File.AppendAllText(path, DateTime.UtcNow.ToString("o") + " | " + status + "\n" + details + "\n\n");
        }
        catch (Exception) { }
    }

    // Disabled: On-screen debug display for cleaner emulator/build
    /*
    void OnGUI()
    {
        GUI.backgroundColor = Color.black;
        GUILayout.BeginArea(new Rect(8, 8, Screen.width - 16, 120), GUI.skin.box);
        GUILayout.Label("Firebase Runtime Debugger", EditorStyleBold());
        GUILayout.Label(status);
        GUILayout.Label(details, GUILayout.Height(40));

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Re-check now", GUILayout.Width(120))) CheckOnce();
        if (GUILayout.Button("Save status file now", GUILayout.Width(160))) SaveStatusToFile();
        GUILayout.EndHorizontal();

        GUILayout.EndArea();
    }
    */

    GUIStyle EditorStyleBold()
    {
        var s = new GUIStyle(GUI.skin.label);
        s.fontStyle = FontStyle.Bold;
        s.fontSize = 14;
        return s;
    }

    // Auto-create if not present
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureExists()
    {
        if (UnityEngine.Object.FindObjectOfType<FirebaseRuntimeDebugger>() == null)
        {
            var go = new GameObject("FirebaseRuntimeDebugger");
            go.AddComponent<FirebaseRuntimeDebugger>();
        }
    }
}
