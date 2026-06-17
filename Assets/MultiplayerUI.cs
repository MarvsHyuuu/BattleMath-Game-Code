using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine.UI;
using System.Net;
using System.Collections.Generic;

public class LANManagerUI : MonoBehaviour
{
    [Header("UI Elements")]
    public Button hostButton;         // assign your Host button
    public Button refreshButton;      // assign Refresh/Join list button
    public GameObject hostListPanel;  // assign panel to list hosts
    public GameObject hostButtonPrefab; // assign prefab button for each host

    private List<GameObject> hostButtons = new List<GameObject>();

    void Start()
    {
        if (hostButton != null)
            hostButton.onClick.AddListener(StartHost);

        if (refreshButton != null)
            refreshButton.onClick.AddListener(RefreshHosts);

        if (hostListPanel != null)
            hostListPanel.SetActive(false);
    }

    // ------------------ HOST ------------------
    public void StartHost()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("No NetworkManager in scene!");
            return;
        }

        string hostIP = GetLocalIPAddress();
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.ConnectionData.Address = hostIP;
        transport.ConnectionData.Port = 7777;

        if (!NetworkManager.Singleton.StartHost())
            Debug.LogError("Failed to start host");
        else
            Debug.Log("Hosting on: " + hostIP + ":7777");
    }

    // ------------------ CLIENT ------------------
    public void RefreshHosts()
    {
        if (hostListPanel == null || hostButtonPrefab == null) return;

        hostListPanel.SetActive(true);

        // Clear previous buttons
        foreach (var btn in hostButtons)
            Destroy(btn);
        hostButtons.Clear();

        // Temporary: manual IP list (replace with LAN discovery later)
        List<string> foundHosts = new List<string>
        {
            "192.168.43.1", // example
            "192.168.43.2"
        };

        foreach (string ip in foundHosts)
        {
            GameObject go = Instantiate(hostButtonPrefab, hostListPanel.transform);
            go.GetComponentInChildren<Text>().text = ip;

            Button btn = go.GetComponent<Button>();
            btn.onClick.AddListener(() => JoinHost(ip));

            hostButtons.Add(go);
        }
    }

    public void JoinHost(string hostIP)
    {
        if (NetworkManager.Singleton == null) return;

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.ConnectionData.Address = hostIP;
        transport.ConnectionData.Port = 7777;

        if (!NetworkManager.Singleton.StartClient())
            Debug.LogError("Failed to join host: " + hostIP);
        else
            Debug.Log("Joining host: " + hostIP + ":7777");
    }

    string GetLocalIPAddress()
    {
        var host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                return ip.ToString();
        }
        return "127.0.0.1";
    }
}
