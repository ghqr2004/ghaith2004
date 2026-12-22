-- ============================================================================
-- CyberPortal Supabase Hardening & Idempotent Bilingual Seed (Phase 1.5)
-- 1) Enables Row Level Security (RLS) on ALL 26 tables in schema `public`
--    (locks down direct PostgREST/anon access since ASP.NET Core handles auth).
-- 2) Seeds Roles, Permissions, Checklists, Scams/FAQs, Quiz, AI KB & Settings.
-- Safe to run multiple times (idempotent via ON CONFLICT DO NOTHING).
-- ============================================================================

-- 1. ENABLE RLS ON ALL 26 TABLES (Defense in Depth)
ALTER TABLE public.users                     ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.roles                     ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.permissions               ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.user_roles                ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.role_permissions          ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.refresh_tokens            ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.otp_codes                 ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.checklist_categories      ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.checklist_items           ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.user_checklist_progress   ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.scam_categories           ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.scam_articles             ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.quizzes                   ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.quiz_questions            ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.quiz_options              ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.quiz_attempts             ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.quiz_attempt_answers      ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.conversations             ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.conversation_participants ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.messages                  ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.password_audit_stats      ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.ai_knowledge_entries      ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.ai_sessions               ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.ai_messages               ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.audit_logs                ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.system_settings           ENABLE ROW LEVEL SECURITY;

-- Optional extra defense: revoke Data API roles so tables are backend-only.
REVOKE ALL ON ALL TABLES IN SCHEMA public FROM anon, authenticated;

-- 2. SEED ROLES (3)
INSERT INTO public.roles (name, display_name_en, display_name_ar, description)
VALUES
  ('SuperAdmin', 'Site Owner',  'مالك الموقع', 'Full administrative and governance access.'),
  ('Moderator',  'Moderator',   'مشرف محتوى',  'Can manage educational checklists, phishing guides, quizzes, and AI knowledge.'),
  ('Student',    'Student',     'طالب',        'Standard portal member with personal progress, quizzes, chat, and AI.')
ON CONFLICT (name) DO NOTHING;

-- 3. SEED PERMISSIONS (12)
INSERT INTO public.permissions (code, module, description)
VALUES
  ('users.read',                   'Users',      'View registered users directory'),
  ('users.manage',                 'Users',      'Activate or deactivate user accounts'),
  ('roles.manage',                 'RBAC',       'Assign or revoke roles on user accounts'),
  ('checklists.write',             'Checklists', 'Create, update, or disable checklist items'),
  ('scams.write',                  'Scams',      'Create, update, or delete phishing guides and FAQs'),
  ('quizzes.write',                'Quizzes',    'Create, update, or delete quiz questions and options'),
  ('ai.knowledge.write',           'AI',         'Manage AI assistant knowledge base entries'),
  ('conversations.monitor',        'Chat',       'View all site conversations for moderation (audited)'),
  ('conversations.reply_as_admin', 'Chat',       'Reply inside conversations as site owner'),
  ('audit.read',                   'Governance', 'View security audit logs'),
  ('dashboard.stats.read',         'Governance', 'View aggregated portal analytics'),
  ('db.export',                    'Governance', 'Export safe database snapshots in JSON')
ON CONFLICT (code) DO NOTHING;

-- 4. ROLE -> PERMISSION MAPPINGS
INSERT INTO public.role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM public.roles r
CROSS JOIN public.permissions p
WHERE r.name = 'SuperAdmin'
ON CONFLICT DO NOTHING;

INSERT INTO public.role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM public.roles r
JOIN public.permissions p ON p.code IN (
  'checklists.write',
  'scams.write',
  'quizzes.write',
  'ai.knowledge.write',
  'dashboard.stats.read'
)
WHERE r.name = 'Moderator'
ON CONFLICT DO NOTHING;

-- 5. SEED CHECKLIST CATEGORIES (3) & ITEMS (11)
INSERT INTO public.checklist_categories (slug, title_en, title_ar, tab_label_en, tab_label_ar, page_number, sort_order)
VALUES
  ('university-email',
   '1. University Email & Academic Student Portal Security',
   '1. أمان البريد الجامعي والبوابة الأكاديمية',
   'Page 1: Email & Account Security',
   'صفحة 1: البريد والحسابات الجامعية', 1, 1),
  ('smartphone-wifi',
   '2. Smartphone Security & Network Connectivity',
   '2. أمان الهاتف الذكي والاتصال بالشبكات',
   'Page 2: Smartphone & Wi-Fi',
   'صفحة 2: الهاتف الذكي والواي فاي', 2, 2),
  ('social-media',
   '3. Social Media Privacy & Account Protection',
   '3. خصوصية وحماية حسابات التواصل الاجتماعي',
   'Page 3: Social Media Privacy',
   'صفحة 3: خصوصية التواصل الاجتماعي', 3, 3)
