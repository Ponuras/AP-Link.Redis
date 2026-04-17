using AP_Link.Redis.Domain.Entities;
using AP_Link.Redis.Domain.Interfaces;
using AP_Link.Redis.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AP_Link.Redis.Infrastructure.Repositories;

/// <summary>
/// Status online — SET z TTL.
/// Klucz: chat:online:{userId} = username, wygasa po OnlineTtlSeconds.
/// Heartbeat = EXPIRE odnawia TTL bez nadpisywania wartości.
/// </summary>
public class UserStatusRepository : IUserStatusRepository
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private readonly RedisSettings _settings;

    private RedisKey OnlineKey(string userId) =>
        $"{_settings.InstanceName}online:{userId}";

    private string OnlinePattern =>
        $"{_settings.InstanceName}online:*";

    private TimeSpan OnlineTtl =>
        TimeSpan.FromSeconds(_settings.OnlineTtlSeconds);

    public UserStatusRepository(IConnectionMultiplexer redis, IOptions<RedisSettings> settings)
    {
        _redis   = redis;
        _db      = redis.GetDatabase();
        _settings = settings.Value;
    }

    // SET chat:online:{userId} {username} EX 30
    public Task SetOnlineAsync(string userId, string username) =>
        _db.StringSetAsync(OnlineKey(userId), username, OnlineTtl);

    // DEL chat:online:{userId}
    public Task SetOfflineAsync(string userId) =>
        _db.KeyDeleteAsync(OnlineKey(userId));

    // EXPIRE chat:online:{userId} 30  — odnawia TTL bez zmiany wartości
    public Task RefreshAsync(string userId) =>
        _db.KeyExpireAsync(OnlineKey(userId), OnlineTtl);

    public async Task<UserStatus?> GetAsync(string userId)
    {
        var result = await _db.StringGetWithExpiryAsync(OnlineKey(userId));
        if (!result.Value.HasValue)
            return null;

        return new UserStatus
        {
            UserId   = userId,
            Username = result.Value.ToString(),
            IsOnline = true
        };
    }

    public async Task<IEnumerable<UserStatus>> GetAllOnlineAsync()
    {
        var server  = _redis.GetServer(_redis.GetEndPoints()[0]);
        var results = new List<UserStatus>();

        await foreach (var key in server.KeysAsync(pattern: OnlinePattern))
        {
            var userId = key.ToString()[(OnlineKey("").ToString().Length)..];
            var status = await GetAsync(userId);
            if (status is not null)
                results.Add(status);
        }

        return results;
    }
}
