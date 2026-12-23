/* ============================================================================
   CyberPortal API Client (Phase 6)
   - Unified fetch wrapper with automatic JWT Bearer injection
   - Single-flight Refresh Token rotation on 401
   - Safe HTML escaping helper to prevent XSS across the entire portal
   ============================================================================ */
window.PortalApi = (function () {
  var BASE_URL = (window.PORTAL_API_BASE || 'http://localhost:5080/api/v1').replace(/\/+$/, '');
  var TOKEN_KEY = 'cp_auth_tokens_v1';
  var refreshPromise = null;

  function escapeHtml(value) {
    return String(value == null ? '' : value)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function getTokens() {
    try {
      return JSON.parse(localStorage.getItem(TOKEN_KEY) || 'null');
    } catch (e) {
      return null;
    }
  }

  function setTokens(tokens) {
    if (!tokens) {
      localStorage.removeItem(TOKEN_KEY);
      return;
    }
    localStorage.setItem(TOKEN_KEY, JSON.stringify({
      accessToken: tokens.accessToken,
      accessTokenExpiresAt: tokens.accessTokenExpiresAt,
      refreshToken: tokens.refreshToken,
      refreshTokenExpiresAt: tokens.refreshTokenExpiresAt
    }));
  }

  function clearTokens() {
    localStorage.removeItem(TOKEN_KEY);
  }

  function extractErrorMessage(payload, status) {
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    if (!payload) {
      return isAr ? ('خطأ في الاتصال بالخادم (HTTP ' + status + ')') : ('Server error (HTTP ' + status + ')');
    }
    if (payload.errors && typeof payload.errors === 'object') {
      var details = [];
      Object.keys(payload.errors).forEach(function (field) {
        var arr = payload.errors[field];
        if (Array.isArray(arr) && arr.length) {
          arr.forEach(function (msg) {
            details.push(translateValidationHint(msg, isAr));
          });
        }
      });
      if (details.length) {
        return details.join(' • ');
      }
    }
    if (isAr && payload.messageAr) return payload.messageAr;
    return payload.detail || payload.message || (isAr ? 'حدث خطأ غير متوقع.' : 'Unexpected error occurred.');
  }

  function translateValidationHint(msg, isAr) {
    if (!isAr || !msg) return msg;
    var map = {
      'Password must be at least 8 characters long.': 'كلمة المرور يجب أن تكون 8 أحرف على الأقل.',
      'Password must contain at least one uppercase letter.': 'كلمة المرور يجب أن تحتوي على حرف إنجليزي كبير (A-Z).',
      'Password must contain at least one lowercase letter.': 'كلمة المرور يجب أن تحتوي على حرف إنجليزي صغير (a-z).',
      'Password must contain at least one digit.': 'كلمة المرور يجب أن تحتوي على رقم (0-9).',
      'Password must contain at least one special symbol.': 'كلمة المرور يجب أن تحتوي على رمز خاص مثل (!@#$%).',
      'Please provide a valid email address.': 'يرجى إدخال بريد إلكتروني صحيح.',
      'Username must be 3–32 characters using letters, numbers, \'.\', \'_\', or \'-\'.': 'اسم المستخدم يجب أن يكون 3–32 حرفاً إنجليزياً أو أرقاماً بدون مسافات.',
      'Full name is required.': 'الاسم الكامل مطلوب.',
      'OTP code must be exactly 6 digits.': 'رمز التأكيد يجب أن يكون 6 أرقام بالضبط.'
    };
    return map[msg] || msg;
  }

  async function tryRefreshTokens() {
    var tokens = getTokens();
    if (!tokens || !tokens.refreshToken) return null;

    if (!refreshPromise) {
      refreshPromise = (async function () {
        try {
          var res = await fetch(BASE_URL + '/auth/refresh', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ refreshToken: tokens.refreshToken })
          });
          if (!res.ok) {
            clearTokens();
            return null;
          }
          var json = await res.json();
          if (json && json.success && json.data) {
            setTokens(json.data);
            return json.data;
          }
          clearTokens();
          return null;
        } catch (e) {
          return null;
        } finally {
          refreshPromise = null;
        }
      })();
    }
    return refreshPromise;
  }

  async function request(path, options, _retried) {
    var opts = options || {};
    var headers = Object.assign({}, opts.headers || {});
    var tokens = getTokens();

    if (opts.body !== undefined && typeof opts.body !== 'string' && !(opts.body instanceof FormData)) {
      headers['Content-Type'] = 'application/json';
      opts.body = JSON.stringify(opts.body);
    }

    if (!opts.skipAuth && tokens && tokens.accessToken) {
      headers['Authorization'] = 'Bearer ' + tokens.accessToken;
    }

    var controller = typeof AbortController === 'function' ? new AbortController() : null;
    var timeoutId = controller ? setTimeout(function () { controller.abort(); }, opts.timeoutMs || 40000) : null;
    var res;
    try {
      res = await fetch(BASE_URL + path, Object.assign({}, opts, {
        headers: headers,
        signal: controller ? controller.signal : undefined
      }));
    } catch (fetchErr) {
      var isArErr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
      if (fetchErr && fetchErr.name === 'AbortError') {
        throw new Error(isArErr ? 'انتهت مهلة الاتصال بالخادم. حاول مرة أخرى خلال لحظات.' : 'Server request timed out. Please try again in a moment.');
      }
      throw new Error(isArErr ? 'تعذّر الاتصال بالخادم. تحقق من الإنترنت وحاول مجدداً.' : 'Unable to reach the server. Check your connection and try again.');
    } finally {
      if (timeoutId) clearTimeout(timeoutId);
    }

    if (res.status === 401 && !opts.skipAuth && !_retried && tokens && tokens.refreshToken) {
      var refreshed = await tryRefreshTokens();
      if (refreshed && refreshed.accessToken) {
        return request(path, options, true);
      }
      window.dispatchEvent(new CustomEvent('portal:authExpired'));
    }

    if (opts.rawResponse) {
      if (!res.ok) {
        var rawErr = null;
        try { rawErr = await res.json(); } catch (e) {}
        var errRaw = new Error(extractErrorMessage(rawErr, res.status));
        errRaw.status = res.status;
        throw errRaw;
      }
      return res;
    }

    var payload = null;
    try { payload = await res.json(); } catch (e) {}

    if (!res.ok || (payload && payload.success === false)) {
      var err = new Error(extractErrorMessage(payload, res.status));
      err.status = res.status;
      err.payload = payload;
      throw err;
    }

    return payload && payload.data !== undefined ? payload.data : payload;
  }

  return {
    baseUrl: BASE_URL,
    escapeHtml: escapeHtml,
    getTokens: getTokens,
    setTokens: setTokens,
    clearTokens: clearTokens,
    get: function (path, opts) { return request(path, Object.assign({ method: 'GET' }, opts)); },
    post: function (path, body, opts) { return request(path, Object.assign({ method: 'POST', body: body }, opts)); },
    put: function (path, body, opts) { return request(path, Object.assign({ method: 'PUT', body: body }, opts)); },
    patch: function (path, body, opts) { return request(path, Object.assign({ method: 'PATCH', body: body }, opts)); },
    del: function (path, opts) { return request(path, Object.assign({ method: 'DELETE' }, opts)); },
    raw: function (path, opts) { return request(path, Object.assign({ method: 'GET', rawResponse: true }, opts)); }
  };
})();
