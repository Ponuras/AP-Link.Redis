using AP_Link.Redis.Domain.Entities;

namespace AP_Link.Redis.Domain.Interfaces;

/// <summary>
/// Pub/Sub — ulotne, real-time notyfikacje przez kanały Redis.
/// Wiadomości NIE są persystowane — tylko aktywni subskrybenci je otrzymują.
/// </summary>
public interface IChatPublisher
{
    Task PublishMessageAsync(ChatMessage message);
    Task PublishTypingAsync(TypingIndicator indicator);
    Task PublishStatusChangeAsync(UserStatus status);
}
