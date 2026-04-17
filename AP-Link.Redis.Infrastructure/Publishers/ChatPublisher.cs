using System.Text.Json;
using AP_Link.Redis.Domain.Entities;
using AP_Link.Redis.Domain.Interfaces;
using AP_Link.Redis.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AP_Link.Redis.Infrastructure.Publishers;

/// <summary>
/// Pub/Sub — PUBLISH do kanałów Redis.
/// Wiadomości są ulotne: nie są persystowane, trafiają tylko do aktualnie subskrybujących.
/// Różnica vs Streams: brak historii, zero narzutu zapisu, ultra niskie opóźnienie.
/// </summary>
public class ChatPublisher : IChatPublisher
{
    private readonly ISubscriber _subscriber;
    private readonly RedisSettings _settings;

    // Kanały: chat:channel:messages:{roomId}, chat:channel:typing:{roomId}, chat:channel:status
    private RedisChannel MessageChannel(string roomId) =>
        new($"{_settings.InstanceName}channel:messages:{roomId}", RedisChannel.PatternMode.Literal);

    private RedisChannel TypingChannel(string roomId) =>
        new($"{_settings.InstanceName}channel:typing:{roomId}", RedisChannel.PatternMode.Literal);

    private RedisChannel StatusChannel =>
        new($"{_settings.InstanceName}channel:status", RedisChannel.PatternMode.Literal);

    public ChatPublisher(IConnectionMultiplexer redis, IOptions<RedisSettings> settings)
    {
        _subscriber = redis.GetSubscriber();
        _settings   = settings.Value;
    }

    public Task PublishMessageAsync(ChatMessage message) =>
        _subscriber.PublishAsync(MessageChannel(message.RoomId), JsonSerializer.Serialize(message));

    public Task PublishTypingAsync(TypingIndicator indicator) =>
        _subscriber.PublishAsync(TypingChannel(indicator.RoomId), JsonSerializer.Serialize(indicator));

    public Task PublishStatusChangeAsync(UserStatus status) =>
        _subscriber.PublishAsync(StatusChannel, JsonSerializer.Serialize(status));
}
