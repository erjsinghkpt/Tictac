using UnityEngine;
using Nakama;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Text;

public class NakamaConnectionManager : MonoBehaviour
{
    public static NakamaConnectionManager Instance { get; private set; }

    public IClient Client { get; private set; }
    public ISession Session { get; private set; }
    public ISocket Socket { get; private set; }
    
    // Store the current match so we can send data to it later
    public IMatch CurrentMatch { get; private set; }
    
    // Any script can subscribe to this to listen for board updates!
    public event Action<MatchStatePayload> OnMatchStateReceived;

    private const string Scheme = "http";
    private const string Host = "13.204.23.151";
    private const int Port = 7350;
    private const string ServerKey = "defaultkey";

    #region Unity Lifecycle & Setup

    private async void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);

        await ConnectToServerAsync();
    }

    private async void OnApplicationQuit()
    {
        if (Socket != null)
        {
            await Socket.CloseAsync();
        }
    }

    #endregion

    #region Authentication & Connection

    private async Task ConnectToServerAsync()
    {
        try
        {
            Client = new Client(Scheme, Host, Port, ServerKey, UnityWebRequestAdapter.Instance);
            
            // 1. Try to load an existing unique ID for this specific installation
            string deviceId = PlayerPrefs.GetString("NakamaDeviceId", "");

            // 2. If it doesn't exist (first time running), generate a random one and save it
            if (string.IsNullOrEmpty(deviceId))
            {
                deviceId = System.Guid.NewGuid().ToString();
                PlayerPrefs.SetString("NakamaDeviceId", deviceId);
                PlayerPrefs.Save();
                Debug.Log($"Generated new unique Device ID: {deviceId}");
            }
            else
            {
                Debug.Log($"Loaded existing Device ID: {deviceId}");
            }

            // 3. Authenticate using our forced unique ID
            Session = await Client.AuthenticateDeviceAsync(deviceId);
            
            // Setup Socket
            Socket = Client.NewSocket(useMainThread: true); 

            Socket.Connected += () => Debug.Log("<color=green>Socket Connected.</color>");
            Socket.Closed += (reason) => Debug.Log($"<color=red>Socket Closed. Reason: {reason}</color>");
            Socket.ReceivedError += (err) => Debug.LogError($"Nakama Socket Error: {err.Message}");
            Socket.ReceivedMatchState += OnReceivedMatchState;
            
            // Connect
            await Socket.ConnectAsync(Session, true);

            // Give the Unity thread a moment to update the IsConnected property
            await Task.Delay(100); 

            if (Socket.IsConnected)
            {
                Debug.Log("<color=cyan>Nakama Ready!</color> Socket is confirmed connected.");
            }
            else
            {
                Debug.LogWarning("Socket task finished, but IsConnected is still false. Retrying check...");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Socket Connection Failed: {ex.Message}");
        }
    }

    #endregion

    #region Matchmaking & Data Flow

    /// <summary>
    /// Connects to a match. Accepts the game type and whether you want to play a bot.
    /// </summary>
    public async Task TryJoinOrCreateGame(string gameType = "tictactoe", bool playAgainstBot = true)
    {
        int retryCount = 0;
        while ((Socket == null || !Socket.IsConnected) && retryCount < 10)
        {
            Debug.Log("Waiting for socket to connect...");
            await Task.Delay(500); 
            retryCount++;
        }

        if (Socket == null || !Socket.IsConnected)
        {
            Debug.LogError("Socket failed to connect in time!");
            return;
        }

        // Create the JSON payload to tell the server what game we want
        string payload = $"{{\"gameType\":\"{gameType}\", \"isBotMatch\":{playAgainstBot.ToString().ToLower()}}}";
        Debug.Log($"Sending RPC Payload: {payload}");

        var rpcResponse = await Client.RpcAsync(Session, "try_join_or_create", payload);
        var responseData = Nakama.TinyJson.JsonParser.FromJson<Dictionary<string, string>>(rpcResponse.Payload);
        
        if (responseData.TryGetValue("matchId", out string matchId))
        {
            // Join the match and save the reference
            CurrentMatch = await Socket.JoinMatchAsync(matchId);
            Debug.Log($"<color=green>Joined {gameType.ToUpper()} Match:</color> {CurrentMatch.Id}");
        }
    }

    /// <summary>
    /// Sends a move (OpCode 1) to the server. 
    /// </summary>
    public async Task SendMove(int index)
    {
        if (CurrentMatch == null) return;

        // Create a simple JSON payload: {"position": 4}
        string payload = "{\"position\":" + index + "}";
        byte[] newState = Encoding.UTF8.GetBytes(payload);

        // OpCode 1 = "Move" as defined in our TypeScript backend
        await Socket.SendMatchStateAsync(CurrentMatch.Id, 1, newState);
        Debug.Log($"Sent move to position: {index} result");
    }

    /// <summary>
    /// Sends a Soft Reset signal to clear the board but keep the players in the room.
    /// </summary>
/// <summary>
    /// Sends a Soft Reset signal to clear the board but keep the players in the room.
    /// </summary>
   /// <summary>
    /// Sends a Soft Reset signal via RPC to clear the board, then checks for success.
    /// </summary>
    public async Task SendResetSignal()
    {
        if (CurrentMatch == null)
        {
            Debug.LogWarning("Cannot reset: No active match found.");
            return;
        }

        string payload = $"{{\"matchId\":\"{CurrentMatch.Id}\"}}";
        
        try 
        {
            // 1. Capture the response from the server
            var response = await Client.RpcAsync(Session, "reset_match", payload);
            
            // 2. Parse the JSON string returned by your TypeScript code
            var responseData = Nakama.TinyJson.JsonParser.FromJson<Dictionary<string, string>>(response.Payload);
            
            // 3. Check for the "status" key
            if (responseData != null && responseData.TryGetValue("status", out string status))
            {
                if (status == "ok" || status == "success")
                {
                    
                    Debug.Log("<color=green>Reset RPC successful!</color> The server has wiped the board.");
                    // You don't need to manually clear the UI here! 
                    // The server will broadcast the empty board via OnReceivedMatchState.
                }
                else
                {
                    Debug.LogWarning($"<color=yellow>Reset RPC returned an unexpected status:</color> {status}");
                }
            }
            else
            {
                Debug.LogWarning($"<color=yellow>Reset RPC succeeded, but payload was unrecognized:</color> {response.Payload}");
            }
        }
        catch (Exception ex)
        {
            // This catches actual server errors (e.g., if the match doesn't exist or your TS code throws an Error)
            Debug.LogError($"Failed to send reset RPC: {ex.Message}");
        }
    }

    /// <summary>
    /// Leaves the current match and finds a completely new one (Hard Reset).
    /// </summary>
    public async Task ReconnectToNewGame(string gameType, bool isBot)
    {
        if (CurrentMatch != null)
        {
            await Socket.LeaveMatchAsync(CurrentMatch.Id);
            CurrentMatch = null;
        }

        await TryJoinOrCreateGame(gameType, isBot);
    }

    #endregion

    #region Server Callbacks

    /// <summary>
    /// Called automatically whenever the server broadcasts a message to this match.
    /// </summary>
  private async void OnReceivedMatchState(IMatchState matchState)
{
    if (matchState.OpCode == 1)
    {
        string json = Encoding.UTF8.GetString(matchState.State);
        Debug.Log($"<color=yellow>Board Update Received:</color> {json}");
        
        // Parse the JSON into the updated C# Object
        var state = Nakama.TinyJson.JsonParser.FromJson<MatchStatePayload>(json);

        // Add delay (example: 700 ms bot thinking time)
        await Task.Delay(700);

        // Broadcast it to UI managers
        OnMatchStateReceived?.Invoke(state);
    }
}

    #endregion
}

#region Data Models

// Updated to match the new TypeScript GameState interface
[System.Serializable]
public class MatchStatePayload
{
    public string gameType;      
    public string[] board;       
    public string nextTurn;      
    public bool isBotMatch;      
    public string botUserId;     
    public int maxPlayers;       
    public string winner;        // Will be null while playing, or "X", "O", or "draw" when finished
}

#endregion