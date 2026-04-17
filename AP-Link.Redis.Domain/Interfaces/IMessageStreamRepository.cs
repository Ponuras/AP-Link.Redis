using AP_Link.Redis.Domain.Entities;

namespace AP_Link.Redis.Domain.Interfaces;

/// <summary>
/// Trwałe wiadomości — Redis Streams (XADD / XRANGE / XREAD).
/// Każda wiadomość jest permanentnie zapisana z auto-generowanym ID.
/// </summary>
public interface IMessageStreamRepository
{
    Task<string> AppendAsync(ChatMessage message);
    Task<IEnumerable<ChatMessage>> GetRangeAsync(string roomId, string fromId = "-", string toId = "+", int count = 50);
    Task<IEnumerable<ChatMessage>> ReadNewAsync(string roomId, string lastId);
}
