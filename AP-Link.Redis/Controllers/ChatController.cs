using AP_Link.Redis.Application.Interfaces;
using AP_Link.Redis.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace AP_Link.Redis.Controllers;

[ApiController]
[Route("api/rooms/{roomId}/[controller]")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>
    /// Wyślij wiadomość — trafi do Redis Stream (historia) i Pub/Sub (real-time).
    /// </summary>
    [HttpPost("messages")]
    public async Task<ActionResult<ChatMessage>> Send(string roomId, SendMessageRequest request)
    {
        var message = await _chatService.SendMessageAsync(
            roomId, request.UserId, request.Username, request.Content);
        return Ok(message);
    }

    /// <summary>
    /// Historia z Redis Stream — XRANGE, zwraca ostatnie N wiadomości.
    /// Działa nawet gdy nikt nie był podłączony (Streams są trwałe).
    /// </summary>
    [HttpGet("messages")]
    public async Task<ActionResult<IEnumerable<ChatMessage>>> GetHistory(string roomId, [FromQuery] int count = 50)
    {
        var messages = await _chatService.GetHistoryAsync(roomId, count);
        return Ok(messages);
    }

    /// <summary>
    /// Kto aktualnie pisze — klucze z TTL 5s, wygasają automatycznie.
    /// </summary>
    [HttpGet("typing")]
    public async Task<ActionResult<IEnumerable<TypingIndicator>>> GetTyping(string roomId)
    {
        var typing = await _chatService.GetTypingUsersAsync(roomId);
        return Ok(typing);
    }

    /// <summary>
    /// Ustaw wskaźnik "pisze..." — klucz wygaśnie po 5s bez ponowienia.
    /// </summary>
    [HttpPost("typing")]
    public async Task<IActionResult> SetTyping(string roomId, TypingRequest request)
    {
        await _chatService.SetTypingAsync(roomId, request.UserId, request.Username);
        return NoContent();
    }
}

public record SendMessageRequest(string UserId, string Username, string Content);
public record TypingRequest(string UserId, string Username);
