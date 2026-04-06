# 🎯 Саятан Тоглоом — ASP.NET Core + Firebase

Вэб хөтчөөр тоглодог "Саятан тоглоом" — бүртгэл, нэвтрэх, онлайн ранктай.

---

## 📁 Төслийн бүтэц

```
SaiatanWeb/
├── Program.cs                  ← Апп тохиргоо, DI
├── appsettings.json            ← Firebase тохиргоо (өөрийнхөөрөө солино)
├── SaiatanWeb.csproj           ← NuGet package-ууд
├── Models/Models.cs            ← Бүх data model
├── Services/
│   ├── AuthService.cs          ← Firebase Auth (REST)
│   ├── Services.cs             ← Question + Leaderboard сервис
│   └── SessionExtensions.cs   ← Session helper
├── Pages/
│   ├── Login.cshtml(.cs)       ← Нэвтрэх / Бүртгүүлэх
│   ├── Menu.cshtml(.cs)        ← Үндсэн цэс
│   ├── Game.cshtml(.cs)        ← Тоглоомын хуудас
│   ├── Result.cshtml(.cs)      ← Үр дүн
│   ├── Leaderboard.cshtml(.cs) ← Онлайн ранк
│   └── Shared/_Layout.cshtml  ← Нийтлэг layout
├── wwwroot/
│   ├── css/site.css            ← Бүх загвар
│   └── js/site.js              ← Таймер
└── Data/questions.json         ← Firebase-т оруулах асуулт (20 ш)
```

---

## ⚙️ ТОХИРГОО — Алхам алхмаар

### 1. Firebase Console дээр төсөл үүсгэх

1. [https://console.firebase.google.com](https://console.firebase.google.com) нэвтэрнэ
2. **Add project** → нэр өгнө (жнь: `SaiatanTogloom`)
3. Google Analytics нэмж болно

### 2. Authentication идэвхжүүлэх

Firebase Console → **Authentication** → **Get started**
→ **Email/Password** → Enable → Save

### 3. Firestore Database үүсгэх

Firebase Console → **Firestore Database** → **Create database**
→ **Production mode** → байршил сонгоно (`asia-east1` ойр байдаг)

### 4. Firestore Rules тохируулах

Firebase Console → Firestore → **Rules** → дараахийг хуулна:

```
rules_version = '2';
service cloud.firestore {
  match /databases/{database}/documents {
    match /questions/{id} {
      allow read: if request.auth != null;
      allow write: if false;
    }
    match /users/{userId} {
      allow read, write: if request.auth != null && request.auth.uid == userId;
    }
    match /leaderboard/{userId} {
      allow read: if request.auth != null;
      allow write: if request.auth != null && request.auth.uid == userId;
    }
  }
}
```

### 5. Service Account Key авах (серверийн нэвтрэлт)

1. Firebase Console → ⚙️ **Project Settings** → **Service accounts**
2. **Generate new private key** → JSON файл татна
3. Татсан файлыг **`firebase-service-account.json`** гэж нэрлэж
   `SaiatanWeb/` хавтаст хийнэ (`.csproj` файлтай нэг хавтас)

> ⚠️ Энэ файлыг git-д commit хийхгүй! `.gitignore`-д нэмнэ.

### 6. appsettings.json тохируулах

```json
{
  "Firebase": {
    "ProjectId": "your-project-id",
    "ServiceAccountPath": "firebase-service-account.json",
    "ApiKey": "AIzaSy..."
  }
}
```

**ProjectId** болон **ApiKey**-г хаанаас авах:
Firebase Console → ⚙️ **Project Settings** → **General** → доош гүйлгэнэ

### 7. Асуулт Firebase-д оруулах

Firebase Console → **Firestore Database** → **Start collection**
- Collection ID: `questions`
- **Add document** (Auto-ID) дарж `Data/questions.json`-оос
  асуулт нэг нэгээр оруулна

Талбарууд:
| Нэр | Төрөл | Утга |
|-----|-------|------|
| text | string | Асуултын текст |
| answers | array | 4 string элемент |
| correct | number | 0, 1, 2, эсвэл 3 |
| category | string | Ангилал |

### 8. Visual Studio дээр ажиллуулах

```bash
# Visual Studio дотор эсвэл terminal-д:
cd SaiatanWeb
dotnet restore
dotnet run
```

Хөтөч дээр: `https://localhost:5001`

---

## 🎮 Хуудсуудын зам

| Зам | Тайлбар |
|-----|---------|
| `/` | Login рүү redirect |
| `/Login` | Нэвтрэх / Бүртгүүлэх |
| `/Menu` | Үндсэн цэс |
| `/Game` | Тоглоомын хуудас (15 асуулт) |
| `/Result` | Үр дүн + оноо хадгалах |
| `/Leaderboard` | Онлайн ранк |

---

## 🐛 Нийтлэг асуудлууд

**"firebase-service-account.json олдсонгүй"**
→ Firebase Console-оос Service Account Key татаж, `SaiatanWeb/` хавтаст хийнэ

**"PERMISSION_DENIED"**
→ Firestore Rules-ийг дээрх жишээгээр шинэчилнэ

**"Invalid API Key"**
→ `appsettings.json`-д `ApiKey` зөв оруулсан эсэхийг шалга

**Асуулт гарахгүй байна**
→ Firestore-д `questions` collection + дор хаяж 15 document байгаа эсэхийг шалга

---

Амжилт хүсье! 🚀
