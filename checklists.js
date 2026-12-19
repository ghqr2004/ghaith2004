window.PortalChecklists = (function () {
  var STORAGE_KEY = 'portal_checklist_state_v1';
  var currentPage = 1;
  var totalPages = 3;

  function getCheckboxes() {
    return Array.from(document.querySelectorAll('#checklists input[type="checkbox"]'));
  }

  function getProgressPercent() {
    var boxes = getCheckboxes();
    if (!boxes.length) return 0;
    var checked = boxes.filter(function (b) { return b.checked; }).length;
    return Math.round((checked / boxes.length) * 100);
  }

  function updateProgressUI() {
    var pct = getProgressPercent();
    var fill = document.getElementById('progressFill');
    var label = document.getElementById('progressPercent');
    var hubBadge = document.getElementById('hubChecklistBadge');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    if (fill) fill.style.width = pct + '%';
    if (label) label.textContent = pct + '%';
    if (hubBadge) hubBadge.textContent = pct + (isAr ? '% مكتمل' : '% Done');
  }

  function saveState() {
    var state = {};
    getCheckboxes().forEach(function (b) { state[b.id] = b.checked; });
    localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
    updateProgressUI();
  }

  function loadState() {
    try {
      var state = JSON.parse(localStorage.getItem(STORAGE_KEY) || '{}');
      getCheckboxes().forEach(function (b) { b.checked = Boolean(state[b.id]); });
    } catch (e) {}
    updateProgressUI();
  }

  function showPage(pageNum) {
    currentPage = Math.max(1, Math.min(totalPages, pageNum));
    document.querySelectorAll('.chk-page-panel').forEach(function (panel) {
      var num = Number(panel.getAttribute('data-chk-panel'));
      panel.classList.toggle('portal-section-hidden', num !== currentPage);
    });
    document.querySelectorAll('.chk-page-tab').forEach(function (tab) {
      var num = Number(tab.getAttribute('data-chk-page'));
      tab.classList.toggle('active', num === currentPage);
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
      box.addEventListener('change', saveState);
    });

    var resetBtn = document.getElementById('resetChecklistBtn');
    if (resetBtn) {
      resetBtn.addEventListener('click', function () {
        getCheckboxes().forEach(function (b) { b.checked = false; });
        saveState();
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
      updateProgressUI();
      showPage(currentPage);
    });

    loadState();
    showPage(1);
  }

  return { init: init, getProgressPercent: getProgressPercent };
})();
