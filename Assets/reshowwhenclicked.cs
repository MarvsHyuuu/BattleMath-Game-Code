using UnityEngine;
using UnityEngine.UI;

public class PanelController : MonoBehaviour
{
    [Header("UI Elements")]
    public GameObject panelToControl;  // The panel you want to open/close
    public Button openPanelButton;     // Button to open the panel
    public Button closePanelButton;    // Button to close the panel

    void Start()
    {
        // Make sure panel starts hidden
        if (panelToControl != null)
            panelToControl.SetActive(false);

        // Assign button listeners
        if (openPanelButton != null)
            openPanelButton.onClick.AddListener(OpenPanel);

        if (closePanelButton != null)
            closePanelButton.onClick.AddListener(ClosePanel);
    }

    // Function to open the panel
    public void OpenPanel()
    {
        if (panelToControl != null)
            panelToControl.SetActive(true);
    }

    // Function to close the panel
    public void ClosePanel()
    {
        if (panelToControl != null)
            panelToControl.SetActive(false);
    }
}
