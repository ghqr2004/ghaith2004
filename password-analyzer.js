window.PortalPasswordAnalyzer = (function () {
  function init() {
    var input = document.getElementById('passwordInput');
    var toggleBtn = document.getElementById('togglePasswordBtn');
    var meterFill = document.getElementById('meterFill');
    var strengthLabel = document.getElementById('strengthLabel');
    var entropyValue = document.getElementById('entropyValue');
    var tipsList = document.getElementById('passwordTips');
    if (!input) return;

    function update() {
      var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
      var isAr = lang === 'ar';
      var pwd = input.value || '';

      if (toggleBtn) {
        toggleBtn.textContent = input.type === 'password' ? (isAr ? 'إظهار' : 'Show') : (isAr ? 'إخفاء' : 'Hide');
      }

      if (!pwd) {
        meterFill.style.width = '0%';
        meterFill.style.backgroundColor = 'var(--primary-color)';
        strengthLabel.textContent = isAr ? 'أدخل كلمة مرور لبدء التحليل' : 'Enter a password to start analyzing';
        entropyValue.textContent = isAr ? '0 بت' : '0 Bits';
        tipsList.innerHTML = '<li>' + (isAr
          ? 'أدخل كلمة مرور بطول 12 حرفاً على الأقل مع مزيج من الرموز والأرقام والأحرف الكبيرة والصغيرة.'
          : 'Enter a password of at least 12 characters with a mix of symbols, numbers, and upper/lowercase letters.') + '</li>';
        return;
      }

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
      entropyValue.textContent = entropy + (isAr ? ' بت' : ' Bits');

      var pct = Math.min(100, Math.round((entropy / 85) * 100));
      meterFill.style.width = pct + '%';

      var level = '';
      var color = '#f87171';
      if (entropy < 35) {
        level = isAr ? 'ضعيفة جداً (سهل كسرها)' : 'Very Weak (Easily Cracked)';
        color = '#ef4444';
      } else if (entropy < 55) {
        level = isAr ? 'متوسطة (تحتاج تقوية)' : 'Fair (Needs Strengthening)';
        color = '#f59e0b';
      } else if (entropy < 75) {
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
      if (pwd.length < 12) tips.push(isAr ? 'ارفع طول كلمة المرور إلى 12 حرفاً على الأقل.' : 'Increase password length to at least 12 characters.');
      if (!hasUpper) tips.push(isAr ? 'أضف أحرفاً إنجليزية كبيرة (A-Z).' : 'Add uppercase letters (A-Z).');
      if (!hasLower) tips.push(isAr ? 'أضف أحرفاً إنجليزية صغيرة (a-z).' : 'Add lowercase letters (a-z).');
      if (!hasDigit) tips.push(isAr ? 'أضف أرقاماً (0-9).' : 'Include numbers (0-9).');
      if (!hasSymbol) tips.push(isAr ? 'أضف رموزاً خاصة مثل (!@#$%^&*).' : 'Add special symbols such as (!@#$%^&*).');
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
    window.addEventListener('portal:langChanged', update);
    update();
  }

  return { init: init };
})();
