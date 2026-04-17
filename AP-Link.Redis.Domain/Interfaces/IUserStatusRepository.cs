using AP_Link.Redis.Domain.Entities;

namespace AP_Link.Redis.Domain.Interfaces;

/// <summary>
/// Status online/offline — klucze z TTL.
/// Klucz wygasa automatycznie gdy użytkownik nie odnowi heartbeatu.
/// </summary>
public interface IUserStatusRepository
{
    Task SetOnlineAsync(string userId, string username);
    Task SetOfflineAsync(string userId);
    Task RefreshAsync(string userId);
    Task<UserStatus?> GetAsync(string userId);
    Task<IEnumerable<UserStatus>> GetAllOnlineAsync();
}
