namespace SaiatanWeb.Models;

// ── Хэрэглэгч ────────────────────────────────────────────────
public class AppUser
{
    public string Uid      { get; set; } = "";
    public string Email    { get; set; } = "";
    public string Username { get; set; } = "";
    public long   BestScore   { get; set; } = 0;
    public int    GamesPlayed { get; set; } = 0;
    public string CreatedAt   { get; set; } = "";
}

// ── Асуулт ───────────────────────────────────────────────────
public class Question
{
    public string       Id       { get; set; } = "";
    public string       Text     { get; set; } = "";
    public List<string> Answers  { get; set; } = new();
    public int          Correct  { get; set; } = 0;
    public string       Category { get; set; } = "";
}

// ── Ранк мөр ─────────────────────────────────────────────────
public class LeaderboardEntry
{
    public string Uid      { get; set; } = "";
    public string Username { get; set; } = "";
    public long   Score    { get; set; } = 0;
    public int    Rank     { get; set; } = 0;
}

// ── Тоглоомын session төлөв ───────────────────────────────────
public class GameState
{
    public List<Question> Questions       { get; set; } = new();
    public int            CurrentIndex    { get; set; } = 0;
    public long           CurrentScore    { get; set; } = 0;
    public bool           GameOver        { get; set; } = false;
    public bool           Won             { get; set; } = false;
    public int?           SelectedAnswer  { get; set; } = null;
    public bool           Revealed        { get; set; } = false;
}

// ── Шагналын шат ─────────────────────────────────────────────
public static class PrizeLevels
{
    public static readonly long[] Prizes =
    {
        100, 200, 300, 500, 1_000,
        2_000, 4_000, 8_000, 16_000, 32_000,
        64_000, 125_000, 250_000, 500_000, 1_000_000
    };

    public static long Get(int index)
        => index >= 0 && index < Prizes.Length ? Prizes[index] : 0;

    // Хамгаалалтын шат (0-based: 4, 9)
    public static bool IsSafeLevel(int index)
        => index == 4 || index == 9;

    // Буруу хариулсан үеийн аюулгүй оноо
    public static long SafeScore(int reachedIndex)
    {
        if (reachedIndex >= 10) return Prizes[9];
        if (reachedIndex >= 5)  return Prizes[4];
        return 0;
    }

    public static string Format(long amount)
        => $"₮{amount:N0}";
}
