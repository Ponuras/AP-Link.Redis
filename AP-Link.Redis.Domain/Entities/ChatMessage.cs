namespace AP_Link.Redis.Domain.Entities;

public class ChatMessage
{
    /// <summary>Redis Stream entry ID (np. "1713000000000-0")</summary>
    public string Id { get; set; } = string.Empty;
    public string RoomId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; }
}
