/* ============================================================================
   Smart Cybersecurity & Website AI Assistant (Phase 6)
   - Backed by PostgreSQL Knowledge Base (/api/v1/ai/chat)
   - Shared session synced between main page and floating popup
   - Safe text escaping (XSS-proof!)
   ============================================================================ */
window.PortalAI = (function () {
  var sessionId = null;
  var messages = []; // [{ role: 'user'|'ai', text: '' }]

  function getWelcomeText() {
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    return isAr
      ? 'أهلاً بك! يمكنني مساعدتك في إنشاء كلمات مرور قوية، كشف رسائل التصيد، تفعيل المصادقة الثنائية (2FA)، حماية شبكات الواي فاي، أو شرح أي صفحة في البوابة. اكتب سؤالك!'
      : 'Welcome! I can help you build strong passwords, spot phishing emails, set up 2FA, stay safe on public Wi-Fi, or navigate any tool on this portal. Ask me anything!';
  }

  function renderContainer(container) {
    if (!container) return;
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    var esc = window.PortalApi.escapeHtml;

    var list = messages.length ? messages : [{ role: 'ai', text: getWelcomeText() }];
    container.innerHTML = list.map(function (m) {
      var isUser = m.role === 'user';
      var meta = isUser ? (isAr ? 'أنت' : 'You') : (isAr ? '🤖 المساعد الذكي' : '🤖 Cyber AI');
      return '<div class="chat-msg ' + (isUser ? 'self' : 'other') + '">' +
        '<div class="chat-msg-meta">' + esc(meta) + '</div>' +
        '<div>' + esc(m.text) + '</div></div>';
    }).join('');
    container.scrollTop = container.scrollHeight;
  }

  function renderAll() {
    renderContainer(document.getElementById('portalAiChatLog'));
    renderContainer(document.getElementById('floatingAiBody'));
  }

  async function sendQuestion(rawText) {
    var text = String(rawText || '').trim();
    if (!text) return;

    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    messages.push({ role: 'user', text: text });
    renderAll();

    try {
      var res = await window.PortalApi.post('/ai/chat', {
        sessionId: sessionId,
        question: text,
        lang: lang
      });
      if (res.sessionId) sessionId = res.sessionId;
      messages.push({ role: 'ai', text: res.reply });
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
      if (!messages.length) renderAll();
    });

    renderAll();
  }

  return { init: init };
})();
