/* ============================================================================
   CyberPortal Authentication (Phase 6 + Email / 2FA Login Verification)
   - Backed by ASP.NET Core 8 JWT + Rotating Refresh Tokens + BCrypt + RBAC
   - Two-Factor Authentication (6-digit Email OTP / Demo fallback) on Sign In
   - Client-side OWNER_DIGEST removed completely for real security
   ============================================================================ */
window.PortalAuth = (function () {
  var currentUser = null;
  var mode = 'login'; // 'login' | 'register' | 'owner'
  var pendingStage = null; // null | 'register' | 'login2fa'
  var pendingIdentifier = null;
  var pendingRegistrationToken = null;
  var pendingChallengeToken = null;
  var pendingMaskedEmail = null;
  var pendingEmailSent = false;
  var pendingDemoCode = null;
  var pendingExpiresAt = null;
  var expiryTimerId = null;
  var resendTimerId = null;
  var resendCooldownSec = 0;

  function isOwnerUser(user) {
    return Boolean(user && Array.isArray(user.roles) && user.roles.indexOf('SuperAdmin') !== -1);
  }

  function isArLang() {
    return Boolean(window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar');
  }

  function getSession() {
    if (!currentUser) return null;
    return {
      id: currentUser.id,
      name: currentUser.fullName,
      username: currentUser.username,
      email: currentUser.email,
      major: currentUser.major,
      roles: currentUser.roles || [],
      permissions: currentUser.permissions || [],
      isOwner: isOwnerUser(currentUser)
    };
  }

  function setUser(user) {
    currentUser = user || null;
    updateNavbarUser();
    window.dispatchEvent(new CustomEvent('portal:authChanged', { detail: getSession() }));
  }

  function showError(msg) {
    var err = document.getElementById('authErrorBox');
    var ok = document.getElementById('authSuccessBox');
    if (ok) ok.classList.remove('show');
    if (err) {
      err.textContent = msg;
      err.classList.add('show');
    }
  }

  function showSuccess(msg) {
    var err = document.getElementById('authErrorBox');
    var ok = document.getElementById('authSuccessBox');
    if (err) err.classList.remove('show');
    if (ok) {
      ok.textContent = msg;
      ok.classList.add('show');
    }
  }

  function clearAlerts() {
    var err = document.getElementById('authErrorBox');
    var ok = document.getElementById('authSuccessBox');
    if (err) err.classList.remove('show');
    if (ok) ok.classList.remove('show');
  }

  function stopTimers() {
    if (expiryTimerId) {
      clearInterval(expiryTimerId);
      expiryTimerId = null;
    }
    if (resendTimerId) {
      clearInterval(resendTimerId);
      resendTimerId = null;
    }
    resendCooldownSec = 0;
  }

  function formatRemaining(ms) {
    var totalSec = Math.max(0, Math.floor(ms / 1000));
    var min = Math.floor(totalSec / 60);
    var sec = totalSec % 60;
    return (min < 10 ? '0' : '') + min + ':' + (sec < 10 ? '0' : '') + sec;
  }

  function renderExpiryTimer() {
    var timerEl = document.getElementById('verifyExpiryTimer');
    if (!timerEl) return;
    if (!pendingStage || !pendingExpiresAt) {
      timerEl.textContent = '';
      return;
    }
    var remaining = new Date(pendingExpiresAt).getTime() - Date.now();
    var isAr = isArLang();
    if (remaining <= 0) {
      timerEl.textContent = isAr
        ? 'انتهت صلاحية الرمز — اضغط إعادة إرسال.'
        : 'Code expired — click Resend Code.';
      return;
    }
    timerEl.textContent = isAr
      ? ('صلاحية الرمز: ' + formatRemaining(remaining))
      : ('Expires in ' + formatRemaining(remaining));
  }

  function renderResendButton() {
    var btn = document.getElementById('resendOtpBtn');
    if (!btn) return;
    var isAr = isArLang();
    if (resendCooldownSec > 0) {
      btn.disabled = true;
      btn.textContent = isAr
        ? ('إعادة الإرسال (' + resendCooldownSec + 'ث)')
        : ('Resend (' + resendCooldownSec + 's)');
    } else {
      btn.disabled = false;
      btn.textContent = isAr ? 'إعادة إرسال الرمز' : 'Resend Code';
    }
  }

  function startResendCooldown(seconds) {
    if (resendTimerId) clearInterval(resendTimerId);
    resendCooldownSec = seconds;
    renderResendButton();
    resendTimerId = setInterval(function () {
      resendCooldownSec = Math.max(0, resendCooldownSec - 1);
      renderResendButton();
      if (resendCooldownSec <= 0) {
        clearInterval(resendTimerId);
        resendTimerId = null;
      }
    }, 1000);
  }

  function startExpiryTimer() {
    if (expiryTimerId) clearInterval(expiryTimerId);
    renderExpiryTimer();
    if (pendingExpiresAt) {
      expiryTimerId = setInterval(renderExpiryTimer, 1000);
    }
  }

  function updateVerificationBoxUI() {
    var verifyBox = document.getElementById('verificationStepBox');
    var titleEl = document.getElementById('verifyBoxTitle');
    var emailEl = document.getElementById('verifyEmailTarget');
    var demoWrap = document.getElementById('demoOtpWrapper');
    var demoLabel = document.getElementById('demoOtpLabel');
    var otpDisplay = document.getElementById('generatedOtpDisplay');
    var hintEl = document.getElementById('verifyBoxHint');
    var cancelBtn = document.getElementById('cancelOtpBtn');
    var isAr = isArLang();

    if (!verifyBox) return;
    if (!pendingStage) {
      verifyBox.style.display = 'none';
      return;
    }

    var is2Fa = pendingStage === 'login2fa';
    verifyBox.style.display = 'block';

    if (titleEl) {
      titleEl.textContent = is2Fa
        ? (isAr ? '🔐 رمز المصادقة الثنائية (2FA)' : '🔐 Two-Factor Authentication (2FA)')
        : (isAr ? '✅ رمز تأكيد البريد الإلكتروني' : '✅ Email Verification Code');
    }

    if (emailEl) {
      if (pendingMaskedEmail) {
        emailEl.textContent = pendingMaskedEmail;
        emailEl.style.display = 'inline-block';
      } else {
        emailEl.style.display = 'none';
      }
    }

    if (demoWrap && otpDisplay) {
      if (pendingDemoCode) {
        demoWrap.style.display = 'block';
        otpDisplay.textContent = pendingDemoCode;
        if (demoLabel) {
          demoLabel.textContent = isAr
            ? 'وضع التجربة — رمز التحقق المؤقت:'
            : 'Demo Mode — Temporary 6-Digit Code:';
        }
      } else {
        demoWrap.style.display = 'none';
        otpDisplay.textContent = '------';
      }
    }

    if (hintEl) {
      if (is2Fa) {
        hintEl.textContent = pendingEmailSent
          ? (isAr ? 'أدخل الرمز المكوّن من 6 أرقام المرسل إلى بريدك الإلكتروني (Gmail) لإتمام الدخول:' : 'Enter the 6-digit verification code sent to your email to complete sign-in:')
          : (isAr ? 'أدخل رمز التحقق المكوّن من 6 أرقام أدناه لإتمام تسجيل الدخول:' : 'Enter the 6-digit verification code below to complete sign-in:');
      } else {
        hintEl.textContent = pendingEmailSent
          ? (isAr ? 'أدخل الرمز المكوّن من 6 أرقام المرسل إلى بريدك الإلكتروني لتفعيل حسابك:' : 'Enter the 6-digit code sent to your email to activate your account:')
          : (isAr ? 'أدخل رمز التأكيد المكوّن من 6 أرقام أدناه لتفعيل حسابك:' : 'Enter the 6-digit confirmation code below to activate your account:');
      }
    }

    if (cancelBtn) {
      cancelBtn.textContent = isAr ? 'رجوع' : 'Back';
    }

    renderExpiryTimer();
    renderResendButton();
  }

  function clearPendingVerification() {
    stopTimers();
    pendingStage = null;
    pendingIdentifier = null;
    pendingRegistrationToken = null;
    pendingChallengeToken = null;
    pendingMaskedEmail = null;
    pendingEmailSent = false;
    pendingDemoCode = null;
    pendingExpiresAt = null;
  }

  function updateFieldVisibility() {
    var inOtp = Boolean(pendingStage);
    var isReg = mode === 'register' && !inOtp;

    document.getElementById('authNameGroup').style.display = isReg ? 'block' : 'none';
    document.getElementById('authUsernameGroup').style.display = isReg ? 'block' : 'none';
    document.getElementById('authMajorGroup').style.display = isReg ? 'block' : 'none';
    document.getElementById('authEmailGroup').style.display = inOtp ? 'none' : 'block';
    document.getElementById('authPasswordGroup').style.display = inOtp ? 'none' : 'block';
    document.getElementById('authOwnerKeyGroup').style.display = 'none';
    updateVerificationBoxUI();
  }

  function updateSubmitButtonLabel() {
    var submitBtn = document.getElementById('authSubmitBtn');
    if (!submitBtn) return;
    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var dict = (window.PORTAL_I18N && window.PORTAL_I18N[lang]) || window.PORTAL_I18N.en;
    if (pendingStage === 'login2fa') {
      submitBtn.textContent = lang === 'ar' ? 'تأكيد الرمز وتسجيل الدخول' : 'Verify Code & Sign In';
      return;
    }
    if (pendingStage === 'register') {
      submitBtn.textContent = lang === 'ar' ? 'تأكيد الرمز وتفعيل الحساب' : 'Verify Code & Activate Account';
      return;
    }
    submitBtn.textContent = mode === 'owner'
      ? dict.auth_submit_owner
      : (mode === 'register' ? dict.auth_submit_register : dict.auth_submit_login);
  }

  function setMode(nextMode) {
    mode = nextMode;
    clearPendingVerification();
    clearAlerts();

    var isLogin = mode === 'login';
    var isReg = mode === 'register';
    var isOwner = mode === 'owner';

    var tabLogin = document.getElementById('tabLoginBtn');
    var tabReg = document.getElementById('tabRegisterBtn');
    var tabOwner = document.getElementById('tabOwnerBtn');
    if (tabLogin) tabLogin.classList.toggle('active', isLogin);
    if (tabReg) tabReg.classList.toggle('active', isReg);
    if (tabOwner) tabOwner.classList.toggle('active', isOwner);

    var otpInput = document.getElementById('authOtpInput');
    if (otpInput) otpInput.value = '';

    updateFieldVisibility();
    updateSubmitButtonLabel();
  }

  function openVerificationStep(opts) {
    pendingStage = opts.stage;
    pendingIdentifier = opts.identifier || null;
    pendingRegistrationToken = opts.registrationToken || null;
    pendingChallengeToken = opts.challengeToken || null;
    pendingMaskedEmail = opts.maskedEmail || null;
    pendingEmailSent = Boolean(opts.emailSent);
    pendingDemoCode = opts.demoOtpCode || null;
    pendingExpiresAt = opts.expiresAt || null;

    var otpInput = document.getElementById('authOtpInput');
    if (otpInput) {
      otpInput.value = '';
    }

    updateFieldVisibility();
    updateSubmitButtonLabel();
    startExpiryTimer();
    startResendCooldown(30);

    if (otpInput) {
      setTimeout(function () { otpInput.focus(); }, 60);
    }
  }

  function openModal(initialMode) {
    var overlay = document.getElementById('authGateOverlay');
    if (overlay) overlay.classList.remove('hidden');
    if (initialMode) setMode(initialMode);
  }

  function closeModal() {
    var overlay = document.getElementById('authGateOverlay');
    if (overlay) overlay.classList.add('hidden');
  }

  function updateNavbarUser() {
    var sess = getSession();
    var navName = document.getElementById('navUserName');
    var ownerPill = document.getElementById('ownerBadgePill');
    var myUserBadge = document.getElementById('currentMyUsernameBadge');
    var isAr = isArLang();

    if (sess) {
      if (navName) navName.textContent = sess.username || sess.name;
      if (ownerPill) ownerPill.style.display = sess.isOwner ? 'inline-flex' : 'none';
      if (myUserBadge) myUserBadge.textContent = sess.username || '@user';
      closeModal();
    } else {
      if (navName) navName.textContent = isAr ? 'الحساب' : 'Account';
      if (ownerPill) ownerPill.style.display = 'none';
      openModal(mode);
    }
  }

  async function restoreSession() {
    var tokens = window.PortalApi.getTokens();
    if (!tokens || !tokens.accessToken) {
      setUser(null);
      return;
    }
    try {
      var me = await window.PortalApi.get('/auth/me');
      setUser(me);
    } catch (e) {
      window.PortalApi.clearTokens();
      setUser(null);
    }
  }

  async function finishAuthenticatedSession(authRes, isAr) {
    if (mode === 'owner' && !isOwnerUser(authRes.user)) {
      await window.PortalApi.post('/auth/logout', { refreshToken: authRes.refreshToken }, { skipAuth: true });
      clearPendingVerification();
      updateFieldVisibility();
      updateSubmitButtonLabel();
      showError(isAr ? 'هذا الحساب لا يملك صلاحيات مالك الموقع (SuperAdmin).' : 'This account does not have Site Owner (SuperAdmin) privileges.');
      return;
    }

    window.PortalApi.setTokens(authRes);
    document.getElementById('authPasswordInput').value = '';
    clearPendingVerification();
    setUser(authRes.user);
    try {
      if (window.PortalSecurityIntro) window.PortalSecurityIntro.play(authRes.user);
    } catch (e) {}
  }

  async function handleResendOtp() {
    if (!pendingStage || resendCooldownSec > 0) return;
    clearAlerts();
    var isAr = isArLang();
    var resendBtn = document.getElementById('resendOtpBtn');
    if (resendBtn) {
      resendBtn.disabled = true;
      resendBtn.textContent = isAr ? 'جاري الإرسال...' : 'Sending...';
    }

    try {
      if (pendingStage === 'login2fa') {
        var res2fa = await window.PortalApi.post('/auth/login/resend-2fa', {
          challengeToken: pendingChallengeToken
        }, { skipAuth: true });

        openVerificationStep({
          stage: 'login2fa',
          challengeToken: res2fa.challengeToken,
          maskedEmail: res2fa.maskedEmail,
          emailSent: res2fa.twoFactorSentViaEmail,
          demoOtpCode: res2fa.demoOtpCode,
          expiresAt: res2fa.expiresAt
        });

        showSuccess(res2fa.twoFactorSentViaEmail
          ? (isAr ? 'تم إرسال رمز تحقق جديد إلى بريدك الإلكتروني.' : 'A new verification code was sent to your email.')
          : (isAr ? 'تم توليد رمز تحقق تجريبي جديد أدناه.' : 'A new demo verification code is shown below.'));
        return;
      }

      if (pendingStage === 'register') {
        var regResend = await window.PortalApi.post('/auth/resend-otp', {
          identifier: pendingIdentifier,
          registrationToken: pendingRegistrationToken
        }, { skipAuth: true });

        pendingEmailSent = Boolean(regResend.emailSent);
        pendingDemoCode = regResend.demoOtpCode || null;
        if (regResend.registrationToken) {
          pendingRegistrationToken = regResend.registrationToken;
        }
        pendingExpiresAt = regResend.expiresAt || new Date(Date.now() + 10 * 60 * 1000).toISOString();
        updateVerificationBoxUI();
        startExpiryTimer();
        startResendCooldown(30);

        showSuccess(regResend.emailSent
          ? (isAr ? 'تم إرسال رمز تأكيد جديد إلى بريدك الإلكتروني (تحقق من Inbox أو Spam).' : 'A new confirmation code was sent to your email (check Inbox or Spam).')
          : (isAr ? 'تم توليد رمز تأكيد جديد.' : 'A new confirmation code has been generated.'));
      }
    } catch (err) {
      startResendCooldown(5);
      showError(err.message || (isAr ? 'تعذّرت إعادة إرسال الرمز.' : 'Failed to resend code.'));
    }
  }

  function handleCancelOtp() {
    clearPendingVerification();
    clearAlerts();
    var otpInput = document.getElementById('authOtpInput');
    if (otpInput) otpInput.value = '';
    updateFieldVisibility();
    updateSubmitButtonLabel();
  }

  async function handleSubmit(e) {
    e.preventDefault();
    clearAlerts();
    var isAr = isArLang();
    var submitBtn = document.getElementById('authSubmitBtn');
    if (submitBtn) {
      submitBtn.disabled = true;
      submitBtn.textContent = isAr ? '⏳ جاري التحقق...' : '⏳ Please wait...';
    }

    try {
      if (pendingStage === 'login2fa') {
        var code2fa = (document.getElementById('authOtpInput').value || '').replace(/\D/g, '').trim();
        if (!/^\d{6}$/.test(code2fa)) {
          showError(isAr ? 'يرجى إدخال رمز التحقق المكوّن من 6 أرقام.' : 'Please enter the 6-digit verification code.');
          return;
        }

        var verifiedAuth = await window.PortalApi.post('/auth/login/verify-2fa', {
          challengeToken: pendingChallengeToken,
          otpCode: code2fa
        }, { skipAuth: true });

        await finishAuthenticatedSession(verifiedAuth, isAr);
        return;
      }

      if (pendingStage === 'register') {
        var otpVal = (document.getElementById('authOtpInput').value || '').replace(/\D/g, '').trim();
        if (!/^\d{6}$/.test(otpVal)) {
          showError(isAr ? 'يرجى إدخال رمز التأكيد المكوّن من 6 أرقام.' : 'Please enter the 6-digit confirmation code.');
          return;
        }

        var verifyRes = await window.PortalApi.post('/auth/verify-otp', {
          identifier: pendingIdentifier,
          otpCode: otpVal,
          registrationToken: pendingRegistrationToken
        }, { skipAuth: true });

        window.PortalApi.setTokens(verifyRes);
        clearPendingVerification();
        setUser(verifyRes.user);
        try {
          if (window.PortalSecurityIntro) window.PortalSecurityIntro.play(verifyRes.user);
        } catch (e) {}
        return;
      }

      if (mode === 'login' || mode === 'owner') {
        var idVal = document.getElementById('authEmailInput').value.trim();
        var pwdVal = document.getElementById('authPasswordInput').value;
        if (!idVal || !pwdVal) {
          showError(isAr ? 'يرجى إدخال البريد أو @username وكلمة المرور.' : 'Please enter your email or @username and password.');
          return;
        }

        var loginRes = await window.PortalApi.post('/auth/login', {
          identifier: idVal,
          password: pwdVal
        }, { skipAuth: true });

        // Support both 2FA challenge response and legacy direct AuthResponse safely
        if (loginRes && loginRes.requiresTwoFactor) {
          document.getElementById('authPasswordInput').value = '';
          openVerificationStep({
            stage: 'login2fa',
            challengeToken: loginRes.challengeToken,
            maskedEmail: loginRes.maskedEmail,
            emailSent: loginRes.twoFactorSentViaEmail,
            demoOtpCode: loginRes.demoOtpCode,
            expiresAt: loginRes.expiresAt
          });

          showSuccess(loginRes.twoFactorSentViaEmail
            ? (isAr ? 'تم إرسال رمز التحقق (6 أرقام) إلى بريدك الإلكتروني (تحقق من البريد الوارد أو Spam).' : 'A 6-digit verification code was sent to your email (check Inbox or Spam).')
            : (isAr ? 'أدخل رمز التحقق المكوّن من 6 أرقام لإتمام تسجيل الدخول.' : 'Enter the 6-digit verification code to complete sign-in.'));
          return;
        }

        var directAuth = (loginRes && loginRes.auth) ? loginRes.auth : loginRes;
        await finishAuthenticatedSession(directAuth, isAr);
        return;
      }

      if (mode === 'register') {
        var name = document.getElementById('authNameInput').value.trim();
        var username = document.getElementById('authUsernameInput').value.trim();
        var email = document.getElementById('authEmailInput').value.trim();
        var pwd = document.getElementById('authPasswordInput').value;
        var major = document.getElementById('authMajorInput').value.trim();

        var regRes = await window.PortalApi.post('/auth/register', {
          fullName: name,
          username: username,
          email: email,
          password: pwd,
          major: major || null,
          preferredLang: isAr ? 'ar' : 'en'
        }, { skipAuth: true });

        openVerificationStep({
          stage: 'register',
          identifier: regRes.email,
          registrationToken: regRes.registrationToken || null,
          maskedEmail: regRes.email,
          emailSent: Boolean(regRes.emailSent),
          demoOtpCode: regRes.demoOtpCode || null,
          expiresAt: regRes.expiresAt || new Date(Date.now() + 10 * 60 * 1000).toISOString()
        });

        showSuccess(regRes.emailSent
          ? (isAr ? 'تم إرسال رمز التأكيد إلى بريدك الإلكتروني (تحقق من Inbox أو Spam). لن يُسجَّل حسابك أو بياناتك إلا بعد إدخال الرمز الصحيح.' : 'A verification code was sent to your email (check Inbox or Spam). Your account will NOT be registered until you enter the correct code.')
          : (isAr ? 'أدخل رمز التأكيد المكوّن من 6 أرقام لتفعيل وتسجيل حسابك.' : 'Enter the 6-digit verification code to confirm and register your account.'));
      }
    } catch (err) {
      showError(err.message || (isAr ? 'حدث خطأ أثناء المصادقة.' : 'Authentication failed.'));
    } finally {
      if (submitBtn) {
        submitBtn.disabled = false;
        updateSubmitButtonLabel();
      }
    }
  }

  async function logout() {
    var tokens = window.PortalApi.getTokens();
    try {
      if (tokens && tokens.refreshToken) {
        await window.PortalApi.post('/auth/logout', { refreshToken: tokens.refreshToken }, { skipAuth: true });
      }
    } catch (e) {}
    window.PortalApi.clearTokens();
    clearPendingVerification();
    setUser(null);
  }

  function init() {
    var tabLogin = document.getElementById('tabLoginBtn');
    var tabReg = document.getElementById('tabRegisterBtn');
    var tabOwner = document.getElementById('tabOwnerBtn');
    if (tabLogin) tabLogin.addEventListener('click', function () { setMode('login'); });
    if (tabReg) tabReg.addEventListener('click', function () { setMode('register'); });
    if (tabOwner) tabOwner.addEventListener('click', function () { setMode('owner'); });
    document.getElementById('portalAuthForm').addEventListener('submit', handleSubmit);

    var otpInput = document.getElementById('authOtpInput');
    if (otpInput) {
      otpInput.addEventListener('input', function () {
        this.value = this.value.replace(/\D/g, '').slice(0, 6);
      });
    }

    var resendBtn = document.getElementById('resendOtpBtn');
    if (resendBtn) resendBtn.addEventListener('click', handleResendOtp);

    var cancelBtn = document.getElementById('cancelOtpBtn');
    if (cancelBtn) cancelBtn.addEventListener('click', handleCancelOtp);

    // Silent warm-up ping so Render free instance wakes up while user types credentials
    if (window.PortalApi) {
      window.PortalApi.get('/health', { skipAuth: true }).catch(function () {});
    }

    var logoutBtn = document.getElementById('openAuthModalBtn');
    if (logoutBtn) logoutBtn.addEventListener('click', logout);

    var ownerPanelBtn = document.getElementById('toggleOwnerAccessBtn');
    if (ownerPanelBtn) {
      ownerPanelBtn.addEventListener('click', function () {
        var sess = getSession();
        if (!sess || !sess.isOwner) openModal('owner');
      });
    }

    window.addEventListener('portal:langChanged', function () {
      updateSubmitButtonLabel();
      updateVerificationBoxUI();
      if (!getSession()) {
        var navName = document.getElementById('navUserName');
        if (navName) navName.textContent = isArLang() ? 'الحساب' : 'Account';
      }
    });

    window.addEventListener('portal:authExpired', function () {
      clearPendingVerification();
      setUser(null);
    });

    setMode('login');
    restoreSession();
  }

  return { init: init, getSession: getSession, openModal: openModal, logout: logout };
})();
