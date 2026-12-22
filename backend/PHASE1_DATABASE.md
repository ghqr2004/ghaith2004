# Phase 1 — طبقة قاعدة البيانات (26 جدولاً مطبّعاً + Seeders)

## 1. ما تم بناؤه في Phase 1
- **الكيانات (26 جدولاً) والـ Enums والثوابت** داخل `CyberPortal.Domain`:
  - `PortalEnums.cs` & `SecurityConstants.cs` (`RoleNames` و12 صلاحية في `PermissionCodes`)
  - **Identity & RBAC (7):** `users`, `roles`, `permissions`, `user_roles`, `role_permissions`, `refresh_tokens`, `otp_codes`
  - **Checklists (3):** `checklist_categories`, `checklist_items`, `user_checklist_progress`
  - **Scams & FAQ CMS (2):** `scam_categories`, `scam_articles`
  - **Quizzes (5):** `quizzes`, `quiz_questions`, `quiz_options`, `quiz_attempts`, `quiz_attempt_answers`
  - **Direct Chat (3):** `conversations`, `conversation_participants`, `messages`
  - **Password Analyzer Stats (1):** `password_audit_stats` *(بدون أي عمود لكلمة المرور الخام!)*
  - **Cyber AI (3):** `ai_knowledge_entries`, `ai_sessions`, `ai_messages`
  - **Governance & Audit (2):** `audit_logs`, `system_settings`
- **Fluent API Configurations** داخل `CyberPortal.Infrastructure/Persistence/Configurations/` بأسماء `snake_case` وفهارس (`Indexes`) وقيود (`UNIQUE`, `CHECK`, `FOREIGN KEY`).
- **DatabaseSeeder** داخل `CyberPortal.Infrastructure/Persistence/Seeding/DatabaseSeeder.cs`: يزرع الأدوار، الصلاحيات، قوائم الحماية الـ 11، أدلة التصيد الـ 6، الاختبار والأسئلة الـ 5 (15 خياراً)، 8 مداخل معرفة ذكية للمساعد، وإعدادات النظام (idempotent — آمن للتشغيل المتكرر).
- **نسخة SQL جاهزة لـ Supabase:** `backend/scripts/001_schema_supabase.sql`.

## 2. التحقق وتطبيق الـ Migration بعد تثبيت .NET 8 SDK
```powershell
# 1. تثبيت .NET 8 SDK (إذا لم يكن مثبّتاً) + أداة EF Core CLI
winget install Microsoft.DotNet.SDK.8
# (أعد فتح الطرفية بعد التثبيت)
dotnet tool install --global dotnet-ef

# 2. حفظ نص الاتصال بأمان
cd backend
powershell -ExecutionPolicy Bypass -File .\scripts\setup-secrets.ps1

# 3. البناء وإنشاء وتطبيق أول Migration
dotnet restore
dotnet build
dotnet ef migrations add InitialCreate `
  --project .\src\CyberPortal.Infrastructure `
  --startup-project .\src\CyberPortal.Api `
  --output-dir Persistence\Migrations

dotnet ef database update `
  --project .\src\CyberPortal.Infrastructure `
  --startup-project .\src\CyberPortal.Api
```

## 3. البديل السريع في Supabase SQL Editor (اختياري)
يمكنك نسخ محتوى `backend/scripts/001_schema_supabase.sql` وتشغيله مباشرة داخل **Supabase → SQL Editor** لإنشاء الجداول الـ 26 فوراً.

> **ملاحظة:** في حالة استخدام `001_schema_supabase.sql` مباشرةً قبل `dotnet ef database update`، يجب تجنب تعارض أول Migration عبر إما الاعتماد على `dotnet ef database update` على قاعدة فارغة (الأفضل مع EF Core)، أو تشغيل السكربت فقط للعرض/الاختبار السريع.
