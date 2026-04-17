using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AP_Link.Redis.Web.Pages;

public class ChatModel : PageModel
{
    private readonly IConfiguration _config;

    public string RoomId   { get; private set; } = string.Empty;
    public string UserId   { get; private set; } = string.Empty;
    public string Username { get; private set; } = string.Empty;
    public string ApiBaseUrl { get; private set; } = string.Empty;
    public string HubUrl     { get; private set; } = string.Empty;

    public ChatModel(IConfiguration config)
    {
        _config = config;
    }

    public IActionResult OnGet(string roomId, string userId, string username)
    {
        if (string.IsNullOrWhiteSpace(roomId) ||
            string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(username))
            return RedirectToPage("/Index");

        RoomId   = roomId;
        UserId   = userId;
        Username = username;
        ApiBaseUrl = _config["ApiBaseUrl"] ?? "https://localhost:7001";
        HubUrl     = _config["HubUrl"]     ?? "https://localhost:7001/chat-hub";

        return Page();
    }
}
