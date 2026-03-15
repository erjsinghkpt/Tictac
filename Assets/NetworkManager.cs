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
    private const string Host = "127.0.0.1";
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
            string deviceId = SystemInfo.deviceUniqueIdentifier;
            Session = await Client.AuthenticateDeviceAsync(deviceId);
            
            Socket = Client.NewSocket();

            // --- THE LISTENER ---
            // Subscribe to incoming match messages BEFORE connecting
            Socket.ReceivedMatchState += OnReceivedMatchState;
            
            await Socket.ConnectAsync(Session, true);
            Debug.Log("<color=cyan>Nakama Ready!</color> Socket Connected.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Connection Error: {ex.Message}");
        }
    }

    // =======================================================================
    // MATCHMAKING & DATA FLOW
    // =======================================================================

    public async Task TryJoinOrCreateGame()
    {
        if (Socket == null || !Socket.IsConnected)
        {
            Debug.LogError("Socket not connected! Cannot join match.");
            return;
        }

        var rpcResponse = await Client.RpcAsync(Session, "try_join_or_create", "{}");
        var responseData = Nakama.TinyJson.JsonParser.FromJson<Dictionary<string, string>>(rpcResponse.Payload);
        
        if (responseData.TryGetValue("matchId", out string matchId))
        {
            // Join the match and save the reference to CurrentMatch
            CurrentMatch = await Socket.JoinMatchAsync(matchId);
            Debug.Log($"<color=green>Joined Match:</color> {CurrentMatch.Id}");
        }
    }

    /// <summary>
    /// Sends a move (OpCode 1) to the server. 
    /// index: 0-8 representing the Tic-Tac-Toe grid.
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
        // Check if the message is a "Board Update" (OpCode 1)
        if (matchState.OpCode == 1)
        {
            string json = Encoding.UTF8.GetString(matchState.State);
            Debug.Log($"<color=yellow>Board Update Received:</color> {json}");
            // NEXT STEP: Trigger your UI to redraw the board using this JSON!
            // 3. Parse the JSON into a C# Object
            var state = Nakama.TinyJson.JsonParser.FromJson<MatchStatePayload>(json);

            // 4. FIRE THE EVENT (Broadcast it)
            // The '?.' ensures it only fires if something is actually listening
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

[System.Serializable]
public class MatchStatePayload
{
    public string[] board; // Matches 'board' in TypeScript
    public string nextTurn; // Matches 'nextTurn'
    public string botUserId; // Matches 'botUserId'
    public bool isBotMatch; // Matches 'isBotMatch'
}