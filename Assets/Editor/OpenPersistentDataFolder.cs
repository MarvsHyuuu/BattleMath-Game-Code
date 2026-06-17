using UnityEditor;
using UnityEngine;
using System.Diagnostics;

public static class OpenPersistentDataFolder
{
    [MenuItem("Tools/Open Player Persistent Data Folder")]
    public static void OpenFolder()
    {
        string folder = Application.persistentDataPath;
        UnityEngine.Debug.Log("Opening persistent data folder: " + folder);
#if UNITY_EDITOR_WIN
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
#else
        Process.Start(folder);
#endif
    }
}
