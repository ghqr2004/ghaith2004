window.PortalNavigation = (function () {
  var SECTIONS = ['password-analyzer', 'checklists', 'scams', 'quiz', 'community', 'ai-assistant'];

  function openLocation(loc) {
    var hub = document.getElementById('portal-entry-locations');
    var backBar = document.getElementById('activeLocationBar');
    var currentLbl = document.getElementById('currentLocationLabel');
    var target = loc || 'hub';

    if (hub) hub.classList.toggle('portal-section-hidden', target !== 'hub');
    if (backBar) backBar.classList.toggle('portal-section-hidden', target === 'hub');

    SECTIONS.forEach(function (secId) {
      var el = document.getElementById(secId);
      if (el) el.classList.toggle('portal-section-hidden', target !== secId);
    });

    document.querySelectorAll('.loc-tab-btn').forEach(function (btn) {
      btn.classList.toggle('active', btn.getAttribute('data-loc-btn') === target);
    });
    document.querySelectorAll('.nav-links a[data-loc-target]').forEach(function (a) {
      a.classList.toggle('active', a.getAttribute('data-loc-target') === target);
    });

    if (currentLbl && target !== 'hub') {
      var activeBtn = document.querySelector('.loc-tab-btn[data-loc-btn="' + target + '"]');
      currentLbl.textContent = activeBtn ? activeBtn.textContent.trim() : target;
    }

    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  function init() {
    document.querySelectorAll('[data-loc-btn]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        openLocation(btn.getAttribute('data-loc-btn'));
      });
    });

    document.querySelectorAll('[data-open-loc]').forEach(function (card) {
      card.addEventListener('click', function () {
        openLocation(card.getAttribute('data-open-loc'));
      });
    });

    document.querySelectorAll('.nav-links a[data-loc-target]').forEach(function (a) {
      a.addEventListener('click', function (e) {
        e.preventDefault();
        openLocation(a.getAttribute('data-loc-target'));
      });
    });

    var backBtn = document.getElementById('backToHubBtn');
    if (backBtn) backBtn.addEventListener('click', function () { openLocation('hub'); });

    openLocation('hub');
  }

  return { init: init, openLocation: openLocation };
})();
