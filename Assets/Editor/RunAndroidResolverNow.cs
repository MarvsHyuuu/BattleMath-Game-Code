using UnityEditor;
using UnityEngine;

public static class RunAndroidResolverNow
{
    [MenuItem("Tools/Run Android Resolver Now")]
    public static void RunResolver()
    {
        string menuPath = "Assets/External Dependency Manager/Android Resolver/Resolve";
        bool ok = EditorApplication.ExecuteMenuItem(menuPath);
        if (ok)
        {
            Debug.Log("RunAndroidResolverNow: Android Resolver executed via menu.");
        }
        else
        {
            Debug.LogWarning($"RunAndroidResolverNow: Failed to execute menu item '{menuPath}'. If the menu is missing, re-import External Dependency Manager (Play Services Resolver) from Assets/ExternalDependencyManager.");
        }
    }
}
