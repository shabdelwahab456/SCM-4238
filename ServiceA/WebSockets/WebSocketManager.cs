using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;

namespace ServiceA.WebSockets
{
    public class WebSocketManager
    {
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<WebSocket, byte>>
            _subscriptions = new();

        public void Subscribe(string resourceId, WebSocket socket)
        {
            var subscribers = _subscriptions.GetOrAdd(
                resourceId,
                _ => new ConcurrentDictionary<WebSocket, byte>());

            subscribers.TryAdd(socket, 0);
        }

        public void Unsubscribe(string resourceId, WebSocket socket)
        {
            if (_subscriptions.TryGetValue(resourceId, out var subscribers))
            {
                subscribers.TryRemove(socket, out _);
            }
        }

        public async Task NotifyResourceAsync(string resourceId, string message)
        {
            if (!_subscriptions.TryGetValue(resourceId, out var subscribers))
                return;

            var bytes = Encoding.UTF8.GetBytes(message);

            foreach (var socket in subscribers.Keys)
            {
                if (socket.State == WebSocketState.Open)
                {
                    try
                    {
                        await socket.SendAsync(
                            new ArraySegment<byte>(bytes),
                            WebSocketMessageType.Text,
                            true,
                            CancellationToken.None);
                    }
                    catch
                    {
                        Unsubscribe(resourceId, socket);
                    }
                }
                else
                {
                    Unsubscribe(resourceId, socket);
                }
            }
        }
    }
}