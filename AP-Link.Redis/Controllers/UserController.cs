using AP_Link.Redis.Application.Interfaces;
using AP_Link.Redis.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace AP_Link.Redis.Controllers;

[ApiController]
[Route("api/[controller]s")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>
    /// Użytkownik dołącza — SET chat:online:{userId} EX 30.
    /// </summary>
    [HttpPost("{userId}/join")]
    public async Task<IActionResult> Join(string userId, JoinRequest request)
    {
        await _userService.JoinAsync(userId, request.Username);
        return NoContent();
    }

    /// <summary>
    /// Użytkownik wychodzi — DEL chat:online:{userId}.
    /// </summary>
    [HttpDelete("{userId}")]
    public async Task<IActionResult> Leave(string userId)
    {
        await _userService.LeaveAsync(userId);
        return NoContent();
    }

    /// <summary>
    /// Heartbeat — EXPIRE chat:online:{userId} 30.
    /// Klient wywołuje co ~15s aby nie wygasnąć.
    /// </summary>
    [HttpPost("{userId}/heartbeat")]
    public async Task<IActionResult> Heartbeat(string userId)
    {
        await _userService.HeartbeatAsync(userId);
        return NoContent();
    }

    /// <summary>
    /// Lista aktywnych użytkowników — SCAN chat:online:* (tylko nieaktualnie nieaktywne klucze).
    /// </summary>
    [HttpGet("online")]
    public async Task<ActionResult<IEnumerable<UserStatus>>> GetOnline()
    {
        var users = await _userService.GetOnlineUsersAsync();
        return Ok(users);
    }
}

public record JoinRequest(string Username);
