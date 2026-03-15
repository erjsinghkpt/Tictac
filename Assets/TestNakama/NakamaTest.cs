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

        await NakamaConnectionManager.Instance.TestHelloWorldRPC();
    }
}