window.PortalThemeLang = (function () {
  function getResolvedLang() {
    var pref = localStorage.getItem('portal_lang') || 'auto';
    if (pref === 'auto') {
      return (navigator.language || 'en').toLowerCase().startsWith('ar') ? 'ar' : 'en';
    }
    return pref === 'ar' ? 'ar' : 'en';
  }

  function applyTheme(option) {
    localStorage.setItem('portal_theme', option);
    var resolved = option;
    if (option === 'system') {
      resolved = window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
    }
    document.documentElement.setAttribute('data-theme', resolved);
    document.querySelectorAll('.theme-btn').forEach(function (btn) {
      btn.classList.toggle('active', btn.getAttribute('data-theme-option') === option);
    });
  }

  function applyLang(option) {
    localStorage.setItem('portal_lang', option);
    var lang = getResolvedLang();
    document.documentElement.setAttribute('lang', lang);
    document.documentElement.setAttribute('dir', lang === 'ar' ? 'rtl' : 'ltr');
    document.title = lang === 'ar'
      ? 'بوابة التوعية بالأمن السيبراني | University Cybersecurity Portal'
      : 'Cybersecurity Awareness Portal | بوابة التوعية بالأمن السيبراني';

    var dict = (window.PORTAL_I18N && window.PORTAL_I18N[lang]) || window.PORTAL_I18N.en;
    document.querySelectorAll('[data-i18n]').forEach(function (el) {
      var key = el.getAttribute('data-i18n');
      if (dict[key]) el.textContent = dict[key];
    });
    document.querySelectorAll('[data-i18n-placeholder]').forEach(function (el) {
      var key = el.getAttribute('data-i18n-placeholder');
      if (dict[key]) el.setAttribute('placeholder', dict[key]);
    });

    document.querySelectorAll('.lang-btn').forEach(function (btn) {
      var btnOpt = btn.getAttribute('data-lang-option');
      btn.classList.toggle('active', btnOpt === option || (option === 'auto' && btnOpt === lang));
    });

    window.dispatchEvent(new CustomEvent('portal:langChanged', { detail: { lang: lang } }));
  }

  function init() {
    var savedTheme = localStorage.getItem('portal_theme') || 'system';
    var savedLang = localStorage.getItem('portal_lang') || 'auto';

    document.querySelectorAll('.theme-btn').forEach(function (btn) {
      btn.addEventListener('click', function () {
        applyTheme(btn.getAttribute('data-theme-option'));
      });
    });

    document.querySelectorAll('.lang-btn').forEach(function (btn) {
      btn.addEventListener('click', function () {
        applyLang(btn.getAttribute('data-lang-option'));
      });
    });

    if (window.matchMedia) {
      var mq = window.matchMedia('(prefers-color-scheme: light)');
      var onChange = function () {
        if ((localStorage.getItem('portal_theme') || 'system') === 'system') {
          applyTheme('system');
        }
      };
      if (mq.addEventListener) mq.addEventListener('change', onChange);
      else if (mq.addListener) mq.addListener(onChange);
    }

    applyTheme(savedTheme);
    applyLang(savedLang);
  }

  return { init: init, getLang: getResolvedLang, applyTheme: applyTheme, applyLang: applyLang };
})();
