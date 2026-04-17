using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AP_Link.Redis.Web.Pages;

public class IndexModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string Username { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string RoomId { get; set; } = "general";

    public string Error { get; set; } = string.Empty;

    public void OnGet() { }

    public IActionResult OnPost(string username, string roomId)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            Error = "Podaj swoje imię.";
            return Page();
        }

        if (string.IsNullOrWhiteSpace(roomId))
        {
            Error = "Podaj nazwę pokoju.";
            return Page();
        }

        var userId = Guid.NewGuid().ToString("N")[..8];

        return RedirectToPage("/Chat", new
        {
            roomId   = roomId.Trim().ToLower(),
            userId,
            username = username.Trim()
        });
    }
}
