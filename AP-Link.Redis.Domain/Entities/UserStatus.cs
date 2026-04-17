namespace AP_Link.Redis.Domain.Entities;

public class UserStatus
{
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public bool IsOnline { get; set; }
    public DateTimeOffset? LastSeen { get; set; }
}
