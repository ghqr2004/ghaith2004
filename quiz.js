/* ============================================================================
   Security Self-Assessment Quiz (Phase 6 — Server-Side Grading)
   - Never receives `isCorrect` before submission
   - Preserves selected answers & graded results across language switches
   ============================================================================ */
window.PortalQuiz = (function () {
  var QUIZ_SLUG = 'cyber-awareness-v1';
  var quizData = null;
  var selectedMap = {};   // questionId -> optionId
  var lastResult = null;  // server SubmitQuizResponse

  function render() {
    var container = document.getElementById('quizContainer');
    var resultBox = document.getElementById('quizResultBox');
    if (!container) return;

    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var isAr = lang === 'ar';
    var esc = window.PortalApi.escapeHtml;

    if (!quizData || !quizData.questions) {
      container.innerHTML = '<div class="quiz-question"><p>' +
        (isAr ? 'تعذر تحميل الاختبار من الخادم حالياً.' : 'Unable to load quiz from the server right now.') +
        '</p></div>';
      return;
    }

    var resultMap = {};
    if (lastResult && lastResult.results) {
      lastResult.results.forEach(function (r) { resultMap[r.questionId] = r; });
    }

    container.innerHTML = quizData.questions.map(function (q, idx) {
      var qText = isAr ? q.questionAr : q.questionEn;
      var fb = resultMap[q.id];
      var fbHtml = '';
      if (fb) {
        var exp = isAr ? fb.explanationAr : fb.explanationEn;
        fbHtml = '<div class="quiz-feedback ' + (fb.isCorrect ? 'correct' : 'wrong') + '">' +
          (fb.isCorrect ? (isAr ? '✅ إجابة صحيحة! ' : '✅ Correct! ') : (isAr ? '❌ إجابة غير صحيحة. ' : '❌ Incorrect. ')) +
          esc(exp) + '</div>';
      }

      return '<div class="quiz-question" data-q-id="' + esc(q.id) + '">' +
        '<h4>' + (idx + 1) + '. ' + esc(qText) + '</h4>' +
        q.options.map(function (opt) {
          var optText = isAr ? opt.optionAr : opt.optionEn;
          var checked = selectedMap[q.id] === opt.id ? ' checked' : '';
          return '<label class="quiz-option">' +
            '<input type="radio" name="quiz_q_' + esc(q.id) + '" value="' + esc(opt.id) + '"' + checked + '>' +
            '<span>' + esc(optText) + '</span>' +
          '</label>';
        }).join('') +
        fbHtml +
      '</div>';
    }).join('');

    container.querySelectorAll('input[type="radio"]').forEach(function (radio) {
      radio.addEventListener('change', function () {
        var qEl = radio.closest('.quiz-question');
        if (qEl) selectedMap[qEl.getAttribute('data-q-id')] = radio.value;
      });
    });

    if (resultBox) {
      if (lastResult) {
        resultBox.style.display = 'block';
        var msg = lastResult.score === lastResult.totalQuestions
          ? (isAr ? 'ممتاز! وعيك السيبراني عالٍ جداً.' : 'Excellent! Your cybersecurity awareness is top-notch.')
          : (lastResult.passed
            ? (isAr ? 'جيد جداً! راجع الملاحظات أعلاه لتعزيز حمايتك.' : 'Good job! Review the notes above to strengthen your defense.')
            : (isAr ? 'تحتاج لمراجعة شروحات التصيد وقوائم الحماية.' : 'Review the phishing guides and checklists to improve your score.'));
        resultBox.innerHTML = '<h3 style="color:var(--primary-color);margin-bottom:6px;">' +
          (isAr ? ('نتيجتك: ' + lastResult.score + ' من ' + lastResult.totalQuestions + ' (' + lastResult.percentage + '%)')
                : ('Your Score: ' + lastResult.score + ' / ' + lastResult.totalQuestions + ' (' + lastResult.percentage + '%)')) +
          '</h3><p style="color:var(--text-muted);">' + esc(msg) + '</p>';
      } else {
        resultBox.style.display = 'none';
      }
    }
  }

  async function loadQuiz() {
    try {
      quizData = await window.PortalApi.get('/quizzes/' + QUIZ_SLUG, { skipAuth: true });
      render();
    } catch (e) {
      quizData = null;
      render();
    }
  }

  async function submitQuiz() {
    if (!quizData) return;
    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var answers = Object.keys(selectedMap).map(function (qId) {
      return { questionId: qId, selectedOptionId: selectedMap[qId] };
    });

    try {
      lastResult = await window.PortalApi.post('/quizzes/' + QUIZ_SLUG + '/submit', {
        langUsed: lang,
        answers: answers
      });
      render();
    } catch (err) {
      var resultBox = document.getElementById('quizResultBox');
      if (resultBox) {
        resultBox.style.display = 'block';
        resultBox.textContent = err.message;
      }
    }
  }

  function init() {
    var submitBtn = document.getElementById('submitQuizBtn');
    if (submitBtn) submitBtn.addEventListener('click', submitQuiz);
    window.addEventListener('portal:langChanged', render);
    loadQuiz();
  }

  return { init: init, refresh: loadQuiz };
})();
