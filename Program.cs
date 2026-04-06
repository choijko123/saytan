using System.Text;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using SaiatanWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Firebase Credential ───────────────────────────────────────
GoogleCredential credential;
var credJson = Environment.GetEnvironmentVariable("FIREBASE_CREDENTIALS_JSON");

if (!string.IsNullOrWhiteSpace(credJson))
{
    // Railway: env variable-аас унших
    credJson = credJson.Trim();
    var bytes  = Encoding.UTF8.GetBytes(credJson);
    var stream = new MemoryStream(bytes);
    credential = GoogleCredential.FromStream(stream);
    Console.WriteLine("✅ Firebase credential: env variable-аас уншлаа.");
}
else
{
    // Локал: файлаас унших
    var filePath = Path.Combine(
        builder.Environment.ContentRootPath,
        "firebase-service-account.json"
    );
    credential = GoogleCredential.FromFile(filePath);
    Console.WriteLine("✅ Firebase credential: файлаас уншлаа.");
}

// ── Firebase ProjectId ────────────────────────────────────────
var projectId =
    Environment.GetEnvironmentVariable("FIREBASE_PROJECT_ID")
    ?? builder.Configuration["Firebase:ProjectId"]
    ?? throw new Exception("FIREBASE_PROJECT_ID тохируулаагүй байна!");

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