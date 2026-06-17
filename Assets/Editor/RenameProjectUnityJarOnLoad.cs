using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class RenameProjectUnityJarOnLoad
{
    static RenameProjectUnityJarOnLoad()
    {
        TryRenameProjectJar();
    }

    [MenuItem("Tools/Rename project unity-classes.jar to unity-classes-project.jar")]
    public static void ManualRun()
    {
        TryRenameProjectJar();
        EditorUtility.DisplayDialog("Rename Unity JAR", "Rename attempt complete. Check console for details.", "OK");
    }

    private static void TryRenameProjectJar()
    {
        string projectLibs = Path.Combine(Application.dataPath, "Plugins", "Android", "libs");
        if (!Directory.Exists(projectLibs)) return;
        string original = Path.Combine(projectLibs, "unity-classes.jar");
        string renamed = Path.Combine(projectLibs, "unity-classes-project.jar");
        try
        {
            if (File.Exists(original))
            {
                // If renamed already exists remove it to allow move
                if (File.Exists(renamed)) File.Delete(renamed);
                File.Move(original, renamed);
                AssetDatabase.Refresh();
                Debug.Log("RenameProjectUnityJarOnLoad: renamed unity-classes.jar -> unity-classes-project.jar");
            }
            else
            {
                Debug.Log("RenameProjectUnityJarOnLoad: no project unity-classes.jar found to rename.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("RenameProjectUnityJarOnLoad: failed to rename unity-classes.jar: " + e.Message);
        }
    }
}
