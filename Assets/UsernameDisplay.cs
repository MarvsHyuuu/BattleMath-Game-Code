using UnityEngine;
using TMPro;
using System.Collections;

/// <summary>
/// Displays the currently logged-in username in a TextMeshPro component
/// Attach this script to the "nameshow" GameObject or any GameObject with a TextMeshPro component
/// </summary>
public class UsernameDisplay : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI usernameText;

    void Start()
    {
        // Auto-find TextMeshPro component if not assigned
        if (usernameText == null)
            usernameText = GetComponent<TextMeshProUGUI>();

        if (usernameText == null)
        {
            Debug.LogWarning("[UsernameDisplay] ⚠ TextMeshProUGUI component not found!");
            return;
        }

        // Display the username with a delay to allow FirebaseAuthManager to initialize
        StartCoroutine(DisplayUsernameDelayed());
    }

    IEnumerator DisplayUsernameDelayed()
    {
        // Wait for FirebaseAuthManager to initialize (max 5 seconds)
        int retries = 0;
        while (FirebaseAuthManager.Instance == null && retries < 50)
        {
            yield return new WaitForSeconds(0.1f);
            retries++;
        }

        // If still null, create it
        if (FirebaseAuthManager.Instance == null)
        {
            Debug.Log("[UsernameDisplay] Creating FirebaseAuthManager instance...");
            GameObject authManagerObj = new GameObject("FirebaseAuthManager");
            authManagerObj.AddComponent<FirebaseAuthManager>();
            yield return new WaitForSeconds(0.5f);
        }
        
        // Wait for session to be loaded (additional check)
        // In Awake, FirebaseAuthManager calls LoadSession(), but we need to ensure it's done
        retries = 0;
        while (FirebaseAuthManager.Instance != null && 
               string.IsNullOrEmpty(FirebaseAuthManager.Instance.GetCurrentUsername()) && 
               retries < 20)
        {
            // Only wait if no saved session exists (prevents infinite wait on first login)
            if (!PlayerPrefs.HasKey("CurrentUsername"))
                break;
                
            yield return new WaitForSeconds(0.1f);
            retries++;
        }

        DisplayUsername();
    }

    void DisplayUsername()
    {
        FirebaseAuthManager authManager = FirebaseAuthManager.Instance;
        
        if (authManager == null)
        {
            Debug.LogError("[UsernameDisplay] ❌ FirebaseAuthManager not found after waiting!");
            usernameText.text = "Error: Auth not initialized";
            return;
        }

        string username = authManager.GetCurrentUsername();
        Debug.Log($"[UsernameDisplay] GetCurrentUsername() returned: '{username}'");
        Debug.Log($"[UsernameDisplay] PlayerPrefs CurrentUsername: '{PlayerPrefs.GetString("CurrentUsername", "")}'");
        
        if (string.IsNullOrEmpty(username))
        {
            // Try fallback to PlayerPrefs directly
            username = PlayerPrefs.GetString("CurrentUsername", "");
            Debug.Log($"[UsernameDisplay] Using PlayerPrefs fallback: '{username}'");
        }
        
        if (string.IsNullOrEmpty(username))
        {
            Debug.LogWarning("[UsernameDisplay] ⚠ No user logged in");
            usernameText.text = "Guest";
            return;
        }

        usernameText.text = username;
        Debug.Log($"[UsernameDisplay] ✅ Displaying username: {username}");
    }
}
