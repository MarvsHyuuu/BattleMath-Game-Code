using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class EnsureFirebaseAarAndJsonInPlugins : IPreprocessBuildWithReport
{
    public int callbackOrder => 1;

    [MenuItem("Tools/Ensure Firebase AARs and google-services.json in Plugins/Android/libs")]
    public static void EnsureMenu()
    {
        EnsureFiles();
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        EnsureFiles();
    }

    private static void EnsureFiles()
    {
        string pluginsLibs = Path.Combine(Application.dataPath, "Plugins", "Android", "libs");
        Directory.CreateDirectory(pluginsLibs);

        // Copy google-services.json if present in project root Assets
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string[] jsonCandidates = new string[] {
            Path.Combine(Application.dataPath, "Plugins", "Android", "google-services.json"),
            Path.Combine(projectRoot, "google-services.json"),
            Path.Combine(Application.dataPath, "google-services.json")
        };

        foreach (var candidate in jsonCandidates)
        {
            if (File.Exists(candidate))
            {
                string dst = Path.Combine(pluginsLibs, "google-services.json");
                File.Copy(candidate, dst, true);
                Debug.Log($"EnsureFirebaseAarAndJsonInPlugins: Copied google-services.json from '{candidate}' to '{dst}'");
                break;
            }
        }

        // Copy firebase AARs from GeneratedLocalRepo into plugins libs to ensure inclusion
        string generatedRepo = Path.Combine(Application.dataPath, "GeneratedLocalRepo");
        if (Directory.Exists(generatedRepo))
        {
            string[] aarFiles = Directory.GetFiles(generatedRepo, "*.aar", SearchOption.AllDirectories);
            int copied = 0;
            foreach (var aar in aarFiles)
            {
                string fileName = Path.GetFileName(aar);
                if (fileName.StartsWith("firebase-") || fileName.Contains("play-services") || fileName.Contains("gms") )
                {
                    string dest = Path.Combine(pluginsLibs, fileName);
                    try
                    {
                        File.Copy(aar, dest, true);
                        copied++;
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"EnsureFirebaseAarAndJsonInPlugins: failed to copy '{aar}': {e.Message}");
                    }
                }
            }
            if (copied > 0)
            {
                AssetDatabase.Refresh();
                Debug.Log($"EnsureFirebaseAarAndJsonInPlugins: Copied {copied} AAR(s) to Plugins/Android/libs.");
                // Also write a manifest into StreamingAssets so the built player can inspect what was packaged
                try
                {
                    string streaming = Path.Combine(Application.dataPath, "StreamingAssets");
                    Directory.CreateDirectory(streaming);
                    string manifestPath = Path.Combine(streaming, "firebase_package_manifest.txt");
                    using (var sw = new StreamWriter(manifestPath, false))
                    {
                        sw.WriteLine("Manifest generated: " + DateTime.UtcNow.ToString("o"));
                        foreach (var f in Directory.GetFiles(pluginsLibs))
                        {
                            sw.WriteLine(Path.GetFileName(f));
                        }
                    }
                    AssetDatabase.Refresh();
                    Debug.Log($"EnsureFirebaseAarAndJsonInPlugins: Wrote manifest to {manifestPath}");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("EnsureFirebaseAarAndJsonInPlugins: failed writing manifest: " + e.Message);
                }
            }
            else
            {
                Debug.LogWarning("EnsureFirebaseAarAndJsonInPlugins: No firebase AARs found in GeneratedLocalRepo to copy.");
            }
        }
        else
        {
            Debug.LogWarning("EnsureFirebaseAarAndJsonInPlugins: GeneratedLocalRepo not found.");
        }
    }
}
