using AP_Link.Redis.Application.Interfaces;
using AP_Link.Redis.Domain.Entities;
using AP_Link.Redis.Domain.Interfaces;

namespace AP_Link.Redis.Application.Services;

public class ChatService : IChatService
{
    private readonly IMessageStreamRepository _streams;
    private readonly ITypingRepository _typing;
    private readonly IChatPublisher _publisher;

    public ChatService(
        IMessageStreamRepository streams,
        ITypingRepository typing,
        IChatPublisher publisher)
    {
        _streams = streams;
        _typing = typing;
        _publisher = publisher;
    }

    public async Task<ChatMessage> SendMessageAsync(string roomId, string userId, string username, string content)
    {
        var message = new ChatMessage
        {
            RoomId = roomId,
            UserId = userId,
            Username = username,
            Content = content,
            Timestamp = DateTimeOffset.UtcNow
        };

        // 1. Zapisz trwale w Redis Stream (XADD) — historia nie zniknie
        message.Id = await _streams.AppendAsync(message);

        // 2. Rozgłoś przez Pub/Sub (PUBLISH) — ulotne, trafia tylko do aktywnych subskrybentów
        await _publisher.PublishMessageAsync(message);

        return message;
    }

    public Task<IEnumerable<ChatMessage>> GetHistoryAsync(string roomId, int count = 50)
        => _streams.GetRangeAsync(roomId, count: count);

    public async Task SetTypingAsync(string roomId, string userId, string username)
    {
        var indicator = new TypingIndicator
        {
            RoomId = roomId,
            UserId = userId,
            Username = username
        };

        // Klucz wygaśnie sam po TypingTtlSeconds — brak potrzeby jawnego usuwania
        await _typing.SetTypingAsync(roomId, userId, username);
        await _publisher.PublishTypingAsync(indicator);
    }

    public Task<IEnumerable<TypingIndicator>> GetTypingUsersAsync(string roomId)
        => _typing.GetTypingUsersAsync(roomId);
}
