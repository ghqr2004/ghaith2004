/* ============================================================================
   Smart Cybersecurity & Website AI Assistant (Upgraded!)
   - Multi-turn conversational memory via /api/v1/ai/chat (Gemini + smart KB)
   - Animated thinking/typing indicator + double-submit protection
   - Safe lightweight Markdown rendering (**bold** and `code`, strictly XSS-escaped)
   - Quick-suggestion prompt chips + shared session across main page & popup
   ============================================================================ */
window.PortalAI = (function () {
  var sessionId = null;
  var messages = []; // [{ role: 'user'|'ai', text: '', relatedPage?: '', pending?: bool }]
  var isSending = false;

  var QUICK_PROMPTS = {
    ar: [
      'ما هو الرانسوموير وكيف أحمي نفسي؟',
      'كيف أنشئ كلمة مرور قوية؟',
      'ليش ما وصلني رمز التحقق بالإيميل؟',
      'ماذا أفعل إذا ضغطت رابط تصيد؟',
      'كيف أحمي حسابات التواصل؟',
      'كيف أتواصل مع المالك؟',
      'هل الموقع يحفظ كلمة مروري؟',
      'مين فريق مشروع التخرج؟'
    ],
    en: [
      'What is ransomware & how to prevent it?',
      'How do I build a strong password?',
      'Why didn\'t I receive my 2FA email code?',
      'I clicked a phishing link—help!',
      'How do I secure social media?',
      'How do I contact the Owner?',
      'Does this site store my password?',
      'Who built this project?'
    ]
  };

  function getWelcomeText() {
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    return isAr
      ? 'أهلاً بك! 👋 أنا المساعد الذكي (**Cyber AI**).\nاسألني مباشرة بأسلوبك عن كلمات المرور، التصيد، الرانسوموير، المصادقة الثنائية (2FA)، خصوصية حساباتك، أو أي صفحة في الموقع.'
      : 'Welcome! 👋 I am **Cyber AI**.\nAsk me directly in your own words about passwords, phishing, ransomware, 2FA/email OTP, account privacy, or any page in this portal.';
  }

  function isArabicText(text) {
    return /[\u0600-\u06FF]/.test(String(text || ''));
  }

  // Strictly escapes HTML FIRST, then adds safe **bold** and `code` formatting
  function formatSafeMarkdown(raw) {
    var esc = window.PortalApi.escapeHtml(raw);
    return esc
      .replace(/`([^`\n]+)`/g, '<code class="ai-inline-code">$1</code>')
      .replace(/\*\*([^*\n]+)\*\*/g, '<strong>$1</strong>');
  }

  function localGuardrailAndEnrich(question) {
    var q = String(question || '').trim().toLowerCase();
    var isAr = isArabicText(question) || (window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar');

    // Ethical safety guardrail (refuse harmful/illegal instructions — never block defensive questions!)
    if (/(how to hack|hack someone|steal password|crack wifi|make a virus|ddos attack|keylogger|bypass login|sql injection payload|علمني اختراق|كيف اخترق|كيف أهكر|تهكير حساب شخص|سرقة باسورد|اختراق واي فاي|اصنع فيروس|صنع فيروس|تخطي تسجيل الدخول)/.test(q)) {
      return isAr
        ? '🛡️ لا أستطيع المساعدة في اختراق الحسابات أو تجاوز الأمان أو أي نشاط غير قانوني.\nلكن يسعدني أشرح لك كيف **تحمي** حساباتك وتكشف الهجمات بشكل دفاعي وأخلاقي!'
        : '🛡️ I cannot help with hacking accounts, stealing credentials, or unauthorized access.\nI can gladly explain **defensive** cybersecurity and how to protect your accounts!';
    }

    // Instant responses for short pure greetings/thanks only (don't swallow real questions!)
    var wordCount = q.split(/\s+/).filter(Boolean).length;
    if (wordCount <= 3 && /^(مرحبا|اهلا|أهلا|السلام عليكم|سلام|هلا|هاي|صباح الخير|مساء الخير|hi|hello|hey|salam)[!؟.?]*$/.test(q)) {
      return isAr
        ? 'أهلاً وسهلاً! 😊 كيف أقدر أساعدك اليوم؟ اسألني أي شيء عن الأمان الرقمي أو الموقع مباشرةً.'
        : 'Hello! 😊 How can I help you today? Ask me anything about cybersecurity or this portal.';
    }
    if (wordCount <= 4 && /^(شكرا|شكراً|يسلمو|مشكور|يعطيك العافية|thanks|thank you|thx)[!؟.?]*$/.test(q)) {
      return isAr
        ? 'على الرحب والسعة! 😊 إذا عندك أي سؤال ثاني أنا جاهز.'
        : 'You are welcome! 😊 Feel free to ask anytime.';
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
      existing.className = 'ai-chip-row';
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

      if (m.pending) {
        return '<div class="chat-msg other ai-typing-bubble">' +
          '<div class="chat-msg-meta">' + esc(meta) + '</div>' +
          '<div class="ai-typing-row">' +
            '<span>' + (isAr ? 'جاري التفكير' : 'Thinking') + '</span>' +
            '<span class="ai-typing-dots"><i></i><i></i><i></i></span>' +
          '</div>' +
        '</div>';
      }

      var linkBtn = '';
      if (!isUser && m.relatedPage && m.relatedPage !== 'ai-assistant') {
        linkBtn = '<div style="margin-top:8px;"><button type="button" class="btn-reset" style="padding:4px 10px;font-size:0.78rem;" data-ai-goto="' + esc(m.relatedPage) + '">' +
          (isAr ? '↪ فتح الصفحة المرتبطة' : '↪ Open Related Page') + '</button></div>';
      }

      return '<div class="chat-msg ' + (isUser ? 'self' : 'other') + '">' +
        '<div class="chat-msg-meta">' + esc(meta) + '</div>' +
        '<div style="white-space:pre-line;">' + formatSafeMarkdown(m.text) + '</div>' +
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

  function setSendDisabled(disabled) {
    var mainBtn = document.querySelector('#portalAiForm button[type="submit"]');
    var floatBtn = document.querySelector('#floatingAiForm button[type="submit"]');
    if (mainBtn) mainBtn.disabled = disabled;
    if (floatBtn) floatBtn.disabled = disabled;
  }

  async function sendQuestion(rawText) {
    var text = String(rawText || '').trim();
    if (!text || isSending) return;

    var lang = isArabicText(text) ? 'ar' : (window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en');
    messages.push({ role: 'user', text: text });
    renderAll();

    // Instant safety/greeting handling
    var guardReply = localGuardrailAndEnrich(text);
    if (guardReply) {
      messages.push({ role: 'ai', text: guardReply });
      renderAll();
      return;
    }

    isSending = true;
    setSendDisabled(true);
    var pendingItem = { role: 'ai', text: '', pending: true };
    messages.push(pendingItem);
    renderAll();

    try {
      var res = await window.PortalApi.post('/ai/chat', {
        sessionId: sessionId,
        question: text,
        lang: lang
      });
      if (res.sessionId) sessionId = res.sessionId;
      pendingItem.pending = false;
      pendingItem.text = res.reply;
      pendingItem.relatedPage = res.relatedPage || null;
    } catch (err) {
      pendingItem.pending = false;
      pendingItem.text = lang === 'ar'
        ? ('تعذر الاتصال بخادم المساعد حالياً: ' + err.message)
        : ('Unable to reach Cyber AI right now: ' + err.message);
    } finally {
      isSending = false;
      setSendDisabled(false);
    }
    renderAll();
  }

  async function clearChat() {
    if (isSending) return;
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
        if (!val || isSending) return;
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
        if (!val || isSending) return;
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
