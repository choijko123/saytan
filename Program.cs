using System.Text;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using SaiatanWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Firebase Credential — 2 аргаар тохируулна ────────────────
// 1) Railway/Production: FIREBASE_CREDENTIALS_JSON env variable
// 2) Локал: firebase-service-account.json файл
GoogleCredential credential;

var credJson = Environment.GetEnvironmentVariable("FIREBASE_CREDENTIALS_JSON");

if (!string.IsNullOrEmpty(credJson))
{
    // Railway дээр: environment variable-аас унших
    var stream = new MemoryStream(Encoding.UTF8.GetBytes(credJson));
    credential = GoogleCredential.FromStream(stream);
}
else
{
    // Локал дээр: файлаас унших
    var path = Path.Combine(
        builder.Environment.ContentRootPath,
        builder.Configuration["Firebase:ServiceAccountPath"]
            ?? "firebase-service-account.json"
    );
    credential = GoogleCredential.FromFile(path);
}

// ── Firebase Admin SDK ───────────────────────────────────────
if (FirebaseApp.DefaultInstance == null)
{
    FirebaseApp.Create(new AppOptions { Credential = credential });
}

// ── Firestore ────────────────────────────────────────────────
var projectId = builder.Configuration["Firebase:ProjectId"]
    ?? Environment.GetEnvironmentVariable("FIREBASE_PROJECT_ID")
    ?? throw new Exception("Firebase ProjectId тохируулаагүй байна!");

var firestoreDb = new FirestoreDbBuilder {
    ProjectId  = projectId,
    Credential = credential
}.Build();

builder.Services.AddSingleton(FirebaseApp.DefaultInstance!);
builder.Services.AddSingleton(firestoreDb);

// ── Сервисүүд ────────────────────────────────────────────────
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IQuestionService, QuestionService>();
builder.Services.AddScoped<ILeaderboardService, LeaderboardService>();
builder.Services.AddScoped<IAdminService, AdminService>();

// ── Cookie Auth ──────────────────────────────────────────────
builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options => {
        options.LoginPath      = "/Login";
        options.LogoutPath     = "/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
    });

builder.Services.AddAuthorization();
builder.Services.AddRazorPages();

// ── Session ──────────────────────────────────────────────────
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => {
    options.IdleTimeout        = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly    = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();
app.MapRazorPages();

app.Run();
