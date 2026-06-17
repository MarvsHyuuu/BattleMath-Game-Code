using UnityEngine;
using UnityEngine.UI;

public class TogglePanel3 : MonoBehaviour
{
    public Button toggleButton;   // assign your button
    public GameObject panel;      // assign the panel you want to show/hide

    private bool isShown = true;

    void Start()
    {
        toggleButton.onClick.AddListener(Toggle);
        panel.SetActive(false); // start hidden (optional)
    }

    void Toggle()
    {
        isShown = !isShown;
        panel.SetActive(isShown);
    }
}
