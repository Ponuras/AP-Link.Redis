using AP_Link.Redis.Domain.Entities;
using AP_Link.Redis.Domain.Interfaces;
using AP_Link.Redis.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AP_Link.Redis.Infrastructure.Repositories;

/// <summary>
/// "Pisze..." — klucze z bardzo krótkim TTL (domyślnie 5s).
/// Wygasają automatycznie — klient musi wysyłać ponownie co ~3s aby utrzymać wskaźnik.
/// </summary>
public class TypingRepository : ITypingRepository
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private readonly RedisSettings _settings;

    private RedisKey TypingKey(string roomId, string userId) =>
        $"{_settings.InstanceName}typing:{roomId}:{userId}";

    private string TypingPattern(string roomId) =>
        $"{_settings.InstanceName}typing:{roomId}:*";

    private TimeSpan TypingTtl =>
        TimeSpan.FromSeconds(_settings.TypingTtlSeconds);

    public TypingRepository(IConnectionMultiplexer redis, IOptions<RedisSettings> settings)
    {
        _redis    = redis;
        _db       = redis.GetDatabase();
        _settings = settings.Value;
    }

    // SET chat:typing:{roomId}:{userId} {username} EX 5
    public Task SetTypingAsync(string roomId, string userId, string username) =>
        _db.StringSetAsync(TypingKey(roomId, userId), username, TypingTtl);

    // DEL chat:typing:{roomId}:{userId}
    public Task ClearTypingAsync(string roomId, string userId) =>
        _db.KeyDeleteAsync(TypingKey(roomId, userId));

    public async Task<IEnumerable<TypingIndicator>> GetTypingUsersAsync(string roomId)
    {
        var server  = _redis.GetServer(_redis.GetEndPoints()[0]);
        var results = new List<TypingIndicator>();

        await foreach (var key in server.KeysAsync(pattern: TypingPattern(roomId)))
        {
            var keyStr = key.ToString();
            var prefix = $"{_settings.InstanceName}typing:{roomId}:";
            var userId = keyStr[prefix.Length..];

            var username = await _db.StringGetAsync(key);
            if (username.HasValue)
            {
                results.Add(new TypingIndicator
                {
                    RoomId   = roomId,
                    UserId   = userId,
                    Username = username.ToString()
                });
            }
        }

        return results;
    }
}
