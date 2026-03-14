using UnityEngine;
using Nakama;
using System.Threading.Tasks;
using System;

public class NakamaTest : MonoBehaviour
{
    async void Start()
    {
        // Wait a brief moment to ensure NakamaConnectionManager finishes its login process
        // (In a production game, you would use an Event/Delegate like 'OnConnected')
        await Task.Delay(1500); 

        await TestHelloWorldRPC();
    }

    private async Task TestHelloWorldRPC()
    {
        try
        {
            Debug.Log("NakamaTest: Requesting 'hello_world' via NakamaConnectionManager...");

            // 1. Grab the Client and Session from our Singleton
            var client = NakamaConnectionManager.Instance.Client;
            var session = NakamaConnectionManager.Instance.Session;

            // Safety check
            if (client == null || session == null)
            {
                Debug.LogError("NakamaConnectionManager is not ready or failed to connect!");
                return;
            }

            // 2. Call the RPC using the centralized connection
            var rpcResponse = await client.RpcAsync(session, "hello_world", "{}");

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
}