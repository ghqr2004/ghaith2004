/* ============================================================================
   CyberPortal Authentication (Phase 6)
   - Backed by ASP.NET Core 8 JWT + Rotating Refresh Tokens + BCrypt + RBAC
   - Client-side OWNER_DIGEST removed completely for real security
   ============================================================================ */
window.PortalAuth = (function () {
  var currentUser = null;
  var mode = 'login'; // 'login' | 'register' | 'owner'
  var pendingIdentifier = null;

  function isOwnerUser(user) {
    return Boolean(user && Array.isArray(user.roles) && user.roles.indexOf('SuperAdmin') !== -1);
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

  function updateSubmitButtonLabel() {
    var submitBtn = document.getElementById('authSubmitBtn');
    if (!submitBtn) return;
    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var dict = (window.PORTAL_I18N && window.PORTAL_I18N[lang]) || window.PORTAL_I18N.en;
    if (pendingIdentifier) {
      submitBtn.textContent = lang === 'ar' ? 'تأكيد الرمز وتفعيل الحساب' : 'Verify Code & Activate Account';
      return;
    }
    submitBtn.textContent = mode === 'owner'
      ? dict.auth_submit_owner
      : (mode === 'register' ? dict.auth_submit_register : dict.auth_submit_login);
  }

  function setMode(nextMode) {
    mode = nextMode;
    pendingIdentifier = null;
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

    document.getElementById('authNameGroup').style.display = isReg ? 'block' : 'none';
    document.getElementById('authUsernameGroup').style.display = isReg ? 'block' : 'none';
    document.getElementById('authMajorGroup').style.display = isReg ? 'block' : 'none';
    // Owner tab now uses real SuperAdmin email/@username + password verified by server RBAC!
    document.getElementById('authEmailGroup').style.display = 'block';
    document.getElementById('authPasswordGroup').style.display = 'block';
    document.getElementById('authOwnerKeyGroup').style.display = 'none';
    document.getElementById('verificationStepBox').style.display = 'none';

    updateSubmitButtonLabel();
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
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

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

  async function handleSubmit(e) {
    e.preventDefault();
    clearAlerts();
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    var submitBtn = document.getElementById('authSubmitBtn');
    if (submitBtn) {
      submitBtn.disabled = true;
      submitBtn.textContent = isAr ? '⏳ جاري التحقق...' : '⏳ Please wait...';
    }

    try {
      if (mode === 'register' && pendingIdentifier) {
        var otpVal = document.getElementById('authOtpInput').value.trim();
        var verifyRes = await window.PortalApi.post('/auth/verify-otp', {
          identifier: pendingIdentifier,
          otpCode: otpVal
        }, { skipAuth: true });

        window.PortalApi.setTokens(verifyRes);
        pendingIdentifier = null;
        setUser(verifyRes.user);
        return;
      }

      if (mode === 'login' || mode === 'owner') {
        var idVal = document.getElementById('authEmailInput').value.trim();
        var pwdVal = document.getElementById('authPasswordInput').value;
        if (!idVal || !pwdVal) {
          showError(isAr ? 'يرجى إدخال البريد أو @username وكلمة المرور.' : 'Please enter your email or @username and password.');
          return;
        }

        var authRes = await window.PortalApi.post('/auth/login', {
          identifier: idVal,
          password: pwdVal
        }, { skipAuth: true });

        if (mode === 'owner' && !isOwnerUser(authRes.user)) {
          await window.PortalApi.post('/auth/logout', { refreshToken: authRes.refreshToken }, { skipAuth: true });
          showError(isAr ? 'هذا الحساب لا يملك صلاحيات مالك الموقع (SuperAdmin).' : 'This account does not have Site Owner (SuperAdmin) privileges.');
          return;
        }

        window.PortalApi.setTokens(authRes);
        document.getElementById('authPasswordInput').value = '';
        setUser(authRes.user);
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

        pendingIdentifier = regRes.email;
        var verifyBox = document.getElementById('verificationStepBox');
        var otpDisplay = document.getElementById('generatedOtpDisplay');
        document.getElementById('authOtpInput').value = '';
        if (otpDisplay) {
          otpDisplay.textContent = regRes.demoOtpCode || '------';
        }
        if (verifyBox) verifyBox.style.display = 'block';
        updateSubmitButtonLabel();

        showSuccess(regRes.demoOtpCode
          ? (isAr ? 'تم إنشاء الحساب! أدخل رمز التأكيد التجريبي الظاهر أدناه للتفعيل.' : 'Account created! Enter the demo OTP code shown below to activate.')
          : (isAr ? 'تم إنشاء الحساب! أدخل رمز التأكيد المرسل إلى بريدك.' : 'Account created! Enter the confirmation code sent to your email.'));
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
      if (!getSession()) {
        var navName = document.getElementById('navUserName');
        if (navName) navName.textContent = window.PortalThemeLang.getLang() === 'ar' ? 'الحساب' : 'Account';
      }
    });

    window.addEventListener('portal:authExpired', function () {
      setUser(null);
    });

    setMode('login');
    restoreSession();
  }

  return { init: init, getSession: getSession, openModal: openModal, logout: logout };
})();
