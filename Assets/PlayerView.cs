using UnityEngine;
using UnityEngine.UI;
using TMPro;
// VIEW: This is what the player sees and interacts with
// It displays data and sends user actions to the ViewModel
public class PlayerView : MonoBehaviour
{
    // UI elements - drag these in the Unity Inspector
    public TextMeshProUGUI healthText;
    public TextMeshProUGUI nameText;
    public Button damageButton;
    public Button healButton;

    // Reference to the ViewModel
    private PlayerViewModel viewModel;

    void Start()
    {
        // GET ViewModel from central GameManager (not creating it here)
        viewModel = GameManager.Instance.PlayerViewModel;

        // BINDING: Subscribe to ViewModel events
        viewModel.OnHealthChanged += UpdateHealthDisplay;

        // BINDING: Connect buttons to ViewModel commands
        damageButton.onClick.AddListener(() => viewModel.DamagePlayer(10));
        healButton.onClick.AddListener(() => viewModel.HealPlayer(15));

        // Initial display
        UpdateHealthDisplay(viewModel.Health);
        nameText.text = viewModel.Name;
    }

    // This method updates the UI when data changes
    private void UpdateHealthDisplay(int newHealth)
    {
        healthText.text = $"Health: {newHealth}";
    }

    // Clean up when destroyed
    void OnDestroy()
    {
        viewModel.OnHealthChanged -= UpdateHealthDisplay;
        damageButton.onClick.RemoveAllListeners();
        healButton.onClick.RemoveAllListeners();
    }
}
