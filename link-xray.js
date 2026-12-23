/* ============================================================================
   Link & QR Scam X-Ray (100% Client-Side Zero-Knowledge!)
   - Analyzes URLs & QR images strictly inside the browser (ZERO network calls!)
   - Detects Cyrillic/Greek homographs, Punycode (xn--), invisible/RLO chars,
     @ userinfo deception, brand impersonation, raw IPs, risky TLDs/files & shorteners
   - Never stores or shares any checked URL or QR image
   ============================================================================ */
window.PortalLinkXRay = (function () {
  var lastAnalysis = null;
  var lastQrText = null;

  var MULTI_TLDS = [
    'edu.jo', 'gov.jo', 'com.jo', 'net.jo', 'org.jo', 'mil.jo',
    'co.uk', 'ac.uk', 'org.uk', 'gov.uk',
    'edu.sa', 'gov.sa', 'com.sa', 'org.sa',
    'edu.eg', 'gov.eg', 'com.eg', 'ae', 'co.ae', 'com.tr'
  ];

  var RISKY_TLDS = [
    'zip', 'mov', 'xyz', 'top', 'click', 'tk', 'ml', 'ga', 'cf', 'gq',
    'monster', 'rest', 'buzz', 'fit', 'loan', 'work', 'support', 'cfd', 'sbs', 'vip'
  ];

  var SHORTENERS = [
    'bit.ly', 'tinyurl.com', 't.co', 'is.gd', 'cutt.ly', 'rb.gy',
    'shorturl.at', 'goo.su', 'ow.ly', 'buff.ly', 'tiny.cc', 'rebrand.ly'
  ];

  var RISKY_EXTENSIONS = [
    '.exe', '.apk', '.msi', '.bat', '.cmd', '.ps1', '.scr', '.vbs',
    '.js', '.jar', '.hta', '.docm', '.xlsm', '.pptm', '.zip', '.rar', '.7z', '.iso'
  ];

  var KNOWN_BRANDS = [
    { name: 'google', official: ['google.com', 'google.jo', 'google.com.jo', 'accounts.google.com', 'gmail.com'] },
    { name: 'gmail', official: ['gmail.com', 'google.com', 'googlemail.com'] },
    { name: 'microsoft', official: ['microsoft.com', 'live.com', 'outlook.com', 'office.com', 'microsoftonline.com'] },
    { name: 'outlook', official: ['outlook.com', 'live.com', 'microsoft.com'] },
    { name: 'apple', official: ['apple.com', 'icloud.com'] },
    { name: 'paypal', official: ['paypal.com'] },
    { name: 'whatsapp', official: ['whatsapp.com', 'wa.me'] },
    { name: 'instagram', official: ['instagram.com'] },
    { name: 'facebook', official: ['facebook.com', 'fb.com', 'meta.com'] },
    { name: 'telegram', official: ['telegram.org', 't.me'] },
    { name: 'netflix', official: ['netflix.com'] },
    { name: 'binance', official: ['binance.com'] },
    { name: 'zoom', official: ['zoom.us'] },
    { name: 'amazon', official: ['amazon.com', 'amazon.ae', 'amazon.sa'] },
    { name: 'arabbank', official: ['arabbank.com', 'arabbank.com.jo'] },
    { name: 'zain', official: ['zain.com', 'jo.zain.com'] },
    { name: 'orange', official: ['orange.jo', 'orange.com'] },
    { name: 'umniah', official: ['umniah.com'] }
  ];

  // Safe test presets (note: homograph example uses real Cyrillic letters!)
  var DEMO_PRESETS = {
    homograph: 'https://\u0430\u0440\u0440\u04CF\u0435.com/login',
    atsign: 'https://portal.edu.jo@secure-verify-account.xyz/login.php',
    shortener: 'https://bit.ly/free-scholarship-2026',
    official: 'https://www.ju.edu.jo'
  };

  var INVISIBLE_CHARS = /[\u200B-\u200F\u202A-\u202E\u2060-\u206F\uFEFF]/;

  function isAr() {
    return Boolean(window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar');
  }

  function isCyrillic(ch) {
    var c = ch.charCodeAt(0);
    return c >= 0x0400 && c <= 0x04FF;
  }

  function isGreek(ch) {
    var c = ch.charCodeAt(0);
    return c >= 0x0370 && c <= 0x03FF;
  }

  function isInvisible(ch) {
    return INVISIBLE_CHARS.test(ch);
  }

  function isAsciiSafeHostChar(ch) {
    return /^[a-zA-Z0-9.\-:]$/.test(ch);
  }

  function getScriptLabel(ch, ar) {
    if (isInvisible(ch)) return ar ? 'حرف مخفي/اتجاه (Invisible/RLO)' : 'Invisible/RLO control char';
    if (isCyrillic(ch)) return ar ? 'حرف روسي/سيريلي (Cyrillic)' : 'Cyrillic lookalike char';
    if (isGreek(ch)) return ar ? 'حرف يوناني (Greek)' : 'Greek lookalike char';
    return ar ? 'حرف Unicode غير لاتيني' : 'Non-ASCII Unicode char';
  }

  function extractBaseDomain(host) {
    var clean = String(host || '').toLowerCase().replace(/\.$/, '');
    if (!clean || /^[\d.]+$/.test(clean) || clean.indexOf(':') !== -1) return clean;
    var parts = clean.split('.');
    if (parts.length <= 2) return clean;
    var lastTwo = parts.slice(-2).join('.');
    if (MULTI_TLDS.indexOf(lastTwo) !== -1 && parts.length >= 3) {
      return parts.slice(-3).join('.');
    }
    return lastTwo;
  }

  function extractRawAuthority(input) {
    var s = String(input || '').trim();
    var m = s.match(/^[a-zA-Z][a-zA-Z0-9+.\-]*:\/\/([^/?#]*)/);
    if (m) return m[1];
    return s.split(/[/?#]/)[0];
  }

  function analyzeUrl(rawInput) {
    var input = String(rawInput || '').trim();
    if (!input) return null;

    var findings = []; // { sev: 'danger'|'warn'|'ok'|'info', titleAr, titleEn, descAr, descEn }
    var score = 0;

    // 1. Check invisible/RLO characters anywhere in the FULL raw string first
    var hasInvisible = INVISIBLE_CHARS.test(input);
    if (hasInvisible) {
      score += 40;
      findings.push({
        sev: 'danger',
        titleAr: 'أحرف مخفية أو عاكسة للاتجاه (RLO / Zero-Width)',
        titleEn: 'Hidden or Right-to-Left Override Characters',
        descAr: 'يحتوي النص على أحرف غير مرئية قد تُستخدم لإخفاء امتداد ملف خطير (مثل إظهار .exe كأنه .pdf) أو تمويه الرابط.',
        descEn: 'This string contains invisible or direction-override characters commonly used to disguise dangerous links or file extensions.'
      });
    }

    // 2. Dangerous non-web schemes
    var lowerInput = input.toLowerCase();
    if (/^(javascript|data|vbscript|file):/.test(lowerInput)) {
      score = 100;
      var scheme = lowerInput.split(':')[0];
      findings.push({
        sev: 'danger',
        titleAr: 'بروتوكول تنفيذي خطير (' + scheme + ':)',
        titleEn: 'Dangerous Executable Scheme (' + scheme + ':)',
        descAr: 'هذا ليس رابط موقع عادي! فتحه قد ينفّذ كوداً خبيثاً داخل المتصفح فوراً (XSS / Malware).',
        descEn: 'This is not a normal website URL! Opening it may execute malicious code directly in your browser.'
      });
      return {
        raw: input,
        rawHost: input.slice(0, 60),
        punyHost: '',
        baseDomain: '',
        protocol: scheme + ':',
        score: 100,
        verdict: 'high',
        findings: findings,
        xrayChars: buildXrayChars(input.slice(0, 80)),
        isEduJo: false
      };
    }

    // 3. Extract raw host BEFORE URL parser encodes Unicode to Punycode!
    var rawAuthority = extractRawAuthority(input);
    var hasAtTrick = rawAuthority.indexOf('@') !== -1;
    var rawHostPort = hasAtTrick ? rawAuthority.split('@').slice(-1)[0] : rawAuthority;
    var rawHost = rawHostPort.replace(/:\d+$/, '').toLowerCase();

    var hasScheme = /^[a-zA-Z][a-zA-Z0-9+.\-]*:\/\//.test(input);
    var normalizedForParse = hasScheme ? input : ('https://' + input);

    var parsed = null;
    try {
      parsed = new URL(normalizedForParse);
    } catch (e) {
      findings.push({
        sev: 'warn',
        titleAr: 'صيغة غير قياسية / قد يكون نصاً وليس رابطاً',
        titleEn: 'Non-Standard URL Format',
        descAr: 'لم يتمكن المتصفح من تحليل النص كرابط موقع قياسي. تأكد قبل فتحه أو النسخ منه.',
        descEn: 'Could not parse as a standard web URL. Be cautious if this came from a QR code or unknown message.'
      });
      return {
        raw: input,
        rawHost: rawHost || input,
        punyHost: '',
        baseDomain: '',
        protocol: '',
        score: Math.min(100, Math.max(score, 20)),
        verdict: score >= 50 ? 'high' : 'warn',
        findings: findings,
        xrayChars: buildXrayChars(input.slice(0, 100)),
        isEduJo: false
      };
    }

    var protocol = parsed.protocol.toLowerCase();
    var punyHost = parsed.hostname.toLowerCase();
    var baseDomain = extractBaseDomain(punyHost);
    var pathLower = (parsed.pathname + parsed.search).toLowerCase();
    var isEduJo = baseDomain.endsWith('.edu.jo') || baseDomain.endsWith('.gov.jo');

    // 4. @ Userinfo Deception
    if (hasAtTrick) {
      score += 45;
      var fakePrefix = rawAuthority.split('@')[0];
      findings.push({
        sev: 'danger',
        titleAr: 'خدعة علامة (@) لإخفاء الموقع الحقيقي!',
        titleEn: 'Deceptive @ Sign Hiding the Real Destination!',
        descAr: 'الجزء "' + fakePrefix + '" قبل علامة @ يتم تجاهله تماماً! المتصفح سيفتح النطاق الحقيقي: ' + baseDomain,
        descEn: 'Everything before "@" ("' + fakePrefix + '") is ignored! Your browser actually takes you to: ' + baseDomain
      });
    }

    // 5. Homograph / Cyrillic / Greek / Non-ASCII / Punycode check
    var nonAsciiChars = [];
    for (var i = 0; i < rawHost.length; i++) {
      var ch = rawHost.charAt(i);
      if (!isAsciiSafeHostChar(ch)) {
        nonAsciiChars.push(ch);
      }
    }
    var hasPunycode = punyHost.indexOf('xn--') !== -1 || rawHost.indexOf('xn--') !== -1;

    if (nonAsciiChars.length > 0 || hasPunycode) {
      score += 55;
      var hasLookalike = nonAsciiChars.some(function (c) { return isCyrillic(c) || isGreek(c); });
      findings.push({
        sev: 'danger',
        titleAr: hasLookalike
          ? 'هجوم تمويه بصري بحروف مشابهة (Homograph Attack)!'
          : 'نطاق يحتوي على ترميز Punycode / أحرف غير إنجليزية',
        titleEn: hasLookalike
          ? 'Visual Homograph Spoofing Attack Detected!'
          : 'Punycode / Non-ASCII Domain Detected',
        descAr: 'النطاق يحتوي على أحرف أجنبية (ملوّنة بالأحمر في الأشعة أدناه) أو ترميز ' + punyHost + ' — قد يقلّد موقعاً مشهوراً لخداعك!',
        descEn: 'The hostname contains non-ASCII lookalike characters (highlighted in red below) or Punycode (' + punyHost + '). It may impersonate a trusted brand!'
      });
    }

    // 6. Protocol check
    if (protocol === 'http:') {
      score += 22;
      findings.push({
        sev: 'warn',
        titleAr: 'اتصال غير مشفّر (HTTP)',
        titleEn: 'Unencrypted Connection (HTTP)',
        descAr: 'لا تستخدم هذا الرابط لإدخال كلمات مرور أو بيانات بطاقات لأن الاتصال غير مشفّر (بدون HTTPS).',
        descEn: 'Never enter passwords or payment info on an HTTP link — your data is sent unencrypted.'
      });
    } else if (protocol === 'https:') {
      findings.push({
        sev: 'info',
        titleAr: 'يستخدم اتصالاً مشفّراً (HTTPS)',
        titleEn: 'Encrypted Connection (HTTPS)',
        descAr: 'تذكّر: علامة القفل / HTTPS تعني أن الاتصال مشفّر فقط — ولا تضمن أبداً أن الموقع رسمي أو آمن!',
        descEn: 'Reminder: HTTPS only encrypts traffic — phishing sites also use HTTPS! Always verify the real domain.'
      });
    }

    // 7. Raw IP address
    if (/^(\d{1,3}\.){3}\d{1,3}$/.test(punyHost) || punyHost.indexOf(':') !== -1) {
      score += 35;
      findings.push({
        sev: 'danger',
        titleAr: 'الرابط يستخدم عنوان IP مباشر بدل اسم نطاق',
        titleEn: 'Raw IP Address Instead of a Domain Name',
        descAr: 'المواقع الجامعية والرسمية لا تطلب تسجيل الدخول عبر عنوان IP رقمي مباشر.',
        descEn: 'Official universities and services do not ask students to sign in via a raw IP address.'
      });
    }

    // 8. URL Shortener
    if (SHORTENERS.indexOf(baseDomain) !== -1 || SHORTENERS.indexOf(punyHost) !== -1) {
      score += 28;
      findings.push({
        sev: 'warn',
        titleAr: 'رابط مختصر يخفي الوجهة الحقيقية',
        titleEn: 'Shortened URL Hiding Real Destination',
        descAr: 'الروابط المختصرة (' + baseDomain + ') تخفي عنوان الموقع النهائي — لا تفتحه من مصدر غير موثوق.',
        descEn: 'Shortened links (' + baseDomain + ') mask where they lead. Avoid opening them from unknown senders.'
      });
    }

    // 9. Suspicious TLD
    var tld = baseDomain.split('.').slice(-1)[0];
    if (RISKY_TLDS.indexOf(tld) !== -1) {
      score += 25;
      findings.push({
        sev: 'warn',
        titleAr: 'امتداد نطاق عالي الخطورة (.' + tld + ')',
        titleEn: 'High-Risk Domain Extension (.' + tld + ')',
        descAr: 'النطاقات المنتهية بـ .' + tld + ' تُستخدم بكثرة في حملات التصيّد والمنح المزيفة.',
        descEn: 'Domains ending in .' + tld + ' are frequently abused in phishing and fake scholarship scams.'
      });
    }

    // 10. Excessive subdomains
    var dotCount = (punyHost.match(/\./g) || []).length;
    if (dotCount >= 4 && !isEduJo) {
      score += 18;
      findings.push({
        sev: 'warn',
        titleAr: 'نطاقات فرعية كثيرة قد تُستخدم للتضليل',
        titleEn: 'Excessive Subdomains Detected',
        descAr: 'النطاق الحقيقي الذي تملكه الجهة هو فقط: ' + baseDomain + ' — كل ما قبله يمكن للمهاجم تسميته كما يشاء.',
        descEn: 'The real registered domain is ' + baseDomain + '. Everything before it can be freely forged by an attacker.'
      });
    }

    // 11. Brand Impersonation in subdomain/path
    KNOWN_BRANDS.forEach(function (b) {
      var isOfficial = b.official.some(function (off) {
        return punyHost === off || punyHost.endsWith('.' + off);
      });
      if (!isOfficial && (punyHost.indexOf(b.name) !== -1 || (pathLower.indexOf(b.name) !== -1 && pathLower.indexOf('login') !== -1))) {
        score += 38;
        findings.push({
          sev: 'danger',
          titleAr: 'اشتباه انتحال اسم "' + b.name + '"',
          titleEn: 'Possible "' + b.name + '" Brand Impersonation',
          descAr: 'يظهر اسم "' + b.name + '" في الرابط، لكن النطاق الحقيقي هو "' + baseDomain + '" وليس الموقع الرسمي!',
          descEn: 'The name "' + b.name + '" appears in this URL, but the actual domain is "' + baseDomain + '" — NOT the official site!'
        });
      }
    });

    // 12. Risky file extension in URL path
    var cleanPath = parsed.pathname.toLowerCase();
    var matchedExt = RISKY_EXTENSIONS.find(function (ext) { return cleanPath.endsWith(ext); });
    if (matchedExt) {
      score += 32;
      findings.push({
        sev: 'danger',
        titleAr: 'الرابط يقود لملف قد يكون خطيراً (' + matchedExt + ')',
        titleEn: 'Direct Link to Risky File Type (' + matchedExt + ')',
        descAr: 'لا تحمّل أو تفتح ملفات ' + matchedExt + ' من روابط غير موثوقة — افحصها عبر VirusTotal أولاً.',
        descEn: 'Do not open ' + matchedExt + ' files from untrusted sources. Scan suspicious files on VirusTotal first.'
      });
    }

    // 13. Urgency / phishing keywords in path
    if (/(verify|login|signin|password|reset|scholarship|urgent|suspended|bonus|reward|free-gift|claim)/.test(pathLower) && !isEduJo && score > 0) {
      score += 10;
    }

    // 14. Official Jordanian university / gov domain highlight (only if no critical spoofing!)
    if (isEduJo && !hasAtTrick && nonAsciiChars.length === 0 && !hasPunycode) {
      findings.push({
        sev: 'ok',
        titleAr: 'نطاق جامعي / حكومي أردني رسمي (' + baseDomain + ')',
        titleEn: 'Official Academic / Gov Domain (' + baseDomain + ')',
        descAr: 'هذا النطاق ينتمي لمؤسسة تعليمية أو حكومية رسمية في الأردن (.edu.jo / .gov.jo).',
        descEn: 'This domain belongs to an official Jordanian educational or government entity (.edu.jo / .gov.jo).'
      });
    }

    score = Math.min(100, score);
    var verdict = score >= 50 ? 'high' : (score >= 20 ? 'warn' : 'low');

    if (verdict === 'low' && !findings.some(function (f) { return f.sev === 'ok'; })) {
      findings.unshift({
        sev: 'ok',
        titleAr: 'لم تُكتشف مؤشرات خداع واضحة في بنية الرابط',
        titleEn: 'No Obvious Structural Spoofing Found',
        descAr: 'مع ذلك، تحقّق دائماً من هوية المُرسل قبل إدخال أي كلمة مرور أو تحميل أي ملف.',
        descEn: 'Still verify the sender before entering any password or downloading any file.'
      });
    }

    return {
      raw: input,
      rawHost: rawHost,
      punyHost: punyHost,
      baseDomain: baseDomain,
      protocol: protocol,
      score: score,
      verdict: verdict,
      findings: findings,
      xrayChars: buildXrayChars(rawHost || input.slice(0, 60)),
      isEduJo: isEduJo
    };
  }

  function buildXrayChars(text) {
    var arr = [];
    for (var i = 0; i < text.length; i++) {
      var ch = text.charAt(i);
      var code = ch.charCodeAt(0);
      var bad = !isAsciiSafeHostChar(ch) || isInvisible(ch);
      arr.push({
        ch: isInvisible(ch) ? '⬚' : ch,
        codeHex: 'U+' + code.toString(16).toUpperCase().padStart(4, '0'),
        suspicious: bad,
        script: bad ? getScriptLabel(ch, false) : '',
        raw: ch
      });
    }
    return arr;
  }

  function renderAnalysis(res) {
    var out = document.getElementById('linkXrayResult');
    if (!out) return;
    if (!res) {
      out.style.display = 'none';
      out.innerHTML = '';
      return;
    }

    var ar = isAr();
    var esc = window.PortalApi.escapeHtml;

    var verdictClass = res.verdict === 'high' ? 'ec-danger' : (res.verdict === 'warn' ? 'ec-warn' : 'ec-ok');
    var verdictText = res.verdict === 'high'
      ? (ar ? '🚨 خطر مرتفع — لا تفتحه!' : '🚨 High Risk — Do Not Open!')
      : (res.verdict === 'warn'
          ? (ar ? '⚠️ مشبوه — تحقّق قبل الفتح' : '⚠️ Suspicious — Verify First')
          : (ar ? '✅ خطورة منخفضة ظاهرياً' : '✅ Low Structural Risk'));

    var barColor = res.verdict === 'high' ? '#f87171' : (res.verdict === 'warn' ? '#f59e0b' : '#10b981');

    var charsHtml = res.xrayChars.map(function (c) {
      var tip = c.suspicious ? (getScriptLabel(c.raw, ar) + ' — ' + c.codeHex) : c.codeHex;
      return '<span class="lx-char ' + (c.suspicious ? 'lx-bad' : 'lx-ok') + '" title="' + esc(tip) + '">' +
        esc(c.ch) +
        (c.suspicious ? ('<small>' + esc(c.codeHex) + '</small>') : '') +
      '</span>';
    }).join('');

    var findingsHtml = res.findings.map(function (f) {
      var icon = f.sev === 'danger' ? '🛑' : (f.sev === 'warn' ? '⚠️' : (f.sev === 'ok' ? '✅' : 'ℹ️'));
      var cls = f.sev === 'danger' ? 'lx-find-danger' : (f.sev === 'warn' ? 'lx-find-warn' : (f.sev === 'ok' ? 'lx-find-ok' : 'lx-find-info'));
      return '<div class="lx-finding ' + cls + '">' +
        '<strong>' + icon + ' ' + esc(ar ? f.titleAr : f.titleEn) + '</strong>' +
        '<div>' + esc(ar ? f.descAr : f.descEn) + '</div>' +
      '</div>';
    }).join('');

    var domainSummary = '';
    if (res.baseDomain) {
      domainSummary =
        '<div class="lx-meta-grid">' +
          '<div class="lx-meta-item"><span>' + (ar ? 'النطاق الحقيقي الفعلي:' : 'Real Registered Domain:') + '</span><strong dir="ltr">' + esc(res.baseDomain) + '</strong></div>' +
          (res.punyHost && res.punyHost !== res.rawHost
            ? '<div class="lx-meta-item"><span>' + (ar ? 'الترجمة الفعلية (Punycode):' : 'Decoded Punycode:') + '</span><strong dir="ltr" style="color:#fca5a5;">' + esc(res.punyHost) + '</strong></div>'
            : '') +
          '<div class="lx-meta-item"><span>' + (ar ? 'البروتوكول:' : 'Protocol:') + '</span><strong dir="ltr">' + esc(res.protocol || '—') + '</strong></div>' +
        '</div>';
    }

    out.style.display = 'block';
    out.innerHTML =
      '<div class="lx-summary-card">' +
        '<div class="lx-summary-top">' +
          '<span class="ec-badge ' + verdictClass + '" style="font-size:0.86rem;padding:6px 14px;">' + verdictText + '</span>' +
          '<span class="lx-score-label">' + (ar ? ('مؤشر الخطر: ' + res.score + ' / 100') : ('Risk Score: ' + res.score + ' / 100')) + '</span>' +
        '</div>' +
        '<div class="lx-meter"><div class="lx-meter-fill" style="width:' + Math.max(6, res.score) + '%;background:' + barColor + ';"></div></div>' +
        domainSummary +
      '</div>' +
      '<div class="lx-xray-box">' +
        '<div class="lx-xray-title">' + (ar ? '🔬 أشعة X-Ray لحروف النطاق (الحروف المموّهة تظهر بالأحمر):' : '🔬 Hostname Character X-Ray (Suspicious chars highlighted in red):') + '</div>' +
        '<div class="lx-char-strip" dir="ltr">' + charsHtml + '</div>' +
      '</div>' +
      '<div class="lx-findings-list">' + findingsHtml + '</div>';
  }

  async function decodeQrFromFile(file) {
    var ar = isAr();
    var qrStatus = document.getElementById('qrDecodeStatus');
    var input = document.getElementById('linkXrayInput');
    if (!file || !qrStatus) return;

    qrStatus.style.display = 'block';
    qrStatus.className = 'lx-qr-status';
    qrStatus.textContent = ar ? '⏳ جاري قراءة رمز الـ QR داخل متصفحك (بدون رفع الصورة)...' : '⏳ Decoding QR locally inside your browser (no upload)...';

    try {
      var dataUrl = await new Promise(function (resolve, reject) {
        var reader = new FileReader();
        reader.onload = function () { resolve(reader.result); };
        reader.onerror = function () { reject(new Error(ar ? 'تعذّر قراءة الصورة.' : 'Could not read image file.')); };
        reader.readAsDataURL(file);
      });

      var img = await new Promise(function (resolve, reject) {
        var im = new Image();
        im.onload = function () { resolve(im); };
        im.onerror = function () { reject(new Error(ar ? 'صيغة الصورة غير مدعومة.' : 'Unsupported image format.')); };
        im.src = dataUrl;
      });

      var decoded = null;

      // Method 1: Native browser BarcodeDetector API (instant, zero external scripts!)
      if ('BarcodeDetector' in window) {
        try {
          var detector = new window.BarcodeDetector({ formats: ['qr_code'] });
          var barcodes = await detector.detect(img);
          if (barcodes && barcodes.length && barcodes[0].rawValue) {
            decoded = barcodes[0].rawValue;
          }
        } catch (e) {}
      }

      // Method 2: Local Canvas + jsQR fallback (works in Firefox / Safari / older Chrome)
      if (!decoded && typeof window.jsQR === 'function') {
        var canvas = document.createElement('canvas');
        var maxSide = 1200;
        var scale = Math.min(1, maxSide / Math.max(img.width, img.height));
        canvas.width = Math.max(1, Math.round(img.width * scale));
        canvas.height = Math.max(1, Math.round(img.height * scale));
        var ctx = canvas.getContext('2d');
        ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
        var imgData = ctx.getImageData(0, 0, canvas.width, canvas.height);
        var qrResult = window.jsQR(imgData.data, imgData.width, imgData.height);
        if (qrResult && qrResult.data) {
          decoded = qrResult.data;
        }
      }

      if (!decoded) {
        qrStatus.className = 'lx-qr-status lx-qr-warn';
        qrStatus.textContent = ar
          ? '⚠️ لم يتم العثور على رمز QR واضح في الصورة (تأكد أنها واضحة أو جرّب متصفح Chrome/Edge).'
          : '⚠️ No clear QR code detected in this image (try a sharper crop or Chrome/Edge).';
        return;
      }

      lastQrText = decoded;
      if (input) input.value = decoded;
      qrStatus.className = 'lx-qr-status lx-qr-ok';
      qrStatus.textContent = ar
        ? ('✅ تم استخراج المحتوى من الـ QR بنجاح وتحليله أدناه (لم يُفتح تلقائياً لأمانك!).')
        : ('✅ QR decoded locally and analyzed below (NOT opened automatically for your safety!).');

      lastAnalysis = analyzeUrl(decoded);
      renderAnalysis(lastAnalysis);
    } catch (err) {
      qrStatus.className = 'lx-qr-status lx-qr-warn';
      qrStatus.textContent = err.message || (ar ? 'تعذّر تحليل الصورة.' : 'Failed to decode image.');
    }
  }

  function updateLabels() {
    var ar = isAr();
    var t = document.getElementById('linkXrayTitle');
    if (t) t.textContent = ar ? '🔍 كاشف الروابط المموّهة ورموز الـ QR' : '🔍 Link & QR Scam X-Ray';
    var d = document.getElementById('linkXrayDesc');
    if (d) d.textContent = ar
      ? 'افحص أي رابط أو صورة QR قبل فتحها — يكشف الحروف الروسية المموّهة (Homograph)، Punycode، خدعة @، الأحرف المخفية، وانتحال المواقع. 100% داخل متصفحك بدون إرسال أو حفظ أي شيء!'
      : 'Inspect any link or QR image before opening it — detects Cyrillic homographs, Punycode, @ deception, hidden chars & brand spoofing. 100% local in your browser with zero uploads or storage!';
    var b = document.getElementById('linkXraySubmitBtn');
    if (b) b.textContent = ar ? '🔬 فحص الرابط' : '🔬 Analyze Link';
    var clr = document.getElementById('linkXrayClearBtn');
    if (clr) clr.textContent = ar ? 'مسح' : 'Clear';
    var inp = document.getElementById('linkXrayInput');
    if (inp) inp.placeholder = ar ? 'الصق الرابط المشبوه هنا (مثال: https://...)' : 'Paste a suspicious URL here (e.g. https://...)';
    var qrTitle = document.getElementById('qrUploadLabel');
    if (qrTitle) qrTitle.textContent = ar ? '📷 أو ارفع صورة QR Code لفحصها محلياً قبل مسحها بالكاميرا' : '📷 Or upload a QR code image to inspect safely before scanning';
    var badge = document.getElementById('linkXrayPrivacyBadge');
    if (badge) badge.textContent = ar
      ? '🔒 خصوصية 100%: لا يُرسل أي رابط أو صورة للخادم ولا يظهر لأي مستخدم آخر'
      : '🔒 100% Private: No URL or QR image leaves your browser or is saved';

    var presetWrap = document.getElementById('linkXrayPresets');
    if (presetWrap) {
      presetWrap.querySelectorAll('[data-lx-preset]').forEach(function (btn) {
        var key = btn.getAttribute('data-lx-preset');
        if (key === 'homograph') btn.textContent = ar ? '🧪 تجربة: حروف روسية مموّهة' : '🧪 Demo: Homograph Attack';
        if (key === 'atsign') btn.textContent = ar ? '🧪 تجربة: خدعة علامة @' : '🧪 Demo: @ Deception';
        if (key === 'shortener') btn.textContent = ar ? '🧪 تجربة: رابط مختصر' : '🧪 Demo: Shortened Link';
        if (key === 'official') btn.textContent = ar ? '🧪 تجربة: موقع جامعي رسمي' : '🧪 Demo: Official .edu.jo';
      });
    }

    if (lastAnalysis) renderAnalysis(lastAnalysis);
  }

  function init() {
    var form = document.getElementById('linkXrayForm');
    var input = document.getElementById('linkXrayInput');
    var clearBtn = document.getElementById('linkXrayClearBtn');
    var qrInput = document.getElementById('qrFileInput');
    var qrDrop = document.getElementById('qrDropZone');

    if (form) {
      form.addEventListener('submit', function (e) {
        e.preventDefault();
        var val = input ? input.value.trim() : '';
        if (!val) return;
        lastAnalysis = analyzeUrl(val);
        renderAnalysis(lastAnalysis);
      });
    }

    if (clearBtn) {
      clearBtn.addEventListener('click', function () {
        if (input) input.value = '';
        lastAnalysis = null;
        lastQrText = null;
        renderAnalysis(null);
        var qrStatus = document.getElementById('qrDecodeStatus');
        if (qrStatus) qrStatus.style.display = 'none';
        if (qrInput) qrInput.value = '';
      });
    }

    document.querySelectorAll('[data-lx-preset]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        var key = btn.getAttribute('data-lx-preset');
        var url = DEMO_PRESETS[key];
        if (!url) return;
        if (input) input.value = url;
        lastAnalysis = analyzeUrl(url);
        renderAnalysis(lastAnalysis);
      });
    });

    if (qrInput) {
      qrInput.addEventListener('change', function () {
        if (qrInput.files && qrInput.files[0]) {
          decodeQrFromFile(qrInput.files[0]);
        }
      });
    }

    if (qrDrop) {
      qrDrop.addEventListener('dragover', function (e) {
        e.preventDefault();
        qrDrop.classList.add('dragover');
      });
      qrDrop.addEventListener('dragleave', function () {
        qrDrop.classList.remove('dragover');
      });
      qrDrop.addEventListener('drop', function (e) {
        e.preventDefault();
        qrDrop.classList.remove('dragover');
        if (e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files[0]) {
          decodeQrFromFile(e.dataTransfer.files[0]);
        }
      });
    }

    // Clear sensitive input on auth change/logout (great for shared university lab PCs!)
    window.addEventListener('portal:authChanged', function () {
      if (!window.PortalAuth || !window.PortalAuth.getSession()) {
        if (input) input.value = '';
        lastAnalysis = null;
        renderAnalysis(null);
      }
    });

    window.addEventListener('portal:langChanged', updateLabels);
    updateLabels();
  }

  return { init: init, analyzeUrl: analyzeUrl };
})();
