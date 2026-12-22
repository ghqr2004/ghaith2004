# دليل رفع الباك إند أونلاين مجاناً على Render.com (مع Supabase)

تم تجهيز كل الملفات المطلوبة:
- `backend/Dockerfile` (بناء Multi-stage لـ `.NET 8` + ربط تلقائي بـ `$PORT`)
- `backend/.dockerignore`
- `render.yaml` (Blueprint جاهز بضغطة زر + CORS لـ `https://ghqr2004.github.io`)

## خطوات الرفع (3 دقائق فقط!)

### 1. جلب نص الاتصال الصحيح (مهم جداً: Session Pooler IPv4!)
> سيرفرات **Render المجانية** تعمل بـ **IPv4 فقط**، لذلك **لا تستخدم** الرابط المباشر `db.*.supabase.co:5432` إن كان IPv6.
1. افتح لوحة **Supabase** ← اضغط زر **`Connect`** الأخضر في الأعلى.
2. اختر تبويب **`Session pooler`** (بدل Direct connection).
3. انسخ القيم وحوّلها لصيغة Npgsql:
   ```text
   Host=aws-0-<REGION>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<PROJECT_REF>;Password=<YOUR_DB_PASSWORD>;SSL Mode=Require;Trust Server Certificate=true
   ```
   *(أو انسخ نفس القيم التي تظهر لك تحت Session pooler مع كلمة مرور قاعدة البيانات الجديدة).*

### 2. إنشاء الخدمة على Render.com
1. ادخل إلى https://dashboard.render.com وسجّل الدخول بـ **GitHub**.
2. اضغط **`New +`** ← **`Blueprint`**.
3. اختر مستودع **`ghqr2004/ghaith2004`** (سيقرأ ملف `render.yaml` تلقائياً!).
4. سيطلب منك Render قيمة المتغير السري الوحيد:
   - **`ConnectionStrings__DefaultConnection`** ← الصق نص الاتصال الخاص بـ **Session pooler** هنا.
   - *(ملاحظة: `Jwt__SigningKey` يتولّد تلقائياً وبأمان داخل Render!)*
5. اضغط **`Apply`** وانتظر 2–4 دقائق حتى يصبح **`Live`**.

### 3. التحقق وربط الواجهة (`GitHub Pages`)
1. افتح الرابط الذي سيعطيك إياه Render (مثل `https://cyberportal-api.onrender.com`):
   - `https://YOUR-URL.onrender.com/api/v1/health/db` ← يجب أن يرجع `isConnected: true`!
   - `https://YOUR-URL.onrender.com/swagger` ← Swagger شغّال أونلاين!
2. انسخ رابط `https://YOUR-URL.onrender.com/api/v1` وأرسله لي وسأضعه في [index.html](../index.html) وأرفعه على GitHub فوراً ليعمل موقع `https://ghqr2004.github.io/ghaith2004/` **100% أونلاين!**

> **ملاحظة:** الخطة المجانية في Render تدخل وضع السكون بعد 15 دقيقة بدون زيارات، وأول طلب بعدها قد يستغرق 20–40 ثانية لإيقاظ السيرفر.
