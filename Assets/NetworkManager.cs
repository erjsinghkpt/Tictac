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
    private const string Host = "65.1.85.180";
    private const int Port = 7350;
    private const string ServerKey = "defaultkey";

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

    private async Task ConnectToServerAsync()
    {
        try
        {
            Client = new Client(Scheme, Host, Port, ServerKey, UnityWebRequestAdapter.Instance);
            
            // --- UPDATED AUTHENTICATION LOGIC ---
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

    // =======================================================================
    // MATCHMAKING & DATA FLOW
    // =======================================================================

    /// <summary>
    /// Connects to a match. Now accepts the game type and whether you want to play a bot!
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
    /// index: 0-8 for Tic-Tac-Toe, 0-41 for Connect4.
    /// </summary>
    public async Task SendMove(int index)
    {
        if (CurrentMatch == null) return;

        // Create a simple JSON payload: {"position": 4}
        string payload = "{\"position\":" + index + "}";
        byte[] newState = Encoding.UTF8.GetBytes(payload);

        // OpCode 1 = "Move" as defined in our TypeScript backend
        await Socket.SendMatchStateAsync(CurrentMatch.Id, 1, newState);
        Debug.Log($"Sent move to position: {index}");
    }

    /// <summary>
    /// Called automatically whenever the server broadcasts a message to this match.
    /// </summary>
    private void OnReceivedMatchState(IMatchState matchState)
    {
        if (matchState.OpCode == 1)
        {
            string json = Encoding.UTF8.GetString(matchState.State);
            Debug.Log($"<color=yellow>Board Update Received:</color> {json}");
            
            // Parse the JSON into the updated C# Object
            var state = Nakama.TinyJson.JsonParser.FromJson<MatchStatePayload>(json);

            // Broadcast it to any listening UI managers
            OnMatchStateReceived?.Invoke(state);
        }
    }

    private async void OnApplicationQuit()
    {
        if (Socket != null)
        {
            await Socket.CloseAsync();
        }
    }
}

// Updated to match the new TypeScript GameState interface
[System.Serializable]
public class MatchStatePayload
{
    public string gameType;      // e.g., "tictactoe" or "connect4"
    public string[] board;       // The array of board positions
    public string nextTurn;      // "X" or "O"
    public bool isBotMatch;      // true or false
    public string botUserId;     // e.g., "ai-bot-connect4"
    public int maxPlayers;       // e.g., 2
    
    // Note: Nakama's TinyJson doesn't handle Dictionaries automatically in simple classes.
    // If you need access to the 'marks' mapping (who is X and who is O), 
    // you will likely need to parse it manually using Nakama.TinyJson.JsonParser directly 
    // or use a library like Newtonsoft.Json.
    // NEW FIELD: Tracks the game result
    // Will be null while playing, or "X", "O", or "draw" when finished
    public string winner;
}