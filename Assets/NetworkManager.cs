using UnityEngine;
using Nakama;
using System.Threading.Tasks;
using System;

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