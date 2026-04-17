using AP_Link.Redis.Application.Interfaces;
using AP_Link.Redis.Domain.Entities;
using AP_Link.Redis.Domain.Interfaces;

namespace AP_Link.Redis.Application.Services;

public class UserService : IUserService
{
    private readonly IUserStatusRepository _statusRepo;
    private readonly IChatPublisher _publisher;

    public UserService(IUserStatusRepository statusRepo, IChatPublisher publisher)
    {
        _statusRepo = statusRepo;
        _publisher = publisher;
    }

    public async Task JoinAsync(string userId, string username)
    {
        // SET chat:online:{userId} {username} EX 30
        await _statusRepo.SetOnlineAsync(userId, username);
        await _publisher.PublishStatusChangeAsync(new UserStatus
        {
            UserId = userId,
            Username = username,
            IsOnline = true,
            LastSeen = DateTimeOffset.UtcNow
        });
    }

    public async Task LeaveAsync(string userId)
    {
        var existing = await _statusRepo.GetAsync(userId);
        await _statusRepo.SetOfflineAsync(userId);

        if (existing is not null)
        {
            existing.IsOnline = false;
            existing.LastSeen = DateTimeOffset.UtcNow;
            await _publisher.PublishStatusChangeAsync(existing);
        }
    }

    public Task HeartbeatAsync(string userId)
        // Odnawia TTL — użytkownik pozostaje "online" dopóki wysyła heartbeaty
        => _statusRepo.RefreshAsync(userId);

    public Task<IEnumerable<UserStatus>> GetOnlineUsersAsync()
        => _statusRepo.GetAllOnlineAsync();
}
