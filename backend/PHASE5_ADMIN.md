# Phase 5 — لوحة المالك (`SuperAdmin` Governance Panel — 10 Endpoints)

| Method | Endpoint | الصلاحية المطلوبة | الوصف |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/v1/admin/dashboard/stats` | `dashboard.stats.read` | إحصاءات حية شاملة وتوزيع قوة كلمات المرور المجهول |
| `GET` | `/api/v1/admin/users` | `users.read` | قائمة المستخدمين (بحث/دور/Pagination بدون `password_hash`) |
| `GET` | `/api/v1/admin/roles` | `users.read` | عرض الأدوار وصلاحياتها |
| `PATCH` | `/api/v1/admin/users/{id}/status` | `users.manage` | تفعيل/تعطيل حساب (مع إلغاء الجلسات ومنع التعطيل الذاتي) |
| `PUT` | `/api/v1/admin/users/{id}/roles` | `roles.manage` | تحديث أدوار المستخدم (مع منع إزالة `SuperAdmin` عن النفس) |
| `GET` | `/api/v1/admin/conversations` | `conversations.monitor` | عرض كل محادثات الموقع (يُوثَّق في `audit_logs`) |
| `GET` | `/api/v1/admin/conversations/{id}/messages` | `conversations.monitor` | عرض رسائل محادثة محددة (يُوثَّق في `audit_logs`) |
| `POST` | `/api/v1/admin/conversations/{id}/messages` | `conversations.reply_as_admin` | رد رسمي كمالك مع بث فوري عبر SignalR (موثَّق في `audit_logs`) |
| `GET` | `/api/v1/admin/audit-logs` | `audit.read` | استعلام سجل التدقيق الأمني بالتاريخ/الحدث/المنفّذ |
| `GET` | `/api/v1/admin/export/json` | `db.export` | تصدير JSON آمن يستبعد `password_hash` و`refresh_tokens` و`otp_codes` |
