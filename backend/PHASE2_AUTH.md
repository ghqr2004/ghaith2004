# Phase 2 — نظام المصادقة والأمان (Auth + JWT + Rotating Refresh Tokens + RBAC)

## 1. ما تم بناؤه في Phase 2
- **BCrypt Password Hashing (Work Factor 12)** عبر `PasswordHasher.cs`.
- **JWT Access Token (15 دقيقة)** + **Rotating Refresh Tokens (7 أيام)** عبر `TokenService.cs`:
  - Token عشوائي 64-byte (`CSPRNG`) يُحفظ **مُجزَّأً بـ SHA-256** فقط في جدول `refresh_tokens`.
  - **Reuse Detection:** إعادة استخدام أي Refresh Token مُبطل تُنهي **جميع جلسات المستخدم فوراً** وتُسجَّل في `audit_logs`.
- **RBAC + Permission Claims:**
  - `CurrentUserService.cs` + `PermissionAuthorizationHandler` + `[HasPermission(PermissionCodes.X)]`.
  - 12 صلاحية مسجلة كـ Authorization Policies (`perm:users.read`, `perm:scams.write`, `perm:conversations.monitor`, ...).
- **حماية Brute-Force:**
  - Rate Limiting: `10 req/min` لكل IP على `/auth/register`, `/auth/login`, `/auth/verify-otp`, `/auth/resend-otp`, `/auth/refresh` و`120 req/min` عام.
  - Account Lockout: 5 محاولات دخول فاشلة ← قفل الحساب 15 دقيقة.
- **OTP آمن:** مولّد بـ `RandomNumberGenerator.GetInt32`، مخزّن مجزّأ بـ SHA-256، ومقارَن بـ `CryptographicOperations.FixedTimeEquals`. (في `Development` يُرجَع `demoOtpCode` طالما `Auth:DemoOtpEnabled = true`).
- **Audit Logging:** كل أحداث المصادقة تُسجَّل تلقائياً في `audit_logs`.
- **SuperAdmin Seeder:** يقرأ بيانات المالك من `user-secrets` فقط (`Seed:SuperAdminEmail/Username/Password`) — بدون أي سر مكتوب في الكود!

## 2. الـ Endpoints الجاهزة (`/api/v1/auth`)
| Method | Endpoint | الوصف | Auth |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/auth/register` | إنشاء حساب `Student` وتوليد OTP | Public + Rate Limit |
| `POST` | `/api/v1/auth/verify-otp` | تفعيل الحساب + إصدار JWT & Refresh | Public + Rate Limit |
| `POST` | `/api/v1/auth/resend-otp` | إعادة إرسال OTP (بدون كشف وجود الحساب) | Public + Rate Limit |
| `POST` | `/api/v1/auth/login` | الدخول بـ Email أو `@username` | Public + Rate Limit |
| `POST` | `/api/v1/auth/refresh` | تدوير Refresh Token + إصدار JWT جديد | Public + Rate Limit |
| `POST` | `/api/v1/auth/logout` | إلغاء Refresh Token الحالي | Public |
| `POST` | `/api/v1/auth/logout-all` | إلغاء جميع الجلسات | JWT Required |
| `GET`  | `/api/v1/auth/me` | بيانات المستخدم + الأدوار + الصلاحيات | JWT Required |
| `POST` | `/api/v1/auth/change-password` | تغيير كلمة المرور وإنهاء كل الجلسات | JWT Required |

## 3. ملاحظة مهمة حول Startup Migration
بما أننا أنشأنا الجداول يدوياً في Supabase عبر `001_schema_supabase.sql` + `002_enable_rls_and_seed_supabase.sql`:
عند تشغيل الـ API، `DatabaseSeeder.SeedAsync` آمن للتكرار (idempotent)، كما أن `GetPendingMigrationsAsync()` لن يُنفّذ شيئاً ما لم تُنشئ Migration جديدة لاحقاً.

## 4. التحقق السريع عبر Swagger
1. شغّل `.\scripts\setup-secrets.ps1` لتوليد `Jwt:SigningKey` وبيانات `SuperAdmin`.
2. شغّل `dotnet run --project .\src\CyberPortal.Api\CyberPortal.Api.csproj`.
3. افتح `http://localhost:5080/swagger` وجرّب: `register` ← `verify-otp` ← انسخ `accessToken` ← اضغط زر **Authorize** واكتب `Bearer <token>` ← جرّب `GET /api/v1/auth/me` ← جرّب `refresh` ← جرّب إعادة استخدام الـ `refreshToken` القديم لتشاهد **Reuse Detection**!
