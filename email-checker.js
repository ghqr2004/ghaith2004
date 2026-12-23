/* ============================================================================
   Email Validity, Data Breach & Active Devices Checker
   - Checks format, typo fixes, live DNS MX records, and XposedOrNot breaches
   - Zero-knowledge: checked emails are NEVER stored in PostgreSQL
   - Shows honest Google devices link + REAL active sessions on this portal
   ============================================================================ */
window.PortalEmailChecker = (function () {
  var lastResult = null;
  var isChecking = false;

  function isAr() {
    return Boolean(window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar');
  }

  function renderResults(res) {
    var container = document.getElementById('emailCheckResults');
    if (!container) return;
    if (!res) {
      container.style.display = 'none';
      container.innerHTML = '';
      return;
    }

    var ar = isAr();
    var esc = window.PortalApi.escapeHtml;

    // 1. Format & MX Card
    var fmtBadge = !res.isValidFormat
      ? '<span class="ec-badge ec-danger">' + (ar ? '✕ صيغة غير صحيحة' : '✕ Invalid Format') + '</span>'
      : (res.suggestedEmail
          ? '<span class="ec-badge ec-warn">' + (ar ? '⚠ خطأ إملائي محتمل' : '⚠ Possible Typo') + '</span>'
          : (res.hasValidMxRecords
              ? '<span class="ec-badge ec-ok">' + (ar ? '✓ صيغة صحيحة + نطاق فعّال (MX)' : '✓ Valid Format & Active MX') + '</span>'
              : '<span class="ec-badge ec-warn">' + (ar ? '⚠ لم يُعثر على خوادم MX' : '⚠ No MX Records Found') + '</span>'));

    var mxListHtml = (res.mxHosts && res.mxHosts.length)
      ? '<div class="ec-mx-list" dir="ltr">' + res.mxHosts.map(function (h) {
          return '<code class="ai-inline-code">' + esc(h) + '</code>';
        }).join(' ') + '</div>'
      : '';

    var typoFixBtn = res.suggestedEmail
      ? '<button type="button" class="btn-primary" style="margin-top:10px;padding:7px 14px;font-size:0.84rem;" id="applyTypoFixBtn">' +
        (ar ? ('تصحيح إلى ' + esc(res.suggestedEmail) + ' وإعادة الفحص') : ('Fix to ' + esc(res.suggestedEmail) + ' & Re-check')) +
        '</button>'
      : '';

    // 2. Breach Card
    var breachBadge = '';
    var breachBody = '';
    if (res.breachStatus === 'clean') {
      breachBadge = '<span class="ec-badge ec-ok">' + (ar ? '✓ غير موجود في التسرّبات المعروفة' : '✓ Not Found in Known Breaches') + '</span>';
      breachBody = '<p class="ec-desc">' +
        (ar ? 'لم يظهر هذا البريد في سجلات التسرّبات العامة المعروفة (XposedOrNot). استمر باستخدام كلمة مرور قوية وفريدة ومصادقة ثنائية.' : 'This email was not found in known public breach databases (XposedOrNot). Keep using a strong unique password and 2FA.') +
        '</p>';
    } else if (res.breachStatus === 'breached') {
      breachBadge = '<span class="ec-badge ec-danger">' +
        (ar ? ('⚠ ظهر في ' + res.breachCount + ' تسريب بيانات!') : ('⚠ Found in ' + res.breachCount + ' Data Breach(es)!')) +
        '</span>';
      var chips = (res.breaches || []).map(function (b) {
        return '<span class="ec-breach-chip">' + esc(b) + '</span>';
      }).join('');
      breachBody = '<p class="ec-desc">' +
        (ar ? 'ظهر هذا البريد في تسرّبات سابقة من المواقع التالية (لا يعني بالضرورة أن الجيميل نفسه مخترق الآن، لكن غيّر أي كلمة مرور مكررة فوراً وفعّل 2FA):' : 'This email appeared in past breaches from the sites below (doesn\'t guarantee Gmail itself is currently hacked, but change any reused password and enable 2FA immediately):') +
        '</p><div class="ec-breach-list">' + chips + '</div>';
    } else if (res.breachStatus === 'rate_limited') {
      breachBadge = '<span class="ec-badge ec-warn">' + (ar ? '⏳ تم تجاوز الحد مؤقتاً' : '⏳ Temporarily Rate-Limited') + '</span>';
      breachBody = '<p class="ec-desc">' + (ar ? 'خدمة XposedOrNot المجانية تطلب الانتظار قليلاً قبل فحص بريد جديد.' : 'The free XposedOrNot API asked to wait a moment before checking again.') + '</p>';
    } else if (res.breachStatus === 'skipped') {
      breachBadge = '<span class="ec-badge ec-muted">' + (ar ? 'تم التخطي' : 'Skipped') + '</span>';
      breachBody = '<p class="ec-desc">' + (ar ? 'صحّح صيغة البريد الإلكتروني أولاً لفحص التسرّبات.' : 'Fix the email address first to run the breach scan.') + '</p>';
    } else {
      breachBadge = '<span class="ec-badge ec-warn">' + (ar ? '⚠ تعذّر الفحص مؤقتاً' : '⚠ Check Unavailable') + '</span>';
      breachBody = '<p class="ec-desc">' + (ar ? 'تعذّر الوصول إلى خدمة فحص التسرّبات حالياً. يمكنك المحاولة بعد قليل.' : 'Could not reach the breach database right now. Please try again shortly.') + '</p>';
    }

    // 3. Google Devices Transparency Card
    var devicesCard = '<div class="ec-card">' +
      '<div class="ec-card-head">' +
        '<h4>📱 ' + (ar ? 'الأجهزة المسجّلة على حساب Gmail' : 'Devices Signed Into Gmail') + '</h4>' +
        '<span class="ec-badge ec-muted">' + (ar ? '🔒 خصوصية Google' : '🔒 Google Privacy') + '</span>' +
      '</div>' +
      '<p class="ec-desc">' + esc(ar ? res.devicesPrivacyNoteAr : res.devicesPrivacyNoteEn) + '</p>' +
      '<div class="ec-actions-row">' +
        '<a href="' + esc(res.googleDevicesUrl) + '" target="_blank" rel="noopener noreferrer" class="btn-primary" style="text-decoration:none;padding:8px 14px;font-size:0.84rem;">' +
          (ar ? '📱 عرض أجهزتي في Google' : '📱 View My Google Devices') +
        '</a>' +
        '<a href="' + esc(res.googleSecurityUrl) + '" target="_blank" rel="noopener noreferrer" class="btn-reset" style="text-decoration:none;padding:8px 14px;font-size:0.84rem;">' +
          (ar ? '🛡️ فحص أمان Google' : '🛡️ Google Security Checkup') +
        '</a>' +
      '</div>' +
      '<ul class="ec-mini-tips">' +
        '<li>' + (ar ? 'تحقق من الأجهزة النشطة وسجّل خروج أي جهاز لا تعرفه.' : 'Review active devices and sign out any unrecognized device.') + '</li>' +
        '<li>' + (ar ? 'في Gmail اضغط Details أسفل الصفحة لرؤية آخر عناوين IP.' : 'In Gmail, click Details at the bottom to inspect recent IPs.') + '</li>' +
        '<li>' + (ar ? 'افحص إعدادات التحويل التلقائي (Forwarding & Filters) والتطبيقات المرتبطة.' : 'Check Forwarding/Filters and Third-party app permissions.') + '</li>' +
      '</ul>' +
    '</div>';

    container.style.display = 'grid';
    container.innerHTML =
      '<div class="ec-card">' +
        '<div class="ec-card-head">' +
          '<h4>✉️ ' + (ar ? 'صحة الصيغة والنطاق' : 'Format & Domain (MX) Check') + '</h4>' +
          fmtBadge +
        '</div>' +
        '<p class="ec-desc">' + esc(ar ? res.mailboxStatusNoteAr : res.mailboxStatusNoteEn) + '</p>' +
        mxListHtml +
        typoFixBtn +
      '</div>' +
      '<div class="ec-card">' +
        '<div class="ec-card-head">' +
          '<h4>🕵️ ' + (ar ? 'فحص التسرّبات والاختراقات' : 'Data Breach Check') + '</h4>' +
          breachBadge +
        '</div>' +
        breachBody +
      '</div>' +
      devicesCard;

    var fixBtn = document.getElementById('applyTypoFixBtn');
    if (fixBtn && res.suggestedEmail) {
      fixBtn.addEventListener('click', function () {
        var inp = document.getElementById('emailCheckInput');
        if (inp) inp.value = res.suggestedEmail;
        runCheck(res.suggestedEmail);
      });
    }
  }

  async function runCheck(rawEmail) {
    var ar = isAr();
    var email = String(rawEmail || '').trim();
    var btn = document.getElementById('emailCheckSubmitBtn');
    var errBox = document.getElementById('emailCheckError');
    if (errBox) { errBox.style.display = 'none'; errBox.textContent = ''; }

    if (!email) {
      if (errBox) {
        errBox.textContent = ar ? 'يرجى كتابة البريد الإلكتروني أولاً.' : 'Please enter an email address first.';
        errBox.style.display = 'block';
      }
      return;
    }

    if (isChecking) return;
    isChecking = true;
    if (btn) {
      btn.disabled = true;
      btn.textContent = ar ? '⏳ جاري الفحص...' : '⏳ Checking...';
    }

    try {
      var res = await window.PortalApi.post('/email-security/check', { email: email }, { skipAuth: true });
      lastResult = res;
      renderResults(res);
    } catch (err) {
      if (errBox) {
        errBox.textContent = err.message || (ar ? 'تعذّر إجراء الفحص حالياً.' : 'Unable to run the check right now.');
        errBox.style.display = 'block';
      }
    } finally {
      isChecking = false;
      if (btn) {
        btn.disabled = false;
        btn.textContent = ar ? '🔍 فحص البريد الآن' : '🔍 Check Email Now';
      }
    }
  }

  async function loadPortalSessions() {
    var listEl = document.getElementById('portalActiveSessionsList');
    var countEl = document.getElementById('portalSessionsCountBadge');
    var logoutAllBtn = document.getElementById('revokeAllDevicesBtn');
    if (!listEl) return;

    var ar = isAr();
    var esc = window.PortalApi.escapeHtml;
    var sess = window.PortalAuth ? window.PortalAuth.getSession() : null;

    if (!sess) {
      if (countEl) countEl.textContent = '0';
      if (logoutAllBtn) logoutAllBtn.style.display = 'none';
      listEl.innerHTML = '<div class="ec-desc">' +
        (ar ? 'سجّل الدخول لعرض عدد الأجهزة النشطة على حسابك في هذه البوابة.' : 'Sign in to inspect your active devices on this portal.') +
        '</div>';
      return;
    }

    try {
      var rows = await window.PortalApi.get('/auth/sessions');
      var count = Array.isArray(rows) ? rows.length : 0;
      if (countEl) countEl.textContent = ar ? (count + ' جهاز/جلسة') : (count + ' active');
      if (logoutAllBtn) logoutAllBtn.style.display = count > 0 ? 'inline-flex' : 'none';

      if (!count) {
        listEl.innerHTML = '<div class="ec-desc">' + (ar ? 'لا توجد جلسات نشطة.' : 'No active sessions.') + '</div>';
        return;
      }

      listEl.innerHTML = rows.map(function (r) {
        return '<div class="ec-session-row">' +
          '<div>' +
            '<strong>💻 ' + esc(r.deviceSummary) + '</strong>' +
            '<div class="ec-session-meta" dir="ltr">' +
              (r.maskedIp ? ('IP: ' + esc(r.maskedIp) + ' • ') : '') +
              esc(new Date(r.createdAt).toLocaleString()) +
            '</div>' +
          '</div>' +
          '<button type="button" class="btn-reset" style="padding:5px 10px;font-size:0.78rem;color:var(--danger-color);" data-revoke-session="' + esc(r.id) + '">' +
            (ar ? 'إنهاء' : 'Revoke') +
          '</button>' +
        '</div>';
      }).join('');

      listEl.querySelectorAll('[data-revoke-session]').forEach(function (btn) {
        btn.addEventListener('click', async function () {
          var id = btn.getAttribute('data-revoke-session');
          btn.disabled = true;
          try {
            await window.PortalApi.del('/auth/sessions/' + id);
            await loadPortalSessions();
          } catch (err) {
            btn.disabled = false;
            alert(err.message);
          }
        });
      });
    } catch (err) {
      listEl.innerHTML = '<div class="ec-desc">' + esc(err.message) + '</div>';
    }
  }

  function updateStaticLabels() {
    var ar = isAr();
    var btn = document.getElementById('emailCheckSubmitBtn');
    if (btn && !isChecking) btn.textContent = ar ? '🔍 فحص البريد الآن' : '🔍 Check Email Now';
    var inp = document.getElementById('emailCheckInput');
    if (inp) inp.placeholder = ar ? 'مثال: example@gmail.com' : 'e.g. example@gmail.com';
    var title = document.getElementById('emailCheckTitle');
    if (title) title.textContent = ar ? '📧 فاحص صحة الجيميل والتسرّبات والأجهزة' : '📧 Gmail Validity, Breach & Devices Checker';
    var desc = document.getElementById('emailCheckDesc');
    if (desc) desc.textContent = ar
      ? 'يتحقق من صحة صيغة البريد وفعالية النطاق (DNS MX)، ويفحص إذا ظهر في تسرّبات عالمية (بدون حفظ البريد!)، ويعرض أجهزتك النشطة على البوابة.'
      : 'Verifies email syntax & active MX mail servers, scans public data breaches (never stored!), and shows your real active devices on this portal.';
    var sTitle = document.getElementById('portalSessionsTitle');
    if (sTitle) sTitle.textContent = ar ? '🖥️ أجهزتك النشطة فعلياً على هذه البوابة' : '🖥️ Your Active Devices on This Portal';
    var revokeAll = document.getElementById('revokeAllDevicesBtn');
    if (revokeAll) revokeAll.textContent = ar ? 'تسجيل الخروج من كل الأجهزة' : 'Sign Out All Devices';
    if (lastResult) renderResults(lastResult);
    loadPortalSessions();
  }

  function init() {
    var form = document.getElementById('emailCheckForm');
    if (form) {
      form.addEventListener('submit', function (e) {
        e.preventDefault();
        var inp = document.getElementById('emailCheckInput');
        runCheck(inp ? inp.value : '');
      });
    }

    var revokeAll = document.getElementById('revokeAllDevicesBtn');
    if (revokeAll) {
      revokeAll.addEventListener('click', async function () {
        var ar = isAr();
        if (!window.confirm(ar ? 'هل تريد إنهاء جميع جلساتك على كل الأجهزة؟' : 'Revoke all active sessions on every device?')) return;
        try {
          await window.PortalApi.post('/auth/logout-all', {});
          if (window.PortalAuth) window.PortalAuth.logout();
        } catch (err) {
          alert(err.message);
        }
      });
    }

    window.addEventListener('portal:langChanged', updateStaticLabels);
    window.addEventListener('portal:authChanged', loadPortalSessions);

    updateStaticLabels();
  }

  return { init: init, loadPortalSessions: loadPortalSessions };
})();
