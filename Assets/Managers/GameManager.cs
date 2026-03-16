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
    public bool serverCall = false;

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
        await Task.Delay(2000);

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
    public async void AddTileToBoard(int id)
    {
        var result = await _gameModel.MakeMove(id);
        serverCall = false;
    }


    public async Task OpenWinnerScreen(){
        Debug.Log("We have a WINNER!!");
        await Task.Delay(3000);
        // ONLY once the room is joined do we change the UI/Stage!
        OnGameStageChanged?.Invoke((int)CanvasManager.CanvasState.GameComplete);
    }

    /// <summary>
/// Independent check to see if a local move is currently valid.
/// </summary>
public bool CanPlaceTile(int index)
{
    // 1. If the game is already over, nobody moves.
    if (_gameModel.IsGameOver) return false;

    // 2. Check if it's actually our turn (X)
    // We get this from the GameManager which stays synced with Nakama
    if (_gameModel.CurrentPlayer != 1) 
    {
        Debug.Log("<color=yellow>Wait for your turn!</color>");
        return false;
    }
    return true;
}
public void RePlay(){
    NakamaConnectionManager.Instance.SendResetSignal();
    OnGameStageChanged?.Invoke((int)CanvasManager.CanvasState.GameStart);
}
public void UpdateGameState(MatchStatePayload serverState){
   _gameModel.UpdateFromServer(serverState);
   GameManager.Instance.serverCall = false;
}
}
