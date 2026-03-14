public class PlayerModel
{
    // The actual data we want to store
    private int health;
    private string playerName;

    // Constructor - initializes the data when created
    public PlayerModel(string name, int startingHealth)
    {
        playerName = name;
        health = startingHealth;
    }

    // Getter methods - allow others to read the data
    public int GetHealth() => health;
    public string GetName() => playerName;

    // Business logic - this is where game rules live
    public void TakeDamage(int damage)
    {
        health -= damage;
        if (health < 0) health = 0; // Don't go below zero
    }

    public void Heal(int amount)
    {
        health += amount;
        if (health > 100) health = 100; // Cap at 100
    }
    public void ChangeName(string newName)
    {
        playerName = newName;
    }
}
