using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using SaiatanWeb.Models;
using SaiatanWeb.Services;

namespace SaiatanWeb.Pages;

[Authorize]
public class ResultModel : PageModel
{
    private readonly ILeaderboardService _lb;
    private readonly IAuthService        _auth;
    public ResultModel(ILeaderboardService lb, IAuthService auth)
    { _lb = lb; _auth = auth; }

    public bool   Won                { get; set; }
    public int    ReachedLevel       { get; set; }
    public string ScoreFormatted     { get; set; } = "₮0";
    public string BestScoreFormatted { get; set; } = "₮0";

    public async Task OnGetAsync()
    {
        var state = HttpContext.Session.GetObject<GameState>("GameState");
        if (state == null) return;

        Won          = state.Won;
        ReachedLevel = state.CurrentIndex;
        ScoreFormatted = PrizeLevels.Format(state.CurrentScore);

        var uid      = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var username = User.FindFirstValue(ClaimTypes.Name) ?? "";

        // Оноог хадгалах
        await _lb.SaveScoreAsync(uid, username, state.CurrentScore);

        // Шинэчилсэн профайл унших
        var user = await _auth.GetUserAsync(uid);
        BestScoreFormatted = PrizeLevels.Format(user?.BestScore ?? state.CurrentScore);

        // Session цэвэрлэх
        HttpContext.Session.Remove("GameState");
    }
}
