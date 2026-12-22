using CyberPortal.Domain.Constants;
using CyberPortal.Domain.Entities.Ai;
using CyberPortal.Domain.Entities.Checklists;
using CyberPortal.Domain.Entities.Governance;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Domain.Entities.Quizzes;
using CyberPortal.Domain.Entities.Scams;
using CyberPortal.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CyberPortal.Infrastructure.Persistence.Seeding;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext db, ILogger logger, CancellationToken ct = default)
    {
        await SeedRbacAsync(db, ct);
        await SeedChecklistsAsync(db, ct);
        await SeedScamsAsync(db, ct);
        await SeedQuizzesAsync(db, ct);
        await SeedAiKnowledgeAsync(db, ct);
        await SeedSettingsAsync(db, ct);

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Database seeding completed successfully (idempotent).");
    }

    private static async Task SeedRbacAsync(AppDbContext db, CancellationToken ct)
    {
        var existingPerms = await db.Permissions.ToDictionaryAsync(p => p.Code, ct);
        foreach (var (code, module, desc) in PermissionCodes.All)
        {
            if (!existingPerms.ContainsKey(code))
            {
                var perm = new Permission { Code = code, Module = module, Description = desc };
                db.Permissions.Add(perm);
                existingPerms[code] = perm;
            }
        }

        var existingRoles = await db.Roles
            .Include(r => r.RolePermissions)
            .ToDictionaryAsync(r => r.Name, ct);

        Role EnsureRole(string name, string en, string ar, string desc)
        {
            if (existingRoles.TryGetValue(name, out var found)) return found;
            var role = new Role { Name = name, DisplayNameEn = en, DisplayNameAr = ar, Description = desc };
            db.Roles.Add(role);
            existingRoles[name] = role;
            return role;
        }

        var superAdmin = EnsureRole(RoleNames.SuperAdmin, "Site Owner", "مالك الموقع", "Full administrative and governance access.");
        var moderator = EnsureRole(RoleNames.Moderator, "Moderator", "مشرف محتوى", "Can manage educational checklists, phishing guides, quizzes, and AI knowledge.");
        _ = EnsureRole(RoleNames.Student, "Student", "طالب", "Standard portal member with personal progress, quizzes, chat, and AI.");

        await db.SaveChangesAsync(ct);

        void Grant(Role role, IEnumerable<string> codes)
        {
            var current = role.RolePermissions.Select(rp => rp.PermissionId).ToHashSet();
            foreach (var code in codes)
            {
                var perm = existingPerms[code];
                if (current.Add(perm.Id))
                {
                    db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
                }
            }
        }

        Grant(superAdmin, PermissionCodes.All.Select(p => p.Code));
        Grant(moderator,
        [
            PermissionCodes.ChecklistsWrite,
            PermissionCodes.ScamsWrite,
            PermissionCodes.QuizzesWrite,
            PermissionCodes.AiKnowledgeWrite,
            PermissionCodes.DashboardStatsRead
        ]);
    }

    private static async Task SeedChecklistsAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.ChecklistCategories.AnyAsync(ct)) return;

        var cat1 = new ChecklistCategory
        {
            Slug = "university-email",
            TitleEn = "1. University Email & Academic Student Portal Security",
            TitleAr = "1. أمان البريد الجامعي والبوابة الأكاديمية",
            TabLabelEn = "Page 1: Email & Account Security",
            TabLabelAr = "صفحة 1: البريد والحسابات الجامعية",
            PageNumber = 1,
            SortOrder = 1,
            Items =
            [
                new() { Code = "chk_uni_1", SortOrder = 1, SeverityWeight = 3,
                    TitleEn = "Enable Two-Factor Authentication (2FA / MFA) on University Email",
                    TitleAr = "تفعيل المصادقة الثنائية (2FA / MFA) على البريد الجامعي",
                    DescEn = "Link your login to an authenticator app or phone number to prevent account compromise even if your password is leaked.",
                    DescAr = "اربط حسابك بتطبيق مصادقة أو رقم هاتف لمنع اختراق الحساب حتى لو تسرّبت كلمة المرور." },
                new() { Code = "chk_uni_2", SortOrder = 2, SeverityWeight = 3,
                    TitleEn = "Use a Unique Password Different from Personal Accounts",
                    TitleAr = "استخدام كلمة مرور فريدة مختلفة عن الحسابات الشخصية",
                    DescEn = "Never reuse your university email password on Facebook, Instagram, or entertainment websites.",
                    DescAr = "لا تُعد استخدام كلمة مرور البريد الجامعي في فيسبوك أو إنستغرام أو المواقع الترفيهية." },
                new() { Code = "chk_uni_3", SortOrder = 3, SeverityWeight = 2,
                    TitleEn = "Log Out from Campus Computer Labs and Shared Devices",
                    TitleAr = "تسجيل الخروج من مختبرات الجامعة والأجهزة المشتركة",
                    DescEn = "Always make sure to sign out and never save credentials in public browsers inside university facilities.",
                    DescAr = "تأكد دائماً من تسجيل الخروج وعدم حفظ بيانات الدخول في متصفحات الأجهزة العامة." },
                new() { Code = "chk_uni_4", SortOrder = 4, SeverityWeight = 2,
                    TitleEn = "Verify the Official Academic Portal URL Before Logging In",
                    TitleAr = "التحقق من رابط البوابة الأكاديمية الرسمي قبل تسجيل الدخول",
                    DescEn = "Bookmark the official university link and verify the .edu.jo domain to avoid cloned phishing pages.",
                    DescAr = "احفظ رابط الجامعة الرسمي وتأكد من النطاق .edu.jo لتجنب صفحات التصيد المقلدة." }
            ]
        };

        var cat2 = new ChecklistCategory
        {
            Slug = "smartphone-wifi",
            TitleEn = "2. Smartphone Security & Network Connectivity",
            TitleAr = "2. أمان الهاتف الذكي والاتصال بالشبكات",
            TabLabelEn = "Page 2: Smartphone & Wi-Fi",
            TabLabelAr = "صفحة 2: الهاتف الذكي والواي فاي",
            PageNumber = 2,
            SortOrder = 2,
            Items =
            [
                new() { Code = "chk_phone_1", SortOrder = 1, SeverityWeight = 2,
                    TitleEn = "Lock Your Smartphone with Biometrics (Fingerprint/Face) or a Strong PIN",
                    TitleAr = "قفل الهاتف بالبصمة أو الوجه أو رمز PIN قوي",
                    DescEn = "Prevent unauthorized access to your data and messages in case your device is lost or stolen on campus.",
                    DescAr = "منع الوصول غير المصرح به لبياناتك ورسائلك في حال فقدان الجهاز أو سرقته داخل الحرم الجامعي." },
                new() { Code = "chk_phone_2", SortOrder = 2, SeverityWeight = 2,
                    TitleEn = "Update Operating System and Apps Regularly",
                    TitleAr = "تحديث نظام التشغيل والتطبيقات بشكل دوري",
                    DescEn = "Install official security updates to patch software vulnerabilities on Android or iOS.",
                    DescAr = "تثبيت التحديثات الأمنية الرسمية لسد الثغرات البرمجية في أندرويد أو iOS." },
                new() { Code = "chk_phone_3", SortOrder = 3, SeverityWeight = 3,
                    TitleEn = "Disable Auto-Connect to Public Wi-Fi Networks",
                    TitleAr = "إيقاف الاتصال التلقائي بشبكات الواي فاي العامة",
                    DescEn = "Turn off automatic Wi-Fi connections to avoid falling into rogue or unencrypted hotspots in public places.",
                    DescAr = "عطّل الاتصال التلقائي لتجنب الوقوع في شبكات مزيفة أو غير مشفرة في الأماكن العامة." },
                new() { Code = "chk_phone_4", SortOrder = 4, SeverityWeight = 1,
                    TitleEn = "Review App Permissions and Revoke Unnecessary Access",
                    TitleAr = "مراجعة صلاحيات التطبيقات وإلغاء غير الضروري",
                    DescEn = "Prevent regular apps from having unjustified access to your camera, microphone, and location history.",
                    DescAr = "امنَع التطبيقات العادية من الوصول غير المبرر للكاميرا والميكروفون والموقع الجغرافي." }
            ]
        };

        var cat3 = new ChecklistCategory
        {
            Slug = "social-media",
            TitleEn = "3. Social Media Privacy & Account Protection",
            TitleAr = "3. خصوصية وحماية حسابات التواصل الاجتماعي",
            TabLabelEn = "Page 3: Social Media Privacy",
            TabLabelAr = "صفحة 3: خصوصية التواصل الاجتماعي",
            PageNumber = 3,
            SortOrder = 3,
            Items =
            [
                new() { Code = "chk_soc_1", SortOrder = 1, SeverityWeight = 3,
                    TitleEn = "Never Share Verification Codes (OTP) or Screenshots with Anyone",
                    TitleAr = "عدم مشاركة رموز التحقق (OTP) أو لقطات الشاشة مع أي شخص",
                    DescEn = "Codes received via SMS or email are strictly confidential and must never be shared under the pretext of contests or voting.",
                    DescAr = "الرموز الواردة عبر الرسائل أو البريد سرية للغاية ويجب عدم مشاركتها بحجة المسابقات أو التصويت." },
                new() { Code = "chk_soc_2", SortOrder = 2, SeverityWeight = 1,
                    TitleEn = "Restrict Public Visibility of Posts and Friends List",
                    TitleAr = "تقييد ظهور المنشورات وقائمة الأصدقاء للعامة",
                    DescEn = "Limit access to your personal information to close acquaintances to reduce social engineering risks.",
                    DescAr = "اجعل معلوماتك الشخصية متاحة للمعارف فقط لتقليل مخاطر الهندسة الاجتماعية." },
                new() { Code = "chk_soc_3", SortOrder = 3, SeverityWeight = 2,
                    TitleEn = "Review Active Sessions and Logged-in Devices Periodically",
                    TitleAr = "مراجعة الجلسات النشطة والأجهزة المسجلة دورياً",
                    DescEn = "Check security settings in WhatsApp, Facebook, and Instagram, and terminate any unrecognized or old active sessions.",
                    DescAr = "افحص إعدادات الأمان في واتساب وفيسبوك وإنستغرام وأنهِ أي جلسة غير معروفة." }
            ]
        };

        db.ChecklistCategories.AddRange(cat1, cat2, cat3);
    }

    private static async Task SeedScamsAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.ScamCategories.AnyAsync(ct)) return;

        var email = new ScamCategory { Slug = "university_email", NameEn = "University Email", NameAr = "البريد الجامعي", SortOrder = 1 };
        var grants = new ScamCategory { Slug = "scholarships", NameEn = "Scholarships & Grants", NameAr = "المنح والمساعدات", SortOrder = 2 };
        var wifi = new ScamCategory { Slug = "wifi", NameEn = "Wi-Fi Networks", NameAr = "شبكات الواي فاي", SortOrder = 3 };
        var social = new ScamCategory { Slug = "social", NameEn = "Social Accounts", NameAr = "التواصل الاجتماعي", SortOrder = 4 };
        var faq = new ScamCategory { Slug = "faq", NameEn = "FAQs", NameAr = "أسئلة شائعة", SortOrder = 5 };

        db.ScamCategories.AddRange(email, grants, wifi, social, faq);

        db.ScamArticles.AddRange(
            new ScamArticle
            {
                Category = email, Severity = ScamSeverity.High,
                TagEn = "University Email", TagAr = "البريد الجامعي",
                TitleEn = "Fake Account Suspension Alert", TitleAr = "تنبيه مزيف بإغلاق الحساب الجامعي",
                DescEn = "An urgent email claiming your university mailbox will be deleted in 24 hours unless you click a link and re-enter your password.",
                DescAr = "رسالة عاجلة تدّعي أن بريدك الجامعي سيُحذف خلال 24 ساعة ما لم تضغط على رابط وتعيد إدخال كلمة المرور.",
                TipEn = "Always verify the sender domain (.edu.jo) and navigate directly to the official portal instead of clicking email links.",
                TipAr = "تحقق دائماً من نطاق المرسل (.edu.jo) وافتح البوابة الرسمية بنفسك دون الضغط على الروابط المرفقة."
            },
            new ScamArticle
            {
                Category = grants, Severity = ScamSeverity.High,
                TagEn = "Scholarships & Grants", TagAr = "المنح والمساعدات",
                TitleEn = "Urgent Scholarship Registration Fee", TitleAr = "رسالة منحة دراسية مقابل رسوم تسجيل",
                DescEn = "A message offering an instant student grant that asks for a small processing fee or bank card verification.",
                DescAr = "إعلان يعد بمنحة فورية للطلبة ويطلب دفع رسوم بسيطة أو إدخال بيانات البطاقة البنكية لتأكيد الأهلية.",
                TipEn = "Legitimate university scholarships never ask for payment, card PINs, or OTP codes to register.",
                TipAr = "المنح الجامعية الرسمية لا تطلب أبداً رسوماً عبر روابط مجهولة أو رموز تحقق بنكية."
            },
            new ScamArticle
            {
                Category = wifi, Severity = ScamSeverity.High,
                TagEn = "Wi-Fi Networks", TagAr = "شبكات الواي فاي",
                TitleEn = "Evil Twin Free Campus Wi-Fi", TitleAr = "شبكة واي فاي مجانية مزيفة (Evil Twin)",
                DescEn = "An attacker creates a fake open hotspot named \"Free_University_WiFi\" to intercept login credentials and traffic.",
                DescAr = "ينشئ المهاجم شبكة مفتوحة باسم مشابه لشبكة الجامعة لاعتراض كلمات المرور وحركة البيانات.",
                TipEn = "Disable Wi-Fi auto-connect, avoid banking or portal logins on open networks, and verify official SSIDs.",
                TipAr = "أوقف الاتصال التلقائي بالواي فاي، وتجنب تسجيل الدخول لحساباتك الحساسة عبر الشبكات المفتوحة."
            },
            new ScamArticle
            {
                Category = social, Severity = ScamSeverity.High,
                TagEn = "Social Accounts", TagAr = "التواصل الاجتماعي",
                TitleEn = "Friend Asking for 6-Digit Verification Code", TitleAr = "صديق يطلب رمز التحقق المكوّن من 6 أرقام",
                DescEn = "A hijacked friend account asks you to forward an SMS code \"sent by mistake\" to help them recover their account.",
                DescAr = "حساب صديق مخترق يطلب منك إرسال رمز وصلك برسالة SMS بحجة أنه وصل بالخطأ لمساعدته في استعادة حسابه.",
                TipEn = "Never share OTP or verification codes with anyone—even close friends. Call them directly to verify.",
                TipAr = "لا تشارك أي رمز تحقق (OTP) مع أي شخص مهما كانت قرابته، وتأكد بالاتصال به صوتياً."
            },
            new ScamArticle
            {
                Category = faq, Severity = ScamSeverity.Medium,
                TagEn = "FAQ", TagAr = "سؤال شائع",
                TitleEn = "What Should I Do If I Clicked a Phishing Link?", TitleAr = "ماذا أفعل إذا ضغطت على رابط تصيد وأدخلت بياناتي؟",
                DescEn = "If you entered your password on a suspicious page, act within minutes to limit damage.",
                DescAr = "إذا أدخلت كلمة مرورك في صفحة مشبوهة، التصرف السريع خلال دقائق يقلل الضرر بشكل كبير.",
                TipEn = "Change your password immediately, enable 2FA, terminate active sessions, and notify your university IT helpdesk.",
                TipAr = "غيّر كلمة المرور فوراً، فعّل المصادقة الثنائية (2FA)، أنهِ الجلسات النشطة، وأبلغ الدعم الفني في الجامعة."
            },
            new ScamArticle
            {
                Category = faq, Severity = ScamSeverity.Low,
                TagEn = "FAQ", TagAr = "سؤال شائع",
                TitleEn = "Why Is 2FA (Two-Factor Authentication) Essential?", TitleAr = "لماذا تُعد المصادقة الثنائية (2FA) ضرورية جداً؟",
                DescEn = "Passwords alone can be leaked in breaches or guessed via phishing campaigns.",
                DescAr = "كلمات المرور وحدها قد تتسرب من مواقع أخرى أو تُسرق عبر هجمات التصيد.",
                TipEn = "Using an authenticator app adds a rotating second layer so attackers cannot sign in even with your password.",
                TipAr = "تطبيق المصادقة يضيف طبقة حماية ثانية متغيرة تمنع المخترق من الدخول حتى لو عرف كلمة مرورك."
            }
        );
    }

    private static async Task SeedQuizzesAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.Quizzes.AnyAsync(ct)) return;

        var quiz = new Quiz
        {
            Slug = "cyber-awareness-v1",
            TitleEn = "Quick Security Awareness Quiz (5 Questions)",
            TitleAr = "اختبار الوعي الأمني السريع (5 أسئلة)",
            DescEn = "Test your ability to spot phishing attempts and get an instant evaluation of your cybersecurity knowledge.",
            DescAr = "اختبر قدرتك على اكتشاف محاولات التصيد واحصل على تقييم فوري لمعرفتك بالأمن السيبراني.",
            PassingScorePercent = 60,
            IsActive = true,
            Questions =
            [
                new QuizQuestion
                {
                    SortOrder = 1,
                    QuestionEn = "You receive an email from \"admin@uni-security-update.xyz\" demanding you reset your password within 1 hour. What should you do?",
                    QuestionAr = "وصلك بريد من \"admin@uni-security-update.xyz\" يطلب تحديث كلمة مرورك خلال ساعة وإلا سيُغلق حسابك. ما التصرف الصحيح؟",
                    ExplanationEn = "Suspicious non-official domains and artificial urgency are classic signs of phishing.",
                    ExplanationAr = "النطاقات غير الرسمية والاستعجال المصطنع من أبرز علامات رسائل التصيد.",
                    Options =
                    [
                        new() { SortOrder = 1, IsCorrect = false, OptionEn = "Click the link quickly so your account is not locked", OptionAr = "الضغط على الرابط بسرعة لحماية الحساب" },
                        new() { SortOrder = 2, IsCorrect = true,  OptionEn = "Ignore the link and check the official university portal directly", OptionAr = "تجاهل الرابط والتحقق من البوابة الجامعية الرسمية مباشرة" },
                        new() { SortOrder = 3, IsCorrect = false, OptionEn = "Reply with your student ID and password", OptionAr = "الرد على الرسالة برقمك الجامعي وكلمة المرور" }
                    ]
                },
                new QuizQuestion
                {
                    SortOrder = 2,
                    QuestionEn = "Which password offers the strongest protection against brute-force attacks?",
                    QuestionAr = "أي كلمة مرور توفر أقوى حماية ضد هجمات التخمين؟",
                    ExplanationEn = "Long passwords (12+ chars) combining random upper/lowercase letters, digits, and symbols maximize entropy.",
                    ExplanationAr = "كلمات المرور الطويلة (12 خانة فأكثر) التي تمزج بين الأحرف الكبيرة والصغيرة والأرقام والرموز ترفع الإنتروبيا بشكل كبير.",
                    Options =
                    [
                        new() { SortOrder = 1, IsCorrect = false, OptionEn = "Ahmad2004", OptionAr = "Ahmad2004" },
                        new() { SortOrder = 2, IsCorrect = false, OptionEn = "123456789012", OptionAr = "123456789012" },
                        new() { SortOrder = 3, IsCorrect = true,  OptionEn = "T9#mK2!vL8@pQ4$x", OptionAr = "T9#mK2!vL8@pQ4$x" }
                    ]
                },
                new QuizQuestion
                {
                    SortOrder = 3,
                    QuestionEn = "A classmate messages you on WhatsApp asking for a 6-digit SMS code that just arrived on your phone. What is happening?",
                    QuestionAr = "زميل يراسلك على واتساب ويطلب رمزاً من 6 أرقام وصلك للتو عبر SMS. ماذا يحدث؟",
                    ExplanationEn = "One-Time Passwords (OTP) are strictly private and are used by attackers to hijack accounts.",
                    ExplanationAr = "رموز التحقق (OTP) سرية للغاية ويستخدمها المهاجمون للاستيلاء على الحسابات.",
                    Options =
                    [
                        new() { SortOrder = 1, IsCorrect = true,  OptionEn = "An account takeover attempt—never share OTP codes", OptionAr = "محاولة اختراق لحسابك — لا تشارك رموز التحقق أبداً" },
                        new() { SortOrder = 2, IsCorrect = false, OptionEn = "A normal WhatsApp backup feature", OptionAr = "ميزة طبيعية للنسخ الاحتياطي في واتساب" },
                        new() { SortOrder = 3, IsCorrect = false, OptionEn = "A harmless university attendance verification", OptionAr = "تحقق عادي من الحضور الجامعي" }
                    ]
                },
                new QuizQuestion
                {
                    SortOrder = 4,
                    QuestionEn = "What is the safest habit when using a computer in a university lab?",
                    QuestionAr = "ما هي العادة الأكثر أماناً عند استخدام جهاز في مختبر الجامعة؟",
                    ExplanationEn = "Always sign out and avoid saving credentials on shared or public computers.",
                    ExplanationAr = "يجب دائماً تسجيل الخروج وعدم حفظ بيانات الدخول على الأجهزة المشتركة.",
                    Options =
                    [
                        new() { SortOrder = 1, IsCorrect = false, OptionEn = "Save your password in Chrome for next time", OptionAr = "حفظ كلمة المرور في المتصفح للمرة القادمة" },
                        new() { SortOrder = 2, IsCorrect = true,  OptionEn = "Use private browsing, sign out completely, and close the browser", OptionAr = "استخدام التصفح المتخفي وتسجيل الخروج الكامل وإغلاق المتصفح" },
                        new() { SortOrder = 3, IsCorrect = false, OptionEn = "Leave your email open if you are coming back in 10 minutes", OptionAr = "ترك البريد مفتوحاً إذا كنت ستعود خلال 10 دقائق" }
                    ]
                },
                new QuizQuestion
                {
                    SortOrder = 5,
                    QuestionEn = "Why should you disable automatic Wi-Fi connection on your smartphone?",
                    QuestionAr = "لماذا يُنصح بإيقاف الاتصال التلقائي بشبكات الواي فاي على هاتفك؟",
                    ExplanationEn = "Auto-connect can link your device to malicious Evil Twin hotspots without your awareness.",
                    ExplanationAr = "الاتصال التلقائي قد يربط جهازك بشبكات مزيفة (Evil Twin) دون علمك.",
                    Options =
                    [
                        new() { SortOrder = 1, IsCorrect = false, OptionEn = "To increase screen brightness", OptionAr = "لزيادة سطوع الشاشة" },
                        new() { SortOrder = 2, IsCorrect = false, OptionEn = "To delete old photos faster", OptionAr = "لحذف الصور القديمة بشكل أسرع" },
                        new() { SortOrder = 3, IsCorrect = true,  OptionEn = "To prevent joining rogue or unencrypted public hotspots automatically", OptionAr = "لمنع الاتصال التلقائي بشبكات عامة مزيفة أو غير مشفرة" }
                    ]
                }
            ]
        };

        db.Quizzes.Add(quiz);
    }

    private static async Task SeedAiKnowledgeAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.AiKnowledgeEntries.AnyAsync(ct)) return;

        db.AiKnowledgeEntries.AddRange(
            new()
            {
                IntentKey = "strong_password", Priority = 100, RelatedPage = "password-analyzer",
                KeywordsEn = "password|pass|entropy|brute force|strong|passphrase",
                KeywordsAr = "كلمة مرور|كلمة سر|باسورد|إنتروبيا|قوية|تخمين",
                AnswerEn = "For a strong password, use at least 12–16 characters mixing uppercase, lowercase, digits, and symbols (or a random passphrase), and never reuse it across sites. Test it locally in the Password Analyzer page—your raw password never leaves your browser.",
                AnswerAr = "لإنشاء كلمة مرور قوية، استخدم 12 إلى 16 خانة على الأقل مع مزيج من الأحرف الكبيرة والصغيرة والأرقام والرموز، وتجنب إعادة استخدامها. اختبرها محلياً في صفحة فاحص كلمات المرور دون إرسالها للخادم."
            },
            new()
            {
                IntentKey = "phishing", Priority = 100, RelatedPage = "scams",
                KeywordsEn = "phish|scam|fake link|suspicious email|scholarship scam",
                KeywordsAr = "تصيد|احتيال|رابط مزيف|رسالة مشبوهة|منحة مزيفة",
                AnswerEn = "To spot phishing: inspect the exact sender domain (e.g., .edu.jo), distrust urgent account-suspension threats, never pay scholarship fees via links, and always navigate directly to the official portal. Explore all 6 examples in the Tutorials Page.",
                AnswerAr = "لكشف التصيد: افحص نطاق المرسل الرسمي (مثل .edu.jo)، احذر من رسائل الاستعجال والتهديد بإغلاق الحساب، ولا تدفع رسوم منح عبر روابط خارجية. راجع صفحة الشروحات والتصيد لمزيد من الأمثلة."
            },
            new()
            {
                IntentKey = "two_factor_auth", Priority = 95, RelatedPage = "checklists",
                KeywordsEn = "2fa|mfa|otp|authenticator|two factor|verification code",
                KeywordsAr = "مصادقة ثنائية|تحقق ثنائي|رمز تحقق|otp|2fa",
                AnswerEn = "Two-Factor Authentication (2FA) blocks attackers even if your password leaks. Prefer an authenticator app (TOTP) over SMS, and never share 6-digit OTP codes or screenshots with anyone—even friends.",
                AnswerAr = "المصادقة الثنائية (2FA) تحمي حسابك حتى لو تسرّبت كلمة مرورك. يُفضّل استخدام تطبيق مصادقة بدلاً من SMS، ولا تشارك رموز OTP مع أي شخص إطلاقاً."
            },
            new()
            {
                IntentKey = "public_wifi", Priority = 90, RelatedPage = "checklists",
                KeywordsEn = "wifi|wi-fi|hotspot|evil twin|public network|vpn",
                KeywordsAr = "واي فاي|شبكة عامة|مفتوحة|evil twin|vpn",
                AnswerEn = "On public Wi-Fi: disable auto-connect to avoid Evil Twin rogue hotspots, avoid banking or academic portal logins on open networks, and use a trusted VPN when needed.",
                AnswerAr = "على شبكات الواي فاي العامة: أوقف الاتصال التلقائي لتجنب الشبكات المزيفة (Evil Twin)، وتجنب تسجيل الدخول للحسابات البنكية أو الجامعية، واستخدم VPN موثوقاً."
            },
            new()
            {
                IntentKey = "campus_labs", Priority = 85, RelatedPage = "checklists",
                KeywordsEn = "lab|shared computer|university pc|logout|incognito|private browsing",
                KeywordsAr = "مختبر|جهاز مشترك|كمبيوتر الجامعة|تسجيل خروج|تصفح متخفي",
                AnswerEn = "On shared campus computers: always use Private/Incognito mode, never save passwords in the browser, sign out completely from all accounts, and close the browser window when finished.",
                AnswerAr = "على أجهزة مختبرات الجامعة: استخدم التصفح المتخفي دائماً، لا تحفظ كلمات المرور في المتصفح، وسجّل الخروج الكامل ثم أغلق النافذة عند الانتهاء."
            },
            new()
            {
                IntentKey = "clicked_phishing", Priority = 95, RelatedPage = "scams",
                KeywordsEn = "clicked link|hacked|compromised|entered password|stolen account",
                KeywordsAr = "ضغطت رابط|مخترق|أدخلت كلمة المرور|سرقة حساب|تهكير",
                AnswerEn = "If you clicked a phishing link and entered credentials: 1) Change your password immediately, 2) Enable 2FA, 3) Sign out of all active sessions, 4) Scan your device and alert university IT support.",
                AnswerAr = "إذا ضغطت على رابط تصيد وأدخلت بياناتك: 1) غيّر كلمة المرور فوراً، 2) فعّل المصادقة الثنائية (2FA)، 3) أنهِ جميع الجلسات النشطة، 4) أبلغ الدعم الفني في الجامعة."
            },
            new()
            {
                IntentKey = "portal_guide", Priority = 80, RelatedPage = "hub",
                KeywordsEn = "how to use|portal|pages|website|features|guide|help|site",
                KeywordsAr = "كيف أستخدم|صفحات الموقع|دليل الموقع|مميزات|مساعدة|البوابة",
                AnswerEn = "This portal has 6 modules: (1) Password Analyzer (100% local zero-knowledge check), (2) 3-page Security Checklists with saved progress, (3) Phishing Tutorials & FAQs, (4) 5-question Self-Quiz, (5) Private Direct Chat via @username, and (6) this Cyber AI Assistant.",
                AnswerAr = "تضم البوابة 6 أقسام: (1) فاحص كلمات المرور محلياً 100%، (2) قوائم الحماية (3 صفحات) مع حفظ التقدم، (3) شروحات التصيد والأسئلة الشائعة، (4) الاختبار التقييمي السريع، (5) المحادثة الخاصة عبر @username، و(6) المساعد الذكي."
            },
            new()
            {
                IntentKey = "direct_chat_help", Priority = 75, RelatedPage = "community",
                KeywordsEn = "chat|message|username|@username|contact|peer",
                KeywordsAr = "محادثة|رسالة|اسم مستخدم|دردشة|تواصل",
                AnswerEn = "Open the Direct Chat (@username) page, enter a registered user's @username, and start a private conversation. You can also share your verified checklist completion score with one click.",
                AnswerAr = "افتح صفحة المحادثة المباشرة (@username)، وأدخل اسم مستخدم مسجل لبدء محادثة خاصة، ويمكنك مشاركة نسبة إنجاز قوائم الحماية بضغطة زر."
            }
        );
    }

    private static async Task SeedSettingsAsync(AppDbContext db, CancellationToken ct)
    {
        var defaults = new Dictionary<string, string>
        {
            ["portal.version"] = "\"1.0.0\"",
            ["auth.demoOtpEnabled"] = "true",
            ["password.zeroKnowledgeMode"] = "true"
        };

        foreach (var (key, val) in defaults)
        {
            if (!await db.SystemSettings.AnyAsync(s => s.Key == key, ct))
            {
                db.SystemSettings.Add(new SystemSetting { Key = key, ValueJson = val });
            }
        }
    }
}
