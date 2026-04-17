using AP_Link.Redis.Domain.Entities;

namespace AP_Link.Redis.Application.Interfaces;

/// <summary>
/// Abstrakcja push-notyfikacji do podłączonych klientów (implementowana przez SignalR w warstwie API).
/// Infrastructure nie zna SignalR — komunikuje się przez ten interfejs.
/// </summary>
public interface IRealtimeNotifier
{
    Task NotifyMessageAsync(ChatMessage message);
    Task NotifyTypingAsync(TypingIndicator indicator);
    Task NotifyStatusChangeAsync(UserStatus status);
}
