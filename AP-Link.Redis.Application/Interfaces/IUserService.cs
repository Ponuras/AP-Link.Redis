using AP_Link.Redis.Domain.Entities;

namespace AP_Link.Redis.Application.Interfaces;

public interface IUserService
{
    Task JoinAsync(string userId, string username);
    Task LeaveAsync(string userId);
    Task HeartbeatAsync(string userId);
    Task<IEnumerable<UserStatus>> GetOnlineUsersAsync();
}
