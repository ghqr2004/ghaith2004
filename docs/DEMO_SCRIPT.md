# دليل العرض الحي أمام لجنة المناقشة (Live Demo Script — 6 دقائق)

استخدم هذا التسلسل لعرض قوة المشروع هندسياً وأمنياً بأعلى احترافية:

## 1. دقيقة 0:00 — قاعدة البيانات وSupabase Security
- افتح **Supabase → Table Editor** واعرض الـ **26 جدولاً المطبّعة** (`users`, `roles`, `permissions`, `refresh_tokens`, `checklists`, `scams`, `quizzes`, `conversations`, `messages`, `password_audit_stats`, `ai_*`, `audit_logs`).
- وضّح أن **RLS مفعّل على 26/26 جدول** لمنع أي وصول مباشر غير مصرح عبر Data API، وأن كل العمليات تمر عبر **ASP.NET Core 8 Web API**.

## 2. دقيقة 1:00 — Swagger & Architecture
- افتح `http://localhost:5080/swagger` وجرّب `GET /api/v1/health/db` لإثبات الاتصال الحي مع **PostgreSQL (Supabase)** وزمن الاستجابة.
- اشرح هيكل **Clean Architecture** (`Domain`, `Application`, `Infrastructure`, `Api`) بـ **63 Endpoint + SignalR**.

## 3. دقيقة 2:00 — إثبات JWT + Refresh Rotation + RBAC
- سجّل طالباً جديداً (`register` ← `verify-otp`)، وادخل بحسابه.
- حاول استدعاء `GET /api/v1/admin/users` بحساب **`Student`** ← يرد السيرفر فوراً **`403 Forbidden`**!
- نفّذ `POST /api/v1/auth/refresh` لتحصل على زوج جديد من التوكنات، ثم **أعد إرسال التوكن القديم** ← يكتشف السيرفر **Reuse Detection** ويُلغي جميع جلسات الحساب فوراً ويسجّل الحدث في `audit_logs`!

## 4. دقيقة 3:30 — خصوصية محلل كلمات المرور (Zero-Knowledge)
- افتح تبويب **Network** في المتصفح (F12).
- اكتب كلمة مرور داخل **فاحص كلمات المرور** — أثبت للجنة أنه **صفر طلبات شبكة تُرسَل** أثناء التحليل!
- اضغط زر **Save Anonymized Score** — أظهر في Network أن المرسَل فقط `{ length, entropyBits, strengthLevel, hasUpper... }` بدون أي حرف من كلمة المرور!

## 5. دقيقة 4:30 — الأدوات التفاعلية + المحادثة الخاصة + AI
- فعّل عنصراً في قوائم الحماية ← أعد تحميل الصفحة (تأتي القيمة محفوظة من PostgreSQL).
- حل الاختبار السريع ← وضّح في Network أن `GET /quizzes/cyber-awareness-v1` **لا يحتوي `isCorrect`** قبل التسليم.
- بدّل اللغة عربي/إنجليزي ← الإجابات والنتيجة تبقى محفوظة بدون مسح!
- أرسل سؤالاً للمساعد الذكي (`Cyber AI`) وجرّب المحادثة المباشرة `@username` (ومشاركة نسبة الإنجاز المحسوبة سيرفرياً).

## 6. دقيقة 5:30 — لوحة المالك (`SuperAdmin`)
- سجّل الدخول بحساب `SuperAdmin`، واعرض:
  - جدول الحسابات بدون `password_hash`.
  - إحصاءات `dashboard/stats`.
  - `audit-logs` التي توثّق كل محاولة دخول ورفض ومراقبة وتصدير!
  - تصدير JSON الآمن المستبعد منه جميع الأسرار والتوكنات.
