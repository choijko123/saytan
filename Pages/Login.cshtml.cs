using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using SaiatanWeb.Services;

namespace SaiatanWeb.Pages;

public class LoginModel : PageModel
{
    private readonly IAuthService _auth;
    public LoginModel(IAuthService auth) => _auth = auth;

    public bool   IsRegister { get; set; }
    public string ErrorMsg   { get; set; } = "";
    public string Email      { get; set; } = "";
    public string Username   { get; set; } = "";

    public void OnGet([FromQuery] bool register = false)
        => IsRegister = register;

    // ── Нэвтрэх ─────────────────────────────────────────────
    public async Task<IActionResult> OnPostLoginAsync(string email, string password)
    {
        Email = email;
        var (ok, uid, error) = await _auth.LoginAsync(email, password);
        if (!ok) { ErrorMsg = error; return Page(); }

        var user = await _auth.GetUserAsync(uid);
        await SignInAsync(uid, user?.Username ?? email, email);
        return RedirectToPage("/Menu");
    }

    // ── Бүртгүүлэх ──────────────────────────────────────────
    public async Task<IActionResult> OnPostRegisterAsync(
        string email, string password, string username)
    {
        Email    = email;
        Username = username;
        IsRegister = true;

        if (string.IsNullOrWhiteSpace(username) || username.Length < 2) {
            ErrorMsg = "Хэрэглэгчийн нэр хамгийн багадаа 2 тэмдэгт байх ёстой.";
            return Page();
        }

        var (ok, uid, error) = await _auth.RegisterAsync(email, password, username);
        if (!ok) { ErrorMsg = error; return Page(); }

        await SignInAsync(uid, username, email);
        return RedirectToPage("/Menu");
    }

    // ── Cookie үүсгэх ───────────────────────────────────────
    private async Task SignInAsync(string uid, string username, string email)
    {
        var claims = new List<Claim> {
            new(ClaimTypes.NameIdentifier, uid),
            new(ClaimTypes.Name,           username),
            new(ClaimTypes.Email,          email)
        };
        var identity  = new ClaimsIdentity(claims, "Cookies");
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync("Cookies", principal);
    }
}