ON CONFLICT (slug) DO NOTHING;

INSERT INTO public.checklist_items (category_id, code, title_en, title_ar, desc_en, desc_ar, severity_weight, sort_order)
SELECT c.id, v.code, v.title_en, v.title_ar, v.desc_en, v.desc_ar, v.weight, v.sort_order
FROM (VALUES
  ('university-email', 'chk_uni_1', 3, 1,
   'Enable Two-Factor Authentication (2FA / MFA) on University Email',
   'تفعيل المصادقة الثنائية (2FA / MFA) على البريد الجامعي',
   'Link your login to an authenticator app or phone number to prevent account compromise even if your password is leaked.',
   'اربط حسابك بتطبيق مصادقة أو رقم هاتف لمنع اختراق الحساب حتى لو تسرّبت كلمة المرور.'),
  ('university-email', 'chk_uni_2', 3, 2,
   'Use a Unique Password Different from Personal Accounts',
   'استخدام كلمة مرور فريدة مختلفة عن الحسابات الشخصية',
   'Never reuse your university email password on Facebook, Instagram, or entertainment websites.',
   'لا تُعد استخدام كلمة مرور البريد الجامعي في فيسبوك أو إنستغرام أو المواقع الترفيهية.'),
  ('university-email', 'chk_uni_3', 2, 3,
   'Log Out from Campus Computer Labs and Shared Devices',
   'تسجيل الخروج من مختبرات الجامعة والأجهزة المشتركة',
   'Always make sure to sign out and never save credentials in public browsers inside university facilities.',
   'تأكد دائماً من تسجيل الخروج وعدم حفظ بيانات الدخول في متصفحات الأجهزة العامة.'),
  ('university-email', 'chk_uni_4', 2, 4,
   'Verify the Official Academic Portal URL Before Logging In',
   'التحقق من رابط البوابة الأكاديمية الرسمي قبل تسجيل الدخول',
   'Bookmark the official university link and verify the .edu.jo domain to avoid cloned phishing pages.',
   'احفظ رابط الجامعة الرسمي وتأكد من النطاق .edu.jo لتجنب صفحات التصيد المقلدة.'),
  ('smartphone-wifi', 'chk_phone_1', 2, 1,
   'Lock Your Smartphone with Biometrics (Fingerprint/Face) or a Strong PIN',
   'قفل الهاتف بالبصمة أو الوجه أو رمز PIN قوي',
   'Prevent unauthorized access to your data and messages in case your device is lost or stolen on campus.',
   'منع الوصول غير المصرح به لبياناتك ورسائلك في حال فقدان الجهاز أو سرقته داخل الحرم الجامعي.'),
  ('smartphone-wifi', 'chk_phone_2', 2, 2,
   'Update Operating System and Apps Regularly',
   'تحديث نظام التشغيل والتطبيقات بشكل دوري',
   'Install official security updates to patch software vulnerabilities on Android or iOS.',
   'تثبيت التحديثات الأمنية الرسمية لسد الثغرات البرمجية في أندرويد أو iOS.'),
  ('smartphone-wifi', 'chk_phone_3', 3, 3,
   'Disable Auto-Connect to Public Wi-Fi Networks',
   'إيقاف الاتصال التلقائي بشبكات الواي فاي العامة',
   'Turn off automatic Wi-Fi connections to avoid falling into rogue or unencrypted hotspots in public places.',
   'عطّل الاتصال التلقائي لتجنب الوقوع في شبكات مزيفة أو غير مشفرة في الأماكن العامة.'),
  ('smartphone-wifi', 'chk_phone_4', 1, 4,
   'Review App Permissions and Revoke Unnecessary Access',
   'مراجعة صلاحيات التطبيقات وإلغاء غير الضروري',
   'Prevent regular apps from having unjustified access to your camera, microphone, and location history.',
   'امنَع التطبيقات العادية من الوصول غير المبرر للكاميرا والميكروفون والموقع الجغرافي.'),
  ('social-media', 'chk_soc_1', 3, 1,
   'Never Share Verification Codes (OTP) or Screenshots with Anyone',
   'عدم مشاركة رموز التحقق (OTP) أو لقطات الشاشة مع أي شخص',
   'Codes received via SMS or email are strictly confidential and must never be shared under the pretext of contests or voting.',
   'الرموز الواردة عبر الرسائل أو البريد سرية للغاية ويجب عدم مشاركتها بحجة المسابقات أو التصويت.'),
  ('social-media', 'chk_soc_2', 1, 2,
   'Restrict Public Visibility of Posts and Friends List',
   'تقييد ظهور المنشورات وقائمة الأصدقاء للعامة',
   'Limit access to your personal information to close acquaintances to reduce social engineering risks.',
   'اجعل معلوماتك الشخصية متاحة للمعارف فقط لتقليل مخاطر الهندسة الاجتماعية.'),
  ('social-media', 'chk_soc_3', 2, 3,
   'Review Active Sessions and Logged-in Devices Periodically',
   'مراجعة الجلسات النشطة والأجهزة المسجلة دورياً',
   'Check security settings in WhatsApp, Facebook, and Instagram, and terminate any unrecognized or old active sessions.',
   'افحص إعدادات الأمان في واتساب وفيسبوك وإنستغرام وأنهِ أي جلسة غير معروفة.')
) AS v(slug, code, weight, sort_order, title_en, title_ar, desc_en, desc_ar)
JOIN public.checklist_categories c ON c.slug = v.slug
ON CONFLICT (code) DO NOTHING;

