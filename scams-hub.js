window.PortalScamsHub = (function () {
  var ITEMS = [
    {
      category: 'university_email',
      en: { tag: 'University Email', title: 'Fake Account Suspension Alert', desc: 'An urgent email claiming your university mailbox will be deleted in 24 hours unless you click a link and re-enter your password.', tip: 'Always verify the sender domain (.edu.jo) and navigate directly to the official portal instead of clicking email links.' },
      ar: { tag: 'البريد الجامعي', title: 'تنبيه مزيف بإغلاق الحساب الجامعي', desc: 'رسالة عاجلة تدّعي أن بريدك الجامعي سيُحذف خلال 24 ساعة ما لم تضغط على رابط وتعيد إدخال كلمة المرور.', tip: 'تحقق دائماً من نطاق المرسل (.edu.jo) وافتح البوابة الرسمية بنفسك دون الضغط على الروابط المرفقة.' }
    },
    {
      category: 'scholarships',
      en: { tag: 'Scholarships & Grants', title: 'Urgent Scholarship Registration Fee', desc: 'A message offering an instant student grant that asks for a small processing fee or bank card verification.', tip: 'Legitimate university scholarships never ask for payment, card PINs, or OTP codes to register.' },
      ar: { tag: 'المنح والمساعدات', title: 'رسالة منحة دراسية مقابل رسوم تسجيل', desc: 'إعلان يعد بمنحة فورية للطلبة ويطلب دفع رسوم بسيطة أو إدخال بيانات البطاقة البنكية لتأكيد الأهلية.', tip: 'المنح الجامعية الرسمية لا تطلب أبداً رسوماً عبر روابط مجهولة أو رموز تحقق بنكية.' }
    },
    {
      category: 'wifi',
      en: { tag: 'Wi-Fi Networks', title: 'Evil Twin Free Campus Wi-Fi', desc: 'An attacker creates a fake open hotspot named "Free_University_WiFi" to intercept login credentials and traffic.', tip: 'Disable Wi-Fi auto-connect, avoid banking or portal logins on open networks, and verify official SSIDs.' },
      ar: { tag: 'شبكات الواي فاي', title: 'شبكة واي فاي مجانية مزيفة (Evil Twin)', desc: 'ينشئ المهاجم شبكة مفتوحة باسم مشابه لشبكة الجامعة لاعتراض كلمات المرور وحركة البيانات.', tip: 'أوقف الاتصال التلقائي بالواي فاي، وتجنب تسجيل الدخول لحساباتك الحساسة عبر الشبكات المفتوحة.' }
    },
    {
      category: 'social',
      en: { tag: 'Social Accounts', title: 'Friend Asking for 6-Digit Verification Code', desc: 'A hijacked friend account asks you to forward an SMS code "sent by mistake" to help them recover their account.', tip: 'Never share OTP or verification codes with anyone—even close friends. Call them directly to verify.' },
      ar: { tag: 'التواصل الاجتماعي', title: 'صديق يطلب رمز التحقق المكوّن من 6 أرقام', desc: 'حساب صديق مخترق يطلب منك إرسال رمز وصلك برسالة SMS بحجة أنه وصل بالخطأ لمساعدته في استعادة حسابه.', tip: 'لا تشارك أي رمز تحقق (OTP) مع أي شخص مهما كانت قرابته، وتأكد بالاتصال به صوتياً.' }
    },
    {
      category: 'faq',
      en: { tag: 'FAQ', title: 'What Should I Do If I Clicked a Phishing Link?', desc: 'If you entered your password on a suspicious page, act within minutes to limit damage.', tip: 'Change your password immediately, enable 2FA, terminate active sessions, and notify your university IT helpdesk.' },
      ar: { tag: 'سؤال شائع', title: 'ماذا أفعل إذا ضغطت على رابط تصيد وأدخلت بياناتي؟', desc: 'إذا أدخلت كلمة مرورك في صفحة مشبوهة، التصرف السريع خلال دقائق يقلل الضرر بشكل كبير.', tip: 'غيّر كلمة المرور فوراً، فعّل المصادقة الثنائية (2FA)، أنهِ الجلسات النشطة، وأبلغ الدعم الفني في الجامعة.' }
    },
    {
      category: 'faq',
      en: { tag: 'FAQ', title: 'Why Is 2FA (Two-Factor Authentication) Essential?', desc: 'Passwords alone can be leaked in breaches or guessed via phishing campaigns.', tip: 'Using an authenticator app adds a rotating second layer so attackers cannot sign in even with your password.' },
      ar: { tag: 'سؤال شائع', title: 'لماذا تُعد المصادقة الثنائية (2FA) ضرورية جداً؟', desc: 'كلمات المرور وحدها قد تتسرب من مواقع أخرى أو تُسرق عبر هجمات التصيد.', tip: 'تطبيق المصادقة يضيف طبقة حماية ثانية متغيرة تمنع المخترق من الدخول حتى لو عرف كلمة مرورك.' }
    }
  ];

  var activeCategory = 'all';

  function render() {
    var grid = document.getElementById('scamGrid');
    var searchInput = document.getElementById('searchInput');
    if (!grid) return;

    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var q = (searchInput ? searchInput.value : '').trim().toLowerCase();

    var filtered = ITEMS.filter(function (item) {
      var catMatch = activeCategory === 'all' || item.category === activeCategory;
      var data = item[lang] || item.en;
      var textMatch = !q || (data.title + ' ' + data.desc + ' ' + data.tip + ' ' + data.tag).toLowerCase().includes(q);
      return catMatch && textMatch;
    });

    if (!filtered.length) {
      grid.innerHTML = '<div class="scam-card"><p>' + (lang === 'ar' ? 'لا توجد نتائج مطابقة للبحث.' : 'No matching guides found.') + '</p></div>';
      return;
    }

    grid.innerHTML = filtered.map(function (item) {
      var d = item[lang] || item.en;
      return '<article class="scam-card">' +
        '<span class="scam-card-tag">' + d.tag + '</span>' +
        '<h3>' + d.title + '</h3>' +
        '<p>' + d.desc + '</p>' +
        '<div class="scam-tip"><strong>' + (lang === 'ar' ? '🛡️ كيف تحمي نفسك: ' : '🛡️ Protection Tip: ') + '</strong>' + d.tip + '</div>' +
      '</article>';
    }).join('');
  }

  function init() {
    var searchInput = document.getElementById('searchInput');
    if (searchInput) searchInput.addEventListener('input', render);

    document.querySelectorAll('.btn-filter').forEach(function (btn) {
      btn.addEventListener('click', function () {
        activeCategory = btn.getAttribute('data-category');
        document.querySelectorAll('.btn-filter').forEach(function (b) { b.classList.remove('active'); });
        btn.classList.add('active');
        render();
      });
    });

    window.addEventListener('portal:langChanged', render);
    render();
  }

  return { init: init };
})();
