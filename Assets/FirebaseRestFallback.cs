using System;
using UnityEngine;
using UnityEngine.Networking;

public class FirebaseRestFallback : MonoBehaviour
{
    private Action<bool,string> callback;

    public static void StartRestCheck(string dbUrl, Action<bool,string> cb)
    {
        // ensure URL ends without trailing slash
        if (dbUrl.EndsWith("/")) dbUrl = dbUrl.TrimEnd('/');
        var go = new GameObject("FirebaseRestFallback");
        var comp = go.AddComponent<FirebaseRestFallback>();
        comp.callback = cb;
        comp.StartCoroutine(comp.RunCheck(dbUrl));
    }

    private System.Collections.IEnumerator RunCheck(string dbUrl)
    {
        string checkUrl = dbUrl + "/.json?shallow=true";
        using (UnityWebRequest www = UnityWebRequest.Get(checkUrl))
        {
            www.timeout = 10;
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                string txt = www.downloadHandler.text;
                callback?.Invoke(true, txt);
            }
            else
            {
                string err = www.error;
                callback?.Invoke(false, err);
            }
        }

        Destroy(gameObject);
    }
}
