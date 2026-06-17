using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Runtime diagnostic script to identify Firebase connectivity issues on Android builds.
/// This script performs comprehensive checks and logs detailed debug information.
/// </summary>
public class FirebaseDebugDiagnostic : MonoBehaviour
{
    private void Start()
    {
        StartCoroutine(RunDiagnostics());
    }

    private IEnumerator RunDiagnostics()
    {
        Debug.Log("\n========== FIREBASE DIAGNOSTIC START ==========\n");

        // Check 1: Scripting Define Symbol
        CheckScriptingDefineSymbol();

        // Check 2: FirebaseManager Instance
        yield return CheckFirebaseManager();

        // Check 3: Firebase Initialization Status
        yield return CheckFirebaseInitialization();

        // Check 4: Network Connectivity
        CheckNetworkConnectivity();

        // Check 5: google-services.json
        CheckGoogleServicesConfiguration();

        // Check 6: Firebase Permissions
        CheckAndroidPermissions();

        Debug.Log("\n========== FIREBASE DIAGNOSTIC END ==========\n");
    }

    private void CheckScriptingDefineSymbol()
    {
        Debug.Log("[DIAGNOSTIC] Checking Scripting Define Symbols...");
#if FIREBASE_INSTALLED
        Debug.Log("✅ FIREBASE_INSTALLED symbol IS DEFINED");
#else
        Debug.LogError("❌ FIREBASE_INSTALLED symbol NOT DEFINED - This is the main issue!");
        Debug.LogError("   FIX: Go to Edit > Project Settings > Player > Other Settings > Scripting Define Symbols");
        Debug.LogError("   ADD: FIREBASE_INSTALLED (for both Android and iOS platforms)");
#endif
    }

    private IEnumerator CheckFirebaseManager()
    {
        Debug.Log("\n[DIAGNOSTIC] Checking FirebaseManager Instance...");
        
        try
        {
            var instance = FirebaseManager.Instance;
            if (instance != null)
            {
                Debug.Log("✅ FirebaseManager instance created successfully");
            }
            else
            {
                Debug.LogError("❌ FirebaseManager instance is NULL");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Exception accessing FirebaseManager: {ex.Message}");
        }

        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator CheckFirebaseInitialization()
    {
        Debug.Log("\n[DIAGNOSTIC] Checking Firebase Initialization Status...");
        
        var firebaseManager = FirebaseManager.Instance;
        if (firebaseManager == null)
        {
            Debug.LogError("❌ Cannot check initialization - FirebaseManager is NULL");
            yield break;
        }

        Debug.Log($"  IsInitialized: {firebaseManager.IsInitialized}");
        Debug.Log($"  IsOnline: {firebaseManager.IsOnline}");

        if (!firebaseManager.IsInitialized)
        {
            Debug.LogWarning("⏳ Firebase not yet initialized - waiting up to 5 seconds...");
            float elapsed = 0f;
            while (!firebaseManager.IsInitialized && elapsed < 5f)
            {
                yield return new WaitForSeconds(0.5f);
                elapsed += 0.5f;
                Debug.Log($"   [{elapsed:F1}s] IsInitialized={firebaseManager.IsInitialized}");
            }

            if (firebaseManager.IsInitialized)
            {
                Debug.Log($"✅ Firebase initialized after {elapsed:F1} seconds");
            }
            else
            {
                Debug.LogError("❌ Firebase failed to initialize after 5 seconds");
                Debug.LogError("   Possible causes:");
                Debug.LogError("   1. FIREBASE_INSTALLED symbol not defined");
                Debug.LogError("   2. google-services.json not in Assets/");
                Debug.LogError("   3. Firebase SDK dependencies not resolved");
                Debug.LogError("   4. Network connectivity issue");
            }
        }
        else
        {
            Debug.Log("✅ Firebase already initialized");
        }
    }

    private void CheckNetworkConnectivity()
    {
        Debug.Log("\n[DIAGNOSTIC] Checking Network Connectivity...");
        
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Debug.LogError("❌ Device has NO internet connection");
        }
        else if (Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork)
        {
            Debug.Log("✅ Connected via mobile data (carrier)");
        }
        else if (Application.internetReachability == NetworkReachability.ReachableViaLocalAreaNetwork)
        {
            Debug.Log("✅ Connected via WiFi (LAN)");
        }
    }

    private void CheckGoogleServicesConfiguration()
    {
        Debug.Log("\n[DIAGNOSTIC] Checking google-services.json Configuration...");
        
        // This is a placeholder - actual validation happens in Firebase SDK
        Debug.Log("   Google Services file should be at: Assets/google-services.json");
        Debug.Log("   This file must match your Firebase project's bundle ID");
        Debug.Log("   Bundle ID in this project: com.PSUGameDev.Battlemath");
    }

    private void CheckAndroidPermissions()
    {
        Debug.Log("\n[DIAGNOSTIC] Checking Android Permissions...");
        
#if UNITY_ANDROID
        Debug.Log("✅ Android platform detected");
        Debug.Log("   Ensure INTERNET permission is set in AndroidManifest.xml");
        Debug.Log("   Required: <uses-permission android:name=\"android.permission.INTERNET\" />");
#else
        Debug.Log("   (Skipped - not running on Android)");
#endif
    }
}
