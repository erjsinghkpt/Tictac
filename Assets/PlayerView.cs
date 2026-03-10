using UnityEngine;
using UnityEngine.UI;
// VIEW: This is what the player sees and interacts with
// It displays data and sends user actions to the ViewModel
public class PlayerView : MonoBehaviour
{
    // UI elements - drag these in the Unity Inspector
    public Text healthText;
    public Text nameText;
    public Button damageButton;
    public Button healButton;

    // Reference to the ViewModel
    private PlayerViewModel viewModel;

    void Start()
    {
        // SETUP: Create the Model and ViewModel
        PlayerModel model = new PlayerModel("Hero", 100);
        viewModel = new PlayerViewModel(model);

        // BINDING: Subscribe to ViewModel events
        // When ViewModel says "health changed", we update the UI
        viewModel.OnHealthChanged += UpdateHealthDisplay;

        // BINDING: Connect buttons to ViewModel commands
        // When button is clicked, tell ViewModel to do something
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
