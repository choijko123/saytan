using System.Text;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using SaiatanWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// Railway PORT-г ашиглах
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

Console.WriteLine($"[INFO] PORT: {port}");

// ── Firebase Credential ───────────────────────────────────────
GoogleCredential credential;
var credJson = Environment.GetEnvironmentVariable("FIREBASE_CREDENTIALS_JSON");

Console.WriteLine($"[DEBUG] FIREBASE_CREDENTIALS_JSON урт: {credJson?.Length ?? 0}");

if (!string.IsNullOrWhiteSpace(credJson))
{
    var stream = new MemoryStream(Encoding.UTF8.GetBytes(credJson.Trim()));
    credential = GoogleCredential.FromStream(stream);
    Console.WriteLine("✅ Env variable-аас credential уншлаа.");
}
else
{
    var filePath = Path.Combine(
        builder.Environment.ContentRootPath,
        "firebase-service-account.json"
    );
    credential = GoogleCredential.FromFile(filePath);
    Console.WriteLine("✅ Файлаас credential уншлаа.");
}

var projectId =
    Environment.GetEnvironmentVariable("FIREBASE_PROJECT_ID")
    ?? builder.Configuration["Firebase:ProjectId"]
    ?? throw new Exception("FIREBASE_PROJECT_ID тохируулаагүй байна!");

Console.WriteLine($"✅ ProjectId: {projectId}");

if (FirebaseApp.DefaultInstance == null)
    FirebaseApp.Create(new AppOptions { Credential = credential });

var firestoreDb = new FirestoreDbBuilder {
    ProjectId  = projectId,
    Credential = credential
}.Build();

builder.Services.AddSingleton(FirebaseApp.DefaultInstance!);
builder.Services.AddSingleton(firestoreDb);

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<ILeaderboardService, LeaderboardService>();
builder.Services.AddScoped<IAdminService, AdminService>();

builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options => {
        options.LoginPath      = "/Login";
        options.LogoutPath     = "/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

builder.Services.AddAuthorization();
builder.Services.AddRazorPages();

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

Console.WriteLine($"[INFO] Апп эхэллээ: http://0.0.0.0:{port}");

app.Run();