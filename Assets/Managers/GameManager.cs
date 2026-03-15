using System;
using UnityEngine;
using System.Collections;
using System.Threading.Tasks;
using System.Collections.Generic;
// GAME MANAGER: Central place where all non-Unity classes are created
// This is a Singleton - only one exists in the entire game
public class GameManager : MonoBehaviour
{
    // Singleton instance - accessible from anywhere via GameManager.Instance
    public static GameManager Instance { get; private set; }
    private GameModel _gameModel;

    // ViewModels - created here, accessed by Views
    public PlayerViewModel PlayerViewModel { get; private set; }

    public event Action<int> OnGameStageChanged;

    void Awake()
    {
        // Singleton setup - ensure only one GameManager exists
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject); // Persists between scenes

        // INITIALIZE ALL NON-UNITY CLASSES HERE
        InitializeGame();
    }

    private void InitializeGame()
    {
        // Create Models
        PlayerModel playerModel = new PlayerModel("Hero", 100);

        // Create ViewModels with their Models
        PlayerViewModel = new PlayerViewModel(playerModel);
        _gameModel = new GameModel();

        Debug.Log("Game initialized!");
    }

    public void CloseGame()
    {
        Debug.Log("Closing game...");
        Application.Quit();
    }

    // 1. Change 'void' to 'async void' so this button click can wait for Tasks
    public async void FindMeAGame()
    {
        Debug.Log("Finding a Game...");
        
        // 2. Ditch StartCoroutine entirely and just await the Task!
        await StartGameAfterDelay();
    }

// 1. We change the Coroutine into an async method
    private async Task StartGameAfterDelay()
    {
        // 2. This is the modern async equivalent of 'yield return new WaitForSeconds(3f)'
        // Task.Delay uses milliseconds, so 3 seconds = 3000ms
        await Task.Delay(3000);

        // 3. Now we can safely and properly wait for matchmaking to finish!
        await TestMatchmaking();
    }

    private async Task TestMatchmaking()
    {
        // Wait for Nakama to find or create the room...
        await NakamaConnectionManager.Instance.TryJoinOrCreateGame();
        
        // ONLY once the room is joined do we change the UI/Stage!
        OnGameStageChanged?.Invoke((int)CanvasManager.CanvasState.GameStart);
    }
    public int AddTileToBoard(int id)
    {
         int row = (id - 1) / 3;
         int col = (id - 1) % 3;
         Debug.Log($"Row: {row}, Col: {col} for {id}");
        return _gameModel.MakeMove(row, col);
    }
}
