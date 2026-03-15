using UnityEngine;
using Nakama;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

public class NakamaConnectionManager : MonoBehaviour
{
    // Singleton instance so any script can access the connection
    public static NakamaConnectionManager Instance { get; private set; }

    // The HTTP Client (used for login, leaderboards, and RPCs)
    public IClient Client { get; private set; }
    
    // The User's Session (holds their auth token)
    public ISession Session { get; private set; }
    
    // The persistent WebSocket (used for matchmaking and live game state)
    public ISocket Socket { get; private set; }

    // Local Docker Configuration
    private const string Scheme = "http";
    private const string Host = "127.0.0.1";
    private const int Port = 7350;
    private const string ServerKey = "defaultkey";

    private async void Awake()
    {
        // Enforce Singleton Pattern: Only one connection manager should exist
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject); // Keep the connection alive if we load a new Unity Scene

        await ConnectToServerAsync();
    }

    private async Task ConnectToServerAsync()
    {
        try
        {
            // 1. Setup the HTTP Client
            Client = new Client(Scheme, Host, Port, ServerKey, UnityWebRequestAdapter.Instance);

            // 2. Authenticate the User
            string deviceId = SystemInfo.deviceUniqueIdentifier;
            Session = await Client.AuthenticateDeviceAsync(deviceId);
            Debug.Log($"<color=green>Successfully Authenticated!</color> User ID: {Session.UserId}");

            // 3. Setup and Connect the WebSocket
            Socket = Client.NewSocket();
            
            // ConnectAsync takes two parameters: the session, and a boolean for "appear online".
            // Setting it to 'true' tells Nakama's Presence system that this user is active.
            await Socket.ConnectAsync(Session, true);
            Debug.Log("<color=cyan>WebSocket Connected!</color> Ready for real-time multiplayer.");
        }
        catch (ApiResponseException ex)
        {
            Debug.LogError($"Nakama API Error: {ex.Message} (Status: {ex.StatusCode})");
        }
        catch (Exception ex)
        {
            Debug.LogError($"General Connection Error: {ex.Message}");
        }
    }

    public async Task TestHelloWorldRPC()
    {
        try
        {
            Debug.Log("NakamaTest: Requesting 'hello_world' via NakamaConnectionManager...");

            // Safety check
            if (Client == null || Session == null)
            {
                Debug.LogError("NakamaConnectionManager is not ready or failed to connect!");
                return;
            }

            // 2. Call the RPC using the centralized connection
            var rpcResponse = await Client.RpcAsync(Session, "hello_world", "{}");

            // 3. Output Result
            Debug.Log($"<color=cyan>NakamaTest Response:</color> {rpcResponse.Payload}");
        }
        catch (ApiResponseException ex)
        {
            Debug.LogError($"Nakama API Error: {ex.Message} (Status: {ex.StatusCode})");
        }
        catch (Exception ex)
        {
            Debug.LogError($"General Error: {ex.Message}");
        }
    }

    public async Task TryJoinOrCreateGame()
    {
        try
        {
            Debug.Log("NakamaTest: Requesting 'try_join_or_create' via NakamaConnectionManager...");

            // 1. Safety check (Make sure you also check that your Socket is connected!)
            if (Client == null || Session == null || Socket == null)
            {
                Debug.LogError("NakamaConnectionManager is not ready! Client, Session, or Socket is null.");
                return;
            }

            // 2. Call the RPC to get a Match ID from the server
            var rpcResponse = await Client.RpcAsync(Session, "try_join_or_create", "{}");
            Debug.Log($"<color=cyan>NakamaTest RPC Response:</color> {rpcResponse.Payload}");

            // 3. Parse the Match ID from the JSON payload
            // Nakama has a built-in JSON parser we can use to extract the string
            var responseData = Nakama.TinyJson.JsonParser.FromJson<Dictionary<string, string>>(rpcResponse.Payload);
            
            if (responseData.TryGetValue("matchId", out string matchId))
            {
                Debug.Log($"Received Match ID: {matchId}. Attempting to connect via Socket...");

                // 4. Use the real-time Socket to actually join the room
                var match = await Socket.JoinMatchAsync(matchId);
                
                Debug.Log($"<color=green>Success!</color> Joined match: {match.Id}");
                
                // Note: You might want to save the 'match' object to a class variable here 
                // so you can use it later to send gameplay data (like Tic-Tac-Toe moves).
            }
            else
            {
                Debug.LogError("Server responded, but couldn't find 'matchId' in the payload.");
            }
        }
        catch (ApiResponseException ex)
        {
            Debug.LogError($"Nakama API Error: {ex.Message} (Status: {ex.StatusCode})");
        }
        catch (Exception ex)
        {
            Debug.LogError($"General Error: {ex.Message}");
        }
    }
    // It is very important to safely close WebSockets when the game shuts down.
    // Otherwise, the server will keep them "alive" until they time out.
    private async void OnApplicationQuit()
    {
        if (Socket != null)
        {
            Debug.Log("Closing Nakama Socket...");
            await Socket.CloseAsync();
        }
    }
}