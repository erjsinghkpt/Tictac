using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class GameBoardManager : MonoBehaviour
{
    [Header("Board Setup")]
    [SerializeField] private GameObject[] Tiles;
    [SerializeField] private GameObject TilePrefab;
    [SerializeField] private Button[] placeTileOn;

    [Header("UI Popups (Optional)")]
    [SerializeField] private GameObject winPopup; // Assign in Inspector if you have one

    private readonly Queue<Action> mainThreadActions = new Queue<Action>();
    private bool isGameOver = false;

    #region Unity Lifecycle

    private void OnEnable()
    {
        if (NakamaConnectionManager.Instance != null)
        {
            NakamaConnectionManager.Instance.OnMatchStateReceived += OnServerBoardUpdated;
        }
    }

    private void OnDisable()
    {
        if (NakamaConnectionManager.Instance != null)
        {
            NakamaConnectionManager.Instance.OnMatchStateReceived -= OnServerBoardUpdated;
        }
    }

    private void Update()
    {
        // Process network events on the Main Thread
        lock (mainThreadActions)
        {
            while (mainThreadActions.Count > 0)
            {
                mainThreadActions.Dequeue()?.Invoke();
            }
        }
    }

    #endregion

    #region Public API

    public void AddTile(int tileId)
    {
        if (isGameOver) return;

        // Convert 1-based UI ID to 0-based array index
        int index = tileId - 1;

        Debug.Log($"Local Prediction: Adding X to tile index {index}");
        
        // 1. Prediction: Visual feedback at 0ms latency
        SpawnVisualTile(index, "X");

        // 2. Authoritative: Send request to Nakama
        GameManager.Instance.AddTileToBoard(tileId);
    }

    #endregion

    #region Network Event Handling

    private void OnServerBoardUpdated(MatchStatePayload serverState)
    {
        lock (mainThreadActions)
        {
            mainThreadActions.Enqueue(() =>
            {
                // Update board visuals
                UpdateVisualBoard(serverState.board);
                // 2. Defensive Winner Check
                // This handles C# null, "", and the literal string "null" from JSON
                bool hasRealWinner = !string.IsNullOrEmpty(serverState.winner) && 
                                 serverState.winner != "null";
                // Handle Game End
                if (hasRealWinner)
                {
                    HandleGameEnd(serverState.winner);
                }
            });
        }
    }

    #endregion

    #region Board Logic

    private void UpdateVisualBoard(string[] serverBoard)
    {
        for (int i = 0; i < serverBoard.Length; i++)
        {
            string mark = serverBoard[i];
            if (mark == "X" || mark == "O")
            {
                SpawnVisualTile(i, mark);
            }
        }
    }

    private void SpawnVisualTile(int index, string mark)
    {
        // Safety: Prevent double-spawning (Prediction vs Server Update)
        // ChildCount > 1 because the slot itself usually has 1 child (text/bg)
        if (Tiles[index].transform.childCount > 1) return;

        GameObject newTile = Instantiate(TilePrefab, Tiles[index].transform);
        
        // Setup Visuals
        int playerId = (mark == "X") ? 1 : 2;
        newTile.GetComponent<TileController>()?.OnSetValue(playerId);

        // Lock button interaction
        if (index < placeTileOn.Length && placeTileOn[index] != null)
        {
            placeTileOn[index].interactable = false;
        }
    }

    private void HandleGameEnd(string winner)
    {
        if (isGameOver) return;
        isGameOver = true;

        // Freeze all buttons
        foreach (var btn in placeTileOn)
        {
            if (btn != null) btn.interactable = false;
        }

        if (winner == "draw")
        {
            Debug.Log("<color=orange>🏁 Game Over: DRAW!</color>");
        }
        else
        {
            Debug.Log($"<color=gold>🏆 Game Over: {winner} WINS!</color>");
        }
        
        // Optional: Show your UI Popup here
        if (winPopup != null) winPopup.SetActive(true);
    }

    #endregion
}