-- 6. SEED SCAM CATEGORIES (5) & ARTICLES (6)
INSERT INTO public.scam_categories (slug, name_en, name_ar, sort_order)
VALUES
  ('university_email', 'University Email',      'البريد الجامعي',     1),
  ('scholarships',     'Scholarships & Grants', 'المنح والمساعدات',   2),
  ('wifi',             'Wi-Fi Networks',        'شبكات الواي فاي',    3),
  ('social',           'Social Accounts',       'التواصل الاجتماعي',  4),
  ('faq',              'FAQs',                  'أسئلة شائعة',        5)
ON CONFLICT (slug) DO NOTHING;

INSERT INTO public.scam_articles (category_id, tag_en, tag_ar, title_en, title_ar, desc_en, desc_ar, tip_en, tip_ar, severity, is_published)
SELECT c.id, v.tag_en, v.tag_ar, v.title_en, v.title_ar, v.desc_en, v.desc_ar, v.tip_en, v.tip_ar, v.severity, TRUE
FROM (VALUES
  ('university_email', 'University Email', 'البريد الجامعي', 'High',
   'Fake Account Suspension Alert', 'تنبيه مزيف بإغلاق الحساب الجامعي',
   'An urgent email claiming your university mailbox will be deleted in 24 hours unless you click a link and re-enter your password.',
   'رسالة عاجلة تدّعي أن بريدك الجامعي سيُحذف خلال 24 ساعة ما لم تضغط على رابط وتعيد إدخال كلمة المرور.',
   'Always verify the sender domain (.edu.jo) and navigate directly to the official portal instead of clicking email links.',
   'تحقق دائماً من نطاق المرسل (.edu.jo) وافتح البوابة الرسمية بنفسك دون الضغط على الروابط المرفقة.'),
  ('scholarships', 'Scholarships & Grants', 'المنح والمساعدات', 'High',
   'Urgent Scholarship Registration Fee', 'رسالة منحة دراسية مقابل رسوم تسجيل',
   'A message offering an instant student grant that asks for a small processing fee or bank card verification.',
   'إعلان يعد بمنحة فورية للطلبة ويطلب دفع رسوم بسيطة أو إدخال بيانات البطاقة البنكية لتأكيد الأهلية.',
   'Legitimate university scholarships never ask for payment, card PINs, or OTP codes to register.',
   'المنح الجامعية الرسمية لا تطلب أبداً رسوماً عبر روابط مجهولة أو رموز تحقق بنكية.'),
  ('wifi', 'Wi-Fi Networks', 'شبكات الواي فاي', 'High',
   'Evil Twin Free Campus Wi-Fi', 'شبكة واي فاي مجانية مزيفة (Evil Twin)',
   'An attacker creates a fake open hotspot named "Free_University_WiFi" to intercept login credentials and traffic.',
   'ينشئ المهاجم شبكة مفتوحة باسم مشابه لشبكة الجامعة لاعتراض كلمات المرور وحركة البيانات.',
   'Disable Wi-Fi auto-connect, avoid banking or portal logins on open networks, and verify official SSIDs.',
   'أوقف الاتصال التلقائي بالواي فاي، وتجنب تسجيل الدخول لحساباتك الحساسة عبر الشبكات المفتوحة.'),
  ('social', 'Social Accounts', 'التواصل الاجتماعي', 'High',
   'Friend Asking for 6-Digit Verification Code', 'صديق يطلب رمز التحقق المكوّن من 6 أرقام',
   'A hijacked friend account asks you to forward an SMS code "sent by mistake" to help them recover their account.',
   'حساب صديق مخترق يطلب منك إرسال رمز وصلك برسالة SMS بحجة أنه وصل بالخطأ لمساعدته في استعادة حسابه.',
   'Never share OTP or verification codes with anyone—even close friends. Call them directly to verify.',
   'لا تشارك أي رمز تحقق (OTP) مع أي شخص مهما كانت قرابته، وتأكد بالاتصال به صوتياً.'),
  ('faq', 'FAQ', 'سؤال شائع', 'Medium',
   'What Should I Do If I Clicked a Phishing Link?', 'ماذا أفعل إذا ضغطت على رابط تصيد وأدخلت بياناتي؟',
   'If you entered your password on a suspicious page, act within minutes to limit damage.',
   'إذا أدخلت كلمة مرورك في صفحة مشبوهة، التصرف السريع خلال دقائق يقلل الضرر بشكل كبير.',
   'Change your password immediately, enable 2FA, terminate active sessions, and notify your university IT helpdesk.',
   'غيّر كلمة المرور فوراً، فعّل المصادقة الثنائية (2FA)، أنهِ الجلسات النشطة، وأبلغ الدعم الفني في الجامعة.'),
  ('faq', 'FAQ', 'سؤال شائع', 'Low',
   'Why Is 2FA (Two-Factor Authentication) Essential?', 'لماذا تُعد المصادقة الثنائية (2FA) ضرورية جداً؟',
   'Passwords alone can be leaked in breaches or guessed via phishing campaigns.',
   'كلمات المرور وحدها قد تتسرب من مواقع أخرى أو تُسرق عبر هجمات التصيد.',
   'Using an authenticator app adds a rotating second layer so attackers cannot sign in even with your password.',
   'تطبيق المصادقة يضيف طبقة حماية ثانية متغيرة تمنع المخترق من الدخول حتى لو عرف كلمة مرورك.')
) AS v(slug, tag_en, tag_ar, severity, title_en, title_ar, desc_en, desc_ar, tip_en, tip_ar)
JOIN public.scam_categories c ON c.slug = v.slug
WHERE NOT EXISTS (
  SELECT 1 FROM public.scam_articles a WHERE a.title_en = v.title_en
);

