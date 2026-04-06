using System.Text;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using SaiatanWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Firebase Credential ───────────────────────────────────────
GoogleCredential credential;

// Env variable-аас унших оролдлого
var credJson = Environment.GetEnvironmentVariable("FIREBASE_CREDENTIALS_JSON");

Console.WriteLine($"[DEBUG] FIREBASE_CREDENTIALS_JSON урт: {credJson?.Length ?? 0}");
Console.WriteLine($"[DEBUG] FIREBASE_PROJECT_ID: {Environment.GetEnvironmentVariable("FIREBASE_PROJECT_ID")}");

if (!string.IsNullOrWhiteSpace(credJson))
{
    try
    {
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(credJson.Trim()));
        credential = GoogleCredential.FromStream(stream);
        Console.WriteLine("✅ Env variable-аас credential уншлаа.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Env variable-аас унших үед алдаа: {ex.Message}");
        throw;
    }
}
else
{
    // Локал хөгжүүлэлт — файлаас унших
    var filePath = Path.Combine(
        builder.Environment.ContentRootPath,
        "firebase-service-account.json"
    );
    Console.WriteLine($"[DEBUG] Файл хайж байна: {filePath}");
    Console.WriteLine($"[DEBUG] Файл байна уу: {File.Exists(filePath)}");
    credential = GoogleCredential.FromFile(filePath);
    Console.WriteLine("✅ Файлаас credential уншлаа.");
}

// ── Firebase ProjectId ────────────────────────────────────────
var projectId =
    Environment.GetEnvironmentVariable("FIREBASE_PROJECT_ID")
    ?? builder.Configuration["Firebase:ProjectId"]
    ?? throw new Exception("FIREBASE_PROJECT_ID тохируулаагүй байна!");

Console.WriteLine($"✅ ProjectId: {projectId}");

// ── Firebase Admin SDK ────────────────────────────────────────
if (FirebaseApp.DefaultInstance == null)
    FirebaseApp.Create(new AppOptions { Credential = credential });

// ── Firestore ─────────────────────────────────────────────────
var firestoreDb = new FirestoreDbBuilder {
    ProjectId  = projectId,
    Credential = credential
}.Build();

builder.Services.AddSingleton(FirebaseApp.DefaultInstance!);
builder.Services.AddSingleton(firestoreDb);

// ── Сервисүүд ─────────────────────────────────────────────────
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<ILeaderboardService, LeaderboardService>();
builder.Services.AddScoped<IAdminService, AdminService>();

// ── Cookie Auth ───────────────────────────────────────────────
builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options => {
        options.LoginPath      = "/Login";
        options.LogoutPath     = "/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

builder.Services.AddAuthorization();
builder.Services.AddRazorPages();

// ── Session ───────────────────────────────────────────────────
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => {
    options.IdleTimeout        = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly    = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
app.MapRazorPages();

app.Run();