using UnityEngine;
using Nakama;
using System.Threading.Tasks;
using System;

public class NakamaTest : MonoBehaviour
{
    // Local Docker Defaults
    private string scheme = "http";
    private string host = "127.0.0.1"; 
    private int port = 7350;
    private string serverKey = "defaultkey";

    private IClient client;
    private ISession session;

    async void Start()
    {
        await ConnectToServer();
    }

    private async Task ConnectToServer()
    {
        // 1. Setup the Client
        client = new Client(scheme, host, port, serverKey, UnityWebRequestAdapter.Instance);

        try
        {
            // 2. Authenticate (Device ID is easiest for local testing)
            string deviceId = SystemInfo.deviceUniqueIdentifier;
            session = await client.AuthenticateDeviceAsync(deviceId);
            Debug.Log($"<color=green>Successfully Authenticated!</color> User ID: {session.UserId}");

            // 3. Call the Hello World RPC
            Debug.Log("Sending RPC request to 'hello_world'...");
            
            // We send "{}" because our server expects a string-ified JSON object
            var rpcResponse = await client.RpcAsync(session, "hello_world", "{}");

            // 4. Output Result
            Debug.Log($"<color=cyan>Server Response:</color> {rpcResponse.Payload}");
        }
        catch (ApiResponseException ex)
        {
            Debug.LogError($"Nakama Error: {ex.Message} (Status: {ex.StatusCode})");
        }
        catch (Exception ex)
        {
            Debug.LogError($"General Connection Error: {ex.Message}");
        }
    }
}