-- 7. SEED QUIZ (1), QUESTIONS (5) & OPTIONS (15)
INSERT INTO public.quizzes (slug, title_en, title_ar, desc_en, desc_ar, is_active, passing_score_percent)
VALUES (
  'cyber-awareness-v1',
  'Quick Security Awareness Quiz (5 Questions)',
  'اختبار الوعي الأمني السريع (5 أسئلة)',
  'Test your ability to spot phishing attempts and get an instant evaluation of your cybersecurity knowledge.',
  'اختبر قدرتك على اكتشاف محاولات التصيد واحصل على تقييم فوري لمعرفتك بالأمن السيبراني.',
  TRUE, 60
)
ON CONFLICT (slug) DO NOTHING;

DO $$
DECLARE
  v_quiz_id UUID;
  v_q_id    UUID;
BEGIN
  SELECT id INTO v_quiz_id FROM public.quizzes WHERE slug = 'cyber-awareness-v1';

  IF NOT EXISTS (SELECT 1 FROM public.quiz_questions WHERE quiz_id = v_quiz_id) THEN
    INSERT INTO public.quiz_questions (quiz_id, question_en, question_ar, explanation_en, explanation_ar, sort_order)
    VALUES (
      v_quiz_id,
      'You receive an email from "admin@uni-security-update.xyz" demanding you reset your password within 1 hour. What should you do?',
      'وصلك بريد من "admin@uni-security-update.xyz" يطلب تحديث كلمة مرورك خلال ساعة وإلا سيُغلق حسابك. ما التصرف الصحيح؟',
      'Suspicious non-official domains and artificial urgency are classic signs of phishing.',
      'النطاقات غير الرسمية والاستعجال المصطنع من أبرز علامات رسائل التصيد.', 1
    ) RETURNING id INTO v_q_id;
    INSERT INTO public.quiz_options (question_id, option_en, option_ar, is_correct, sort_order) VALUES
      (v_q_id, 'Click the link quickly so your account is not locked', 'الضغط على الرابط بسرعة لحماية الحساب', FALSE, 1),
      (v_q_id, 'Ignore the link and check the official university portal directly', 'تجاهل الرابط والتحقق من البوابة الجامعية الرسمية مباشرة', TRUE, 2),
      (v_q_id, 'Reply with your student ID and password', 'الرد على الرسالة برقمك الجامعي وكلمة المرور', FALSE, 3);

    INSERT INTO public.quiz_questions (quiz_id, question_en, question_ar, explanation_en, explanation_ar, sort_order)
    VALUES (
      v_quiz_id,
      'Which password offers the strongest protection against brute-force attacks?',
      'أي كلمة مرور توفر أقوى حماية ضد هجمات التخمين؟',
      'Long passwords (12+ chars) combining random upper/lowercase letters, digits, and symbols maximize entropy.',
      'كلمات المرور الطويلة (12 خانة فأكثر) التي تمزج بين الأحرف الكبيرة والصغيرة والأرقام والرموز ترفع الإنتروبيا بشكل كبير.', 2
    ) RETURNING id INTO v_q_id;
    INSERT INTO public.quiz_options (question_id, option_en, option_ar, is_correct, sort_order) VALUES
      (v_q_id, 'Ahmad2004', 'Ahmad2004', FALSE, 1),
      (v_q_id, '123456789012', '123456789012', FALSE, 2),
      (v_q_id, 'T9#mK2!vL8@pQ4$x', 'T9#mK2!vL8@pQ4$x', TRUE, 3);

    INSERT INTO public.quiz_questions (quiz_id, question_en, question_ar, explanation_en, explanation_ar, sort_order)
    VALUES (
      v_quiz_id,
      'A classmate messages you on WhatsApp asking for a 6-digit SMS code that just arrived on your phone. What is happening?',
      'زميل يراسلك على واتساب ويطلب رمزاً من 6 أرقام وصلك للتو عبر SMS. ماذا يحدث؟',
      'One-Time Passwords (OTP) are strictly private and are used by attackers to hijack accounts.',
      'رموز التحقق (OTP) سرية للغاية ويستخدمها المهاجمون للاستيلاء على الحسابات.', 3
    ) RETURNING id INTO v_q_id;
    INSERT INTO public.quiz_options (question_id, option_en, option_ar, is_correct, sort_order) VALUES
      (v_q_id, 'An account takeover attempt—never share OTP codes', 'محاولة اختراق لحسابك — لا تشارك رموز التحقق أبداً', TRUE, 1),
      (v_q_id, 'A normal WhatsApp backup feature', 'ميزة طبيعية للنسخ الاحتياطي في واتساب', FALSE, 2),
      (v_q_id, 'A harmless university attendance verification', 'تحقق عادي من الحضور الجامعي', FALSE, 3);

    INSERT INTO public.quiz_questions (quiz_id, question_en, question_ar, explanation_en, explanation_ar, sort_order)
    VALUES (
      v_quiz_id,
      'What is the safest habit when using a computer in a university lab?',
      'ما هي العادة الأكثر أماناً عند استخدام جهاز في مختبر الجامعة؟',
      'Always sign out and avoid saving credentials on shared or public computers.',
      'يجب دائماً تسجيل الخروج وعدم حفظ بيانات الدخول على الأجهزة المشتركة.', 4
    ) RETURNING id INTO v_q_id;
    INSERT INTO public.quiz_options (question_id, option_en, option_ar, is_correct, sort_order) VALUES
      (v_q_id, 'Save your password in Chrome for next time', 'حفظ كلمة المرور في المتصفح للمرة القادمة', FALSE, 1),
      (v_q_id, 'Use private browsing, sign out completely, and close the browser', 'استخدام التصفح المتخفي وتسجيل الخروج الكامل وإغلاق المتصفح', TRUE, 2),
      (v_q_id, 'Leave your email open if you are coming back in 10 minutes', 'ترك البريد مفتوحاً إذا كنت ستعود خلال 10 دقائق', FALSE, 3);

    INSERT INTO public.quiz_questions (quiz_id, question_en, question_ar, explanation_en, explanation_ar, sort_order)
    VALUES (
      v_quiz_id,
      'Why should you disable automatic Wi-Fi connection on your smartphone?',
      'لماذا يُنصح بإيقاف الاتصال التلقائي بشبكات الواي فاي على هاتفك؟',
      'Auto-connect can link your device to malicious Evil Twin hotspots without your awareness.',
      'الاتصال التلقائي قد يربط جهازك بشبكات مزيفة (Evil Twin) دون علمك.', 5
    ) RETURNING id INTO v_q_id;
    INSERT INTO public.quiz_options (question_id, option_en, option_ar, is_correct, sort_order) VALUES
      (v_q_id, 'To increase screen brightness', 'لزيادة سطوع الشاشة', FALSE, 1),
      (v_q_id, 'To delete old photos faster', 'لحذف الصور القديمة بشكل أسرع', FALSE, 2),
      (v_q_id, 'To prevent joining rogue or unencrypted public hotspots automatically', 'لمنع الاتصال التلقائي بشبكات عامة مزيفة أو غير مشفرة', TRUE, 3);
  END IF;
