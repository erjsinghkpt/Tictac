using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WinnerScreenView : MonoBehaviour
{
    [SerializeField] private Button ReplayButton;

    void Start()
    {
        if (ReplayButton != null)
        {
            // We use a local method instead of an anonymous one for cleaner logic
            ReplayButton.onClick.AddListener(OnReplayClicked);
        }
    }

    private void OnReplayClicked()
    {
        // 1. Disable the button immediately to prevent double-clicks
        ReplayButton.interactable = false;

        // 2. Execute the game logic
        if (GameManager.Instance != null)
        {
            GameManager.Instance.FindMeAGame();
        }
    }

    void OnDestroy()
    {
        if (ReplayButton != null)
        {
            // This specifically removes the link to your method
            ReplayButton.onClick.RemoveListener(OnReplayClicked);
        }
    }
    // Clean up: Remove the Update method if it's empty to save on performance
}