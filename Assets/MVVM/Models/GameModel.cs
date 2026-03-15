using System;
using UnityEngine;
using System.Collections;
using System.Threading.Tasks;
using System.Collections.Generic;
/// <summary>
/// GameModel contains the full game state and rules for Tic-Tac-Toe.
/// It does NOT depend on Unity. This keeps the logic clean and testable.
/// </summary>
public class GameModel
{
    // Unique game id (useful for multiplayer or saving state)
    public string Id { get; set; }

    // Player identifiers (for example: userId, opponentId)
    public string[] PlayerIds { get; set; } = new string[2];

    // Player display names
    public string[] PlayerName { get; set; } = new string[] { "You", "Opp" };

    // Game board
    // 0 = empty
    // 1 = Player 1 (X)
    // 2 = Player 2 (O)
    public int[,] Board { get; private set; } = new int[3, 3];

    // Which player should play next (1 or 2)
    public int CurrentPlayer { get; private set; } = 1;

    // True when the game is finished
    public bool IsGameOver { get; private set; }

    // Winning player (0 = no winner / draw)
    public int Winner { get; private set; } = 0;

/// <summary>
    /// Attempts to place a move on the board locally (Client-Side Prediction),
    /// then syncs that move to the server.
    /// Returns 0 if the move is invalid.
    /// </summary>
    public async Task<int> MakeMove(int buttonIndex)
    {
        // Calculate 2D array position from the 1-9 button index
        int row = (buttonIndex - 1) / 3;
        int col = (buttonIndex - 1) % 3;
        Debug.Log($"Row: {row}, Col: {col} for {buttonIndex}");
        
        // Do not allow moves if game is finished
        if (IsGameOver)
            return 0;

        // Do not allow move if cell is already filled
        if (Board[row, col] != 0)
            return 0;

        // 1. LOCAL UPDATE: Place the move immediately for a snappy UI
        Board[row, col] = CurrentPlayer;

        // 2. LOCAL UPDATE: Check if this move wins the game
        CheckWinner();

        // 3. LOCAL UPDATE: If game still running, switch player
        if (!IsGameOver)
        {
            CurrentPlayer = CurrentPlayer == 1 ? 2 : 1;
        }
        
        // 4. NETWORK: Tell the server what we just did so it can update the opponent!
        // (Assuming SendMove expects the 0-8 index, we send buttonIndex - 1)
        await NakamaConnectionManager.Instance.SendMove(buttonIndex - 1);
        
        return Board[row, col];
    }


    /// <summary>
    /// Checks if the board has a winner or a draw.
    /// </summary>
    private void CheckWinner()
    {
      string str = "";
        for (int r = 0; r < 3; r++) {
          for (int c = 0; c < 3; c++)
          {
            str += Board[r, c] +" ";
          }
          str += "\n";
        }
        Debug.Log(str);
        // Check rows and columns
        for (int i = 0; i < 3; i++)
        {
            // Row check
            if (Board[i, 0] != 0 &&
                Board[i, 0] == Board[i, 1] &&
                Board[i, 1] == Board[i, 2])
            {
                SetWinner(Board[i, 0]);
                return;
            }

            // Column check
            if (Board[0, i] != 0 &&
                Board[0, i] == Board[1, i] &&
                Board[1, i] == Board[2, i])
            {
                SetWinner(Board[0, i]);
                return;
            }
        }

        // Diagonal check
        if (Board[0, 0] != 0 &&
            Board[0, 0] == Board[1, 1] &&
            Board[1, 1] == Board[2, 2])
        {
            SetWinner(Board[0, 0]);
            return;
        }

        // Opposite diagonal check
        if (Board[0, 2] != 0 &&
            Board[0, 2] == Board[1, 1] &&
            Board[1, 1] == Board[2, 0])
        {
            SetWinner(Board[0, 2]);
            return;
        }

        // Check for draw (board full)
        bool boardFull = true;

        for (int r = 0; r < 3; r++)
        for (int c = 0; c < 3; c++)
        {
            if (Board[r, c] == 0)
                boardFull = false;
        }

        if (boardFull)
        {
          Debug.Log("Draw!");
          IsGameOver = true;
        }
    }


    /// <summary>
    /// Sets the winning player and ends the game.
    /// </summary>
    private void SetWinner(int player)
    {
        Winner = player;
        IsGameOver = true;
        Debug.Log("SetWinner " + Winner);
    }


    /// <summary>
    /// Resets the board so a new game can start.
    /// </summary>
    public void Reset()
    {
        Board = new int[3, 3];
        CurrentPlayer = 1;
        Winner = 0;
        IsGameOver = false;
    }

    public void UpdateFromServer(MatchStatePayload serverState) {
        Debug.Log("GAME MODEL Update from server");
        int setTile = 0;
        if(serverState.nextTurn == "X") {
           CurrentPlayer = 1; 
        }
        else 
        {
            CurrentPlayer = 2; 
        }
        for (int i = 0; i < serverState.board.Length; i++)
        {
            if (serverState.board[i] == "X" || serverState.board[i] == "O") {
                setTile++;
            }
        }
        if(setTile == 0) {
            Reset();
        }
    }
}