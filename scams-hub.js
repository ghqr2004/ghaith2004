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
  var quizIndex = 0;
  var quizScore = 0;
  var quizAnswered = null; // null | 'phishing' | 'real'
  var quizFinished = false;
  var quizHistory = []; // [{ id, picked, correct }]

  var PHISHING_QUIZ_ITEMS = [
    {
      id: 'pq1',
      answer: 'phishing',
      from: 'IT-Center <support@ju-portal-verify.xyz>',
      replyTo: 'help.reset2026@gmail.com',
      subjectAr: 'عاجل: سيتم إغلاق بريدك الجامعي خلال 3 ساعات!',
      subjectEn: 'URGENT: Your university email will close in 3 hours!',
      bodyAr: 'عزيزي الطالب، يرجى تأكيد كلمة المرور فوراً عبر الرابط التالي حتى لا يُحذف حسابك: http://portal.edu.jo@ju-portal-verify.xyz/login',
      bodyEn: 'Dear Student, confirm your password immediately at http://portal.edu.jo@ju-portal-verify.xyz/login to prevent account deletion.',
      explainAr: 'تصيد واضح! النطاق الحقيقي هو ju-portal-verify.xyz وليس .edu.jo، وعنوان Reply-To مختلف (gmail.com)، ويستخدم خدعة علامة @ وتهديداً بالوقت مع طلب كلمة المرور.',
      explainEn: 'Clearly phishing! The real domain is ju-portal-verify.xyz (not .edu.jo), Reply-To is a personal Gmail, uses the deceptive @ trick, urgency threat, and requests your password.'
    },
    {
      id: 'pq2',
      answer: 'real',
      from: 'Registration Office <noreply@ju.edu.jo>',
      replyTo: 'registration@ju.edu.jo',
      subjectAr: 'تذكير بموعد فترة السحب والإضافة',
      subjectEn: 'Reminder: Add/Drop Registration Window',
      bodyAr: 'مرحباً غيث، نذكّرك بأن فترة السحب والإضافة تبدأ يوم الأحد الساعة 9:00 صباحاً. يرجى الدخول مباشرةً إلى بوابة الطالب الرسمية من متصفحك لإدارة جدولك. لا نطلب كلمة مرورك عبر البريد.',
      bodyEn: 'Hello Ghaith, this is a reminder that add/drop opens Sunday at 9:00 AM. Please open the official student portal directly in your browser to manage your schedule. We never ask for your password by email.',
      explainAr: 'إيميل حقيقي! المرسل وReply-To كلاهما من النطاق الجامعي الرسمي (.edu.jo)، موجّه باسمك، نبرته هادئة، ولا يضع روابط مشبوهة ولا يطلب كلمة مرور أو OTP.',
      explainEn: 'Legitimate! Both From and Reply-To use the official .edu.jo domain, it addresses you by name, has a calm tone, no shady links, and does not request secrets.'
    },
    {
      id: 'pq3',
      answer: 'phishing',
      from: 'Account Security <no-reply@rnicrosoft.com>',
      replyTo: 'no-reply@rnicrosoft.com',
      subjectAr: 'تنبيه أمني: تم رصد دخول مريب إلى حسابك',
      subjectEn: 'Security Alert: Suspicious sign-in detected',
      bodyAr: 'لاحظنا تسجيلاً غير مصرح به من جهاز غير معروف. اضغط هنا الآن لإلغاء الدخول وتأكيد حسابك: https://rnicrosoft.com/verify',
      bodyEn: 'We noticed an unauthorized sign-in from an unknown device. Click here now to cancel and verify: https://rnicrosoft.com/verify',
      explainAr: 'تصيد متقن! لاحظ الدومين rnicrosoft.com — تم استبدال حرف m بحرفَي rn ليخدع العين! دائماً افتح موقع Microsoft أو Google بنفسك بدل الضغط على روابط الإيميل.',
      explainEn: 'Clever phishing! Look closely at "rnicrosoft.com" — it swaps "m" with "r"+"n" to trick your eyes. Always open official account pages directly.'
    },
    {
      id: 'pq4',
      answer: 'phishing',
      from: 'DHL Express <customs@dhl-pay-fee.click>',
      replyTo: 'payments@dhl-pay-fee.click',
      subjectAr: 'شحنتك معلّقة — يرجى دفع 2.40 دينار',
      subjectEn: 'Package on hold — pay $2.40 customs fee',
      bodyAr: 'طردك متوقف في الجمارك. ادفع رسوماً رمزية قدرها 2.40 دينار وأدخل بيانات بطاقتك البنكية ورمز SMS خلال 6 ساعات لتجنب إرجاع الشحنة.',
      bodyEn: 'Your parcel is held at customs. Pay a small $2.40 fee and enter your card details and SMS code within 6 hours to avoid return.',
      explainAr: 'تصيد! امتداد .click غير رسمي وليس موقع DHL، والمبلغ الصغير يُستخدم لتشجيعك على إدخال بطاقتك البنكية وسرقة رمز SMS البنكي (OTP).',
      explainEn: 'Phishing! ".click" is not DHL\'s official domain. Tiny fees lower your guard so attackers can steal your bank card and SMS OTP.'
    },
    {
      id: 'pq5',
      answer: 'real',
      from: 'Google <no-reply@accounts.google.com>',
      replyTo: 'no-reply@accounts.google.com',
      subjectAr: 'إشعار أمني: تسجيل دخول جديد من جهاز Windows',
      subjectEn: 'Security alert: New sign-in on Windows',
      bodyAr: 'تم تسجيل الدخول إلى حسابك للتو من جهاز Windows. إذا كنت أنت من قام بذلك فلا يلزم اتخاذ أي إجراء. للتحقق من أجهزتك افتح إعدادات حسابك مباشرة في myaccount.google.com.',
      bodyEn: 'Your account was just signed in to from a Windows device. If this was you, no action is needed. To review your devices, visit myaccount.google.com directly.',
      explainAr: 'إيميل حقيقي! النطاق الرسمي هو accounts.google.com، يخبرك بأنه لا حاجة لأي إجراء إذا كنت أنت، ولا يطلب كلمة مرورك أو رمز تحقق.',
      explainEn: 'Legitimate! Sent from the genuine accounts.google.com domain, asks for no action if it was you, and never requests your password or OTP.'
    },
    {
      id: 'pq6',
      answer: 'phishing',
      from: 'Dr. Ahmad <ahmad.office.private@gmail.com>',
      replyTo: 'ahmad.office.private@gmail.com',
      subjectAr: 'خدمة عاجلة خلال اجتماع',
      subjectEn: 'Quick favor during my meeting',
      bodyAr: 'مرحباً، أنا في اجتماع حالياً. سيصلك الآن رمز من 6 أرقام على بريدك الإلكتروني لتأكيد حساب المنصة الجامعية — أرسله لي فوراً ومشكور.',
      bodyEn: 'Hi, I am currently in a meeting. A 6-digit code will arrive in your email right now to confirm the portal account — please reply with it ASAP.',
      explainAr: 'تصيد موجّه (Spear Phishing)! المرسل يستخدم Gmail خارجي ينتحل صفة دكتور، ويطلب رمز OTP سرياً. لا تشارك أي رمز تحقق مع أي شخص مهما كان منصبه!',
      explainEn: 'Spear phishing! The sender uses a personal Gmail to impersonate a professor and asks for your secret 6-digit OTP. NEVER share an OTP code with anyone.'
    }
  ];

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
            '<th class="ph-th-fake">' + (ar ? 'علامة تصيد 🚨' : 'Phishing Sign 🚨') + '</th>' +
            '<th class="ph-th-real">' + (ar ? 'علامة حقيقية ✅' : 'Legitimate Sign ✅') + '</th>' +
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
          '<span class="entropy-badge badge-danger">' + esc(sevLabel) + '</span>' +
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

  function renderQuiz() {
    var box = document.getElementById('phishingQuizBox');
    if (!box) return;
    var ar = isAr();
    var esc = window.PortalApi.escapeHtml;
    var total = PHISHING_QUIZ_ITEMS.length;

    if (quizFinished) {
      var pct = Math.round((quizScore / total) * 100);
      var verdictCls = pct >= 80 ? 'ec-ok' : (pct >= 50 ? 'ec-warn' : 'ec-danger');
      var verdictText = pct >= 80
        ? (ar ? '🏆 ممتاز! عينك صائدة للتصيد' : '🏆 Great eye! You spot phishing fast')
        : (pct >= 50
            ? (ar ? '👍 جيد، لكن انتبه للتفاصيل الدقيقة!' : '👍 Good start — watch the subtle clues!')
            : (ar ? '⚠️ راجع المقارنة بالأعلى وحاول مجدداً' : '⚠️ Review the guide above and retry'));

      var reviewHtml = quizHistory.map(function (h, i) {
        var qItem = PHISHING_QUIZ_ITEMS.find(function (x) { return x.id === h.id; });
        var cls = h.correct ? 'lx-find-ok' : 'lx-find-danger';
        var icon = h.correct ? '✅' : '✕';
        return '<div class="lx-finding ' + cls + '">' +
          '<strong>' + icon + ' #' + (i + 1) + ' — ' + esc(ar ? qItem.subjectAr : qItem.subjectEn) + '</strong>' +
          '<div>' + esc(ar ? qItem.explainAr : qItem.explainEn) + '</div>' +
        '</div>';
      }).join('');

      box.innerHTML =
        '<div class="ph-block-head">' +
          '<h3>' + (ar ? '🎯 نتيجة كويز كشف التصيد' : '🎯 Phishing Quiz Results') + '</h3>' +
        '</div>' +
        '<div class="ph-quiz-card">' +
          '<div class="ph-quiz-summary">' +
            '<div class="ph-quiz-score">' + quizScore + ' / ' + total + ' (' + pct + '%)</div>' +
            '<span class="ec-badge ' + verdictCls + '">' + verdictText + '</span>' +
          '</div>' +
          '<div class="lx-findings-list" style="margin:14px 0;">' + reviewHtml + '</div>' +
          '<div style="text-align:center;">' +
            '<button type="button" class="btn-primary" id="phQuizRetryBtn">' + (ar ? '🔄 إعادة الكويز' : '🔄 Retry Quiz') + '</button>' +
          '</div>' +
        '</div>';

      var retryBtn = document.getElementById('phQuizRetryBtn');
      if (retryBtn) {
        retryBtn.addEventListener('click', function () {
          quizIndex = 0;
          quizScore = 0;
          quizAnswered = null;
          quizFinished = false;
          quizHistory = [];
          renderQuiz();
        });
      }
      return;
    }

    var item = PHISHING_QUIZ_ITEMS[quizIndex];
    var progressPct = Math.round(((quizIndex + (quizAnswered ? 1 : 0)) / total) * 100);
    var isCorrect = quizAnswered !== null && quizAnswered === item.answer;

    var feedbackHtml = '';
    if (quizAnswered !== null) {
      var ansLabel = item.answer === 'phishing'
        ? (ar ? '🚨 تصيد (Phishing)' : '🚨 Phishing')
        : (ar ? '✅ إيميل حقيقي' : '✅ Legitimate');
      feedbackHtml =
        '<div class="ph-quiz-feedback ' + (isCorrect ? 'ok' : 'bad') + '">' +
          '<strong>' +
            (isCorrect
              ? (ar ? '✅ إجابة صحيحة! ' : '✅ Correct! ')
              : (ar ? '✕ إجابة خاطئة — الإجابة الصحيحة: ' : '✕ Not quite — correct answer: ')) +
            (!isCorrect ? ansLabel : '') +
          '</strong>' +
          '<p>' + esc(ar ? item.explainAr : item.explainEn) + '</p>' +
          '<button type="button" class="btn-primary" id="phQuizNextBtn" style="margin-top:10px;padding:8px 18px;font-size:0.86rem;">' +
            (quizIndex + 1 < total
              ? (ar ? 'المثال التالي ←' : 'Next Example →')
              : (ar ? 'عرض النتيجة النهائية 🏆' : 'Show Final Score 🏆')) +
          '</button>' +
        '</div>';
    }

    box.innerHTML =
      '<div class="ph-block-head">' +
        '<h3>' + (ar ? '🎯 كويز تطبيقي: هل هذا الإيميل تصيد أم حقيقي؟' : '🎯 Mini-Quiz: Phishing or Legitimate Email?') + '</h3>' +
        '<p>' + (ar ? 'اقرأ بيانات المرسل والمحتوى وحاول كشف الإيميلات المزيفة قبل أن ترى التفسير!' : 'Inspect the sender headers and message carefully, then choose your verdict!') + '</p>' +
      '</div>' +
      '<div class="ph-quiz-card">' +
        '<div class="ph-quiz-meta">' +
          '<span>' + (ar ? ('المثال ' + (quizIndex + 1) + ' من ' + total) : ('Example ' + (quizIndex + 1) + ' of ' + total)) + '</span>' +
          '<span class="entropy-badge">' + (ar ? ('النقاط: ' + quizScore) : ('Score: ' + quizScore)) + '</span>' +
        '</div>' +
        '<div class="meter-track" style="margin-bottom:14px;"><div class="meter-fill" style="width:' + progressPct + '%;"></div></div>' +
        '<div class="ph-email-mock ph-quiz-email">' +
          '<div class="ph-mock-headers" dir="ltr">' +
            '<div><span>From:</span> <strong>' + esc(item.from) + '</strong></div>' +
            '<div><span>Reply-To:</span> ' + esc(item.replyTo) + '</div>' +
            '<div><span>Subject:</span> ' + esc(ar ? item.subjectAr : item.subjectEn) + '</div>' +
          '</div>' +
          '<div class="ph-mock-body">' + esc(ar ? item.bodyAr : item.bodyEn) + '</div>' +
        '</div>' +
        '<div class="ph-quiz-choices">' +
          '<button type="button" class="ph-choice-btn ph-choice-fake' + (quizAnswered === 'phishing' ? ' selected' : '') + '" data-pq-choice="phishing"' + (quizAnswered !== null ? ' disabled' : '') + '>' +
            (ar ? '🚨 إيميل تصيد (Phishing)' : '🚨 Phishing Email') +
          '</button>' +
          '<button type="button" class="ph-choice-btn ph-choice-real' + (quizAnswered === 'real' ? ' selected' : '') + '" data-pq-choice="real"' + (quizAnswered !== null ? ' disabled' : '') + '>' +
            (ar ? '✅ إيميل حقيقي (Real)' : '✅ Legitimate Email') +
          '</button>' +
        '</div>' +
        feedbackHtml +
      '</div>';

    box.querySelectorAll('[data-pq-choice]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        if (quizAnswered !== null) return;
        var picked = btn.getAttribute('data-pq-choice');
        var correct = picked === item.answer;
        quizAnswered = picked;
        if (correct) quizScore++;
        quizHistory.push({ id: item.id, picked: picked, correct: correct });
        renderQuiz();
      });
    });

    var nextBtn = document.getElementById('phQuizNextBtn');
    if (nextBtn) {
      nextBtn.addEventListener('click', function () {
        if (quizIndex + 1 < total) {
          quizIndex++;
          quizAnswered = null;
        } else {
          quizFinished = true;
        }
        renderQuiz();
      });
    }
  }

  function renderAll() {
    renderLifecycle();
    renderComparison();
    renderExamples();
    renderQuiz();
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