END $$;

-- 8. SEED AI KNOWLEDGE ENTRIES (8)
INSERT INTO public.ai_knowledge_entries (intent_key, priority, related_page, keywords_en, keywords_ar, answer_en, answer_ar)
VALUES
  ('strong_password', 100, 'password-analyzer',
   'password|pass|entropy|brute force|strong|passphrase',
   'كلمة مرور|كلمة سر|باسورد|إنتروبيا|قوية|تخمين',
   'For a strong password, use at least 12–16 characters mixing uppercase, lowercase, digits, and symbols (or a random passphrase), and never reuse it across sites. Test it locally in the Password Analyzer page—your raw password never leaves your browser.',
   'لإنشاء كلمة مرور قوية، استخدم 12 إلى 16 خانة على الأقل مع مزيج من الأحرف الكبيرة والصغيرة والأرقام والرموز، وتجنب إعادة استخدامها. اختبرها محلياً في صفحة فاحص كلمات المرور دون إرسالها للخادم.'),
  ('phishing', 100, 'scams',
   'phish|scam|fake link|suspicious email|scholarship scam',
   'تصيد|احتيال|رابط مزيف|رسالة مشبوهة|منحة مزيفة',
   'To spot phishing: inspect the exact sender domain (e.g., .edu.jo), distrust urgent account-suspension threats, never pay scholarship fees via links, and always navigate directly to the official portal. Explore all 6 examples in the Tutorials Page.',
   'لكشف التصيد: افحص نطاق المرسل الرسمي (مثل .edu.jo)، احذر من رسائل الاستعجال والتهديد بإغلاق الحساب، ولا تدفع رسوم منح عبر روابط خارجية. راجع صفحة الشروحات والتصيد لمزيد من الأمثلة.'),
  ('two_factor_auth', 95, 'checklists',
   '2fa|mfa|otp|authenticator|two factor|verification code',
   'مصادقة ثنائية|تحقق ثنائي|رمز تحقق|otp|2fa',
   'Two-Factor Authentication (2FA) blocks attackers even if your password leaks. Prefer an authenticator app (TOTP) over SMS, and never share 6-digit OTP codes or screenshots with anyone—even friends.',
   'المصادقة الثنائية (2FA) تحمي حسابك حتى لو تسرّبت كلمة مرورك. يُفضّل استخدام تطبيق مصادقة بدلاً من SMS، ولا تشارك رموز OTP مع أي شخص إطلاقاً.'),
  ('public_wifi', 90, 'checklists',
   'wifi|wi-fi|hotspot|evil twin|public network|vpn',
   'واي فاي|شبكة عامة|مفتوحة|evil twin|vpn',
   'On public Wi-Fi: disable auto-connect to avoid Evil Twin rogue hotspots, avoid banking or academic portal logins on open networks, and use a trusted VPN when needed.',
   'على شبكات الواي فاي العامة: أوقف الاتصال التلقائي لتجنب الشبكات المزيفة (Evil Twin)، وتجنب تسجيل الدخول للحسابات البنكية أو الجامعية، واستخدم VPN موثوقاً.'),
  ('campus_labs', 85, 'checklists',
   'lab|shared computer|university pc|logout|incognito|private browsing',
   'مختبر|جهاز مشترك|كمبيوتر الجامعة|تسجيل خروج|تصفح متخفي',
   'On shared campus computers: always use Private/Incognito mode, never save passwords in the browser, sign out completely from all accounts, and close the browser window when finished.',
   'على أجهزة مختبرات الجامعة: استخدم التصفح المتخفي دائماً، لا تحفظ كلمات المرور في المتصفح، وسجّل الخروج الكامل ثم أغلق النافذة عند الانتهاء.'),
  ('clicked_phishing', 95, 'scams',
   'clicked link|hacked|compromised|entered password|stolen account',
   'ضغطت رابط|مخترق|أدخلت كلمة المرور|سرقة حساب|تهكير',
   'If you clicked a phishing link and entered credentials: 1) Change your password immediately, 2) Enable 2FA, 3) Sign out of all active sessions, 4) Scan your device and alert university IT support.',
   'إذا ضغطت على رابط تصيد وأدخلت بياناتك: 1) غيّر كلمة المرور فوراً، 2) فعّل المصادقة الثنائية (2FA)، 3) أنهِ جميع الجلسات النشطة، 4) أبلغ الدعم الفني في الجامعة.'),
  ('portal_guide', 80, 'hub',
   'how to use|portal|pages|website|features|guide|help|site',
   'كيف أستخدم|صفحات الموقع|دليل الموقع|مميزات|مساعدة|البوابة',
   'This portal has 6 modules: (1) Password Analyzer (100% local zero-knowledge check), (2) 3-page Security Checklists with saved progress, (3) Phishing Tutorials & FAQs, (4) 5-question Self-Quiz, (5) Private Direct Chat via @username, and (6) this Cyber AI Assistant.',
   'تضم البوابة 6 أقسام: (1) فاحص كلمات المرور محلياً 100%، (2) قوائم الحماية (3 صفحات) مع حفظ التقدم، (3) شروحات التصيد والأسئلة الشائعة، (4) الاختبار التقييمي السريع، (5) المحادثة الخاصة عبر @username، و(6) المساعد الذكي.'),
  ('direct_chat_help', 75, 'community',
   'chat|message|username|@username|contact|peer',
   'محادثة|رسالة|اسم مستخدم|دردشة|تواصل',
   'Open the Direct Chat (@username) page, enter a registered user''s @username, and start a private conversation. You can also share your verified checklist completion score with one click.',
   'افتح صفحة المحادثة المباشرة (@username)، وأدخل اسم مستخدم مسجل لبدء محادثة خاصة، ويمكنك مشاركة نسبة إنجاز قوائم الحماية بضغطة زر.')
