/* ============================================================================
   Smart Cybersecurity & Website AI Assistant (Upgraded!)
   - Backed by PostgreSQL Knowledge Base (/api/v1/ai/chat)
   - Quick-suggestion prompt chips + multi-line formatting (pre-line)
   - Safe ethical guardrail for harmful/illegal hacking requests
   - Shared session synced between main page and floating popup
   - Strict XSS escaping via PortalApi.escapeHtml()
   ============================================================================ */
window.PortalAI = (function () {
  var sessionId = null;
  var messages = []; // [{ role: 'user'|'ai', text: '', relatedPage?: '' }]

  var QUICK_PROMPTS = {
    ar: [
      'كيف أنشئ كلمة مرور قوية؟',
      'هل الموقع يحفظ كلمة مروري؟',
      'ماذا أفعل إذا ضغطت رابط تصيد؟',
      'كيف أحمي حسابات التواصل؟',
      'كيف أتواصل مع المالك؟',
      'ما هو فيروس الفدية (Ransomware)؟',
      'كيف أستخدم صفحات الموقع؟',
      'مين فريق مشروع التخرج؟'
    ],
    en: [
      'How do I build a strong password?',
      'Does this site store my password?',
      'I clicked a phishing link—help!',
      'How do I secure social media?',
      'How do I contact the Owner?',
      'What is ransomware?',
      'How do I use this portal?',
      'Who built this project?'
    ]
  };

  function getWelcomeText() {
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    return isAr
      ? 'أهلاً بك! 👋 أنا المساعد الذكي لبوابة الأمن السيبراني.\n\nيمكنني الإجابة بوضوح عن:\n• كلمات المرور القوية والإنتروبيا ومديري كلمات المرور\n• كشف التصيد، الفيروسات والفدية، والهندسة الاجتماعية\n• المصادقة الثنائية (2FA)، الواي فاي العام، وVPN\n• خصوصية السوشال ميديا والأمان أثناء الدراسة الجامعية\n• خطوات التصرف عند اختراق حساب أو فقدان هاتف\n• شرح كل صفحات البوابة وطريقة المحادثة أو التواصل مع المالك\n\nاكتب سؤالك بأي أسلوب أو اضغط أحد الاقتراحات بالأسفل!'
      : 'Welcome! 👋 I am Cyber AI — your university cybersecurity & portal assistant.\n\nAsk me in your own words about:\n• Strong passwords, entropy & password managers\n• Phishing, malware/ransomware & social engineering\n• 2FA/MFA, public Wi-Fi safety, HTTPS & VPN\n• Social media privacy & safe online studying\n• Incident response & lost-device protection\n• Navigating every page of this portal & contacting the Owner\n\nType any question or click a quick suggestion below!';
  }

  function isArabicText(text) {
    return /[\u0600-\u06FF]/.test(String(text || ''));
  }

  function localGuardrailAndEnrich(question) {
    var q = String(question || '').toLowerCase();
    var isAr = isArabicText(question) || (window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar');

    // Ethical safety guardrail (refuse harmful/illegal hacking instructions)
    if (/(how to hack|hack someone|steal password|crack wifi|ddos|keylogger|phishing template|bypass login|sql injection payload|اختراق حساب شخص|تهكير حساب|سرقة باسورد|اختراق واي فاي|كسر كلمة|صنع فيروس|تخطي تسجيل)/.test(q)) {
      return isAr
        ? '🛡️ لا أستطيع المساعدة في اختراق الحسابات أو تجاوز الأمان أو أي نشاط غير قانوني.\n\nلكن يسعدني جداً تعليمك كيف **تحمي** حساباتك، تكشف هجمات التصيد، وتفهم مفاهيم الأمن السيبراني الدفاعي بشكل أخلاقي ومفيد!'
        : '🛡️ I cannot help with hacking accounts, stealing credentials, or any unauthorized activity.\n\nHowever, I would be happy to explain **defensive** cybersecurity concepts, how attacks work conceptually, and how to protect your accounts!';
    }

    // Extra conversational answers so the assistant feels responsive immediately even before Render redeploys
    if (/^(مرحبا|اهلا|أهلا|السلام|سلام|هلا|صباح|مساء|hi|hello|hey)/.test(q)) {
      return getWelcomeText();
    }
    if (/(شكرا|شكراً|يسلمو|مشكور|يعطيك العافية|thanks|thank you|thx)/.test(q)) {
      return isAr
        ? 'على الرحب والسعة! 😊 إذا خطر ببالك أي سؤال آخر حول الأمان الرقمي أو البوابة أنا جاهز دائماً.'
        : 'You are very welcome! 😊 Ask me anytime about digital safety or any tool in the portal.';
    }
    return null;
  }

  function renderChips() {
    var mainLog = document.getElementById('portalAiChatLog');
    if (!mainLog) return;
    var existing = document.getElementById('aiQuickChips');
    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var prompts = QUICK_PROMPTS[lang === 'ar' ? 'ar' : 'en'];

    if (!existing) {
      existing = document.createElement('div');
      existing.id = 'aiQuickChips';
      existing.style.cssText = 'display:flex;flex-wrap:wrap;gap:8px;margin-bottom:4px;';
      mainLog.parentNode.insertBefore(existing, mainLog);
    }

    var esc = window.PortalApi.escapeHtml;
    existing.innerHTML = prompts.map(function (p) {
      return '<button type="button" class="btn-filter" data-ai-chip="' + esc(p) + '">' + esc(p) + '</button>';
    }).join('');

    existing.querySelectorAll('[data-ai-chip]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        sendQuestion(btn.getAttribute('data-ai-chip'));
      });
    });
  }

  function renderContainer(container) {
    if (!container) return;
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    var esc = window.PortalApi.escapeHtml;

    var list = messages.length ? messages : [{ role: 'ai', text: getWelcomeText() }];
    container.innerHTML = list.map(function (m) {
      var isUser = m.role === 'user';
      var meta = isUser ? (isAr ? 'أنت' : 'You') : (isAr ? '🤖 المساعد الذكي' : '🤖 Cyber AI');
      var linkBtn = '';
      if (!isUser && m.relatedPage && m.relatedPage !== 'ai-assistant') {
        linkBtn = '<div style="margin-top:8px;"><button type="button" class="btn-reset" style="padding:4px 10px;font-size:0.78rem;" data-ai-goto="' + esc(m.relatedPage) + '">' +
          (isAr ? '↪ فتح الصفحة المرتبطة' : '↪ Open Related Page') + '</button></div>';
      }
      return '<div class="chat-msg ' + (isUser ? 'self' : 'other') + '">' +
        '<div class="chat-msg-meta">' + esc(meta) + '</div>' +
        '<div style="white-space:pre-line;">' + esc(m.text) + '</div>' +
        linkBtn +
      '</div>';
    }).join('');

    container.querySelectorAll('[data-ai-goto]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        if (window.PortalNavigation) {
          window.PortalNavigation.openLocation(btn.getAttribute('data-ai-goto'));
        }
      });
    });

    container.scrollTop = container.scrollHeight;
  }

  function renderAll() {
    renderContainer(document.getElementById('portalAiChatLog'));
    renderContainer(document.getElementById('floatingAiBody'));
  }

  async function sendQuestion(rawText) {
    var text = String(rawText || '').trim();
    if (!text) return;

    var lang = isArabicText(text) ? 'ar' : (window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en');
    messages.push({ role: 'user', text: text });
    renderAll();

    // Instant safety/greeting guardrail
    var guardReply = localGuardrailAndEnrich(text);
    if (guardReply) {
      messages.push({ role: 'ai', text: guardReply });
      renderAll();
      return;
    }

    try {
      var res = await window.PortalApi.post('/ai/chat', {
        sessionId: sessionId,
        question: text,
        lang: lang
      });
      if (res.sessionId) sessionId = res.sessionId;
      messages.push({
        role: 'ai',
        text: res.reply,
        relatedPage: res.relatedPage || null
      });
    } catch (err) {
      messages.push({
        role: 'ai',
        text: lang === 'ar'
          ? ('تعذر الاتصال بخادم المساعد حالياً: ' + err.message)
          : ('Unable to reach Cyber AI right now: ' + err.message)
      });
    }
    renderAll();
  }

  async function clearChat() {
    if (sessionId && window.PortalAuth && window.PortalAuth.getSession()) {
      try { await window.PortalApi.del('/ai/sessions/' + sessionId); } catch (e) {}
    }
    sessionId = null;
    messages = [];
    renderAll();
  }

  function init() {
    var mainForm = document.getElementById('portalAiForm');
    var mainInput = document.getElementById('portalAiInput');
    var clearBtn = document.getElementById('clearAiChatBtn');

    var floatBtn = document.getElementById('floatingAiBtn');
    var floatPopup = document.getElementById('floatingAiPopup');
    var closeFloat = document.getElementById('closeFloatingAiBtn');
    var floatForm = document.getElementById('floatingAiForm');
    var floatInput = document.getElementById('floatingAiInput');

    if (mainForm) {
      mainForm.addEventListener('submit', function (e) {
        e.preventDefault();
        var val = mainInput.value.trim();
        if (!val) return;
        mainInput.value = '';
        sendQuestion(val);
      });
    }

    if (clearBtn) {
      clearBtn.addEventListener('click', clearChat);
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
        floatInput.value = '';
        sendQuestion(val);
      });
    }

    window.addEventListener('portal:langChanged', function () {
      renderChips();
      if (!messages.length) renderAll();
    });

    renderChips();
    renderAll();
  }

  return { init: init };
})();
