# Phase 0 — دليل التهيئة والتشغيل (ASP.NET Core 8 + Supabase PostgreSQL)

تم إنشاء هيكل **Clean Architecture** كامل وجاهز للباك إند بدون حفظ أي كلمات مرور أو أسرار داخل المشروع.

## 1. الهيكل المنشأ
```text
backend/
├── CyberPortal.sln
├── Directory.Build.props          # إعدادات net8.0 و Nullable و ImplicitUsings موحدة
├── Directory.Packages.props       # Central Package Management لجميع الحزم
├── .gitignore                     # يمنع رفع bin/obj وملفات الأسرار
├── scripts/
│   └── setup-secrets.ps1          # سكربت تفاعلي لحفظ نص الاتصال في user-secrets بأمان
└── src/
    ├── CyberPortal.Domain/        # BaseEntity (UUID + Timestamps) و IAuditableEntity
    ├── CyberPortal.Application/   # ApiResponse، PagedResult، AppException، IDbHealthService
    ├── CyberPortal.Infrastructure/# AppDbContext (جاهز لـ Phase 1)، DbHealthService (Npgsql)
    └── CyberPortal.Api/           # Program.cs، Swagger (مع JWT Bearer)، CORS، Middlewares، HealthController
```

## 2. تثبيت .NET 8 SDK (مطلوب مرة واحدة)
في PowerShell شغّل الأمر التالي ثم **أعد فتح الطرفية (Terminal)**:
```powershell
winget install Microsoft.DotNet.SDK.8
```
تأكد من التثبيت عبر:
```powershell
dotnet --list-sdks
```

## 3. حفظ نص الاتصال بـ Supabase بأمان (بدون Git)
> **تذكير أمني:** يُنصح بتغيير كلمة مرور قاعدة البيانات في لوحة Supabase أولاً ثم استخدام الجديدة هنا.

من داخل مجلد `backend`:
```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\setup-secrets.ps1
```
أو مباشرة بالأمر:
```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<YOUR_SUPABASE_CONNECTION_STRING>" --project .\src\CyberPortal.Api\CyberPortal.Api.csproj
```

> **ملاحظة Supabase (IPv4 / IPv6):**
> إذا فشل الاتصال بالرابط المباشر `db.*.supabase.co:5432` بسبب أن شبكتك تدعم IPv4 فقط، انسخ رابط **Session Pooler** من لوحة Supabase:
> `Connect -> Connection String -> Session pooler` (منفذ `5432` أو `6543` حسب الإعداد) وضعه في `user-secrets`.

## 4. التحقق والبناء والتشغيل
```powershell
cd backend
dotnet restore
dotnet build
dotnet run --project .\src\CyberPortal.Api\CyberPortal.Api.csproj
```

## 5. نقاط الفحص (Acceptance Criteria لـ Phase 0)
- **Swagger UI:** `http://localhost:5080/swagger`
- **API Health:** `GET http://localhost:5080/api/v1/health` ← يُرجع `200 OK`
- **PostgreSQL Live Health:** `GET http://localhost:5080/api/v1/health/db` ← يُرجع `200 OK` مع زمن الاستجابة (`latencyMs`) وإصدار PostgreSQL بدون كشف أي بيانات حساسة.
- **Built-in Health Endpoint:** `GET http://localhost:5080/health`
