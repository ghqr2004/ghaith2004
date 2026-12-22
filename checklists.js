/* ============================================================================
   Security Checklists (Phase 6 — Synced with PostgreSQL API)
   ============================================================================ */
window.PortalChecklists = (function () {
  var currentPage = 1;
  var totalPages = 3;
  var itemsByCode = {};
  var cachedPercent = 0;

  function getCheckboxes() {
    return Array.from(document.querySelectorAll('#checklists input[type="checkbox"]'));
  }

  function computeLocalPercent() {
    var boxes = getCheckboxes();
    if (!boxes.length) return 0;
    var checked = boxes.filter(function (b) { return b.checked; }).length;
    return Math.round((checked / boxes.length) * 100);
  }

  function updateProgressUI(serverPercent) {
    cachedPercent = typeof serverPercent === 'number' ? serverPercent : computeLocalPercent();
    var fill = document.getElementById('progressFill');
    var label = document.getElementById('progressPercent');
    var hubBadge = document.getElementById('hubChecklistBadge');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    if (fill) fill.style.width = cachedPercent + '%';
    if (label) label.textContent = cachedPercent + '%';
    if (hubBadge) hubBadge.textContent = cachedPercent + (isAr ? '% مكتمل' : '% Done');
  }

  async function syncFromApi() {
    try {
      var categories = await window.PortalApi.get('/checklists');
      itemsByCode = {};
      var done = 0;
      var total = 0;

      categories.forEach(function (cat) {
        (cat.items || []).forEach(function (item) {
          itemsByCode[item.code] = item.id;
          total++;
          var box = document.getElementById(item.code);
          if (box) {
            box.checked = Boolean(item.isCompleted);
            box.setAttribute('data-item-id', item.id);
          }
          if (item.isCompleted) done++;
        });
      });

      updateProgressUI(total ? Math.round((done / total) * 100) : 0);
    } catch (e) {
      updateProgressUI();
    }
  }

  function showPage(pageNum) {
    currentPage = Math.max(1, Math.min(totalPages, pageNum));
    document.querySelectorAll('.chk-page-panel').forEach(function (panel) {
      panel.classList.toggle('portal-section-hidden', Number(panel.getAttribute('data-chk-panel')) !== currentPage);
    });
    document.querySelectorAll('.chk-page-tab').forEach(function (tab) {
      tab.classList.toggle('active', Number(tab.getAttribute('data-chk-page')) === currentPage);
    });

    var prevBtn = document.getElementById('prevChkPageBtn');
    var nextBtn = document.getElementById('nextChkPageBtn');
    var indicator = document.getElementById('chkPageIndicator');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    if (prevBtn) prevBtn.disabled = currentPage <= 1;
    if (nextBtn) nextBtn.disabled = currentPage >= totalPages;
    if (indicator) {
      indicator.textContent = isAr
        ? ('صفحة ' + currentPage + ' من ' + totalPages)
        : ('Page ' + currentPage + ' of ' + totalPages);
    }
  }

  function init() {
    getCheckboxes().forEach(function (box) {
      box.addEventListener('change', async function () {
        var itemId = box.getAttribute('data-item-id') || itemsByCode[box.id];
        updateProgressUI();
        if (itemId && window.PortalAuth && window.PortalAuth.getSession()) {
          try {
            var progress = await window.PortalApi.put('/checklists/items/' + itemId + '/toggle', {
              isCompleted: box.checked
            });
            updateProgressUI(progress.percent);
          } catch (e) {
            // Revert UI on server error
            box.checked = !box.checked;
            updateProgressUI();
          }
        }
      });
    });

    var resetBtn = document.getElementById('resetChecklistBtn');
    if (resetBtn) {
      resetBtn.addEventListener('click', async function () {
        getCheckboxes().forEach(function (b) { b.checked = false; });
        updateProgressUI(0);
        if (window.PortalAuth && window.PortalAuth.getSession()) {
          try {
            var progress = await window.PortalApi.post('/checklists/reset', {});
            updateProgressUI(progress.percent);
          } catch (e) {}
        }
      });
    }

    document.querySelectorAll('.chk-page-tab').forEach(function (tab) {
      tab.addEventListener('click', function () {
        showPage(Number(tab.getAttribute('data-chk-page')));
      });
    });

    var prevBtn = document.getElementById('prevChkPageBtn');
    var nextBtn = document.getElementById('nextChkPageBtn');
    if (prevBtn) prevBtn.addEventListener('click', function () { showPage(currentPage - 1); });
    if (nextBtn) nextBtn.addEventListener('click', function () { showPage(currentPage + 1); });

    window.addEventListener('portal:langChanged', function () {
      updateProgressUI(cachedPercent);
      showPage(currentPage);
    });

    window.addEventListener('portal:authChanged', syncFromApi);

    showPage(1);
    syncFromApi();
  }

  return {
    init: init,
    getProgressPercent: function () { return cachedPercent; },
    refresh: syncFromApi
  };
})();
