using Google.Cloud.Firestore;
using SaiatanWeb.Models;

namespace SaiatanWeb.Services;

// ════════════════════════════════════════════════════════════
//  Асуулт сервис
// ════════════════════════════════════════════════════════════
public interface IQuestionService
{
    Task<List<Question>> GetRandomQuestionsAsync(int count = 15);
}

public class QuestionService : IQuestionService
{
    private readonly FirestoreDb _db;
    public QuestionService(FirestoreDb db) => _db = db;

    public async Task<List<Question>> GetRandomQuestionsAsync(int count = 15)
    {
        var snap = await _db.Collection("questions").GetSnapshotAsync();

        var all = snap.Documents.Select(d => new Question {
            Id       = d.Id,
            Text     = d.GetValue<string>("text"),
            Answers  = d.GetValue<List<string>>("answers"),
            Correct  = (int)d.GetValue<long>("correct"),
            Category = d.ContainsField("category") ? d.GetValue<string>("category") : ""
        }).ToList();

        // Санамсаргүй холих
        var rng = new Random();
        return all.OrderBy(_ => rng.Next()).Take(count).ToList();
    }
}

// ════════════════════════════════════════════════════════════
//  Ранк сервис
// ════════════════════════════════════════════════════════════
public interface ILeaderboardService
{
    Task<List<LeaderboardEntry>> GetTopAsync(int limit = 20);
    Task SaveScoreAsync(string uid, string username, long score);
}

public class LeaderboardService : ILeaderboardService
{
    private readonly FirestoreDb _db;
    public LeaderboardService(FirestoreDb db) => _db = db;

    public async Task<List<LeaderboardEntry>> GetTopAsync(int limit = 20)
    {
        var snap = await _db.Collection("leaderboard")
                            .OrderByDescending("score")
                            .Limit(limit)
                            .GetSnapshotAsync();

        return snap.Documents
            .Select((d, i) => new LeaderboardEntry {
                Uid      = d.Id,
                Username = d.GetValue<string>("username"),
                Score    = d.GetValue<long>("score"),
                Rank     = i + 1
            })
            .ToList();
    }

    public async Task SaveScoreAsync(string uid, string username, long score)
    {
        // Хуучин оноотой харьцуулж, зөвхөн дээд оноог хадгалах
        var existing = await _db.Collection("leaderboard").Document(uid).GetSnapshotAsync();
        long prev = existing.Exists ? existing.GetValue<long>("score") : 0;

        if (score <= prev) return;

        var data = new Dictionary<string, object> {
            ["uid"]      = uid,
            ["username"] = username,
            ["score"]    = score,
            ["updatedAt"]= DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
        };
        await _db.Collection("leaderboard").Document(uid).SetAsync(data);

        // Хэрэглэгчийн профайл шинэчлэх
        await _db.Collection("users").Document(uid).UpdateAsync(
            new Dictionary<string, object> {
                ["bestScore"]    = score,
                ["gamesPlayed"]  = FieldValue.Increment(1)
            });
    }
}
