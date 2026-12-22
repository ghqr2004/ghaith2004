/* ============================================================================
   Phishing Tactics & FAQ Hub (Phase 6 — Backed by PostgreSQL CMS API)
   - All dynamic text safely escaped against XSS
   ============================================================================ */
window.PortalScamsHub = (function () {
  var activeCategory = 'all';
  var cachedItems = [];
  var searchTimer = null;

  function render(items) {
    var grid = document.getElementById('scamGrid');
    if (!grid) return;

    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var isAr = lang === 'ar';
    var esc = window.PortalApi.escapeHtml;

    if (!items || !items.length) {
      grid.innerHTML = '<div class="scam-card"><p>' +
        (isAr ? 'لا توجد نتائج مطابقة للبحث.' : 'No matching guides found.') + '</p></div>';
      return;
    }

    grid.innerHTML = items.map(function (item) {
      var tag = isAr ? item.tagAr : item.tagEn;
      var title = isAr ? item.titleAr : item.titleEn;
      var desc = isAr ? item.descAr : item.descEn;
      var tip = isAr ? item.tipAr : item.tipEn;
      var sevRaw = item.severity;
      var sev = sevRaw === 3 || sevRaw === 'High'
        ? (isAr ? 'خطورة عالية' : 'High')
        : (sevRaw === 2 || sevRaw === 'Medium'
          ? (isAr ? 'خطورة متوسطة' : 'Medium')
          : (sevRaw === 1 || sevRaw === 'Low' ? (isAr ? 'توعوي' : 'Low') : String(sevRaw || '')));

      return '<article class="scam-card">' +
        '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;">' +
          '<span class="scam-card-tag">' + esc(tag) + '</span>' +
          (sev ? '<span class="entropy-badge" style="font-size:0.7rem;">' + esc(sev) + '</span>' : '') +
        '</div>' +
        '<h3>' + esc(title) + '</h3>' +
        '<p>' + esc(desc) + '</p>' +
        '<div class="scam-tip"><strong>' +
          (isAr ? '🛡️ كيف تحمي نفسك: ' : '🛡️ Protection Tip: ') +
        '</strong>' + esc(tip) + '</div>' +
      '</article>';
    }).join('');
  }

  async function loadFromApi() {
    var grid = document.getElementById('scamGrid');
    var searchInput = document.getElementById('searchInput');
    var q = (searchInput ? searchInput.value : '').trim();
    var params = new URLSearchParams({
      category: activeCategory,
      page: '1',
      pageSize: '30'
    });
    if (q) params.set('search', q);

    try {
      var paged = await window.PortalApi.get('/scams?' + params.toString(), { skipAuth: true });
      cachedItems = (paged && paged.items) || [];
      render(cachedItems);
    } catch (e) {
      var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
      if (grid) {
        grid.innerHTML = '<div class="scam-card"><p>' +
          (isAr ? 'تعذر تحميل الأدلة من الخادم. تأكد من تشغيل API على localhost:5080.' : 'Unable to load guides from the API. Ensure the backend is running on localhost:5080.') +
        '</p></div>';
      }
    }
  }

  function init() {
    var searchInput = document.getElementById('searchInput');
    if (searchInput) {
      searchInput.addEventListener('input', function () {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(loadFromApi, 220);
      });
    }

    document.querySelectorAll('.btn-filter').forEach(function (btn) {
      btn.addEventListener('click', function () {
        activeCategory = btn.getAttribute('data-category');
        document.querySelectorAll('.btn-filter').forEach(function (b) { b.classList.remove('active'); });
        btn.classList.add('active');
        loadFromApi();
      });
    });

    window.addEventListener('portal:langChanged', function () {
      render(cachedItems);
    });

    loadFromApi();
  }

  return { init: init, refresh: loadFromApi };
})();
