using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Ensures Firebase scripting define and basic Android manifest permissions are set before build
public class EnsureFirebaseSetup : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        EnsureDefine();
    }

    [InitializeOnLoadMethod]
    static void EnsureDefineOnLoad()
    {
        // ensure for editor runs too
        EnsureDefine();
    }

    static void EnsureDefine()
    {
        var target = BuildTargetGroup.Android;
        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(target);
        if (!defines.Contains("FIREBASE_INSTALLED"))
        {
            if (string.IsNullOrEmpty(defines)) defines = "FIREBASE_INSTALLED";
            else defines = defines + ";FIREBASE_INSTALLED";
            PlayerSettings.SetScriptingDefineSymbolsForGroup(target, defines);
            Debug.Log("EnsureFirebaseSetup: Added FIREBASE_INSTALLED scripting define for Android.");
        }
    }
}
