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
        SpawnVisualTile(tileId - 1, "X");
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
                SpawnVisualTile(i, mark);
            }
        }
    }

    /// <summary>
/// Handles the physical spawning and initialization of a tile on the board.
/// </summary>
private void SpawnVisualTile(int index, string mark)
{
    // 1. Safety Check: If we already have a tile here (childCount > 1), stop.
    // This prevents the server from double-spawning a tile you already predicted.
    if (Tiles[index].transform.childCount > 1) 
    {
        return;
    }

    Debug.Log($"<color=cyan>Spawning Visual:</color> {mark} at index {index}");

    // 2. Instantiate the prefab as a child of the specific slot
    GameObject newTile = Instantiate(TilePrefab, Tiles[index].transform);

    // 3. Logic Conversion: "X" -> Player 1, "O" -> Player 2
    int playerId = (mark == "X") ? 1 : 2;

    // 4. Update the visual component
    TileController controller = newTile.GetComponent<TileController>();
    if (controller != null)
    {
        controller.OnSetValue(playerId);
    }

    // 5. UX: Disable the button at this index so it can't be clicked again
    if (placeTileOn != null && index < placeTileOn.Length)
    {
        placeTileOn[index].interactable = false;
    }
}
}