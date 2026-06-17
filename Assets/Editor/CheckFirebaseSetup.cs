using System.IO;
using UnityEditor;
using UnityEngine;

public static class CheckFirebaseSetup
{
    [MenuItem("Tools/Check Firebase Setup")]
    public static void RunChecks()
    {
        Debug.Log("[CheckFirebaseSetup] Starting checks...");

        // Check scripting define
        var defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android);
        Debug.Log($"[CheckFirebaseSetup] Android scripting defines: {defines}");
        if (!defines.Contains("FIREBASE_INSTALLED"))
            Debug.LogWarning("[CheckFirebaseSetup] FIREBASE_INSTALLED define is missing for Android.");

        // Check google-services.json
        string projectRoot = Application.dataPath.Replace("/Assets", "");
        string googleJson = Path.Combine(projectRoot, "Assets", "google-services.json");
        Debug.Log($"[CheckFirebaseSetup] google-services.json exists: {File.Exists(googleJson)} ({googleJson})");

        // Check GeneratedLocalRepo AARs
        string repoPath = Path.Combine(projectRoot, "Assets", "GeneratedLocalRepo", "Firebase", "m2repository", "com", "google", "firebase");
        bool repoExists = Directory.Exists(repoPath);
        Debug.Log($"[CheckFirebaseSetup] GeneratedLocalRepo Firebase path exists: {repoExists} ({repoPath})");
        if (repoExists)
        {
            var files = Directory.GetFiles(repoPath, "*.aar", SearchOption.AllDirectories);
            Debug.Log($"[CheckFirebaseSetup] Found {files.Length} AAR files under GeneratedLocalRepo Firebase.");
            foreach (var f in files)
            {
                Debug.Log("  - " + f.Replace(projectRoot + Path.DirectorySeparatorChar, ""));
            }
        }

        // Check firebase Android library manifest
        string firebaseLibManifest = Path.Combine(projectRoot, "Assets", "Plugins", "Android", "FirebaseApp.androidlib", "AndroidManifest.xml");
        Debug.Log($"[CheckFirebaseSetup] FirebaseApp.androidlib manifest exists: {File.Exists(firebaseLibManifest)} ({firebaseLibManifest})");

        Debug.Log("[CheckFirebaseSetup] Checks complete. If any item is missing, run External Dependency Manager -> Android Resolver -> Resolve and then rebuild.");
    }
}
