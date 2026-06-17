using UnityEngine;

public class FirebaseInitRetry : MonoBehaviour
{
    private FirebaseManager manager;

    public void InvokeRetry(FirebaseManager mgr, float delaySeconds)
    {
        manager = mgr;
        // Destroy this GameObject after retry runs to avoid leaks
        Invoke(nameof(RunRetry), delaySeconds);
    }

    void RunRetry()
    {
        if (manager != null)
        {
            manager.InitializeFirebase();
        }
        Destroy(gameObject);
    }
}
