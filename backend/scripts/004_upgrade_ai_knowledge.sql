-- ============================================================================
-- CyberPortal Incremental Migration 004: Upgraded Cyber AI Knowledge Base (24 Intents)
-- Safe & idempotent (ON CONFLICT DO UPDATE).
-- Run in Supabase -> SQL Editor (Database) -> Run
-- ============================================================================

INSERT INTO public.ai_knowledge_entries (intent_key, priority, related_page, keywords_en, keywords_ar, answer_en, answer_ar, is_active)
VALUES
  ('greeting', 120, 'hub',
   'hello|hi|hey|salam|good morning|good evening|welcome',
   'مرحبا|اهلا|أهلا|السلام|سلام|صباح|مساء|هلا',
   'Welcome! 👋 I am Cyber AI — your smart university cybersecurity & portal assistant. I can help you with strong passwords, phishing detection, 2FA, social media privacy, malware/ransomware, safe studying online, incident response, and every tool inside this portal. What would you like to know?',
   'أهلاً وسهلاً! 👋 أنا المساعد الذكي (Cyber AI) لبوابة التوعية بالأمن السيبراني. يمكنني مساعدتك في كلمات المرور القوية، كشف التصيد، المصادقة الثنائية (2FA)، خصوصية السوشال ميديا، الفيروسات والفدية، الأمان أثناء الدراسة الجامعية، التصرف عند الاختراق، وشرح كل صفحات الموقع. اسألني ما تريد!', TRUE),

  ('thanks_bye', 120, NULL,
   'thank|thanks|thx|great|awesome|bye|goodbye',
   'شكرا|شكراً|يسلمو|مشكور|يعطيك العافية|ممتاز|وداعا|مع السلامة',
   'You are very welcome! 😊 Stay safe online — feel free to ask me anytime about cybersecurity or any page in the portal.',
   'على الرحب والسعة! 😊 أتمنى لك تصفحاً آمناً دائماً — أنا هنا في أي وقت لأي سؤال حول الأمان الرقمي أو استخدام البوابة.', TRUE),

  ('strong_password', 100, 'password-analyzer',
   'password|pass|entropy|brute force|strong|passphrase|birthday|password manager',
   'كلمة مرور|كلمة سر|باسورد|إنتروبيا|قوية|تخمين|تاريخ ميلاد|مدير كلمات|حفظ كلمات',
   E'🔐 Building a truly strong password:\n• Use at least 12–16 characters (longer beats clever).\n• Mix uppercase (A–Z), lowercase (a–z), digits (0–9), and symbols (!@#$%).\n• Avoid personal info (name, birth year, student ID, "1234", "qwerty").\n• Never reuse the same password on university email and social media.\n• Best option: use a trusted password manager (Bitwarden, Apple Passwords, Google Password Manager).\n\nTest yours locally in the Password Analyzer page — your password never leaves your browser!',
   E'🔐 كيف تبني كلمة مرور قوية فعلاً:\n• استخدم 12 إلى 16 خانة على الأقل (الطول أهم من التعقيد الشكلي).\n• امزج بين أحرف كبيرة (A–Z) وصغيرة (a–z) وأرقام (0–9) ورموز (!@#$%).\n• تجنب اسمك أو تاريخ ميلادك أو رقمك الجامعي أو الأنماط مثل 1234 وqwerty.\n• لا تكرر نفس كلمة المرور بين البريد الجامعي والتواصل الاجتماعي.\n• الأفضل: استخدم مدير كلمات مرور موثوقاً (مثل Bitwarden).\n\nيمكنك اختبارها محلياً في صفحة فاحص كلمات المرور — لا تُرسل كلمة المرور للخادم أبداً!', TRUE),

  ('zero_knowledge_privacy', 110, 'password-analyzer',
   'privacy|save password|store password|safe to type|send password|zero knowledge|log',
   'خصوصية|تحفظ كلمة|يخزن كلمة|أمان الموقع|ترسل|آمن اكتب|بياناتي',
   E'🔒 100% Zero-Knowledge Privacy Guarantee:\n• When you type a password in the Password Analyzer, all entropy calculations run strictly inside your browser (JavaScript).\n• ZERO characters of your password are sent over the network or saved in the database.\n• If you explicitly click "Save Anonymized Score", only harmless metrics (length, entropy bits, flags) are recorded.\n• Account passwords are hashed server-side using BCrypt (Work Factor 12) — never stored in plain text.',
   E'🔒 ضمان الخصوصية المطلقة (Zero-Knowledge):\n• عند كتابة أي كلمة مرور في الفاحص، تتم كل الحسابات داخل متصفحك فقط.\n• لا يُرسل ولا حرف واحد من كلمة المرور إلى الخادم أو قاعدة البيانات.\n• عند ضغط زر حفظ الإحصاءات المجهولة، تُحفظ أرقام وصفية فقط (الطول والإنتروبيا بدون النص).\n• كلمات مرور الحسابات مشفّرة بـ BCrypt (Work Factor 12) ولا تُخزَّن نصياً أبداً.', TRUE),

  ('phishing', 100, 'scams',
   'phish|scam|fake link|suspicious email|scholarship scam|spoof|smishing|vishing|sms scam',
   'تصيد|احتيال|رابط مزيف|رسالة مشبوهة|منحة مزيفة|نصب|رسالة احتيالية|ايميل مزيف',
   E'🎣 How to spot phishing & scams:\n• Inspect the exact sender domain (official Jordan universities end in .edu.jo — beware lookalikes!).\n• Treat urgent threats ("account closes in 1 hour!") as a major red flag.\n• Never pay fees or enter card details for "instant scholarships".\n• Hover over links before clicking — or better, open the official site manually.\n\nSee real student examples inside the Tutorials Page.',
   E'🎣 كيف تكشف رسائل التصيد والاحتيال:\n• افحص نطاق المرسل بدقة (الجامعات الرسمية تنتهي بـ .edu.jo — انتبه للروابط المقلّدة!).\n• عبارات الاستعجال والتهديد ("سيُغلق حسابك خلال ساعة!") علامة تصيد كلاسيكية.\n• لا تدفع أي رسوم ولا تُدخل بطاقة بنكية بحجة "منحة فورية".\n• لا تضغط على الروابط مباشرة — افتح الموقع الرسمي بنفسك.\n\nتصفّح الأمثلة الواقعية في صفحة الشروحات والتصيد.', TRUE),

  ('malware_ransomware', 95, 'scams',
   'malware|virus|ransomware|trojan|apk|crack|pirated|attachment|pdf virus|infected',
   'فيروس|فايروس|فدية|رانسوموير|ملف خبيث|تهكير|كراك|مقرصن|مرفق|برمجية خبيثة|apk',
   E'🦠 Malware & Ransomware protection:\n• Never download cracked software, unknown APK files, or suspicious email attachments (.exe, .zip, macro-enabled .docm).\n• Keep Windows/Android/iOS and your browser updated to patch vulnerabilities.\n• Follow the 3-2-1 Backup rule (3 copies, 2 media types, 1 cloud/offline copy) so ransomware cannot destroy your thesis or assignments.\n• Scan suspicious files on VirusTotal before opening.',
   E'🦠 الحماية من الفيروسات وبرمجيات الفدية (Ransomware):\n• تجنب البرامج المقرصنة (الكراك)، ملفات APK المجهولة، والمرفقات المشبوهة (.exe، .zip).\n• حدّث نظام التشغيل والمتصفح باستمرار لسد الثغرات الأمنية.\n• طبّق قاعدة النسخ الاحتياطي 3-2-1 حتى لا تفقد أبحاثك ومشروع تخرجك.\n• افحص أي ملف تشك فيه عبر موقع VirusTotal قبل فتحه.', TRUE),

  ('social_media_privacy', 95, 'checklists',
   'instagram|whatsapp|facebook|snapchat|tiktok|social media|active sessions|privacy settings|hijack',
   'واتساب|انستغرام|إنستغرام|فيسبوك|سناب|تيك توك|تواصل اجتماعي|جلسات نشطة|تهكير حساب',
   E'📱 Securing your social media accounts:\n• Enable 2FA with an authenticator app on WhatsApp (Two-step PIN), Instagram, Facebook, and Snapchat.\n• Review "Linked Devices / Active Sessions" monthly and log out of unknown devices.\n• Restrict friends lists and personal details to reduce social engineering.\n• Never forward a 6-digit SMS code — even if a friend asks!',
   E'📱 حماية حسابات التواصل الاجتماعي:\n• فعّل التحقق بخطوتين في واتساب وإنستغرام وفيسبوك وسناب شات.\n• راجع "الأجهزة المرتبطة / الجلسات النشطة" شهرياً وسجّل خروج أي جهاز غريب.\n• قلّل ظهور معلوماتك الشخصية وقائمة الأصدقاء للعامة.\n• لا ترسل أي رمز SMS من 6 أرقام لأي شخص حتى لو بدا أنه صديقك!', TRUE),

  ('social_engineering', 90, 'scams',
   'social engineering|manipulation|impersonat|pretext|fake friend|boss scam',
   'هندسة اجتماعية|انتحال|تلاعب|احتيال نفسي|صديق مزيف|ينتحل',
   E'🎭 Social engineering targets people, not software:\n• Attackers build urgency, fear, greed (free prizes), or fake authority (pretending to be IT or a professor).\n• Always verify out-of-band: call the person or visit university IT in person before sharing info or money.\n• Remember: real IT staff will NEVER ask for your password or OTP code.',
   E'🎭 الهندسة الاجتماعية تستهدف البشر وليس الأجهزة:\n• يعتمد المهاجم على الاستعجال، الخوف، الطمع (جوائز/منح)، أو انتحال صفة الدعم الفني أو دكتور.\n• تحقّق دائماً من قناة ثانية: اتصل بالشخص صوتياً أو راجع الدعم الفني مباشرةً.\n• تذكّر: الدعم الفني الحقيقي لا يطلب كلمة مرورك أو رمز OTP أبداً.', TRUE),

  ('study_university_safety', 90, 'checklists',
   'zoom|teams|drive|onedrive|lms|moodle|assignment|study|student|exam|google docs',
   'دراسة|جامعة|زوم|تيمز|درايف|ون درايف|منصة|واجب|امتحان|مودل|طالب|بحث',
   E'🎓 Digital safety tips for university life:\n• Check Google Drive / OneDrive link permissions before submitting assignments (avoid "Anyone with link can edit").\n• Never share Zoom/Teams meeting links publicly to avoid interruptions.\n• Keep your academic email separate from entertainment or shopping sites.\n• Never paste passwords, IDs, or private records into public AI chatbots.',
   E'🎓 نصائح الأمان الرقمي للحياة الجامعية:\n• تحقق من صلاحيات مشاركة ملفات Google Drive / OneDrive قبل تسليم واجباتك.\n• لا تنشر روابط محاضرات Zoom / Teams للعامة.\n• افصل بريدك الجامعي عن مواقع التسوق والترفيه.\n• لا تلصق كلمات المرور أو الأرقام الوطنية أو بياناتك الحساسة في أدوات الذكاء الاصطناعي العامة.', TRUE),

  ('backup_theft', 85, 'checklists',
   'backup|lost phone|stolen|find my|encryption|bitlocker|device lost|screen lock',
   'نسخ احتياطي|فقدان الهاتف|سرقة|هاتف ضاع|تشفير|قفل الشاشة|find my',
   E'💾 Device loss & backup readiness:\n• Enable Find My iPhone / Google Find My Device before an emergency happens.\n• Use strong biometrics + 6-digit PIN (never 0000 or 1234) and enable auto-lock.\n• Turn on full-disk encryption (BitLocker on Windows, FileVault on Mac).\n• Keep automated cloud backups of your university projects.',
   E'💾 الاستعداد لفقدان الجهاز والنسخ الاحتياطي:\n• فعّل ميزة العثور على جهازي (Find My iPhone / Android) مسبقاً.\n• استخدم بصمة/وجه مع رمز PIN قوي (6 أرقام أو أكثر) وقفل تلقائي سريع.\n• فعّل تشفير القرص (BitLocker في ويندوز / FileVault في ماك).\n• احتفظ بنسخة احتياطية سحابية تلقائية لمشاريعك وأبحاثك الجامعية.', TRUE),

  ('owner_contact_help', 105, 'community',
   'contact owner|message owner|admin|approval|request owner|owner chat',
   'تواصل مع المالك|مراسلة المالك|الأونر|المالك|موافقة المالك|طلب تواصل|الأدمن',
   E'👑 How contacting the Site Owner works:\n• Direct messaging between ANY regular students via @username is open immediately with no approval!\n• ONLY contacting the Site Owner (@owner) requires sending a short Contact Request first.\n• Once the Owner approves your request, you get a one-time notification and the chat opens automatically in your Conversations Archive.',
   E'👑 آلية التواصل مع مالك الموقع (@owner):\n• المحادثة بين أي مستخدمين عاديين عبر @username مفتوحة فوراً بدون أي طلب أو موافقة!\n• فقط مراسلة المالك (@owner) تتطلب إرسال طلب تواصل قصير.\n• بمجرد موافقة المالك، يظهر لك إشعار لمرة واحدة وتُفتح المحادثة تلقائياً في أرشيف المحادثات.', TRUE),

  ('theme_lang_help', 85, 'hub',
   'dark mode|light mode|theme|language|arabic|english|rtl|ltr|change color',
   'الوضع الداكن|الوضع الفاتح|ثيم|تغيير اللغة|عربي|إنجليزي|اتجاه',
   '🎨 You can switch between Arabic (RTL), English (LTR), or Auto browser language — and between Light, Dark, or System Auto themes — using the top toolbar right below the portal title. Your choices are saved automatically!',
   '🎨 يمكنك التبديل بين العربية (RTL) والإنجليزية (LTR) والتلقائي — وكذلك بين الوضع الفاتح والداكن والتلقائي — من الشريط الموجود مباشرةً تحت عنوان البوابة، وتُحفظ اختياراتك تلقائياً!', TRUE),

  ('account_auth_help', 90, 'hub',
   'login|sign in|register|create account|otp|logout|locked|account',
   'تسجيل دخول|إنشاء حساب|حساب جديد|رمز التفعيل|تسجيل خروج|انقفل|حسابي',
   E'🔑 Account & login tips:\n• Register using a unique @username, valid email, and strong password (8+ chars, upper, lower, digit, symbol).\n• Activate your account with the 6-digit OTP code.\n• After 5 wrong password attempts, accounts lock temporarily for 15 minutes (brute-force protection).\n• Use "Sign Out" on any shared or lab computer.',
   E'🔑 مساعدة الحساب وتسجيل الدخول:\n• أنشئ حسابك باسم مستخدم فريد (@username) وكلمة مرور قوية (8+ أحرف مع كبير وصغير ورقم ورمز).\n• فعّل حسابك برمز التأكيد المكوّن من 6 أرقام (OTP).\n• بعد 5 محاولات دخول خاطئة يُقفل الحساب مؤقتاً 15 دقيقة للحماية.\n• اضغط "تسجيل الخروج" دائماً على أي جهاز مشترك.', TRUE),

  ('https_ssl_vpn', 85, 'scams',
   'https|http|ssl|tls|padlock|vpn|encryption|secure site',
   'https|تشفير|قفل|آمن|موقع آمن|vpn|شهادة',
   E'🔐 Understanding HTTPS & VPN:\n• HTTPS encrypts traffic between your browser and the site — always check the URL starts with https:// before logging in.\n• Remember: a padlock ONLY means the connection is encrypted, NOT that the site is honest! Still verify the domain name.\n• Use a reputable VPN on public Wi-Fi (avoid shady "100% free" VPNs that log or sell your data).',
   E'🔐 فهم HTTPS وVPN:\n• بروتوكول HTTPS يشفّر الاتصال بين متصفحك والموقع — تأكد دائماً من وجود https:// قبل إدخال أي بيانات.\n• تذكّر: علامة القفل تعني أن الاتصال مشفّر فقط، ولا تضمن أن الموقع رسمي! تحقّق دائماً من اسم النطاق.\n• استخدم VPN موثوقاً على الشبكات العامة وتجنب التطبيقات المجانية المشبوهة.', TRUE),

  ('about_team', 95, 'hub',
   'who made|team|project|graduation|university|supervisor|ghaith|leen|mahmoud',
   'مين عمل|الفريق|مشروع التخرج|الطلاب|المشرف|غيث|لين|محمود|الدكتور|أحمد الجراح',
   E'🎓 About this Graduation Project:\n• Title: Cybersecurity Awareness & Digital Protection Checklist Portal for University Students.\n• Department: Computer Science (2026/2027).\n• Team: Ghaith Ibrahim Al-Qurashi, Leen Ahmad Al-Zoghoul, Mahmoud Badr Al-Freihat.\n• Supervisor: Dr. Ahmed Al-Jarrah.\n• Stack: ASP.NET Core 8 Clean Architecture, Supabase PostgreSQL (27 RLS-protected tables), JWT + RBAC, and XSS-hardened bilingual UI.',
   E'🎓 عن مشروع التخرج:\n• العنوان: بوابة التوعية بالأمن السيبراني وقوائم الحماية الرقمية لطلبة الجامعات.\n• القسم: علوم الحاسوب (2026/2027).\n• الفريق: غيث إبراهيم القرشي، لين أحمد الزغول، محمود بدر الفريحات.\n• إشراف: د. أحمد الجراح.\n• التقنيات: ASP.NET Core 8 Clean Architecture + Supabase PostgreSQL (27 جدولاً محمياً بـ RLS) + JWT وRBAC + واجهة ثنائية اللغة محمية ضد XSS.', TRUE),

  ('quiz_help', 80, 'quiz',
   'quiz|test|score|exam|evaluate|questions',
   'اختبار|تقييم|نتيجة|أسئلة|امتحان|درجة',
   '📝 Open the Final Quiz Page to test yourself on 5 real-world scenarios! Grading happens securely on the server (answers are never sent to the browser beforehand), and you get clear explanations after submitting. Switching Arabic/English preserves your answers!',
   '📝 افتح صفحة الاختبار التقييمي السريع لاختبار معرفتك في 5 سيناريوهات عملية! التصحيح يتم على السيرفر مباشرةً مع شرح مفصل لكل إجابة، وعند تبديل اللغة تبقى إجاباتك ونتيجتك محفوظة.', TRUE)
ON CONFLICT (intent_key) DO UPDATE SET
  priority     = EXCLUDED.priority,
  related_page = EXCLUDED.related_page,
  keywords_en  = EXCLUDED.keywords_en,
  keywords_ar  = EXCLUDED.keywords_ar,
  answer_en    = EXCLUDED.answer_en,
  answer_ar    = EXCLUDED.answer_ar,
  is_active    = TRUE,
  updated_at   = NOW();

SELECT count(*) AS total_ai_intents FROM public.ai_knowledge_entries WHERE is_active = TRUE;
