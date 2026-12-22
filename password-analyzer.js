/* ============================================================================
   Password Strength & Entropy Analyzer (100% Client-Side Zero-Knowledge!)
   - Raw password NEVER leaves the browser!
   - Optional opt-in saves ONLY anonymized metadata (length/entropy/flags).
   - Fixed: resets label color on empty input + penalizes repeated/sequential chars.
   ============================================================================ */
window.PortalPasswordAnalyzer = (function () {
  var lastMetrics = null;

  function computeMetrics(pwd) {
    var pool = 0;
    var hasLower = /[a-z]/.test(pwd);
    var hasUpper = /[A-Z]/.test(pwd);
    var hasDigit = /[0-9]/.test(pwd);
    var hasSymbol = /[^a-zA-Z0-9]/.test(pwd);
    if (hasLower) pool += 26;
    if (hasUpper) pool += 26;
    if (hasDigit) pool += 10;
    if (hasSymbol) pool += 32;

    var entropy = pool > 0 ? Math.round(pwd.length * Math.log2(pool)) : 0;

    // Penalize obvious repetition or simple ascending sequences
    var hasRepeat = /(.)\1{2,}/.test(pwd);
    var hasSequence = /(0123|1234|2345|3456|4567|5678|6789|abcd|qwerty|password)/i.test(pwd);
    if (hasRepeat) entropy = Math.max(0, entropy - 14);
    if (hasSequence) entropy = Math.max(0, entropy - 16);

    var strengthLevel = entropy < 35 ? 1 : (entropy < 55 ? 2 : (entropy < 75 ? 3 : 4));

    return {
      length: pwd.length,
      entropyBits: entropy,
      strengthLevel: strengthLevel,
      hasUpper: hasUpper,
      hasLower: hasLower,
      hasDigit: hasDigit,
      hasSymbol: hasSymbol,
      hasRepeat: hasRepeat,
      hasSequence: hasSequence
    };
  }

  function init() {
    var input = document.getElementById('passwordInput');
    var toggleBtn = document.getElementById('togglePasswordBtn');
    var meterFill = document.getElementById('meterFill');
    var strengthLabel = document.getElementById('strengthLabel');
    var entropyValue = document.getElementById('entropyValue');
    var tipsList = document.getElementById('passwordTips');
    var saveStatBtn = document.getElementById('savePwdStatBtn');
    var statFeedback = document.getElementById('pwdStatFeedback');
    if (!input) return;

    function update() {
      var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
      var isAr = lang === 'ar';
      var pwd = input.value || '';

      if (toggleBtn) {
        toggleBtn.textContent = input.type === 'password' ? (isAr ? 'إظهار' : 'Show') : (isAr ? 'إخفاء' : 'Hide');
      }

      if (statFeedback) statFeedback.textContent = '';

      if (!pwd) {
        lastMetrics = null;
        if (saveStatBtn) saveStatBtn.disabled = true;
        meterFill.style.width = '0%';
        meterFill.style.backgroundColor = 'var(--primary-color)';
        strengthLabel.textContent = isAr ? 'أدخل كلمة مرور لبدء التحليل' : 'Enter a password to start analyzing';
        strengthLabel.style.color = 'var(--text-color)';
        entropyValue.textContent = isAr ? '0 بت' : '0 Bits';
        tipsList.innerHTML = '<li>' + (isAr
          ? 'أدخل كلمة مرور بطول 12 حرفاً على الأقل مع مزيج من الرموز والأرقام والأحرف الكبيرة والصغيرة.'
          : 'Enter a password of at least 12 characters with a mix of symbols, numbers, and upper/lowercase letters.') + '</li>';
        return;
      }

      var m = computeMetrics(pwd);
      lastMetrics = m;
      if (saveStatBtn) saveStatBtn.disabled = false;

      entropyValue.textContent = m.entropyBits + (isAr ? ' بت' : ' Bits');
      meterFill.style.width = Math.min(100, Math.round((m.entropyBits / 85) * 100)) + '%';

      var level = '';
      var color = '#ef4444';
      if (m.strengthLevel === 1) {
        level = isAr ? 'ضعيفة جداً (سهل كسرها)' : 'Very Weak (Easily Cracked)';
        color = '#ef4444';
      } else if (m.strengthLevel === 2) {
        level = isAr ? 'متوسطة (تحتاج تقوية)' : 'Fair (Needs Strengthening)';
        color = '#f59e0b';
      } else if (m.strengthLevel === 3) {
        level = isAr ? 'قوية (جيدة للاستخدام)' : 'Strong (Good Protection)';
        color = '#38bdf8';
      } else {
        level = isAr ? 'ممتازة (مقاومة عالية جداً)' : 'Excellent (High Brute-Force Resistance)';
        color = '#10b981';
      }

      meterFill.style.backgroundColor = color;
      strengthLabel.textContent = level;
      strengthLabel.style.color = color;

      var tips = [];
      if (m.length < 12) tips.push(isAr ? 'ارفع طول كلمة المرور إلى 12 حرفاً على الأقل.' : 'Increase password length to at least 12 characters.');
      if (!m.hasUpper) tips.push(isAr ? 'أضف أحرفاً إنجليزية كبيرة (A-Z).' : 'Add uppercase letters (A-Z).');
      if (!m.hasLower) tips.push(isAr ? 'أضف أحرفاً إنجليزية صغيرة (a-z).' : 'Add lowercase letters (a-z).');
      if (!m.hasDigit) tips.push(isAr ? 'أضف أرقاماً (0-9).' : 'Include numbers (0-9).');
      if (!m.hasSymbol) tips.push(isAr ? 'أضف رموزاً خاصة مثل (!@#$%^&*).' : 'Add special symbols such as (!@#$%^&*).');
      if (m.hasRepeat) tips.push(isAr ? 'تجنب تكرار نفس الحرف 3 مرات متتالية.' : 'Avoid repeating the same character 3+ times in a row.');
      if (m.hasSequence) tips.push(isAr ? 'تجنب الأنماط الشائعة مثل 1234 أو abcd أو password.' : 'Avoid common sequences like 1234, abcd, qwerty, or password.');
      if (tips.length === 0) {
        tips.push(isAr ? 'ممتاز! كلمة المرور قوية ومتنوعة. تجنب إعادة استخدامها في مواقع أخرى.' : 'Great! Your password is strong and diverse. Avoid reusing it on other websites.');
      }

      tipsList.innerHTML = tips.map(function (t) { return '<li>' + t + '</li>'; }).join('');
    }

    input.addEventListener('input', update);
    if (toggleBtn) {
      toggleBtn.addEventListener('click', function () {
        input.type = input.type === 'password' ? 'text' : 'password';
        update();
      });
    }

    if (saveStatBtn) {
      saveStatBtn.addEventListener('click', async function () {
        if (!lastMetrics) return;
        var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
        saveStatBtn.disabled = true;
        try {
          // Sends ONLY anonymized metrics — never `input.value`!
          await window.PortalApi.post('/password-stats', {
            length: lastMetrics.length,
            entropyBits: lastMetrics.entropyBits,
            strengthLevel: lastMetrics.strengthLevel,
            hasUpper: lastMetrics.hasUpper,
            hasLower: lastMetrics.hasLower,
            hasDigit: lastMetrics.hasDigit,
            hasSymbol: lastMetrics.hasSymbol
          });
          if (statFeedback) {
            statFeedback.style.color = 'var(--success-color)';
            statFeedback.textContent = isAr
              ? '✅ تم حفظ الإحصاءات المجهولة فقط (بدون كلمة المرور).'
              : '✅ Saved anonymized metrics only (no password transmitted).';
          }
        } catch (err) {
          if (statFeedback) {
            statFeedback.style.color = 'var(--danger-color)';
            statFeedback.textContent = err.message;
          }
        } finally {
          saveStatBtn.disabled = !lastMetrics;
        }
      });
    }

    window.addEventListener('portal:langChanged', update);
    update();
  }

  return { init: init };
})();
