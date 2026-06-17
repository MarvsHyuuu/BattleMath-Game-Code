using UnityEditor;
using UnityEngine;

#if UNITY_ANDROID
using Google.JarResolver;
#endif

/// <summary>
/// Editor-only utility to force resolution of Android dependencies for Firebase.
/// This script runs only in the Editor during project import/setup.
/// </summary>
public class ForceAndroidResolver
{
    [InitializeOnLoadMethod]
    private static void ResolveAndroidDependencies()
    {
        Debug.Log("[ForceAndroidResolver] Initializing Android dependency resolution...");
        
#if UNITY_ANDROID
        try
        {
            // Force the Play Services resolver to execute
            GooglePlayServices.PlayServicesResolver.Resolve();
            Debug.Log("[ForceAndroidResolver] Android dependencies resolved.");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[ForceAndroidResolver] Warning during resolution: {e.Message}");
        }
#else
        Debug.Log("[ForceAndroidResolver] Not on Android platform, skipping resolver.");
#endif
    }
}