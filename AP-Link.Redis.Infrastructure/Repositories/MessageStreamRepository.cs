using AP_Link.Redis.Domain.Entities;
using AP_Link.Redis.Domain.Interfaces;
using AP_Link.Redis.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AP_Link.Redis.Infrastructure.Repositories;

/// <summary>
/// Redis Streams — trwałe, append-only logi wiadomości.
/// XADD: zapis z auto-generowanym ID opartym o timestamp.
/// XRANGE: odczyt zakresu (historia chatu).
/// </summary>
public class MessageStreamRepository : IMessageStreamRepository
{
    private readonly IDatabase _db;
    private readonly RedisSettings _settings;

    private RedisKey StreamKey(string roomId) =>
        $"{_settings.InstanceName}stream:{roomId}";

    public MessageStreamRepository(IConnectionMultiplexer redis, IOptions<RedisSettings> settings)
    {
        _db = redis.GetDatabase();
        _settings = settings.Value;
    }

    public async Task<string> AppendAsync(ChatMessage message)
    {
        // XADD chat:stream:{roomId} * userId {u} username {n} content {c} timestamp {t}
        var fields = new NameValueEntry[]
        {
            new("userId",    message.UserId),
            new("username",  message.Username),
            new("content",   message.Content),
            new("timestamp", message.Timestamp.ToUnixTimeMilliseconds().ToString()),
            new("roomId",    message.RoomId)
        };

        var entryId = await _db.StreamAddAsync(StreamKey(message.RoomId), fields);
        return entryId.ToString();
    }

    public async Task<IEnumerable<ChatMessage>> GetRangeAsync(
        string roomId, string fromId = "-", string toId = "+", int count = 50)
    {
        // XRANGE chat:stream:{roomId} - + COUNT 50
        var entries = await _db.StreamRangeAsync(
            StreamKey(roomId),
            minId: fromId,
            maxId: toId,
            count: count,
            messageOrder: Order.Descending);

        return entries.Reverse().Select(ToMessage(roomId));
    }

    public async Task<IEnumerable<ChatMessage>> ReadNewAsync(string roomId, string lastId)
    {
        // XRANGE chat:stream:{roomId} {lastId} + COUNT 100
        var entries = await _db.StreamRangeAsync(
            StreamKey(roomId),
            minId: lastId,
            maxId: "+",
            count: 100);

        return entries
            .Where(e => e.Id.ToString() != lastId)
            .Select(ToMessage(roomId));
    }

    private static Func<StreamEntry, ChatMessage> ToMessage(string roomId) =>
        entry =>
        {
            var d = entry.Values.ToDictionary(v => v.Name.ToString(), v => v.Value.ToString());
            return new ChatMessage
            {
                Id       = entry.Id.ToString(),
                RoomId   = roomId,
                UserId   = d.GetValueOrDefault("userId",   ""),
                Username = d.GetValueOrDefault("username", ""),
                Content  = d.GetValueOrDefault("content",  ""),
                Timestamp = long.TryParse(d.GetValueOrDefault("timestamp"), out var ts)
                    ? DateTimeOffset.FromUnixTimeMilliseconds(ts)
                    : DateTimeOffset.UtcNow
            };
        };
}
