using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using SaiatanWeb.Models;
using SaiatanWeb.Services;

namespace SaiatanWeb.Pages;

[Authorize]
public class GameModel : PageModel
{
    private readonly IQuestionService    _questions;
    private readonly ILeaderboardService _leaderboard;
    private const string SESSION_KEY = "GameState";
    private const int    TIME_LIMIT  = 30;

    public GameModel(IQuestionService q, ILeaderboardService lb)
    {
        _questions   = q;
        _leaderboard = lb;
    }

    public GameState  State           { get; set; } = new();
    public Question?  CurrentQuestion { get; set; }
    public int        TimeLeft        { get; set; } = TIME_LIMIT;

    // ── GET: шинэ тоглоом эхлүүлэх ──────────────────────────
    public async Task<IActionResult> OnGetAsync()
    {
        var questions = await _questions.GetRandomQuestionsAsync(15);
        var state = new GameState {
            Questions    = questions,
            CurrentIndex = 0,
            CurrentScore = 0
        };
        HttpContext.Session.SetObject(SESSION_KEY, state);
        HttpContext.Session.SetInt32("TimeStart", (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        State           = state;
        CurrentQuestion = state.Questions[0];
        TimeLeft        = TIME_LIMIT;
        return Page();
    }

    // ── POST: хариулт сонгох ─────────────────────────────────
    public async Task<IActionResult> OnPostAnswerAsync(int answerIndex)
    {
        var state = HttpContext.Session.GetObject<GameState>(SESSION_KEY);
        if (state == null) return RedirectToPage("/Game");

        state.SelectedAnswer = answerIndex;
        state.Revealed       = true;

        bool correct = answerIndex == state.Questions[state.CurrentIndex].Correct;
        if (correct)
            state.CurrentScore = PrizeLevels.Get(state.CurrentIndex);

        HttpContext.Session.SetObject(SESSION_KEY, state);

        State           = state;
        CurrentQuestion = state.Questions[state.CurrentIndex];
        TimeLeft        = GetTimeLeft();
        return Page();
    }

    // ── POST: дараагийн асуулт ───────────────────────────────
    public IActionResult OnPostNext()
    {
        var state = HttpContext.Session.GetObject<GameState>(SESSION_KEY);
        if (state == null) return RedirectToPage("/Game");

        state.CurrentIndex++;

        if (state.CurrentIndex >= 15) {
            state.Won     = true;
            state.GameOver= true;
            HttpContext.Session.SetObject(SESSION_KEY, state);
            return RedirectToPage("/Result");
        }

        state.Revealed       = false;
        state.SelectedAnswer = null;
        HttpContext.Session.SetObject(SESSION_KEY, state);
        HttpContext.Session.SetInt32("TimeStart", (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        State           = state;
        CurrentQuestion = state.Questions[state.CurrentIndex];
        TimeLeft        = TIME_LIMIT;
        return Page();
    }

    // ── POST: тоглоом дуусгах (буруу хариулт) ───────────────
    public IActionResult OnPostEndGame()
    {
        var state = HttpContext.Session.GetObject<GameState>(SESSION_KEY);
        if (state == null) return RedirectToPage("/Game");

        state.GameOver    = true;
        state.Won         = false;
        state.CurrentScore= PrizeLevels.SafeScore(state.CurrentIndex);
        HttpContext.Session.SetObject(SESSION_KEY, state);
        return RedirectToPage("/Result");
    }

    // ── POST: хугацаа дууссан ────────────────────────────────
    public IActionResult OnPostTimeout()
    {
        var state = HttpContext.Session.GetObject<GameState>(SESSION_KEY);
        if (state == null) return RedirectToPage("/Game");

        state.GameOver    = true;
        state.Won         = false;
        state.CurrentScore= PrizeLevels.SafeScore(state.CurrentIndex);
        state.Revealed    = true;
        HttpContext.Session.SetObject(SESSION_KEY, state);
        return RedirectToPage("/Result");
    }

    // ── Үлдсэн хугацаа тооцох ───────────────────────────────
    private int GetTimeLeft()
    {
        var start = HttpContext.Session.GetInt32("TimeStart") ?? 0;
        var now   = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return Math.Max(0, TIME_LIMIT - (now - start));
    }
}
