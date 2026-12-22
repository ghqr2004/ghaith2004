# Phase 3 — API المحتوى والأدوات الأساسية (26 Endpoint)

| الوحدة | Route Base | عدد Endpoints | أبرز المزايا الأمنية |
| :--- | :--- | :---: | :--- |
| **Users** | `/api/v1/users` | 3 | `lookup` يُرجع `id`, `username`, `fullName` فقط (بدون تسريب البريد الإلكتروني). |
| **Checklists** | `/api/v1/checklists` | 7 | قراءة عامة + حفظ تقدم مرتبط بالمستخدم + درجة أمان موزونة (`severity_weight`) + CRUD محمي بـ `checklists.write`. |
| **Scams & FAQ CMS** | `/api/v1/scams` | 6 | بحث ثنائي اللغة (`EF.Functions.ILike`) + تصفية + Pagination + إخفاء المسودات عن غير المصرح لهم + `scams.write`. |
| **Quizzes** | `/api/v1/quizzes` | 8 | عدم إرجاع `isCorrect` قبل التسليم + تصحيح سيرفري كامل + سجل محاولات محمي ضد IDOR + `quizzes.write`. |
| **Password Stats** | `/api/v1/password-stats` | 2 | **Zero-Knowledge:** يحفظ الطول والإنتروبيا والتصنيف فقط (لا يوجد أي حقل لكلمة المرور الخام). |

> **ملاحظة:** جميع عمليات الإدارة (`POST/PUT/DELETE`) موثقة تلقائياً داخل جدول `audit_logs`.
