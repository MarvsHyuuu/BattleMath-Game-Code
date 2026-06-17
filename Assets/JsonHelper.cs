using System;
using System.Collections.Generic;

// Helper class for JSON array serialization with Unity's JsonUtility
public static class JsonHelper
{
    [Serializable]
    private class Wrapper<T>
    {
        public T[] items;
    }

    public static T[] FromJson<T>(string json)
    {
        Wrapper<T> wrapper = UnityEngine.JsonUtility.FromJson<Wrapper<T>>("{\"items\":" + json + "}");
        return wrapper.items;
    }

    public static string ToJson<T>(T[] array)
    {
        Wrapper<T> wrapper = new Wrapper<T> { items = array };
        string json = UnityEngine.JsonUtility.ToJson(wrapper);
        // Extract just the array part
        int start = json.IndexOf("[");
        int end = json.LastIndexOf("]");
        if (start >= 0 && end > start)
            return json.Substring(start, end - start + 1);
        return "[]";
    }
}
