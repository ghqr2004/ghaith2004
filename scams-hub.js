/* ============================================================================
   Phishing-Only Tutorials & Email Detection Hub
   - 100% focused on Phishing (التصيد الإلكتروني فقط)
   - Includes: 5-step Email Phishing Lifecycle, Side-by-Side Real vs Fake Email,
     7-Point Email Verification Table & 8 Realistic Phishing Examples
   - Strictly XSS-escaped, bilingual (Arabic RTL / English LTR), instant load
   ============================================================================ */
window.PortalScamsHub = (function () {
  var activeCategory = 'all';
  var searchQuery = '';

  var LIFECYCLE_STEPS = [
    {
      num: '1', icon: '🎭',
      titleAr: 'الاستطلاع وتزوير المرسل',
      titleEn: 'Recon & Sender Spoofing',
      descAr: 'يجمع المهاجم إيميلك من موقع عام أو تسريب، ويزوّر اسم المرسل (From) ليبدو كأنه الجامعة أو Google أو شركة شحن.',
      descEn: 'The attacker finds your email and spoofs the display name ("From") to look like your university, Google, or a courier.'
    },
    {
      num: '2', icon: '📨',
      titleAr: 'إرسال الإيميل (جماعي أو موجّه)',
      titleEn: 'Email Delivery',
      descAr: 'يُرسل الإيميل لآلاف الطلاب (Phishing) أو يُخصَّص باسمك وقسمك الدراسي (Spear Phishing) ليبدو حقيقياً ومقنعاً.',
      descEn: 'Sent to thousands of students (Phishing) or tailored with your name & major (Spear Phishing) to appear legitimate.'
    },
    {
      num: '3', icon: '⚡',
      titleAr: 'الطُعم والضغط النفسي',
      titleEn: 'Psychological Trigger',
      descAr: 'يستخدم الخوف والاستعجال ("سيُغلق حسابك خلال ساعتين!") أو الطمع ("منحة فورية!") حتى تضغط بدون تفكير.',
      descEn: 'Uses urgency/fear ("account closes in 2 hours!") or greed ("instant grant!") to make you click before thinking.'
    },
    {
      num: '4', icon: '🪝',
      titleAr: 'الرابط المزيّف أو المرفق الخبيث',
      titleEn: 'Fake Link or Malicious File',
      descAr: 'الرابط يقود لصفحة دخول مقلّدة (مثل g00gle-login.con أو rnicrosoft.com) أو مرفق خطير مثل .pdf.exe.',
      descEn: 'Links lead to a cloned login page (like g00gle-login.con or rnicrosoft.com) or a dangerous file like .pdf.exe.'
    },
    {
      num: '5', icon: '💸',
      titleAr: 'سرقة البيانات والاستغلال',
      titleEn: 'Credential Theft & Takeover',
      descAr: 'بمجرد إدخال كلمة مرورك أو رمز OTP أو البطاقة، يسيطر المهاجم على حسابك أو ينشر التصيد لزملائك باسمك!',
      descEn: 'Once you enter your password, OTP, or card, the attacker hijacks your account or phishes your classmates as you!'
    }
  ];

  var CHECKLIST_ROWS = [
    {
      itemAr: 'عنوان المرسل (From)',
      itemEn: 'Sender Address (From)',
      fakeAr: 'نطاق مقلّد أو مجاني مثل @ju-verify.xyz أو @gmail.com',
      fakeEn: 'Lookalike or free domain like @ju-verify.xyz or @gmail.com',
      realAr: 'نطاق رسمي مطابق مثل @ju.edu.jo أو @google.com',
      realEn: 'Exact official domain like @ju.edu.jo or @google.com'
    },
    {
      itemAr: 'عنوان الرد (Reply-To)',
      itemEn: 'Reply-To Header',
      fakeAr: 'مختلف عن المرسل (مثلاً يحوّل الرد لإيميل شخصي غريب)',
      fakeEn: 'Different from From (redirects replies to an unknown mailbox)',
      realAr: 'نفس النطاق الرسمي للمؤسسة',
      realEn: 'Matches the organization\'s official domain'
    },
    {
      itemAr: 'الرابط الحقيقي (عند التمرير)',
      itemEn: 'Actual Link (On Hover)',
      fakeAr: 'يخفي موقعاً مختلفاً أو فيه @ أو حروف روسية أو خطأ إملائي',
      fakeEn: 'Points elsewhere, uses @, Cyrillic lookalikes, or typos',
      realAr: 'يفتح مباشرة النطاق الرسمي (https://) بدون تضليل',
      realEn: 'Points directly to the official https:// domain'
    },
    {
      itemAr: 'نبرة الرسالة والوقت',
      itemEn: 'Tone & Urgency',
      fakeAr: 'تهديد فوري ("خلال 24 ساعة!" / "تم تعليق حسابك الآن!")',
      fakeEn: 'Threats & panic ("within 24 hours!" / "suspended now!")',
      realAr: 'نبرة هادئة ومهنية ووقت معقول للتصرف',
      realEn: 'Calm, professional tone with reasonable notice'
    },
    {
      itemAr: 'التحية والأخطاء اللغوية',
      itemEn: 'Greeting & Spelling',
      fakeAr: 'تحية عامة ("عزيزي المستخدم") + أخطاء إملائية وركاكة',
      fakeEn: 'Generic ("Dear User") + awkward grammar/spelling mistakes',
      realAr: 'اسمك الكامل عادةً + لغة رسمية سليمة ومنظمة',
      realEn: 'Usually your full name + clean, polished writing'
    },
    {
      itemAr: 'المرفقات (Attachments)',
      itemEn: 'Attachments',
      fakeAr: 'ملفات غريبة أو امتداد مزدوج مثل form.pdf.exe أو .zip أو .docm',
      fakeEn: 'Unexpected executables or double extensions like form.pdf.exe',
      realAr: 'لا مرفقات غير متوقعة؛ وإن وُجدت تكون PDF موثوقاً ومتوقعاً',
      realEn: 'No unexpected files; expected standard PDFs only'
    },
    {
      itemAr: 'طلب معلومات سرية',
      itemEn: 'Asking for Secrets',
      fakeAr: 'يطلب كلمة المرور أو رمز OTP أو رقم البطاقة البنكية مباشرةً',
      fakeEn: 'Asks for your password, OTP code, or bank card details',
      realAr: 'لا تطلب أي جهة رسمية كلمة مرورك أو رمز OTP عبر الإيميل أبداً!',
      realEn: 'Real IT/banks NEVER ask for passwords or OTP via email!'
    }
  ];

  var PHISHING_EXAMPLES = [
    {
      id: 'ex-uni-suspend',
      category: 'university_email',
      severity: 'high',
      tagAr: 'تصيد البريد الجامعي',
      tagEn: 'University Email',
      titleAr: 'تنبيه مزيف بإغلاق البريد الجامعي خلال 24 ساعة',
      titleEn: 'Fake University Account Suspension Alert',
      sampleFrom: 'IT-Support <admin@ju-portal-reset.xyz>',
      sampleAr: '«تنبيه عاجل!! سيتم حذف حسابك الجامعي وبريدك خلال 24 ساعة بسبب عدم تحديث البيانات. اضغط الرابط فوراً لتأكيد كلمة المرور: http://portal.edu.jo@ju-portal-reset.xyz/login»',
      sampleEn: '"URGENT!! Your university mailbox will be deleted in 24 hours unless you verify your password now: http://portal.edu.jo@ju-portal-reset.xyz/login"',
      flagsAr: ['نطاق مزيف (.xyz) بدل (.edu.jo)', 'خدعة علامة @ لإخفاء الموقع الحقيقي', 'تهديد واستعجال (24 ساعة)', 'يطلب كلمة المرور عبر رابط'],
      flagsEn: ['Fake domain (.xyz) instead of (.edu.jo)', 'Uses @ trick to hide the real host', 'Panic deadline (24 hours)', 'Asks for password via link'],
      tipAr: 'لا تضغط الرابط أبداً — افتح بوابة الجامعة بنفسك أو راجع مركز تكنولوجيا المعلومات.',
      tipEn: 'Never click the link — open your university portal manually or contact official IT.'
    },
    {
      id: 'ex-uni-grades',
      category: 'university_email',
      severity: 'high',
      tagAr: 'تصيد البريد الجامعي',
      tagEn: 'University Email',
      titleAr: 'إيميل مزيف عن "تعديل علامات" أو تسجيل مواد',
      titleEn: 'Fake Grade Update / Course Registration Email',
      sampleFrom: 'Registrar <updates-reg2026@gmail.com>',
      sampleAr: '«تم تعديل علامة إحدى موادك لهذا الفصل. لرؤية كشف العلامات المحدّث سجّل دخولك من الرابط التالي فوراً باستخدام الرقم الجامعي وكلمة المرور.»',
      sampleEn: '"One of your course grades has been updated. Sign in via the link below with your student ID and password to view the change."',
      flagsAr: ['المرسل يستخدم @gmail.com وليس بريداً جامعياً', 'يستغل فضول وقلق الطالب حول علاماته', 'يطلب إدخال الرقم الجامعي والباسورد في صفحة خارجية'],
      flagsEn: ['Sender uses @gmail.com instead of official domain', 'Exploits student anxiety about grades', 'Requests credentials on an external page'],
      tipAr: 'تحقق من العلامات والتسجيل دائماً من نظام التسجيل الرسمي فقط (وليس من روابط الإيميل).',
      tipEn: 'Always check grades and registration strictly inside your official student portal.'
    },
    {
      id: 'ex-scholarship',
      category: 'scholarships',
      severity: 'high',
      tagAr: 'تصيد المنح',
      tagEn: 'Scholarship Phishing',
      titleAr: 'منحة دراسية فورية مقابل رسوم تسجيل أو بيانات بطاقة',
      titleEn: 'Instant Scholarship Requesting Processing Fee',
      sampleFrom: 'Global Grant <awards@student-grants-free.click>',
      sampleAr: '«مبروك! تم ترشيحك لمنحة دراسية كاملة بقيمة 5000$ بدون شروط. لتثبيت المقعد ادفع رسوم تأكيد رمزية (15$) وأرسل صورة هويتك وبيانات البطاقة خلال 12 ساعة.»',
      sampleEn: '"Congratulations! You won a full $5,000 student grant with no requirements. Pay a $15 confirmation fee and send your ID & card details within 12 hours."',
      flagsAr: ['عرض "مغري أكثر من اللازم" (منحة بدون تقديم!)', 'امتداد نطاق مشبوه (.click)', 'يطلب رسوماً مالية وبيانات بطاقة وصورة هوية', 'مهلة قصيرة للضغط النفسي'],
      flagsEn: ['Too-good-to-be-true offer (grant you never applied for)', 'Risky domain extension (.click)', 'Demands a fee, card details & ID scan', 'Short 12-hour pressure window'],
      tipAr: 'المنح الحقيقية لا تُطلب عبر إيميل عشوائي ولا تطلب رسوم "تثبيت" عبر بطاقة بنكية.',
      tipEn: 'Real scholarships never arrive unannounced demanding upfront card fees.'
    },
    {
      id: 'ex-scholarship-survey',
      category: 'scholarships',
      severity: 'medium',
      tagAr: 'تصيد المنح',
      tagEn: 'Scholarship Phishing',
      titleAr: 'رابط استبيان منحة يطلب تسجيل الدخول بـ Google/Microsoft',
      titleEn: 'Fake Scholarship Form Asking for Google/Microsoft Login',
      sampleFrom: 'Financial Aid <aid-help@bit.ly-redirect.top>',
      sampleAr: '«لمراجعة طلب الدعم المالي، املأ النموذج التالي بعد تسجيل الدخول بحسابك الجامعي على الرابط المختصر: https://bit.ly/student-aid-form»',
      sampleEn: '"To process your financial aid, sign in with your university account via this shortened link: https://bit.ly/student-aid-form"',
      flagsAr: ['رابط مختصر يخفي الوجهة النهائية', 'نطاق غير رسمي (.top)', 'استمارات Google Forms الرسمية لا تطلب كلمة مرورك أبداً'],
      flagsEn: ['Shortened URL masks true destination', 'Suspicious domain (.top)', 'Legitimate forms never ask for your password'],
      tipAr: 'افحص أي رابط مختصر أو غريب أولاً في صفحة «كاشف الروابط وQR» ولا تكتب باسوردك في نموذج.',
      tipEn: 'Inspect suspicious/shortened links in our Link & QR X-Ray tool before opening.'
    },
    {
      id: 'ex-brand-ms',
      category: 'brand',
      severity: 'high',
      tagAr: 'انتحال شركات وبنوك',
      tagEn: 'Brand Impersonation',
      titleAr: 'انتحال Microsoft / Google برسالة "محاولة دخول مريبة"',
      titleEn: 'Fake Microsoft / Google "Unusual Sign-In" Alert',
      sampleFrom: 'Account Security <no-reply@rnicrosoft.com>',
      sampleAr: '«تم رصد محاولة دخول غير مصرح بها لحسابك من جهاز غير معروف! لتأمين حسابك وإلغاء الدخول اضغط هنا: https://rnicrosoft.com/verify-login»',
      sampleEn: '"Unusual sign-in detected from an unknown device! Click here immediately to cancel and verify: https://rnicrosoft.com/verify-login"',
      flagsAr: ['خدعة بصرية خبيثة: rnicrosoft.com (حرفا rn بدل m!)', 'يثير ذعر "حسابك مخترق" لتضغط فوراً', 'صفحة دخول مقلّدة تسرق كلمة المرور وOTP معاً'],
      flagsEn: ['Visual spoofing: rnicrosoft.com uses "rn" instead of "m"!', 'Triggers panic about an unauthorized login', 'Cloned page steals both password & 2FA code'],
      tipAr: 'لا تضغط الرابط — افتح myaccount.google.com أو account.microsoft.com بنفسك للتحقق.',
      tipEn: 'Ignore the link — open myaccount.google.com or account.microsoft.com directly.'
    },
    {
      id: 'ex-brand-delivery',
      category: 'brand',
      severity: 'high',
      tagAr: 'انتحال شركات وبنوك',
      tagEn: 'Brand Impersonation',
      titleAr: 'إيميل/رسالة شحنة (DHL / Aramex) تطلب رسوماً جمركية',
      titleEn: 'Fake Delivery / Courier Customs Fee Scam',
      sampleFrom: 'Delivery Notice <track@dhl-customs-pay.xyz>',
      sampleAr: '«شحنتك معلّقة في الجمارك لعدم دفع رسوم 2.40 دينار. اضغط الرابط وأدخل بيانات بطاقتك لإعادة الجدولة قبل إرجاع الطرد.»',
      sampleEn: '"Your package is held at customs due to a $2.40 unpaid fee. Click below and enter your card details to reschedule delivery."',
      flagsAr: ['مبلغ صغير جداً (2.40) ليبدو مقنعاً وسهل الدفع', 'نطاق غير رسمي (.xyz)', 'الهدف الحقيقي هو سرقة البطاقة ورمز SMS البنكي'],
      flagsEn: ['Tiny fee ($2.40) lowers your guard', 'Unofficial domain (.xyz)', 'Real goal is stealing your card & bank OTP'],
      tipAr: 'تتبّع أي شحنة فقط عبر التطبيق أو الموقع الرسمي للشركة باستخدام رقم التتبع.',
      tipEn: 'Track parcels strictly through the courier\'s official app or website.'
    },
    {
      id: 'ex-spear-prof',
      category: 'spear',
      severity: 'high',
      tagAr: 'تصيد موجّه ومرفقات',
      tagEn: 'Spear & Attachments',
      titleAr: 'انتحال اسم دكتور أو عميد يطلب رمز OTP أو مساعدة عاجلة',
      titleEn: 'Impersonated Professor / IT Asking for OTP or Favors',
      sampleFrom: 'Dr. Ahmad (Fake) <ahmad.prof.office@gmail.com>',
      sampleAr: '«مرحباً [اسمك]، أنا في اجتماع حالياً وأحتاج منك خدمة عاجلة: سيصلك رمز من 6 أرقام على إيميلك الآن، أرسله لي فوراً لتفعيل حساب المنصة.»',
      sampleEn: '"Hi [Your Name], I am in a meeting and need a quick favor: send me the 6-digit code arriving in your email right now so I can verify the portal."',
      flagsAr: ['موجّه باسمك لإعطائك ثقة مزيفة (Spear Phishing)', 'إيميل خارجي لا يطابق بريد الدكتور الرسمي', 'يطلب رمز OTP سري (ممنوع مشاركته مع أي إنسان!)'],
      flagsEn: ['Uses your real name to build false trust', 'External email unrelated to the professor', 'Asks for your private 6-digit OTP code'],
      tipAr: 'قاعدة ذهبية: لا ترسل أي رمز OTP لأي شخص مهما كان منصبه — تحقّق عبر مكالمة أو وجهاً لوجه.',
      tipEn: 'Golden rule: NEVER share an OTP code with anyone — verify out-of-band by phone or in person.'
    },
    {
      id: 'ex-attachment-double',
      category: 'spear',
      severity: 'high',
      tagAr: 'تصيد موجّه ومرفقات',
      tagEn: 'Spear & Attachments',
      titleAr: 'مرفق فاتورة أو جدول امتحانات بامتداد مزدوج (.pdf.exe)',
      titleEn: 'Infected Exam Schedule Attachment (.pdf.exe / .docm)',
      sampleFrom: 'Exams Office <schedule@uni-exams-2026.top>',
      sampleAr: '«مرفق لكم الجدول النهائي المعدّل للامتحانات. يرجى فتح الملف فوراً على الكمبيوتر وتفعيل "Enable Content": Exam_Schedule.pdf.exe»',
      sampleEn: '"Attached is the revised final exam schedule. Open on a PC and click Enable Content: Exam_Schedule.pdf.exe"',
      flagsAr: ['امتداد مزدوج خطير (.pdf.exe) يتظاهر بأنه PDF!', 'يطلب تفعيل وحدات الماكرو (Enable Content) لتشغيل فيروس', 'مصدر غير متوقع ونطاق .top مشبوه'],
      flagsEn: ['Dangerous double extension (.pdf.exe) disguised as PDF', 'Asks to click "Enable Content" to run malicious macros', 'Untrusted .top domain'],
      tipAr: 'لا تفتح أي ملف ينتهي بـ .exe أو .apk أو .docm أو .zip من إيميل غير موثوق — افحصه عبر VirusTotal.',
      tipEn: 'Never open .exe, .apk, .docm, or unexpected .zip attachments — scan on VirusTotal first.'
    }
  ];

  function isAr() {
    return Boolean(window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar');
  }

  function renderLifecycle() {
    var box = document.getElementById('phishingLifecycleBox');
    if (!box) return;
    var ar = isAr();
    var esc = window.PortalApi.escapeHtml;

    box.innerHTML =
      '<div class="ph-block-head">' +
        '<h3>' + (ar ? '⚙️ كيف يعمل نظام التصيد بالإيميلات؟ (5 مراحل)' : '⚙️ How Does Email Phishing Work? (5 Stages)') + '</h3>' +
        '<p>' + (ar ? 'افهم تسلسل الهجوم من أول رسالة حتى سرقة الحساب لتعرف أين تكسر السلسلة!' : 'Understand the attack chain from the first spoofed email to account takeover.') + '</p>' +
      '</div>' +
      '<div class="ph-steps-grid">' +
        LIFECYCLE_STEPS.map(function (s) {
          return '<div class="ph-step-card">' +
            '<div class="ph-step-num">' + esc(s.num) + '</div>' +
            '<div class="ph-step-icon">' + s.icon + '</div>' +
            '<h4>' + esc(ar ? s.titleAr : s.titleEn) + '</h4>' +
            '<p>' + esc(ar ? s.descAr : s.descEn) + '</p>' +
          '</div>';
        }).join('') +
      '</div>';
  }

  function renderComparison() {
    var box = document.getElementById('phishingCompareBox');
    if (!box) return;
    var ar = isAr();
    var esc = window.PortalApi.escapeHtml;

    var rowsHtml = CHECKLIST_ROWS.map(function (r) {
      return '<tr>' +
        '<td><strong>' + esc(ar ? r.itemAr : r.itemEn) + '</strong></td>' +
        '<td class="ph-cell-fake">✕ ' + esc(ar ? r.fakeAr : r.fakeEn) + '</td>' +
        '<td class="ph-cell-real">✓ ' + esc(ar ? r.realAr : r.realEn) + '</td>' +
      '</tr>';
    }).join('');

    box.innerHTML =
      '<div class="ph-block-head">' +
        '<h3>' + (ar ? '🕵️ كيف تعرف إن الإيميل تصيد ولا حقيقي؟' : '🕵️ How to Tell a Phishing Email from a Real One') + '</h3>' +
        '<p>' + (ar ? 'مقارنة عملية مباشرة بين إيميل تصيد وإيميل جامعي رسمي — لاحظ الفرق في كل سطر:' : 'A direct side-by-side comparison between a fake phishing email and a legitimate university email:') + '</p>' +
      '</div>' +
      '<div class="ph-compare-grid">' +
        '<div class="ph-email-mock ph-mock-fake">' +
          '<div class="ph-mock-banner fake">' + (ar ? '🚨 إيميل تصيد (لا تثق به!)' : '🚨 Phishing Email (Fake!)') + '</div>' +
          '<div class="ph-mock-headers" dir="ltr">' +
            '<div><span>From:</span> <strong>University IT &lt;<mark>alert@ju-portal-verify.xyz</mark>&gt;</strong></div>' +
            '<div><span>Reply-To:</span> <mark>hacker.support2026@gmail.com</mark></div>' +
            '<div><span>Subject:</span> <mark>URGENT!! Account closes in 2 hours</mark></div>' +
          '</div>' +
          '<div class="ph-mock-body">' +
            (ar
              ? '«<mark>عزيزي المستخدم</mark>، سيتم إغلاق حسابك فوراً! اضغط الرابط وأدخل كلمة المرور: <mark dir="ltr">http://portal.edu.jo@verify-now.xyz</mark> أو افتح المرفق: <mark dir="ltr">Form.pdf.exe</mark>»'
              : '"<mark>Dear User</mark>, your account will be deleted now! Enter your password at <mark>http://portal.edu.jo@verify-now.xyz</mark> or open <mark>Form.pdf.exe</mark>."') +
          '</div>' +
          '<div class="ph-mock-foot fake">' +
            (ar ? '6 علامات حمراء: نطاق مزيف • Reply-To غريب • تهديد • تحية عامة • خدعة @ • مرفق .pdf.exe' : '6 red flags: Fake domain • Odd Reply-To • Panic • Generic greeting • @ trick • .pdf.exe') +
          '</div>' +
        '</div>' +
        '<div class="ph-email-mock ph-mock-real">' +
          '<div class="ph-mock-banner real">' + (ar ? '✅ إيميل رسمي حقيقي' : '✅ Legitimate Official Email') + '</div>' +
          '<div class="ph-mock-headers" dir="ltr">' +
            '<div><span>From:</span> <strong>IT Center &lt;<span class="ph-good">noreply@ju.edu.jo</span>&gt;</strong></div>' +
            '<div><span>Reply-To:</span> <span class="ph-good">it-helpdesk@ju.edu.jo</span></div>' +
            '<div><span>Subject:</span> Password expiry reminder</div>' +
          '</div>' +
          '<div class="ph-mock-body">' +
            (ar
              ? '«مرحباً <span class="ph-good">غيث إبراهيم القرشي</span>، تنتهي صلاحية كلمة المرور بعد 14 يوماً. يرجى تحديثها بالدخول مباشرةً إلى البوابة الرسمية بنفسك. <strong>لن نطلب كلمة مرورك أو رمز OTP عبر الإيميل أبداً.</strong>»'
              : '"Hello <span class="ph-good">Ghaith Al-Qurashi</span>, your password expires in 14 days. Please update it by visiting the official portal manually. <strong>We never ask for your password or OTP by email.</strong>"') +
          '</div>' +
          '<div class="ph-mock-foot real">' +
            (ar ? 'نطاق .edu.jo رسمي • Reply-To مطابق • اسمك الكامل • نبرة هادئة • لا روابط أو مرفقات مشبوهة' : 'Official .edu.jo • Matching Reply-To • Real name • Calm tone • No shady links/files') +
          '</div>' +
        '</div>' +
      '</div>' +
      '<div class="db-table-wrapper" style="margin-top:16px;">' +
        '<table class="db-users-table ph-table">' +
          '<thead><tr>' +
            '<th>' + (ar ? 'العنصر الذي تفحصه' : 'What to Check') + '</th>' +
            '<th style="color:#fca5a5;">' + (ar ? 'علامة تصيد 🚨' : 'Phishing Sign 🚨') + '</th>' +
            '<th style="color:#6ee7b7;">' + (ar ? 'علامة حقيقية ✅' : 'Legitimate Sign ✅') + '</th>' +
          '</tr></thead>' +
          '<tbody>' + rowsHtml + '</tbody>' +
        '</table>' +
      '</div>' +
      '<div style="text-align:center;margin-top:10px;">' +
        '<button type="button" class="btn-primary" id="phGoToXrayBtn" style="padding:9px 18px;font-size:0.86rem;">' +
          (ar ? '🔍 لديك رابط تشك فيه؟ افحصه الآن في كاشف الروابط وQR ←' : '🔍 Have a suspicious link? Inspect it in Link & QR X-Ray →') +
        '</button>' +
      '</div>';

    var xrayBtn = document.getElementById('phGoToXrayBtn');
    if (xrayBtn) {
      xrayBtn.addEventListener('click', function () {
        if (window.PortalNavigation) window.PortalNavigation.openLocation('link-xray');
      });
    }
  }

  function renderExamples() {
    var grid = document.getElementById('scamGrid');
    if (!grid) return;

    var ar = isAr();
    var esc = window.PortalApi.escapeHtml;
    var q = searchQuery.trim().toLowerCase();

    var filtered = PHISHING_EXAMPLES.filter(function (item) {
      if (activeCategory !== 'all' && item.category !== activeCategory) return false;
      if (!q) return true;
      var haystack = [
        item.titleAr, item.titleEn, item.tagAr, item.tagEn,
        item.sampleAr, item.sampleEn, item.sampleFrom,
        item.tipAr, item.tipEn,
        item.flagsAr.join(' '), item.flagsEn.join(' ')
      ].join(' ').toLowerCase();
      return haystack.indexOf(q) !== -1;
    });

    if (!filtered.length) {
      grid.innerHTML = '<div class="scam-card"><p>' +
        (ar ? 'لا توجد أمثلة تصيد مطابقة للبحث.' : 'No phishing examples match your search.') + '</p></div>';
      return;
    }

    grid.innerHTML = filtered.map(function (item) {
      var sevLabel = item.severity === 'high'
        ? (ar ? 'خطورة عالية' : 'High Risk')
        : (ar ? 'خطورة متوسطة' : 'Medium Risk');
      var flags = ar ? item.flagsAr : item.flagsEn;
      var flagsHtml = flags.map(function (f) {
        return '<li>' + esc(f) + '</li>';
      }).join('');

      return '<article class="scam-card ph-example-card">' +
        '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;">' +
          '<span class="scam-card-tag">' + esc(ar ? item.tagAr : item.tagEn) + '</span>' +
          '<span class="entropy-badge" style="font-size:0.7rem;color:#fca5a5;border-color:rgba(248,113,113,0.4);">' + esc(sevLabel) + '</span>' +
        '</div>' +
        '<h3>' + esc(ar ? item.titleAr : item.titleEn) + '</h3>' +
        '<div class="ph-sample-box">' +
          '<div class="ph-sample-from" dir="ltr">From: ' + esc(item.sampleFrom) + '</div>' +
          '<div class="ph-sample-text">' + esc(ar ? item.sampleAr : item.sampleEn) + '</div>' +
        '</div>' +
        '<div class="ph-flags-box">' +
          '<strong>' + (ar ? '🚩 علامات كشف التصيد في هذا المثال:' : '🚩 Red flags in this example:') + '</strong>' +
          '<ul>' + flagsHtml + '</ul>' +
        '</div>' +
        '<div class="scam-tip"><strong>' +
          (ar ? '🛡️ كيف تتصرف: ' : '🛡️ What to do: ') +
        '</strong>' + esc(ar ? item.tipAr : item.tipEn) + '</div>' +
      '</article>';
    }).join('');
  }

  function renderAll() {
    renderLifecycle();
    renderComparison();
    renderExamples();
  }

  function init() {
    var searchInput = document.getElementById('searchInput');
    if (searchInput) {
      searchInput.addEventListener('input', function () {
        searchQuery = searchInput.value || '';
        renderExamples();
      });
    }

    // Scoped strictly to #scams so it never touches Link X-Ray presets or AI chips!
    var filterButtons = document.querySelectorAll('#scams .btn-filter');
    filterButtons.forEach(function (btn) {
      btn.addEventListener('click', function () {
        activeCategory = btn.getAttribute('data-category') || 'all';
        filterButtons.forEach(function (b) { b.classList.remove('active'); });
        btn.classList.add('active');
        renderExamples();
      });
    });

    window.addEventListener('portal:langChanged', renderAll);
    renderAll();
  }

  return { init: init, refresh: renderAll };
})();
