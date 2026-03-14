using UnityEngine;
using UnityEngine.UI;
using System;
// VIEWMODEL: The middleman between Model (data) and View (UI)
// It prepares data for display and handles user actions
public class PlayerViewModel
{
    // Reference to the Model (our data source)
    private PlayerModel model;

    // Events - these notify the View when data changes
    // Think of it like a doorbell: when data changes, we "ring" the event
    public event Action<int> OnHealthChanged;
    public event Action<string> OnNameChanged;

    // Constructor - creates the ViewModel with a Model
    public PlayerViewModel(PlayerModel playerModel)
    {
        model = playerModel;
    }

    // Properties - expose data in a format the View can use
    public int Health => model.GetHealth();
    public string Name => model.GetName();

    // Commands - these are actions the View can trigger (like button clicks)
    public void DamagePlayer(int amount)
    {
        model.TakeDamage(amount);
        // After changing data, notify anyone listening (the View)
        OnHealthChanged?.Invoke(model.GetHealth());
    }

    public void HealPlayer(int amount)
    {
        model.Heal(amount);
        // Notify the View that health changed
        OnHealthChanged?.Invoke(model.GetHealth());
    }

    public void ChangeName(string newName)
    {
        Debug.Log($"Changing name to: {newName}");
        model.ChangeName(newName);
        // Notify the View that name changed
        OnNameChanged?.Invoke(model.GetName());
    }
}
