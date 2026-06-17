using UnityEngine;

public class EnemyHideOneObjectOnIdleFalse : MonoBehaviour
{
    [Header("References")]
    public Animator playerAnimator;       // Player Animator
    public GameObject[] objectsToHide;    // Objects enemy can hide

    private int nextObjectIndex = 0;      // Track which object to hide next
    private bool wasIdle = true;          // Track previous isIdle state

    void Update()
    {
        bool playerIsIdle = playerAnimator.GetBool("isIdle");

        // Trigger only on transition: idle -> not idle
        if (wasIdle && !playerIsIdle)
        {
            HideNextObject();
        }

        wasIdle = playerIsIdle; // Update previous state
    }

    private void HideNextObject()
    {
        if (nextObjectIndex < objectsToHide.Length)
        {
            objectsToHide[nextObjectIndex].SetActive(false); // Hide one object
            nextObjectIndex++;
        }
    }
}
