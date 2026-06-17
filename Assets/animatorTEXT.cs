using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class animatorTEXT : MonoBehaviour
{
    [Header("TextMeshPro UI Elements")]
    public TMP_Text[] textElements; // Assign your TMP_Text UI elements here

    [Header("Sentences to Display")]
    [TextArea(3, 10)]
    public string[] sentences; // Input your sentences here in Inspector

    [Header("Animation Settings")]
    public float fadeInDuration = 1f;
    public float[] sentenceDisplayDurations; // Duration for each sentence (if empty, uses default)
    public float defaultDisplayDuration = 3f; // Used if sentenceDisplayDurations is not set
    public float fadeOutDuration = 1f;
    public bool loopSentences = true;

    [Header("Audio Settings")]
    public AudioSource audioSource; // Assign AudioSource component
    public AudioClip[] audioClips; // Audio clips for each sentence (if empty, no audio plays)

    [Header("Image Animation Settings")]
    public RectTransform imageToAnimate; // Assign the UI Image RectTransform here
    public float imageMoveSpeed = 100f; // Speed of the parallax movement (units per second)
    public bool loopImageMovement = true; // Loop the parallax movement

    [Header("Scene Transition Settings")]
    public string nextSceneName; // Name of the scene to load after all sentences
    public Image fadePanel; // Assign a UI Image (black panel) for fade out effect
    public float sceneTransitionDuration = 1f; // Duration of the fade out transition to next scene

    private int currentSentenceIndex = 0;

    void Start()
    {
        // Initialize fade panel to transparent if assigned
        if (fadePanel != null)
        {
            Color color = fadePanel.color;
            color.a = 0f;
            fadePanel.color = color;
            fadePanel.gameObject.SetActive(true);
        }

        // Initialize all text elements to transparent
        if (textElements != null && textElements.Length > 0)
        {
            foreach (TMP_Text textElement in textElements)
            {
                if (textElement != null)
                {
                    Color color = textElement.color;
                    color.a = 0f;
                    textElement.color = color;
                }
            }

            // Start the animation sequence
            if (sentences != null && sentences.Length > 0)
            {
                StartCoroutine(AnimateTextSequence());
            }

            // Start parallax image movement
            if (imageToAnimate != null)
            {
                StartCoroutine(ParallaxImageMovement());
            }
        }
    }

    IEnumerator AnimateTextSequence()
    {
        while (true)
        {
            // Get display duration for this specific sentence
            float displayTime = defaultDisplayDuration;
            if (sentenceDisplayDurations != null && currentSentenceIndex < sentenceDisplayDurations.Length)
            {
                displayTime = sentenceDisplayDurations[currentSentenceIndex];
            }

            // Play audio for this sentence if available
            if (audioSource != null && audioClips != null && currentSentenceIndex < audioClips.Length && audioClips[currentSentenceIndex] != null)
            {
                audioSource.clip = audioClips[currentSentenceIndex];
                audioSource.Play();
            }

            // Set current sentence to all text elements
            foreach (TMP_Text textElement in textElements)
            {
                if (textElement != null)
                {
                    textElement.text = sentences[currentSentenceIndex];
                }
            }

            // Fade In all text elements
            yield return StartCoroutine(FadeAllText(0f, 1f, fadeInDuration));

            // Display
            yield return new WaitForSeconds(displayTime);

            // Fade Out all text elements
            yield return StartCoroutine(FadeAllText(1f, 0f, fadeOutDuration));

            // Move to next sentence
            currentSentenceIndex++;
            if (currentSentenceIndex >= sentences.Length)
            {
                if (loopSentences)
                {
                    currentSentenceIndex = 0;
                }
                else
                {
                    // All sentences finished, transition to next scene
                    if (!string.IsNullOrEmpty(nextSceneName))
                    {
                        yield return StartCoroutine(TransitionToNextScene());
                    }
                    yield break; // Exit coroutine if not looping
                }
            }
        }
    }

    IEnumerator TransitionToNextScene()
    {
        // Fade out the screen
        if (fadePanel != null)
        {
            float elapsed = 0f;
            Color color = fadePanel.color;

            while (elapsed < sceneTransitionDuration)
            {
                elapsed += Time.deltaTime;
                color.a = Mathf.Lerp(0f, 1f, elapsed / sceneTransitionDuration);
                fadePanel.color = color;
                yield return null;
            }

            // Ensure fully opaque
            color.a = 1f;
            fadePanel.color = color;
        }

        // Load the next scene
        SceneManager.LoadScene(nextSceneName);
    }

    IEnumerator ParallaxImageMovement()
    {
        // Set starting position
        Vector2 currentPos = imageToAnimate.anchoredPosition;
        currentPos.x = 3177f;
        imageToAnimate.anchoredPosition = currentPos;

        float targetX = -3120f;

        while (true)
        {
            // Move smoothly towards target
            currentPos = imageToAnimate.anchoredPosition;
            currentPos.x -= imageMoveSpeed * Time.deltaTime;
            imageToAnimate.anchoredPosition = currentPos;

            // Check if reached target
            if (currentPos.x <= targetX)
            {
                if (loopImageMovement)
                {
                    // Reset to start position
                    currentPos.x = 3177f;
                    imageToAnimate.anchoredPosition = currentPos;
                }
                else
                {
                    // Stop at target position
                    currentPos.x = targetX;
                    imageToAnimate.anchoredPosition = currentPos;
                    yield break;
                }
            }

            yield return null;
        }
    }

    IEnumerator FadeAllText(float startAlpha, float endAlpha, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, endAlpha, elapsed / duration);

            foreach (TMP_Text textElement in textElements)
            {
                if (textElement != null)
                {
                    Color color = textElement.color;
                    color.a = alpha;
                    textElement.color = color;
                }
            }

            yield return null;
        }

        // Ensure final alpha is set
        foreach (TMP_Text textElement in textElements)
        {
            if (textElement != null)
            {
                Color color = textElement.color;
                color.a = endAlpha;
                textElement.color = color;
            }
        }
    }

    // Optional: Call this to restart the animation from the beginning
    public void RestartAnimation()
    {
        StopAllCoroutines();
        currentSentenceIndex = 0;
        
        // Reset all text elements to transparent
        foreach (TMP_Text textElement in textElements)
        {
            if (textElement != null)
            {
                Color color = textElement.color;
                color.a = 0f;
                textElement.color = color;
            }
        }
        
        StartCoroutine(AnimateTextSequence());
    }

    // Optional: Call this to skip to next sentence immediately
    public void SkipToNext()
    {
        // Stop audio gracefully before stopping coroutines
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
        
        StopAllCoroutines();
        currentSentenceIndex++;
        if (currentSentenceIndex >= sentences.Length)
        {
            currentSentenceIndex = loopSentences ? 0 : sentences.Length - 1;
        }
        
        // Reset all text elements to transparent
        foreach (TMP_Text textElement in textElements)
        {
            if (textElement != null)
            {
                Color color = textElement.color;
                color.a = 0f;
                textElement.color = color;
            }
        }
        
        StartCoroutine(AnimateTextSequence());
    }
}
