using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using SaiatanWeb.Models;
using SaiatanWeb.Services;

namespace SaiatanWeb.Pages;

[Authorize]
public class LeaderboardModel : PageModel
{
    private readonly ILeaderboardService _lb;
    public LeaderboardModel(ILeaderboardService lb) => _lb = lb;

    public List<LeaderboardEntry> Entries    { get; set; } = new();
    public string                 CurrentUid { get; set; } = "";

    public async Task OnGetAsync()
    {
        CurrentUid = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        Entries    = await _lb.GetTopAsync(20);
    }
}
