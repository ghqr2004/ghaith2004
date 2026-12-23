/* ============================================================================
   3D Cinematic Cybersecurity Login Intro Controller
   - Plays a ~2.8s GPU-accelerated 3D holographic shield + neural canvas intro
     right after login or verified registration
   - Zero external video files, instant load, strictly XSS-safe
   ============================================================================ */
window.PortalSecurityIntro = (function () {
  var overlayEl = null;
  var rafId = null;
  var timers = [];
  var isPlaying = false;

  function clearTimers() {
    while (timers.length) {
      clearTimeout(timers.pop());
    }
    if (rafId) {
      cancelAnimationFrame(rafId);
      rafId = null;
    }
  }

  function ensureDom() {
    if (overlayEl) return overlayEl;
    var div = document.createElement('div');
    div.id = 'cyberSecurityIntroOverlay';
    div.className = 'cyber-intro-overlay';
    div.setAttribute('role', 'dialog');
    div.setAttribute('aria-modal', 'true');
    div.innerHTML =
      '<canvas id="cyberIntroCanvas" class="cyber-intro-canvas"></canvas>' +
      '<div class="cyber-intro-vignette"></div>' +
      '<div class="cyber-intro-stage">' +
        '<div class="cyber-shield-3d">' +
          '<div class="cyber-hex-pulse"></div>' +
          '<div class="cyber-orbit cyber-orbit-1"></div>' +
          '<div class="cyber-orbit cyber-orbit-2"></div>' +
          '<div class="cyber-orbit cyber-orbit-3"></div>' +
          '<div class="cyber-shield-core">' +
            '<svg class="cyber-shield-svg" viewBox="0 0 100 112" aria-hidden="true">' +
              '<path class="cyber-shield-path" d="M50 6 L92 22 L88 64 C84 86 67 100 50 106 C33 100 16 86 12 64 L8 22 Z"/>' +
            '</svg>' +
            '<span class="cyber-shield-glyph" id="cyberIntroGlyph">🔐</span>' +
            '<div class="cyber-scan-line"></div>' +
          '</div>' +
        '</div>' +
        '<div class="cyber-intro-brand">CYBERSECURITY AWARENESS PORTAL</div>' +
        '<h2 class="cyber-intro-title" id="cyberIntroTitle">جاري التحقق من الأمان</h2>' +
        '<div class="cyber-intro-user" id="cyberIntroUser" dir="ltr"></div>' +
        '<div class="cyber-intro-status" id="cyberIntroStatus"></div>' +
        '<div class="cyber-intro-bar"><div class="cyber-intro-bar-fill" id="cyberIntroBarFill"></div></div>' +
        '<div class="cyber-intro-pct" id="cyberIntroPct">0%</div>' +
      '</div>' +
      '<button type="button" class="cyber-intro-skip" id="cyberIntroSkipBtn">تخطي ⏭</button>';

    document.body.appendChild(div);
    overlayEl = div;

    var skipBtn = document.getElementById('cyberIntroSkipBtn');
    if (skipBtn) {
      skipBtn.addEventListener('click', finishIntro);
    }

    return div;
  }

  function startNeuralCanvas(canvas) {
    if (!canvas) return;
    var ctx = canvas.getContext('2d');
    if (!ctx) return;

    var dpr = Math.min(window.devicePixelRatio || 1, 2);
    function resize() {
      canvas.width = Math.max(1, Math.floor(window.innerWidth * dpr));
      canvas.height = Math.max(1, Math.floor(window.innerHeight * dpr));
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    }
    resize();

    var w = window.innerWidth;
    var h = window.innerHeight;
    var nodeCount = Math.min(58, Math.max(28, Math.floor((w * h) / 22000)));
    var nodes = [];
    for (var i = 0; i < nodeCount; i++) {
      nodes.push({
        x: Math.random() * w,
        y: Math.random() * h,
        vx: (Math.random() - 0.5) * 0.9,
        vy: (Math.random() - 0.5) * 0.9,
        r: 1.4 + Math.random() * 2.2
      });
    }

    var pulseRadius = 40;
    var startTime = performance.now();

    function draw(now) {
      if (!isPlaying) return;
      var elapsed = now - startTime;
      var granted = overlayEl && overlayEl.classList.contains('granted');
      var accentRgb = granted ? '16, 185, 129' : '56, 189, 248';

      w = window.innerWidth;
      h = window.innerHeight;
      ctx.clearRect(0, 0, w, h);

      // Subtle perspective cyber grid at bottom
      ctx.save();
      ctx.strokeStyle = 'rgba(' + accentRgb + ', 0.08)';
      ctx.lineWidth = 1;
      var horizonY = h * 0.62;
      var cx = w * 0.5;
      for (var gx = -8; gx <= 8; gx++) {
        ctx.beginPath();
        ctx.moveTo(cx + gx * 42, horizonY);
        ctx.lineTo(cx + gx * 220, h);
        ctx.stroke();
      }
      var shift = (elapsed * 0.06) % 36;
      for (var gy = 0; gy < 9; gy++) {
        var y = horizonY + Math.pow((gy * 36 + shift) / 320, 1.8) * (h - horizonY);
        if (y <= h) {
          ctx.beginPath();
          ctx.moveTo(0, y);
          ctx.lineTo(w, y);
          ctx.stroke();
        }
      }
      ctx.restore();

      // Expanding center radar pulse ring
      pulseRadius = (elapsed * 0.19) % Math.max(w, h) * 0.62;
      var ringAlpha = Math.max(0, 0.35 - pulseRadius / (Math.max(w, h) * 0.55));
      ctx.beginPath();
      ctx.arc(cx, h * 0.44, pulseRadius, 0, Math.PI * 2);
      ctx.strokeStyle = 'rgba(' + accentRgb + ', ' + ringAlpha.toFixed(3) + ')';
      ctx.lineWidth = 1.6;
      ctx.stroke();

      // Drifting neural security nodes + connecting beams
      for (var i = 0; i < nodes.length; i++) {
        var a = nodes[i];
        a.x += a.vx;
        a.y += a.vy;
        if (a.x < 0 || a.x > w) a.vx *= -1;
        if (a.y < 0 || a.y > h) a.vy *= -1;

        for (var j = i + 1; j < nodes.length; j++) {
          var b = nodes[j];
          var dx = a.x - b.x;
          var dy = a.y - b.y;
          var dist = Math.sqrt(dx * dx + dy * dy);
          if (dist < 135) {
            var alpha = (1 - dist / 135) * 0.28;
            ctx.beginPath();
            ctx.moveTo(a.x, a.y);
            ctx.lineTo(b.x, b.y);
            ctx.strokeStyle = 'rgba(' + accentRgb + ', ' + alpha.toFixed(3) + ')';
            ctx.lineWidth = 1;
            ctx.stroke();
          }
        }

        ctx.beginPath();
        ctx.arc(a.x, a.y, a.r, 0, Math.PI * 2);
        ctx.fillStyle = 'rgba(' + accentRgb + ', 0.78)';
        ctx.fill();
      }

      rafId = requestAnimationFrame(draw);
    }

    rafId = requestAnimationFrame(draw);
  }

  function finishIntro() {
    if (!overlayEl || !isPlaying) return;
    isPlaying = false;
    clearTimers();
    overlayEl.classList.add('exiting');
    setTimeout(function () {
      if (overlayEl) {
        overlayEl.classList.remove('active', 'exiting', 'granted');
      }
    }, 520);
  }

  function play(user) {
    // Respect user reduced-motion preference gracefully
    if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      return;
    }

    clearTimers();
    var el = ensureDom();
    var isAr = Boolean(window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar');

    var titleEl = document.getElementById('cyberIntroTitle');
    var userEl = document.getElementById('cyberIntroUser');
    var statusEl = document.getElementById('cyberIntroStatus');
    var barFill = document.getElementById('cyberIntroBarFill');
    var pctEl = document.getElementById('cyberIntroPct');
    var glyphEl = document.getElementById('cyberIntroGlyph');
    var skipBtn = document.getElementById('cyberIntroSkipBtn');
    var canvas = document.getElementById('cyberIntroCanvas');

    var displayHandle = (user && (user.username || user.fullName)) ? String(user.username || user.fullName) : '';

    el.classList.remove('exiting', 'granted');
    if (titleEl) titleEl.textContent = isAr ? 'بوابة التوعية بالأمن السيبراني' : 'Verifying Security Session';
    if (userEl) userEl.textContent = displayHandle;
    if (glyphEl) glyphEl.textContent = '🛡️';
    if (barFill) barFill.style.width = '8%';
    if (pctEl) pctEl.textContent = '8%';
    if (skipBtn) skipBtn.textContent = isAr ? 'تخطي ⏭' : 'Skip ⏭';

    var steps = isAr
      ? [
          { t: 0,    pct: 18,  msg: '🔐 جاري التحقق من الهوية الرقمية...' },
          { t: 680,  pct: 52,  msg: '🛡️ فحص الجلسة المشفّرة (JWT + RLS)...' },
          { t: 1380, pct: 84,  msg: '⚡ تهيئة درع الخصوصية وأدوات الحماية...' },
          { t: 2050, pct: 100, msg: '✅ تم التحقق بنجاح — مرحباً بك!', granted: true }
        ]
      : [
          { t: 0,    pct: 18,  msg: '🔐 Verifying digital identity...' },
          { t: 680,  pct: 52,  msg: '🛡️ Validating encrypted session (JWT + RLS)...' },
          { t: 1380, pct: 84,  msg: '⚡ Initializing Zero-Knowledge shield...' },
          { t: 2050, pct: 100, msg: '✅ Access Granted — Welcome!', granted: true }
        ];

    isPlaying = true;
    // Trigger reflow so CSS transition fades in cleanly
    void el.offsetWidth;
    el.classList.add('active');
    startNeuralCanvas(canvas);

    steps.forEach(function (step) {
      timers.push(setTimeout(function () {
        if (!isPlaying) return;
        if (statusEl) statusEl.textContent = step.msg;
        if (barFill) barFill.style.width = step.pct + '%';
        if (pctEl) pctEl.textContent = step.pct + '%';
        if (step.granted) {
          el.classList.add('granted');
          if (glyphEl) glyphEl.textContent = '✓';
        }
      }, step.t));
    });

    // Total duration ~2.85 seconds, then smooth cinematic reveal
    timers.push(setTimeout(finishIntro, 2850));
  }

  return { play: play, skip: finishIntro };
})();
