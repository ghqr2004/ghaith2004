window.PortalQuiz = (function () {
  var QUESTIONS = [
    {
      correct: 1,
      en: {
        q: '1. You receive an email from "admin@uni-security-update.xyz" demanding you reset your password within 1 hour. What should you do?',
        opts: ['Click the link quickly so your account is not locked', 'Ignore the link and check the official university portal directly', 'Reply with your student ID and password'],
        exp: 'Suspicious non-official domains and artificial urgency are classic signs of phishing.'
      },
      ar: {
        q: '1. وصلك بريد من "admin@uni-security-update.xyz" يطلب تحديث كلمة مرورك خلال ساعة وإلا سيُغلق حسابك. ما التصرف الصحيح؟',
        opts: ['الضغط على الرابط بسرعة لحماية الحساب', 'تجاهل الرابط والتحقق من البوابة الجامعية الرسمية مباشرة', 'الرد على الرسالة برقمك الجامعي وكلمة المرور'],
        exp: 'النطاقات غير الرسمية والاستعجال المصطنع من أبرز علامات رسائل التصيد.'
      }
    },
    {
      correct: 2,
      en: {
        q: '2. Which password offers the strongest protection against brute-force attacks?',
        opts: ['Ahmad2004', '123456789012', 'T9#mK2!vL8@pQ4$x'],
        exp: 'Long passwords (12+ chars) combining random upper/lowercase letters, digits, and symbols maximize entropy.'
      },
      ar: {
        q: '2. أي كلمة مرور توفر أقوى حماية ضد هجمات التخمين؟',
        opts: ['Ahmad2004', '123456789012', 'T9#mK2!vL8@pQ4$x'],
        exp: 'كلمات المرور الطويلة (12 خانة فأكثر) التي تمزج بين الأحرف الكبيرة والصغيرة والأرقام والرموز ترفع الإنتروبيا بشكل كبير.'
      }
    },
    {
      correct: 0,
      en: {
        q: '3. A classmate messages you on WhatsApp asking for a 6-digit SMS code that just arrived on your phone. What is happening?',
        opts: ['An account takeover attempt—never share OTP codes', 'A normal WhatsApp backup feature', 'A harmless university attendance verification'],
        exp: 'One-Time Passwords (OTP) are strictly private and are used by attackers to hijack accounts.'
      },
      ar: {
        q: '3. زميل يراسلك على واتساب ويطلب رمزاً من 6 أرقام وصلك للتو عبر SMS. ماذا يحدث؟',
        opts: ['محاولة اختراق لحسابك — لا تشارك رموز التحقق أبداً', 'ميزة طبيعية للنسخ الاحتياطي في واتساب', 'تحقق عادي من الحضور الجامعي'],
        exp: 'رموز التحقق (OTP) سرية للغاية ويستخدمها المهاجمون للاستيلاء على الحسابات.'
      }
    },
    {
      correct: 1,
      en: {
        q: '4. What is the safest habit when using a computer in a university lab?',
        opts: ['Save your password in Chrome for next time', 'Use private browsing, sign out completely, and close the browser', 'Leave your email open if you are coming back in 10 minutes'],
        exp: 'Always sign out and avoid saving credentials on shared or public computers.'
      },
      ar: {
        q: '4. ما هي العادة الأكثر أماناً عند استخدام جهاز في مختبر الجامعة؟',
        opts: ['حفظ كلمة المرور في المتصفح للمرة القادمة', 'استخدام التصفح المتخفي وتسجيل الخروج الكامل وإغلاق المتصفح', 'ترك البريد مفتوحاً إذا كنت ستعود خلال 10 دقائق'],
        exp: 'يجب دائماً تسجيل الخروج وعدم حفظ بيانات الدخول على الأجهزة المشتركة.'
      }
    },
    {
      correct: 2,
      en: {
        q: '5. Why should you disable automatic Wi-Fi connection on your smartphone?',
        opts: ['To increase screen brightness', 'To delete old photos faster', 'To prevent joining rogue or unencrypted public hotspots automatically'],
        exp: 'Auto-connect can link your device to malicious Evil Twin hotspots without your awareness.'
      },
      ar: {
        q: '5. لماذا يُنصح بإيقاف الاتصال التلقائي بشبكات الواي فاي على هاتفك؟',
        opts: ['لزيادة سطوع الشاشة', 'لحذف الصور القديمة بشكل أسرع', 'لمنع الاتصال التلقائي بشبكات عامة مزيفة أو غير مشفرة'],
        exp: 'الاتصال التلقائي قد يربط جهازك بشبكات مزيفة (Evil Twin) دون علمك.'
      }
    }
  ];

  function render() {
    var container = document.getElementById('quizContainer');
    var resultBox = document.getElementById('quizResultBox');
    if (!container) return;
    if (resultBox) resultBox.style.display = 'none';

    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    container.innerHTML = QUESTIONS.map(function (item, idx) {
      var d = item[lang] || item.en;
      return '<div class="quiz-question" data-q-index="' + idx + '">' +
        '<h4>' + d.q + '</h4>' +
        d.opts.map(function (opt, oIdx) {
          return '<label class="quiz-option"><input type="radio" name="quiz_q_' + idx + '" value="' + oIdx + '"><span>' + opt + '</span></label>';
        }).join('') +
        '<div class="quiz-feedback" id="quizFb_' + idx + '" style="display:none;"></div>' +
      '</div>';
    }).join('');
  }

  function grade() {
    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var isAr = lang === 'ar';
    var score = 0;

    QUESTIONS.forEach(function (item, idx) {
      var selected = document.querySelector('input[name="quiz_q_' + idx + '"]:checked');
      var fb = document.getElementById('quizFb_' + idx);
      var d = item[lang] || item.en;
      if (!fb) return;

      fb.style.display = 'block';
      if (selected && Number(selected.value) === item.correct) {
        score++;
        fb.className = 'quiz-feedback correct';
        fb.textContent = (isAr ? '✅ إجابة صحيحة! ' : '✅ Correct! ') + d.exp;
      } else {
        fb.className = 'quiz-feedback wrong';
        fb.textContent = (isAr ? '❌ إجابة غير صحيحة. ' : '❌ Incorrect. ') + d.exp;
      }
    });

    var resultBox = document.getElementById('quizResultBox');
    if (resultBox) {
      resultBox.style.display = 'block';
      var msg = score === QUESTIONS.length
        ? (isAr ? 'ممتاز! وعيك السيبراني عالٍ جداً.' : 'Excellent! Your cybersecurity awareness is top-notch.')
        : (score >= 3
          ? (isAr ? 'جيد جداً! راجع الملاحظات أعلاه لتعزيز حمايتك.' : 'Good job! Review the notes above to strengthen your defense.')
          : (isAr ? 'تحتاج لمراجعة شروحات التصيد وقوائم الحماية.' : 'Review the phishing guides and checklists to improve your score.'));
      resultBox.innerHTML = '<h3 style="color:var(--primary-color);margin-bottom:6px;">' +
        (isAr ? ('نتيجتك: ' + score + ' من ' + QUESTIONS.length) : ('Your Score: ' + score + ' / ' + QUESTIONS.length)) +
        '</h3><p style="color:var(--text-muted);">' + msg + '</p>';
    }
  }

  function init() {
    var submitBtn = document.getElementById('submitQuizBtn');
    if (submitBtn) submitBtn.addEventListener('click', grade);
    window.addEventListener('portal:langChanged', render);
    render();
  }

  return { init: init };
})();
