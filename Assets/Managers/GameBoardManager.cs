using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class GameBoardManager : MonoBehaviour
{
    [SerializeField]
    GameObject[] Tiles;

    [SerializeField]
    GameObject TilePrefab;

    [SerializeField] 
    private Button[] placeTileOn;

    // A simple queue to safely push background network events to the Main Thread
    private Queue<Action> mainThreadActions = new Queue<Action>();

    void OnEnable()
    {
        // Subscribe to the Nakama broadcast event when this object is active
        if (NakamaConnectionManager.Instance != null)
        {
            NakamaConnectionManager.Instance.OnMatchStateReceived += OnServerBoardUpdated;
        }
    }

    void OnDisable()
    {
        // Always unsubscribe to prevent memory leaks!
        if (NakamaConnectionManager.Instance != null)
        {
            NakamaConnectionManager.Instance.OnMatchStateReceived -= OnServerBoardUpdated;
        }
    }

    void Update()
    {
        // Safely execute any UI updates that were sent from the network thread
        lock (mainThreadActions)
        {
            while (mainThreadActions.Count > 0)
            {
                mainThreadActions.Dequeue()?.Invoke();
            }
        }
    }

    public void AddTile(int tileId)
    {
        Debug.Log("Adding tile: " + tileId);
        GameManager.Instance.AddTileToBoard(tileId);
    }

    // --- NEW LISTENER LOGIC ---

    /// <summary>
    /// This triggers automatically when NakamaConnectionManager fires the event.
    /// Note: This runs on a background thread!
    /// </summary>
    private void OnServerBoardUpdated(MatchStatePayload serverState)
    {
        // Lock the queue and add our UI update action to it
        lock (mainThreadActions)
        {
            mainThreadActions.Enqueue(() =>
            {
                // This code will now safely run in the Update() loop
                UpdateVisualBoard(serverState.board);
            });
        }
    }

    /// <summary>
    /// Safely redraws the board based on the server's Source of Truth
    /// </summary>
    private void UpdateVisualBoard(string[] serverBoard)
    {
        // Loop through all 9 spots from the server's array
        for (int i = 0; i < serverBoard.Length; i++)
        {
            string mark = serverBoard[i];

            // In TypeScript, empty spots are 0. So we only update if it's "X" or "O"
            if (mark == "X" || mark == "O")
            {
                Debug.Log($"<color=green>Updating UI:</color> Tile {i} is now {mark}");
                
                // CRITICAL: Check if we ALREADY spawned a tile here!
                // If childCount is 0, it means this space is empty on our screen.
                if (Tiles[i].transform.childCount == 1)
                {
                    Debug.Log($"<color=green>Updating UI:</color> Spawning {mark} at index {i}");
                    
                    // 1. Instantiate the prefab
                    GameObject newTile = Instantiate(TilePrefab, Tiles[i].transform);
                    
                    // 2. Convert "X" or "O" back into your integer playerId (1 or 2)
                    int playerId = (mark == "X") ? 1 : 2;
                    
                    // 3. Set the visual value
                    newTile.GetComponent<TileController>().OnSetValue(playerId);
                }
            }
        }
    }
}