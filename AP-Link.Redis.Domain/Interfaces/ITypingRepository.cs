using AP_Link.Redis.Domain.Entities;

namespace AP_Link.Redis.Domain.Interfaces;

/// <summary>
/// Wskaźnik pisania — klucze z bardzo krótkim TTL (5s).
/// Wygasa automatycznie — nie wymaga jawnego usunięcia.
/// </summary>
public interface ITypingRepository
{
    Task SetTypingAsync(string roomId, string userId, string username);
    Task ClearTypingAsync(string roomId, string userId);
    Task<IEnumerable<TypingIndicator>> GetTypingUsersAsync(string roomId);
}
