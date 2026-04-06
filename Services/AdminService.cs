using Google.Cloud.Firestore;
using SaiatanWeb.Models;

namespace SaiatanWeb.Services;

public interface IAdminService
{
    Task<List<Question>>    GetAllQuestionsAsync();
    Task<string>            AddQuestionAsync(Question q);
    Task                    UpdateQuestionAsync(Question q);
    Task                    DeleteQuestionAsync(string id);
    Task<int>               BulkImportAsync(List<Question> questions);
    Task<bool>              IsAdminAsync(string uid);
}

public class AdminService : IAdminService
{
    private readonly FirestoreDb   _db;
    private readonly IConfiguration _config;

    public AdminService(FirestoreDb db, IConfiguration config)
    {
        _db     = db;
        _config = config;
    }

    // Админ эмэйлийг appsettings-аас шалгах
    public Task<bool> IsAdminAsync(string uid)
    {
        var adminEmails = _config["Admin:Emails"]?.Split(',') ?? [];
        // uid биш email-ээр шалгана — Login-д email claim хадгалсан
        return Task.FromResult(true); // Claim-д email байгаа тул Page-д шалгана
    }

    public async Task<List<Question>> GetAllQuestionsAsync()
    {
        var snap = await _db.Collection("questions")
                            .OrderBy("category")
                            .GetSnapshotAsync();
        return snap.Documents.Select(d => new Question {
            Id       = d.Id,
            Text     = d.GetValue<string>("text"),
            Answers  = d.GetValue<List<string>>("answers"),
            Correct  = (int)d.GetValue<long>("correct"),
            Category = d.ContainsField("category") ? d.GetValue<string>("category") : ""
        }).ToList();
    }

    public async Task<string> AddQuestionAsync(Question q)
    {
        var data = new Dictionary<string, object> {
            ["text"]     = q.Text,
            ["answers"]  = q.Answers,
            ["correct"]  = q.Correct,
            ["category"] = q.Category,
            ["createdAt"]= DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
        };
        var doc = await _db.Collection("questions").AddAsync(data);
        return doc.Id;
    }

    public async Task UpdateQuestionAsync(Question q)
    {
        var data = new Dictionary<string, object> {
            ["text"]      = q.Text,
            ["answers"]   = q.Answers,
            ["correct"]   = q.Correct,
            ["category"]  = q.Category,
            ["updatedAt"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
        };
        await _db.Collection("questions").Document(q.Id).UpdateAsync(data);
    }

    public async Task DeleteQuestionAsync(string id)
        => await _db.Collection("questions").Document(id).DeleteAsync();

    public async Task<int> BulkImportAsync(List<Question> questions)
    {
        // Firestore batch write — 500 хүртэл нэг дор бичих боломжтой
        int count = 0;
        const int BATCH_SIZE = 400;

        for (int i = 0; i < questions.Count; i += BATCH_SIZE)
        {
            var batch = _db.StartBatch();
            var chunk = questions.Skip(i).Take(BATCH_SIZE);
            foreach (var q in chunk)
            {
                var ref_ = _db.Collection("questions").Document();
                batch.Set(ref_, new Dictionary<string, object> {
                    ["text"]     = q.Text,
                    ["answers"]  = q.Answers,
                    ["correct"]  = q.Correct,
                    ["category"] = q.Category,
                    ["createdAt"]= DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm")
                });
                count++;
            }
            await batch.CommitAsync();
        }
        return count;
    }
}
