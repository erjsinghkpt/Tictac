using UnityEngine;
using UnityEngine.UI;
using TMPro;
// VIEW: This is what the player sees and interacts with
// It displays data and sends user actions to the ViewModel
public class PlayerView : MonoBehaviour
{
    [SerializeField] private TMP_InputField nameText;
    [SerializeField] private Button changeNameButton;

    // Reference to the ViewModel
    private PlayerViewModel viewModel;

    void Start()
    {
        // GET ViewModel from central GameManager (not creating it here)
        viewModel = GameManager.Instance.PlayerViewModel;
        viewModel.OnNameChanged += UpdateName;
        if(changeNameButton != null)
        {
            changeNameButton.onClick.AddListener(() => viewModel.ChangeName(nameText.text)); // You can add a method to change the name, e.g., show an input field
        }
        UpdateName(viewModel.Name);
    }


    private void UpdateName(string newName)
    {
        if(nameText != null)
        {
            Debug.Log($"nameText type: {nameText.GetType()}, gameObject active: {nameText.gameObject.activeInHierarchy}");
             nameText.text = newName;
            Debug.Log($"Updating name in View to: {newName} - Updated Text: {nameText.text}");
        }
    }

    // Clean up when destroyed
    void OnDestroy()
    {
        viewModel.OnNameChanged -= UpdateName;
        changeNameButton.onClick.RemoveAllListeners();
    }
}