ON CONFLICT (intent_key) DO NOTHING;

-- 9. SEED SYSTEM SETTINGS (3)
INSERT INTO public.system_settings (key, value_json)
VALUES
  ('portal.version',               '"1.0.0"'::jsonb),
  ('auth.demoOtpEnabled',          'true'::jsonb),
  ('password.zeroKnowledgeMode',   'true'::jsonb)
ON CONFLICT (key) DO NOTHING;

-- 10. VERIFICATION SUMMARY
SELECT 'roles' AS tbl, count(*) AS cnt FROM public.roles
UNION ALL SELECT 'permissions',          count(*) FROM public.permissions
UNION ALL SELECT 'role_permissions',     count(*) FROM public.role_permissions
UNION ALL SELECT 'checklist_categories', count(*) FROM public.checklist_categories
UNION ALL SELECT 'checklist_items',      count(*) FROM public.checklist_items
UNION ALL SELECT 'scam_categories',      count(*) FROM public.scam_categories
UNION ALL SELECT 'scam_articles',        count(*) FROM public.scam_articles
UNION ALL SELECT 'quizzes',              count(*) FROM public.quizzes
UNION ALL SELECT 'quiz_questions',       count(*) FROM public.quiz_questions
UNION ALL SELECT 'quiz_options',         count(*) FROM public.quiz_options
UNION ALL SELECT 'ai_knowledge_entries', count(*) FROM public.ai_knowledge_entries
UNION ALL SELECT 'system_settings',      count(*) FROM public.system_settings
UNION ALL SELECT 'rls_enabled_tables',   count(*) FROM pg_tables WHERE schemaname = 'public' AND rowsecurity = TRUE
ORDER BY tbl;
