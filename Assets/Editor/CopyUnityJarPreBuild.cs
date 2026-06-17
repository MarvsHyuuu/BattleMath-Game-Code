using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class CopyUnityJarPreBuild : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        CopyUnityJar();
    }

    [MenuItem("Tools/Copy Unity Android JAR to Project/libs")]
    public static void CopyUnityJarMenu()
    {
        CopyUnityJar();
    }

    static void CopyUnityJar()
    {
        try
        {
            string editorContents = EditorApplication.applicationContentsPath; // .../Editor/Data
            string projectLibs = Path.Combine(Application.dataPath, "Plugins", "Android", "libs");
            Directory.CreateDirectory(projectLibs);

            string[] candidates = new string[] {
                Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "Variations", "mono", "Release", "Classes", "java", "libs", "unity-classes.jar"),
                Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "Variations", "mono", "release", "Classes", "java", "libs", "unity-classes.jar"),
                Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "Variations", "mono", "Release", "Classes", "libs", "unity-classes.jar"),
                Path.Combine(editorContents, "PlaybackEngines", "AndroidPlayer", "Variations", "mono", "release", "Classes", "libs", "unity-classes.jar"),
                // Alternate path when EditorApplication.applicationContentsPath points to Editor/Data
                Path.Combine(Path.GetFullPath(Path.Combine(editorContents, "..")), "PlaybackEngines", "AndroidPlayer", "Variations", "mono", "Release", "Classes", "java", "libs", "unity-classes.jar")
            };

            string found = null;
            foreach (var c in candidates)
            {
                if (File.Exists(c))
                {
                    found = c;
                    break;
                }
            }

            if (found == null)
            {
                // If automatic search fails, prompt the user to locate the JAR interactively (Editor only)
                #if UNITY_EDITOR
                string picked = EditorUtility.OpenFilePanel("Locate unity-classes.jar", "", "jar");
                if (!string.IsNullOrEmpty(picked) && File.Exists(picked))
                {
                    found = picked;
                }
                else
                {
                    Debug.LogWarning("CopyUnityJarPreBuild: could not find unity-classes.jar automatically. You can pick it manually when prompted or place it into Assets/Plugins/Android/libs/");
                    return;
                }
                #else
                Debug.LogWarning("CopyUnityJarPreBuild: could not find unity-classes.jar in expected Unity install locations. Please locate unity-classes.jar and copy it into Assets/Plugins/Android/libs/");
                return;
                #endif
            }

            // Ensure we don't leave a file named unity-classes.jar in project libs (Unity also copies its own classes.jar there),
            // rename any existing project-provided unity-classes.jar to unity-classes-project.jar so source and Unity's copy don't target the same destination.
            string projectOriginal = Path.Combine(projectLibs, "unity-classes.jar");
            string projectRenamed = Path.Combine(projectLibs, "unity-classes-project.jar");
            try
            {
                if (File.Exists(projectOriginal))
                {
                    // If target renamed already exists, overwrite it
                    if (File.Exists(projectRenamed)) File.Delete(projectRenamed);
                    File.Move(projectOriginal, projectRenamed);
                    Debug.Log("CopyUnityJarPreBuild: renamed existing unity-classes.jar to unity-classes-project.jar to avoid duplicate copy.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("CopyUnityJarPreBuild: failed renaming existing unity-classes.jar: " + ex.Message);
            }

            string dest = Path.Combine(projectLibs, "unity-classes-project.jar");
            File.Copy(found, dest, true);
            Debug.Log("CopyUnityJarPreBuild: copied unity runtime jar to " + dest + " from " + found);
            AssetDatabase.Refresh();
        }
        catch (Exception ex)
        {
            Debug.LogError("CopyUnityJarPreBuild: error copying unity-classes.jar: " + ex.Message);
        }
    }
}
