using System.Text.Json;
using AP_Link.Redis.Application.Interfaces;
using AP_Link.Redis.Domain.Entities;
using AP_Link.Redis.Infrastructure.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AP_Link.Redis.Infrastructure.BackgroundServices;

/// <summary>
/// Background service subskrybujący kanały Redis Pub/Sub.
/// Odbiera wiadomości i przekazuje je do IRealtimeNotifier (SignalR).
/// Pokazuje jak Pub/Sub działa jako "message bus" między komponentami.
/// </summary>
public class RedisPubSubListener : BackgroundService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IServiceProvider _services;
    private readonly RedisSettings _settings;
    private readonly ILogger<RedisPubSubListener> _logger;

    public RedisPubSubListener(
        IConnectionMultiplexer redis,
        IServiceProvider services,
        IOptions<RedisSettings> settings,
        ILogger<RedisPubSubListener> logger)
    {
        _redis    = redis;
        _services = services;
        _settings = settings.Value;
        _logger   = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var subscriber = _redis.GetSubscriber();

        // Subskrybuj wzorzec — złapie wiadomości ze WSZYSTKICH pokoi
        await subscriber.SubscribeAsync(
            new RedisChannel($"{_settings.InstanceName}channel:messages:*", RedisChannel.PatternMode.Pattern),
            async (channel, value) =>
            {
                if (!value.HasValue) return;
                try
                {
                    var message = JsonSerializer.Deserialize<ChatMessage>(value.ToString());
                    if (message is null) return;

                    using var scope = _services.CreateScope();
                    var notifier = scope.ServiceProvider.GetRequiredService<IRealtimeNotifier>();
                    await notifier.NotifyMessageAsync(message);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Błąd podczas obsługi wiadomości Pub/Sub z kanału {Channel}", channel);
                }
            });

        await subscriber.SubscribeAsync(
            new RedisChannel($"{_settings.InstanceName}channel:typing:*", RedisChannel.PatternMode.Pattern),
            async (channel, value) =>
            {
                if (!value.HasValue) return;
                try
                {
                    var indicator = JsonSerializer.Deserialize<TypingIndicator>(value.ToString());
                    if (indicator is null) return;

                    using var scope = _services.CreateScope();
                    var notifier = scope.ServiceProvider.GetRequiredService<IRealtimeNotifier>();
                    await notifier.NotifyTypingAsync(indicator);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Błąd podczas obsługi typing z kanału {Channel}", channel);
                }
            });

        await subscriber.SubscribeAsync(
            new RedisChannel($"{_settings.InstanceName}channel:status", RedisChannel.PatternMode.Literal),
            async (_, value) =>
            {
                if (!value.HasValue) return;
                try
                {
                    var status = JsonSerializer.Deserialize<UserStatus>(value.ToString());
                    if (status is null) return;

                    using var scope = _services.CreateScope();
                    var notifier = scope.ServiceProvider.GetRequiredService<IRealtimeNotifier>();
                    await notifier.NotifyStatusChangeAsync(status);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Błąd podczas obsługi status Pub/Sub");
                }
            });

        _logger.LogInformation("Redis Pub/Sub listener uruchomiony — subskrybuję kanały {Prefix}channel:*",
            _settings.InstanceName);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
