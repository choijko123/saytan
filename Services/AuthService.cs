using System.Text;
using System.Text.Json;
using SaiatanWeb.Models;
using Google.Cloud.Firestore;

namespace SaiatanWeb.Services;

public interface IAuthService
{
    Task<(bool ok, string uid, string error)> LoginAsync(string email, string password);
    Task<(bool ok, string uid, string error)> RegisterAsync(string email, string password, string username);
    Task<AppUser?> GetUserAsync(string uid);
    Task CreateUserProfileAsync(string uid, string email, string username);
}

public class AuthService : IAuthService
{
    private readonly IConfiguration _config;
    private readonly FirestoreDb     _db;
    private readonly HttpClient      _http = new();

    public AuthService(IConfiguration config, FirestoreDb db)
    {
        _config = config;
        _db     = db;
    }

    // ── Firebase Auth REST API-аар нэвтрэх ──────────────────
    public async Task<(bool ok, string uid, string error)> LoginAsync(
        string email, string password)
    {
        var apiKey = _config["Firebase:ApiKey"];
        var url    = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={apiKey}";

        var payload = JsonSerializer.Serialize(new {
            email, password, returnSecureToken = true
        });

        var resp = await _http.PostAsync(url,
            new StringContent(payload, Encoding.UTF8, "application/json"));
        var json = await resp.Content.ReadAsStringAsync();
        var doc  = JsonDocument.Parse(json);

        if (!resp.IsSuccessStatusCode) {
            var msg = doc.RootElement
                        .GetProperty("error")
                        .GetProperty("message")
                        .GetString() ?? "Алдаа гарлаа";
            return (false, "", TranslateError(msg));
        }

        var uid = doc.RootElement.GetProperty("localId").GetString() ?? "";
        return (true, uid, "");
    }

    // ── Firebase Auth REST API-аар бүртгүүлэх ───────────────
    public async Task<(bool ok, string uid, string error)> RegisterAsync(
        string email, string password, string username)
    {
        var apiKey = _config["Firebase:ApiKey"];
        var url    = $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={apiKey}";

        var payload = JsonSerializer.Serialize(new {
            email, password, returnSecureToken = true
        });

        var resp = await _http.PostAsync(url,
            new StringContent(payload, Encoding.UTF8, "application/json"));
        var json = await resp.Content.ReadAsStringAsync();
        var doc  = JsonDocument.Parse(json);

        if (!resp.IsSuccessStatusCode) {
            var msg = doc.RootElement
                        .GetProperty("error")
                        .GetProperty("message")
                        .GetString() ?? "Алдаа гарлаа";
            return (false, "", TranslateError(msg));
        }

        var uid = doc.RootElement.GetProperty("localId").GetString() ?? "";
        await CreateUserProfileAsync(uid, email, username);
        return (true, uid, "");
    }

    // ── Firestore-оос профайл унших ──────────────────────────
    public async Task<AppUser?> GetUserAsync(string uid)
    {
        var snap = await _db.Collection("users").Document(uid).GetSnapshotAsync();
        if (!snap.Exists) return null;

        return new AppUser {
            Uid        = uid,
            Email      = snap.GetValue<string>("email"),
            Username   = snap.GetValue<string>("username"),
            BestScore  = snap.ContainsField("bestScore")
                            ? snap.GetValue<long>("bestScore") : 0,
            GamesPlayed= snap.ContainsField("gamesPlayed")
                            ? snap.GetValue<int>("gamesPlayed") : 0,
        };
    }

    // ── Firestore-д профайл үүсгэх ───────────────────────────
    public async Task CreateUserProfileAsync(string uid, string email, string username)
    {
        var data = new Dictionary<string, object> {
            ["uid"]         = uid,
            ["email"]       = email,
            ["username"]    = username,
            ["bestScore"]   = 0L,
            ["gamesPlayed"] = 0,
            ["createdAt"]   = DateTime.UtcNow.ToString("yyyy-MM-dd")
        };
        await _db.Collection("users").Document(uid).SetAsync(data);
    }

    // ── Firebase алдааны мессежийг монголчлох ────────────────
    private static string TranslateError(string msg) => msg switch {
        "EMAIL_NOT_FOUND"        => "И-мэйл хаяг бүртгэлгүй байна.",
        "INVALID_PASSWORD"       => "Нууц үг буруу байна.",
        "USER_DISABLED"          => "Энэ хаяг хаагдсан байна.",
        "EMAIL_EXISTS"           => "Энэ и-мэйл хаяг бүртгэлтэй байна.",
        "WEAK_PASSWORD : Password should be at least 6 characters" =>
                                   "Нууц үг хамгийн багадаа 6 тэмдэгт байх ёстой.",
        "INVALID_EMAIL"          => "И-мэйл хаягийн формат буруу байна.",
        _                        => "Алдаа гарлаа: " + msg
    };
}
