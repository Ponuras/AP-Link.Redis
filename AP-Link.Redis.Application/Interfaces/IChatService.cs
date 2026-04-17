using AP_Link.Redis.Domain.Entities;

namespace AP_Link.Redis.Application.Interfaces;

public interface IChatService
{
    Task<ChatMessage> SendMessageAsync(string roomId, string userId, string username, string content);
    Task<IEnumerable<ChatMessage>> GetHistoryAsync(string roomId, int count = 50);
    Task SetTypingAsync(string roomId, string userId, string username);
    Task<IEnumerable<TypingIndicator>> GetTypingUsersAsync(string roomId);
}
