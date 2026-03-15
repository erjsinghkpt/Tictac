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
        string deviceId = SystemInfo.deviceUniqueIdentifier;
        Session = await Client.AuthenticateDeviceAsync(deviceId);
        
        // 2. Setup Socket
Socket = Client.NewSocket(useMainThread: true); 

// FIX: 'Connected' usually takes 0 arguments. 
// If it errors again, try: Socket.Connected += (conn) => { ... };
Socket.Connected += () => Debug.Log("<color=green>Socket Connected.</color>");

// FIX: 'Closed' expects a string (the reason why it closed)
Socket.Closed += (reason) => Debug.Log($"<color=red>Socket Closed. Reason: {reason}</color>");

// Also add this to catch server-side errors (like if your Match ID is wrong)
Socket.ReceivedError += (err) => Debug.LogError($"Nakama Socket Error: {err.Message}");

Socket.ReceivedMatchState += OnReceivedMatchState;

        
        // Connect
        await Socket.ConnectAsync(Session, true);

        // --- THE SETTLE CHECK ---
        // Give the Unity thread 1-2 frames to update the IsConnected property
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

    public async Task TryJoinOrCreateGame()
    {
        // Add a simple retry loop or wait logic
    int retryCount = 0;
    while ((Socket == null || !Socket.IsConnected) && retryCount < 10)
    {
        Debug.Log("Waiting for socket to connect...");
        await Task.Delay(500); // Wait half a second
        retryCount++;
    }

    if (Socket == null || !Socket.IsConnected)
    {
        Debug.LogError("Socket failed to connect in time!");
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