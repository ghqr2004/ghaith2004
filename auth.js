window.PortalAuth = (function () {
  var SESSION_KEY = 'cyber_portal_session_v2';
  var OWNER_DIGEST = '8e742605';
  var mode = 'login'; // 'login' | 'register' | 'owner'
  var pendingReg = null;
  var generatedOtp = '';

  function verifyOwnerSecret(code) {
    var str = 'cp_owner_salt::' + String(code || '').trim();
    var h = 0x811c9dc5;
    for (var i = 0; i < str.length; i++) {
      h ^= str.charCodeAt(i);
      h = Math.imul(h, 0x01000193) >>> 0;
    }
    return ('00000000' + h.toString(16)).slice(-8) === OWNER_DIGEST;
  }

  function getSession() {
    try {
      return JSON.parse(localStorage.getItem(SESSION_KEY) || 'null');
    } catch (e) {
      return null;
    }
  }

  function setSession(sess) {
    if (sess) {
      localStorage.setItem(SESSION_KEY, JSON.stringify(sess));
    } else {
      localStorage.removeItem(SESSION_KEY);
    }
    updateNavbarUser();
    window.dispatchEvent(new CustomEvent('portal:authChanged', { detail: sess }));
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

  function setMode(nextMode) {
    mode = nextMode;
    pendingReg = null;
    clearAlerts();

    var isLogin = mode === 'login';
    var isReg = mode === 'register';
    var isOwner = mode === 'owner';

    document.getElementById('tabLoginBtn').classList.toggle('active', isLogin);
    document.getElementById('tabRegisterBtn').classList.toggle('active', isReg);
    document.getElementById('tabOwnerBtn').classList.toggle('active', isOwner);

    document.getElementById('authNameGroup').style.display = isReg ? 'block' : 'none';
    document.getElementById('authUsernameGroup').style.display = isReg ? 'block' : 'none';
    document.getElementById('authMajorGroup').style.display = isReg ? 'block' : 'none';
    document.getElementById('authEmailGroup').style.display = isOwner ? 'none' : 'block';
    document.getElementById('authPasswordGroup').style.display = isOwner ? 'none' : 'block';
    document.getElementById('authOwnerKeyGroup').style.display = isOwner ? 'block' : 'none';
    document.getElementById('verificationStepBox').style.display = 'none';

    var ownerInput = document.getElementById('authOwnerKeyInput');
    if (ownerInput) ownerInput.value = '';

    var submitBtn = document.getElementById('authSubmitBtn');
    var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
    var dict = (window.PORTAL_I18N && window.PORTAL_I18N[lang]) || window.PORTAL_I18N.en;
    if (submitBtn) {
      submitBtn.textContent = isOwner ? dict.auth_submit_owner : (isReg ? dict.auth_submit_register : dict.auth_submit_login);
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

    if (sess) {
      if (navName) navName.textContent = sess.isOwner ? (sess.name || 'Site Owner') : (sess.username || sess.name);
      if (ownerPill) ownerPill.style.display = sess.isOwner ? 'inline-flex' : 'none';
      if (myUserBadge) myUserBadge.textContent = sess.username || '@owner';
      closeModal();
    } else {
      if (navName) navName.textContent = 'Account';
      if (ownerPill) ownerPill.style.display = 'none';
      openModal('login');
    }
  }

  function handleSubmit(e) {
    e.preventDefault();
    clearAlerts();
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    if (mode === 'owner') {
      var keyVal = document.getElementById('authOwnerKeyInput').value;
      if (!verifyOwnerSecret(keyVal)) {
        showError('الرمز السري غير صحيح | Invalid secret code.');
        return;
      }
      setSession({
        isOwner: true,
        name: isAr ? 'مالك الموقع' : 'Site Owner',
        username: '@owner',
        email: 'owner@portal.local'
      });
      return;
    }

    if (mode === 'login') {
      var idVal = document.getElementById('authEmailInput').value.trim();
      var pwdVal = document.getElementById('authPasswordInput').value;
      if (!idVal || !pwdVal) {
        showError('يرجى إدخال البريد أو @username وكلمة المرور | Please enter your email or @username and password.');
        return;
      }
      var user = window.PortalDB.findUserByLogin(idVal);
      if (!user || user.password !== pwdVal) {
        showError('بيانات الدخول غير صحيحة أو الحساب غير مسجل | Invalid credentials or account not found.');
        return;
      }
      setSession({
        isOwner: false,
        name: user.name,
        username: user.username,
        email: user.email
      });
      return;
    }

    if (mode === 'register') {
      var verifyBox = document.getElementById('verificationStepBox');
      if (pendingReg) {
        var otpVal = document.getElementById('authOtpInput').value.trim();
        if (otpVal !== generatedOtp) {
          showError('رمز التأكيد غير مطابق | Confirmation code does not match.');
          return;
        }
        window.PortalDB.addUser(pendingReg);
        setSession({
          isOwner: false,
          name: pendingReg.name,
          username: pendingReg.username,
          email: pendingReg.email
        });
        pendingReg = null;
        return;
      }

      var name = document.getElementById('authNameInput').value.trim();
      var username = window.PortalDB.normalizeUsername(document.getElementById('authUsernameInput').value);
      var email = document.getElementById('authEmailInput').value.trim();
      var pwd = document.getElementById('authPasswordInput').value;
      var major = document.getElementById('authMajorInput').value.trim();

      if (!name || !username || !email || !pwd) {
        showError('يرجى تعبئة الاسم، اسم المستخدم، البريد، وكلمة المرور | Please fill in Name, @username, Email, and Password.');
        return;
      }
      if (username === '@owner' || window.PortalDB.findUserByUsername(username)) {
        showError('اسم المستخدم هذا محجوز أو مستخدم بالفعل | This @username is reserved or already taken.');
        return;
      }

      generatedOtp = String(Math.floor(100000 + Math.random() * 900000));
      document.getElementById('generatedOtpDisplay').textContent = generatedOtp;
      document.getElementById('authOtpInput').value = '';
      verifyBox.style.display = 'block';
      pendingReg = {
        name: name,
        username: username,
        email: email,
        password: pwd,
        major: major || '-',
        createdAt: new Date().toLocaleString()
      };
      showSuccess('أدخل رمز التأكيد الظاهر أدناه لإتمام التسجيل | Enter the confirmation code below to complete registration.');
    }
  }

  function init() {
    document.getElementById('tabLoginBtn').addEventListener('click', function () { setMode('login'); });
    document.getElementById('tabRegisterBtn').addEventListener('click', function () { setMode('register'); });
    document.getElementById('tabOwnerBtn').addEventListener('click', function () { setMode('owner'); });
    document.getElementById('portalAuthForm').addEventListener('submit', handleSubmit);

    var logoutBtn = document.getElementById('openAuthModalBtn');
    if (logoutBtn) {
      logoutBtn.addEventListener('click', function () {
        setSession(null);
      });
    }

    var ownerPanelBtn = document.getElementById('toggleOwnerAccessBtn');
    if (ownerPanelBtn) {
      ownerPanelBtn.addEventListener('click', function () {
        var sess = getSession();
        if (!sess || !sess.isOwner) {
          openModal('owner');
        }
      });
    }

    setMode('login');
    updateNavbarUser();
  }

  return { init: init, getSession: getSession, openModal: openModal };
})();
