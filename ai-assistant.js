window.PortalAI = (function () {
  function generateReply(question) {
    var q = String(question || '').toLowerCase();
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    if (/(password|pass|entropy|كلمة|مرور|باسورد)/.test(q)) {
      return isAr
        ? 'لإنشاء كلمة مرور قوية، استخدم 12 إلى 16 خانة على الأقل مع مزيج من الأحرف الكبيرة والصغيرة والأرقام والرموز، وتجنب التواريخ أو الأسماء الشخصية. يمكنك اختبارها فوراً في صفحة فاحص كلمات المرور.'
        : 'For a strong password, use at least 12–16 characters mixing uppercase, lowercase, digits, and symbols, and never reuse it across sites. You can test its entropy in the Password Analyzer page.';
    }
    if (/(phish|scam|link|تصيد|احتيال|رابط|مزيف)/.test(q)) {
      return isAr
        ? 'لكشف روابط التصيد: تحقق من النطاق الرسمي للموقع (مثل .edu.jo)، لا تضغط على الروابط العاجلة التي تهدد بإغلاق حسابك، ولا تدخل كلمة مرورك إلا بعد فتح الموقع الرسمي بنفسك.'
        : 'To spot phishing: check the exact domain (e.g., .edu.jo), watch out for urgent threats, and always type the official portal URL directly instead of clicking links in emails.';
    }
    if (/(2fa|mfa|otp|تحقق|ثنائية|رمز)/.test(q)) {
      return isAr
        ? 'المصادقة الثنائية (2FA) تضيف طبقة حماية أساسية لحساباتك؛ يفضل استخدام تطبيق مصادقة مثل Google Authenticator وعدم مشاركة رموز OTP مع أي شخص إطلاقاً.'
        : 'Two-Factor Authentication (2FA) protects your account even if your password leaks. Prefer an authenticator app over SMS and never share OTP codes with anyone.';
    }
    if (/(wifi|wi-fi|شبكة|واي فاي|عامة)/.test(q)) {
      return isAr
        ? 'عند استخدام شبكات الواي فاي العامة: أوقف الاتصال التلقائي، تجنب الدخول لحساباتك البنكية أو الجامعية، واستخدم VPN موثوقاً عند الحاجة.'
        : 'On public Wi-Fi: disable auto-connect, avoid sensitive logins or banking, and use a trusted VPN when connecting from cafés or shared spaces.';
    }
    return isAr
      ? 'أهلاً بك! يمكنني مساعدتك في إنشاء كلمات مرور قوية، كشف رسائل التصيد، تفعيل المصادقة الثنائية (2FA)، حماية شبكات الواي فاي، أو شرح أي صفحة في البوابة. اكتب سؤالك بالتفصيل!'
      : 'Welcome! I can help you build strong passwords, spot phishing emails, set up 2FA, stay safe on public Wi-Fi, or navigate any tool on this portal. Ask me anything!';
  }

  function appendMessage(container, role, text) {
    if (!container) return;
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    var div = document.createElement('div');
    div.className = 'chat-msg ' + (role === 'user' ? 'self' : 'other');
    div.innerHTML = '<div class="chat-msg-meta">' + (role === 'user' ? (isAr ? 'أنت' : 'You') : (isAr ? '🤖 المساعد الذكي' : '🤖 Cyber AI')) + '</div>' +
      '<div>' + text.replace(/</g, '&lt;') + '</div>';
    container.appendChild(div);
    container.scrollTop = container.scrollHeight;
  }

  function init() {
    var mainLog = document.getElementById('portalAiChatLog');
    var mainForm = document.getElementById('portalAiForm');
    var mainInput = document.getElementById('portalAiInput');
    var clearBtn = document.getElementById('clearAiChatBtn');

    var floatBtn = document.getElementById('floatingAiBtn');
    var floatPopup = document.getElementById('floatingAiPopup');
    var closeFloat = document.getElementById('closeFloatingAiBtn');
    var floatBody = document.getElementById('floatingAiBody');
    var floatForm = document.getElementById('floatingAiForm');
    var floatInput = document.getElementById('floatingAiInput');

    if (mainLog) appendMessage(mainLog, 'ai', generateReply(''));
    if (floatBody) appendMessage(floatBody, 'ai', generateReply(''));

    if (mainForm) {
      mainForm.addEventListener('submit', function (e) {
        e.preventDefault();
        var val = mainInput.value.trim();
        if (!val) return;
        appendMessage(mainLog, 'user', val);
        appendMessage(mainLog, 'ai', generateReply(val));
        mainInput.value = '';
      });
    }

    if (clearBtn && mainLog) {
      clearBtn.addEventListener('click', function () {
        mainLog.innerHTML = '';
        appendMessage(mainLog, 'ai', generateReply(''));
      });
    }

    if (floatBtn && floatPopup) {
      floatBtn.addEventListener('click', function () {
        floatPopup.classList.toggle('hidden');
      });
    }
    if (closeFloat && floatPopup) {
      closeFloat.addEventListener('click', function () {
        floatPopup.classList.add('hidden');
      });
    }
    if (floatForm) {
      floatForm.addEventListener('submit', function (e) {
        e.preventDefault();
        var val = floatInput.value.trim();
        if (!val) return;
        appendMessage(floatBody, 'user', val);
        appendMessage(floatBody, 'ai', generateReply(val));
        floatInput.value = '';
      });
    }
  }

  return { init: init };
})();
