using AP_Link.Redis.Application.Interfaces;
using AP_Link.Redis.Domain.Entities;
using AP_Link.Redis.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace AP_Link.Redis.Notifications;

/// <summary>
/// Implementacja IRealtimeNotifier przy użyciu SignalR.
/// Wywoływana przez RedisPubSubListener — zamienia wiadomości Pub/Sub na push do klientów WebSocket.
/// </summary>
public class SignalRNotifier : IRealtimeNotifier
{
    private readonly IHubContext<ChatHub> _hub;

    public SignalRNotifier(IHubContext<ChatHub> hub)
    {
        _hub = hub;
    }

    public Task NotifyMessageAsync(ChatMessage message) =>
        _hub.Clients
            .Group($"room:{message.RoomId}")
            .SendAsync("ReceiveMessage", message);

    public Task NotifyTypingAsync(TypingIndicator indicator) =>
        _hub.Clients
            .Group($"room:{indicator.RoomId}")
            .SendAsync("UserTyping", indicator);

    public Task NotifyStatusChangeAsync(UserStatus status) =>
        _hub.Clients.All.SendAsync("UserStatusChanged", status);
}
