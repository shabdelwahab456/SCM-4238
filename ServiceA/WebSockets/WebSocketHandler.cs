
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace ServiceA.WebSockets
{
    public static class WebSocketHandler
    {
        private static readonly HashSet<string> ValidResources =
            new() { "4238-R1", "4238-R2", "4238-R3" };

        public static async Task HandleAsync(
            WebSocket socket,
            WebSocketManager manager)
        {
            var buffer = new byte[4096];
            string? subscribedResource = null;

            try
            {
                while (socket.State == WebSocketState.Open)
                {
                    using var messageStream = new MemoryStream();
                    WebSocketReceiveResult result;

                    do
                    {
                        result = await socket.ReceiveAsync(
                            new ArraySegment<byte>(buffer),
                            CancellationToken.None);

                        if (result.MessageType == WebSocketMessageType.Close)
                            return;

                        messageStream.Write(buffer, 0, result.Count);

                    } while (!result.EndOfMessage);

                    var message = Encoding.UTF8.GetString(
                        messageStream.ToArray());

                    try
                    {
                        using var document = JsonDocument.Parse(message);

                        var action = document.RootElement
                            .GetProperty("action").GetString();

                        var resourceId = document.RootElement
                            .GetProperty("resourceId").GetString();

                        if (action == "subscribe" &&
                            resourceId != null &&
                            ValidResources.Contains(resourceId))
                        {
                            if (subscribedResource != null)
                                manager.Unsubscribe(subscribedResource, socket);

                            subscribedResource = resourceId;
                            manager.Subscribe(resourceId, socket);

                            await SendAsync(socket, JsonSerializer.Serialize(new
                            {
                                type = "ack",
                                message = "Subscription successful",
                                resourceId
                            }));
                        }
                        else
                        {
                            await SendAsync(socket, JsonSerializer.Serialize(new
                            {
                                type = "error",
                                message = "Invalid or unknown resourceId"
                            }));
                        }
                    }
                    catch
                    {
                        await SendAsync(socket, JsonSerializer.Serialize(new
                        {
                            type = "error",
                            message = "Invalid JSON message"
                        }));
                    }
                }
            }
            finally
            {
                if (subscribedResource != null)
                    manager.Unsubscribe(subscribedResource, socket);

                if (socket.State == WebSocketState.Open ||
                    socket.State == WebSocketState.CloseReceived)
                {
                    await socket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Connection closed",
                        CancellationToken.None);
                }
            }
        }

        private static async Task SendAsync(
            WebSocket socket,
            string message)
        {
            var bytes = Encoding.UTF8.GetBytes(message);

            await socket.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None);
        }
    }
}
