using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using SaiatanWeb.Models;
using SaiatanWeb.Services;

namespace SaiatanWeb.Pages;

[Authorize]
public class MenuModel : PageModel
{
    private readonly IAuthService   _auth;
    private readonly IConfiguration _config;

    public MenuModel(IAuthService auth, IConfiguration config)
    {
        _auth   = auth;
        _config = config;
    }

    public string Username           { get; set; } = "";
    public string BestScoreFormatted { get; set; } = "₮0";
    public bool   IsAdmin            { get; set; }

    public async Task OnGetAsync()
    {
        var uid   = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var email = User.FindFirstValue(ClaimTypes.Email) ?? "";
        Username  = User.FindFirstValue(ClaimTypes.Name) ?? "";

        var user = await _auth.GetUserAsync(uid);
        if (user != null)
            BestScoreFormatted = PrizeLevels.Format(user.BestScore);

        var adminEmails = (_config["Admin:Emails"] ?? "")
                          .Split(',').Select(e => e.Trim().ToLower());
        IsAdmin = adminEmails.Contains(email.ToLower());
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync("Cookies");
        return RedirectToPage("/Login");
    }
}
