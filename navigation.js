window.PortalNavigation = (function () {
  var SECTIONS = ['password-analyzer', 'checklists', 'scams', 'community', 'link-xray', 'ai-assistant'];
  var currentTarget = 'hub';

  function openLocation(loc) {
    var hub = document.getElementById('portal-entry-locations');
    currentTarget = loc || 'hub';

    if (hub) hub.classList.toggle('portal-section-hidden', currentTarget !== 'hub');

    SECTIONS.forEach(function (secId) {
      var el = document.getElementById(secId);
      if (el) el.classList.toggle('portal-section-hidden', currentTarget !== secId);
    });

    document.querySelectorAll('.loc-tab-btn').forEach(function (btn) {
      var isActive = btn.getAttribute('data-loc-btn') === currentTarget;
      btn.classList.toggle('active', isActive);
      if (isActive) {
        btn.setAttribute('aria-current', 'page');
        btn.parentNode.scrollLeft += btn.getBoundingClientRect().left - btn.parentNode.getBoundingClientRect().left - 24;
      } else {
        btn.removeAttribute('aria-current');
      }
    });

    document.body.setAttribute('data-page', currentTarget);
    window.scrollTo(0, 0);
  }

  function init() {
    document.querySelectorAll('[data-loc-btn]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        openLocation(btn.getAttribute('data-loc-btn'));
      });
    });

    document.querySelectorAll('[data-open-loc]').forEach(function (card) {
      card.addEventListener('click', function (e) {
        e.preventDefault();
        openLocation(card.getAttribute('data-open-loc'));
        var preset = card.getAttribute('data-run-preset');
        var presetBtn = preset && document.querySelector('[data-lx-preset="' + preset + '"]');
        if (presetBtn) presetBtn.click();
      });
    });

    openLocation('hub');
  }

  return { init: init, openLocation: openLocation };
})();
