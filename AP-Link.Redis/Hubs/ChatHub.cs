using AP_Link.Redis.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace AP_Link.Redis.Hubs;

/// <summary>
/// SignalR Hub — WebSocket endpoint dla klientów.
/// Klienci dołączają do pokoi (grup SignalR) i komunikują się w czasie rzeczywistym.
/// Wiadomości płyną: Klient → Hub → ChatService → Pub/Sub → RedisPubSubListener → Hub → Klienci w pokoju
/// </summary>
public class ChatHub : Hub
{
    private readonly IChatService _chatService;
    private readonly IUserService _userService;

    public ChatHub(IChatService chatService, IUserService userService)
    {
        _chatService = chatService;
        _userService = userService;
    }

    /// <summary>Dołącz do pokoju (grupy SignalR)</summary>
    public async Task JoinRoom(string roomId, string userId, string username)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"room:{roomId}");
        await _userService.JoinAsync(userId, username);
        await Clients.Group($"room:{roomId}").SendAsync("UserJoined", userId, username);
    }

    /// <summary>Opuść pokój</summary>
    public async Task LeaveRoom(string roomId, string userId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"room:{roomId}");
        await _userService.LeaveAsync(userId);
        await Clients.Group($"room:{roomId}").SendAsync("UserLeft", userId);
    }

    /// <summary>Wyślij wiadomość — zapisze do Streamu i rozgłosi przez Pub/Sub</summary>
    public async Task SendMessage(string roomId, string userId, string username, string content)
    {
        var message = await _chatService.SendMessageAsync(roomId, userId, username, content);
        // Odpowiedź przyjdzie przez RedisPubSubListener → SignalRNotifier → ReceiveMessage
        await Clients.Caller.SendAsync("MessageSent", message.Id);
    }

    /// <summary>Wskaźnik pisania — krótki TTL, wygaśnie po TypingTtlSeconds</summary>
    public Task StartTyping(string roomId, string userId, string username)
        => _chatService.SetTypingAsync(roomId, userId, username);

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}
