using System;
using UnityEngine;
using System.Collections;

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

    public void FindMeAGame()
    {
        Debug.Log("Finding a Game");
        StartCoroutine(StartGameAfterDelay());
    }

    private IEnumerator StartGameAfterDelay()
    {
        yield return new WaitForSeconds(5f);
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
