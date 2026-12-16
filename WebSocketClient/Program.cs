
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

using var httpClient = new HttpClient();

try
{
    // Get JWT token
    var loginData = new
    {
        username = "user",
        password = "user123"
    };

    var loginResponse = await httpClient.PostAsJsonAsync(
        "http://localhost:5053/api/auth/token",
        loginData);

    loginResponse.EnsureSuccessStatusCode();

    var loginResult = await loginResponse.Content
        .ReadFromJsonAsync<TokenResponse>();

    var token = loginResult!.Token;

    Console.WriteLine("JWT Token received!");

    // Connect to WebSocket using JWT
    using var socket = new ClientWebSocket();

    await socket.ConnectAsync(
        new Uri("ws://localhost:5053/ws?access_token=" +
                Uri.EscapeDataString(token)),
        CancellationToken.None);

    Console.WriteLine("Connected to WebSocket server!");

    var subscription = JsonSerializer.Serialize(new
    {
        action = "subscribe",
        resourceId = "4238-R1"
    });

    var bytes = Encoding.UTF8.GetBytes(subscription);

    await socket.SendAsync(
        new ArraySegment<byte>(bytes),
        WebSocketMessageType.Text,
        true,
        CancellationToken.None);

    Console.WriteLine("Subscribed to 4238-R1");
    Console.WriteLine("Waiting for notifications...");

    var buffer = new byte[4096];

    while (socket.State == WebSocketState.Open)
    {
        var result = await socket.ReceiveAsync(
            new ArraySegment<byte>(buffer),
            CancellationToken.None);

        if (result.MessageType == WebSocketMessageType.Close)
            break;

        Console.WriteLine(
            Encoding.UTF8.GetString(buffer, 0, result.Count));
    }
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}

public class TokenResponse
{
    public string Token { get; set; } = "";
}
