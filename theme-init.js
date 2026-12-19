(function () {
  try {
    var savedTheme = localStorage.getItem('portal_theme');
    var themeToApply = 'dark'; // Default to cohesive black/dark theme on first entry
    if (savedTheme === 'light') {
      themeToApply = 'light';
    } else if (savedTheme === 'system') {
      themeToApply = window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
    }
    document.documentElement.setAttribute('data-theme', themeToApply);

    var savedLang = localStorage.getItem('portal_lang') || 'auto';
    var resolvedLang = savedLang;
    if (savedLang === 'auto') {
      var navLang = (navigator.language || 'en').toLowerCase();
      resolvedLang = navLang.startsWith('ar') ? 'ar' : 'en';
    }
    document.documentElement.setAttribute('lang', resolvedLang);
    document.documentElement.setAttribute('dir', resolvedLang === 'ar' ? 'rtl' : 'ltr');
  } catch (e) {
    document.documentElement.setAttribute('data-theme', 'dark');
  }
})();
