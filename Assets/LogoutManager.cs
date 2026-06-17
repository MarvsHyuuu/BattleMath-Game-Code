using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class LogoutManager : MonoBehaviour
{
    [Header("UI Feedback")]
    public TMP_Text confirmationMessage; // Optional: display confirmation message
    public Image fadePanel; // Optional: fade effect during transition
    public float fadeDuration = 0.5f;

    /// <summary>
    /// Performs logout by clearing session data and reloading scene
    /// </summary>
    public void PerformLogout()
    {
        StartCoroutine(LogoutCoroutine());
    }

    private IEnumerator LogoutCoroutine()
    {
        // Show confirmation message if assigned
        if (confirmationMessage != null)
        {
            confirmationMessage.text = "Logging out...";
            confirmationMessage.gameObject.SetActive(true);
        }

        // Fade out if fade panel is assigned
        if (fadePanel != null)
        {
            yield return StartCoroutine(FadeOut());
        }
        else
        {
            yield return new WaitForSeconds(0.3f);
        }

        // Call the FirebaseAuthManager logout to clear session data
        if (FirebaseAuthManager.Instance != null)
        {
            FirebaseAuthManager.Instance.Logout();
            Debug.Log("[LogoutManager] ✓ Logged out via FirebaseAuthManager");
        }

        yield return new WaitForSeconds(0.2f);

        // Reload the MainMenu scene so MainMenuAutoSetup runs again
        // This forces it to see IsLoggedIn() == false and create the login panels
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Fade out effect before panel transition
    /// </summary>
    private IEnumerator FadeOut()
    {
        Color fadeColor = fadePanel.color;
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            fadeColor.a = Mathf.Clamp01(elapsedTime / fadeDuration);
            fadePanel.color = fadeColor;
            yield return null;
        }

        fadeColor.a = 1f;
        fadePanel.color = fadeColor;
    }
}
