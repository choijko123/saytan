using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using System.Text.Json;
using SaiatanWeb.Models;
using SaiatanWeb.Services;

namespace SaiatanWeb.Pages.Admin;

[Authorize]
public class IndexModel : PageModel
{
    private readonly IAdminService  _admin;
    private readonly IConfiguration _config;

    public IndexModel(IAdminService admin, IConfiguration config)
    {
        _admin  = admin;
        _config = config;
    }

    public List<Question> Questions { get; set; } = new();
    public string         Message   { get; set; } = "";
    public bool           IsError   { get; set; }

    // ── Админ эрх шалгах ─────────────────────────────────────
    private bool CheckAdmin()
    {
        var email       = User.FindFirstValue(ClaimTypes.Email) ?? "";
        var adminEmails = (_config["Admin:Emails"] ?? "").Split(',')
                          .Select(e => e.Trim().ToLower());
        return adminEmails.Contains(email.ToLower());
    }

    // ── GET ──────────────────────────────────────────────────
    public async Task<IActionResult> OnGetAsync()
    {
        if (!CheckAdmin()) return Forbid();
        Questions = await _admin.GetAllQuestionsAsync();
        return Page();
    }

    // ── POST: Нэмэх ─────────────────────────────────────────
    public async Task<IActionResult> OnPostAddAsync(
        string text, string category, int correct,
        [FromForm(Name = "answers")] List<string> answers)
    {
        if (!CheckAdmin()) return Forbid();

        var q = new Question {
            Text     = text.Trim(),
            Answers  = answers.Select(a => a.Trim()).ToList(),
            Correct  = correct,
            Category = category.Trim()
        };

        if (string.IsNullOrWhiteSpace(q.Text) || q.Answers.Any(string.IsNullOrWhiteSpace)) {
            IsError = true; Message = "Бүх талбарыг бөглөнө үү!";
            Questions = await _admin.GetAllQuestionsAsync();
            return Page();
        }

        await _admin.AddQuestionAsync(q);
        Message   = "✅ Асуулт амжилттай нэмэгдлээ!";
        Questions = await _admin.GetAllQuestionsAsync();
        return Page();
    }

    // ── POST: Засах ─────────────────────────────────────────
    public async Task<IActionResult> OnPostEditAsync(
        string id, string text, string category, int correct,
        [FromForm(Name = "answers")] List<string> answers)
    {
        if (!CheckAdmin()) return Forbid();

        var q = new Question {
            Id       = id,
            Text     = text.Trim(),
            Answers  = answers.Select(a => a.Trim()).ToList(),
            Correct  = correct,
            Category = category.Trim()
        };

        await _admin.UpdateQuestionAsync(q);
        Message   = "✅ Асуулт амжилттай засагдлаа!";
        Questions = await _admin.GetAllQuestionsAsync();
        return Page();
    }

    // ── POST: Устгах ─────────────────────────────────────────
    public async Task<IActionResult> OnPostDeleteAsync(string id)
    {
        if (!CheckAdmin()) return Forbid();
        await _admin.DeleteQuestionAsync(id);
        Message   = "🗑 Асуулт устгагдлаа.";
        Questions = await _admin.GetAllQuestionsAsync();
        return Page();
    }

    // ── POST: JSON-оор олноор оруулах ────────────────────────
    public async Task<IActionResult> OnPostBulkImportAsync(string jsonData)
    {
        if (!CheckAdmin()) return Forbid();

        try {
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var list = JsonSerializer.Deserialize<List<BulkQuestion>>(jsonData, opts);

            if (list == null || list.Count == 0) {
                IsError = true; Message = "JSON хоосон эсвэл буруу формат байна!";
                Questions = await _admin.GetAllQuestionsAsync();
                return Page();
            }

            var questions = list.Select(b => new Question {
                Text     = b.Text?.Trim()     ?? "",
                Answers  = b.Answers ?? new(),
                Correct  = b.Correct,
                Category = b.Category?.Trim() ?? ""
            }).Where(q => !string.IsNullOrWhiteSpace(q.Text)).ToList();

            var count = await _admin.BulkImportAsync(questions);
            Message   = $"✅ {count} асуулт амжилттай оруулагдлаа!";
            Questions = await _admin.GetAllQuestionsAsync();
            return Page();
        }
        catch (JsonException ex) {
            IsError   = true;
            Message   = "JSON формат буруу байна: " + ex.Message;
            Questions = await _admin.GetAllQuestionsAsync();
            return Page();
        }
    }

    // JSON deserialize-д ашиглах helper class
    private class BulkQuestion
    {
        public string?       Text     { get; set; }
        public List<string>? Answers  { get; set; }
        public int           Correct  { get; set; }
        public string?       Category { get; set; }
    }
}
