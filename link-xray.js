/* ============================================================================
   Link & QR Scam X-Ray v2 (100% Client-Side Zero-Knowledge!)
   - Deep URL validation & phishing/typosquatting diagnostics strictly in-browser
   - Zero network calls, zero storage, clears automatically on logout
   - Detects:
     * Broken / malformed URLs (htp://, single slash, spaces, commas, double dots, invalid TLD/port)
     * Typosquatting via Levenshtein edit distance (googel.com, gogle.com, instgram.com...)
     * Visual/Leetspeak spoofing (g00gle.com, rnicrosoft.com, vvhatsapp.com, paypa1.com, appIe.com)
     * Homograph / Cyrillic / Greek / Punycode (xn--) & Invisible/RLO Unicode attacks
     * @ userinfo deception, brand impersonation in subdomain/path, raw IPs
     * Open-redirect query params (redirect=, next=, url=...), double file extensions (.pdf.exe)
     * URL shorteners, risky TLDs, excessive hyphens/subdomains, heavy percent-encoding
   ============================================================================ */
window.PortalLinkXRay = (function () {
  var lastAnalysis = null;

  var MULTI_TLDS = [
    'edu.jo', 'gov.jo', 'com.jo', 'net.jo', 'org.jo', 'mil.jo',
    'co.uk', 'ac.uk', 'org.uk', 'gov.uk',
    'edu.sa', 'gov.sa', 'com.sa', 'org.sa',
    'edu.eg', 'gov.eg', 'com.eg', 'co.ae', 'com.tr', 'com.au', 'co.in', 'com.br'
  ];

  // Common valid TLDs (used to distinguish genuine TLDs from broken typos like .con/.cmo/.gm/.cpm)
  var COMMON_VALID_TLDS = new Set([
    'com', 'org', 'net', 'edu', 'gov', 'mil', 'int', 'info', 'biz', 'name', 'pro',
    'io', 'ai', 'app', 'dev', 'me', 'co', 'tv', 'gg', 'cc', 'us', 'uk', 'ca', 'de',
    'fr', 'es', 'it', 'nl', 'se', 'no', 'ch', 'jp', 'kr', 'cn', 'in', 'au', 'br',
    'ru', 'ua', 'tr', 'sa', 'ae', 'eg', 'jo', 'kw', 'qa', 'om', 'bh', 'lb', 'ps',
    'sy', 'iq', 'ma', 'dz', 'tn', 'ly', 'sd', 'ye', 'eu', 'tech', 'site', 'online',
    'store', 'shop', 'cloud', 'blog', 'news', 'live', 'club', 'link', 'page', 'xyz',
    'top', 'click', 'zip', 'mov', 'tk', 'ml', 'ga', 'cf', 'gq', 'monster', 'rest',
    'buzz', 'fit', 'loan', 'work', 'support', 'cfd', 'sbs', 'vip', 'ly', 'be', 'to',
    'is', 'gd', 'gs', 'ms', 'sh', 'fm', 'im', 'ac', 'gl', 'vc', 'ws', 'by', 'at'
  ]);

  var TLD_TYPOS = {
    'con': 'com', 'cmo': 'com', 'ocm': 'com', 'cpm': 'com', 'cim': 'com', 'xom': 'com',
    'vom': 'com', 'coom': 'com', 'comm': 'com', 'om': 'com', 'cm': 'com', 'cojm': 'com',
    'ogr': 'org', 'rog': 'org', 'orgg': 'org', 'nte': 'net', 'met': 'net', 'ne': 'net',
    'eud': 'edu', 'deu': 'edu', 'gvo': 'gov', 'oj': 'jo', 'joo': 'jo', 'edujo': 'edu.jo'
  };

  var RISKY_TLDS = new Set([
    'zip', 'mov', 'xyz', 'top', 'click', 'tk', 'ml', 'ga', 'cf', 'gq',
    'monster', 'rest', 'buzz', 'fit', 'loan', 'work', 'support', 'cfd', 'sbs', 'vip',
    'kim', 'men', 'date', 'review', 'party', 'trade', 'stream', 'download', 'racing'
  ]);

  var SHORTENERS = new Set([
    'bit.ly', 'tinyurl.com', 't.co', 'is.gd', 'cutt.ly', 'rb.gy',
    'shorturl.at', 'goo.su', 'ow.ly', 'buff.ly', 'tiny.cc', 'rebrand.ly',
    'soo.gd', 'bl.ink', 's.id', 'short.io', 'clck.ru', 'v.gd', 'lnkd.in'
  ]);

  var RISKY_EXTENSIONS = [
    '.exe', '.apk', '.msi', '.bat', '.cmd', '.ps1', '.scr', '.vbs',
    '.js', '.jse', '.jar', '.hta', '.docm', '.xlsm', '.pptm', '.lnk',
    '.pif', '.reg', '.dll', '.iso', '.img', '.zip', '.rar', '.7z'
  ];

  var SAFE_DOC_EXTENSIONS = ['.pdf', '.doc', '.docx', '.xls', '.xlsx', '.ppt', '.pptx', '.jpg', '.jpeg', '.png', '.txt', '.mp4'];

  var KNOWN_BRANDS = [
    { name: 'google', official: ['google.com', 'google.jo', 'google.com.jo', 'gmail.com', 'googlemail.com', 'googleapis.com', 'google.co.uk'] },
    { name: 'gmail', official: ['gmail.com', 'google.com', 'googlemail.com'] },
    { name: 'youtube', official: ['youtube.com', 'youtu.be'] },
    { name: 'microsoft', official: ['microsoft.com', 'live.com', 'outlook.com', 'office.com', 'microsoftonline.com', 'azure.com'] },
    { name: 'outlook', official: ['outlook.com', 'live.com', 'microsoft.com', 'hotmail.com'] },
    { name: 'hotmail', official: ['hotmail.com', 'outlook.com', 'live.com', 'microsoft.com'] },
    { name: 'apple', official: ['apple.com', 'icloud.com'] },
    { name: 'icloud', official: ['icloud.com', 'apple.com'] },
    { name: 'paypal', official: ['paypal.com'] },
    { name: 'whatsapp', official: ['whatsapp.com', 'wa.me'] },
    { name: 'instagram', official: ['instagram.com'] },
    { name: 'facebook', official: ['facebook.com', 'fb.com', 'meta.com', 'messenger.com'] },
    { name: 'twitter', official: ['twitter.com', 'x.com', 't.co'] },
    { name: 'tiktok', official: ['tiktok.com'] },
    { name: 'snapchat', official: ['snapchat.com'] },
    { name: 'linkedin', official: ['linkedin.com', 'lnkd.in'] },
    { name: 'telegram', official: ['telegram.org', 't.me'] },
    { name: 'discord', official: ['discord.com', 'discord.gg', 'discordapp.com'] },
    { name: 'netflix', official: ['netflix.com'] },
    { name: 'spotify', official: ['spotify.com'] },
    { name: 'binance', official: ['binance.com'] },
    { name: 'amazon', official: ['amazon.com', 'amazon.ae', 'amazon.sa', 'amazon.co.uk', 'amzn.to'] },
    { name: 'github', official: ['github.com', 'github.io', 'githubusercontent.com'] },
    { name: 'yahoo', official: ['yahoo.com'] },
    { name: 'zoom', official: ['zoom.us', 'zoom.com'] },
    { name: 'arabbank', official: ['arabbank.com', 'arabbank.com.jo'] },
    { name: 'zain', official: ['zain.com', 'jo.zain.com'] },
    { name: 'orange', official: ['orange.jo', 'orange.com'] },
    { name: 'umniah', official: ['umniah.com'] }
  ];

  // Common legitimate English words to avoid false typosquatting alerts against short brands
  var COMMON_WORD_SAFELIST = new Set([
    'main', 'rain', 'pain', 'gain', 'lain', 'vain', 'room', 'boom', 'doom', 'loom',
    'mail', 'tail', 'sail', 'fail', 'nail', 'rail', 'ball', 'call', 'wall', 'hall',
    'mall', 'tall', 'fall', 'bill', 'will', 'fill', 'kill', 'meta', 'beta', 'data',
    'time', 'line', 'mine', 'fine', 'nine', 'wine', 'site', 'live', 'give', 'love',
    'home', 'come', 'some', 'name', 'same', 'game', 'code', 'node', 'mode', 'note',
    'work', 'word', 'port', 'post', 'host', 'most', 'cost', 'lost', 'fast', 'last'
  ]);

  var DEMO_PRESETS = {
    typo: 'https://g00gle-login.con/verify-account',
    visual: 'https://rnicrosoft.com/signin',
    homograph: 'https://\u0430\u0440\u0440\u04CF\u0435.com/login',
    atsign: 'https://portal.edu.jo@secure-verify.xyz/scholarship.pdf.exe',
    broken: 'htp://ju..edu.jo /login',
    official: 'https://www.ju.edu.jo'
  };

  var INVISIBLE_CHARS = /[\u200B-\u200F\u202A-\u202E\u2060-\u206F\uFEFF]/;
  var REDIRECT_PARAMS = ['redirect', 'redirect_uri', 'redirect_url', 'url', 'next', 'goto', 'return', 'return_to', 'dest', 'destination', 'target', 'continue'];

  function isAr() {
    return Boolean(window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar');
  }

  function isCyrillic(ch) { var c = ch.charCodeAt(0); return c >= 0x0400 && c <= 0x04FF; }
  function isGreek(ch) { var c = ch.charCodeAt(0); return c >= 0x0370 && c <= 0x03FF; }
  function isInvisible(ch) { return INVISIBLE_CHARS.test(ch); }
  function isAsciiSafeHostChar(ch) { return /^[a-zA-Z0-9.\-:]$/.test(ch); }

  function getScriptLabel(ch, ar) {
    if (isInvisible(ch)) return ar ? 'حرف مخفي/عاكس للاتجاه (Invisible/RLO)' : 'Invisible/RLO control char';
    if (isCyrillic(ch)) return ar ? 'حرف روسي/سيريلي مشابه (Cyrillic)' : 'Cyrillic lookalike char';
    if (isGreek(ch)) return ar ? 'حرف يوناني مشابه (Greek)' : 'Greek lookalike char';
    if (ch === ' ') return ar ? 'مسافة داخل النطاق (خطأ!)' : 'Space inside hostname (invalid!)';
    if (ch === ',') return ar ? 'فاصلة بدل نقطة (خطأ!)' : 'Comma instead of dot (invalid!)';
    return ar ? 'حرف غير قياسي/Unicode' : 'Non-standard/Unicode char';
  }

  // De-obfuscate leetspeak / multi-char visual tricks (g00gle -> google, rnicrosoft -> microsoft, vvhatsapp -> whatsapp)
  function deobfuscateLabel(label) {
    return String(label || '')
      .toLowerCase()
      .replace(/rn/g, 'm')
      .replace(/vv/g, 'w')
      .replace(/cl/g, 'd')
      .replace(/0/g, 'o')
      .replace(/1/g, 'l')
      .replace(/3/g, 'e')
      .replace(/4/g, 'a')
      .replace(/5/g, 's')
      .replace(/6/g, 'g')
      .replace(/7/g, 't')
      .replace(/8/g, 'b')
      .replace(/@/g, 'a')
      .replace(/\$/g, 's');
  }

  // Also test "1 -> i" variant for brands containing 'i' (e.g., paypa1 -> paypal, micros0ft -> microsoft, gma1l -> gmail)
  function deobfuscateLabelI(label) {
    return String(label || '')
      .toLowerCase()
      .replace(/rn/g, 'm')
      .replace(/vv/g, 'w')
      .replace(/0/g, 'o')
      .replace(/1/g, 'i')
      .replace(/3/g, 'e')
      .replace(/4/g, 'a')
      .replace(/5/g, 's')
      .replace(/7/g, 't')
      .replace(/8/g, 'b');
  }

  function levenshtein(a, b) {
    var m = a.length, n = b.length;
    if (m === 0) return n;
    if (n === 0) return m;
    var dp = [];
    for (var i = 0; i <= m; i++) {
      dp[i] = [i];
    }
    for (var j = 0; j <= n; j++) {
      dp[0][j] = j;
    }
    for (i = 1; i <= m; i++) {
      for (j = 1; j <= n; j++) {
        var cost = a.charAt(i - 1) === b.charAt(j - 1) ? 0 : 1;
        dp[i][j] = Math.min(dp[i - 1][j] + 1, dp[i][j - 1] + 1, dp[i - 1][j - 1] + cost);
        // Damerau-Levenshtein transposition (googel <-> google counts as distance 1!)
        if (i > 1 && j > 1 && a.charAt(i - 1) === b.charAt(j - 2) && a.charAt(i - 2) === b.charAt(j - 1)) {
          dp[i][j] = Math.min(dp[i][j], dp[i - 2][j - 2] + 1);
        }
      }
    }
    return dp[m][n];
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
    var m = s.match(/^[a-zA-Z][a-zA-Z0-9+.\-]*:\/+([^/?#]*)/);
    if (m) return m[1];
    return s.split(/[/?#]/)[0];
  }

  function buildXrayChars(text) {
    var arr = [];
    for (var i = 0; i < text.length; i++) {
      var ch = text.charAt(i);
      var code = ch.charCodeAt(0);
      var bad = !isAsciiSafeHostChar(ch) || isInvisible(ch);
      arr.push({
        ch: isInvisible(ch) ? '⬚' : (ch === ' ' ? '␣' : ch),
        codeHex: 'U+' + code.toString(16).toUpperCase().padStart(4, '0'),
        suspicious: bad,
        raw: ch
      });
    }
    return arr;
  }

  function analyzeUrl(rawInput) {
    var input = String(rawInput || '').trim();
    if (!input) return null;

    var findings = [];
    var score = 0;
    var formatError = false;
    var details = {
      raw: input,
      protocol: '—',
      rawHost: '',
      punyHost: '',
      baseDomain: '',
      tld: '',
      port: '—',
      path: '/',
      query: '',
      suspectedBrand: null
    };

    function addFinding(sev, pts, titleAr, titleEn, descAr, descEn) {
      score += pts;
      findings.push({ sev: sev, titleAr: titleAr, titleEn: titleEn, descAr: descAr, descEn: descEn });
    }

    // 1. Invisible / Zero-Width / RLO characters anywhere
    if (INVISIBLE_CHARS.test(input)) {
      addFinding('danger', 45,
        'أحرف مخفية أو عاكسة للاتجاه (RLO / Zero-Width)',
        'Hidden or Direction-Override Unicode Characters',
        'الرابط يحتوي على أحرف غير مرئية قد تُستخدم لإخفاء امتداد ملف خطير (مثل إظهار .exe كأنه .pdf) أو تمويه العنوان.',
        'Contains invisible or RLO override characters often used to disguise malicious links or file extensions.');
    }

    // 2. Spaces inside URL
    if (/\s/.test(input)) {
      formatError = true;
      addFinding('danger', 40,
        'خطأ في الرابط: يحتوي على مسافات فارغة!',
        'Malformed URL: Contains Spaces!',
        'الروابط الصحيحة لا تحتوي على مسافات أبداً. وجود مسافات يدل على رابط خاطئ أو محاولة تضليل.',
        'Valid URLs never contain spaces. This is either broken/mistyped or intentionally obfuscated.');
    }

    // 3. Dangerous non-web schemes
    var lowerInput = input.toLowerCase();
    if (/^(javascript|data|vbscript|file):/.test(lowerInput)) {
      var badScheme = lowerInput.split(':')[0];
      details.protocol = badScheme + ':';
      addFinding('danger', 100,
        'بروتوكول تنفيذي خطير (' + badScheme + ':)',
        'Dangerous Executable Scheme (' + badScheme + ':)',
        'هذا ليس رابط موقع عادي! فتحه قد ينفّذ كوداً خبيثاً داخل متصفحك فوراً.',
        'This is NOT a normal website URL! Opening it can execute malicious code or access local files.');
      return finalizeResult(details, 100, true, findings, input.slice(0, 80));
    }

    // 4. Protocol typos (htp://, htpps://, hxxp://, http:/ single slash, http:\\ backslash)
    var badProtoMatch = input.match(/^([a-zA-Z]+):(\/*|\\+)(.*)$/);
    var detectedScheme = badProtoMatch ? badProtoMatch[1].toLowerCase() : null;
    if (detectedScheme && detectedScheme !== 'http' && detectedScheme !== 'https') {
      formatError = true;
      if (/^(htp|htps|htpps|httpp|httsp|hxxp|hxxps|ttp|ttps|hhtp|hhtps)$/.test(detectedScheme)) {
        addFinding('danger', 45,
          'خطأ في بداية الرابط (البروتوكول "' + detectedScheme + '://")',
          'Broken/Misspelled Protocol ("' + detectedScheme + '://")',
          'البروتوكول الصحيح هو https:// أو http:// — هذا الرابط فيه خطأ إملائي أو مُموَّه لتجنب الفلاتر.',
          'The valid protocol is https:// or http://. This link has a misspelled or obfuscated scheme.');
      } else {
        addFinding('warn', 35,
          'بروتوكول غير قياسي ("' + detectedScheme + ':")',
          'Non-Standard URL Scheme ("' + detectedScheme + ':")',
          'هذا الرابط لا يبدأ بـ https:// أو http:// — تأكد من نوعه قبل فتحه.',
          'This URL does not use http:// or https://. Verify before opening.');
      }
    } else if (/^https?:\/[^/]/i.test(input) || /^https?:\\+/i.test(input)) {
      formatError = true;
      addFinding('danger', 35,
        'خطأ في شرطات الرابط بعد النقطتين (مثل https:/ أو https:\\)',
        'Malformed Slashes After Protocol (e.g. https:/ or https:\\)',
        'الصيغة الصحيحة هي شرطتان مائلتان للأمام: https:// — وجود شرطة واحدة أو شرطة عكسية يدل على رابط خاطئ أو مموّه.',
        'Valid URLs require two forward slashes (https://). Single or backslashes indicate a broken or deceptive URL.');
    }

    // Check backslashes anywhere in authority
    var preQuery = input.split(/[?#]/)[0];
    if (preQuery.indexOf('\\') !== -1) {
      formatError = true;
      addFinding('danger', 35,
        'وجود شرطة مائلة عكسية (\\) داخل الرابط!',
        'Backslash (\\) Inside URL!',
        'تُستخدم الشرطة العكسية أحياناً لخداع المتصفحات وتحويلك لموقع آخر مختلف عمّا تقرأه.',
        'Backslashes are illegal in standard web URLs and are used in browser parser confusion attacks.');
    }

    // 5. Extract raw authority BEFORE URL parser runs
    var rawAuthority = extractRawAuthority(input);
    var hasAtTrick = rawAuthority.indexOf('@') !== -1;
    var rawHostPort = hasAtTrick ? rawAuthority.split('@').slice(-1)[0] : rawAuthority;
    var portMatch = rawHostPort.match(/:(\d+)$/);
    var rawPort = portMatch ? portMatch[1] : null;
    var rawHost = rawHostPort.replace(/:\d+$/, '').toLowerCase();

    // Check commas inside host (www,google.com)
    if (rawHost.indexOf(',') !== -1) {
      formatError = true;
      addFinding('danger', 45,
        'خطأ في النطاق: يحتوي على فاصلة (,) بدل نقطة (.)!',
        'Malformed Domain: Comma (,) Used Instead of Dot (.)!',
        'النطاق "' + rawHost + '" يحتوي على فاصلة، وهذا رابط خاطئ غير صالح.',
        'The hostname "' + rawHost + '" contains a comma instead of a dot.');
    }

    // Check double dots, leading/trailing dot or hyphen
    if (/\.\./.test(rawHost)) {
      formatError = true;
      addFinding('danger', 45,
        'خطأ في النطاق: نقطتان متتاليتان (..)!',
        'Malformed Domain: Consecutive Dots (..)!',
        'النطاق "' + rawHost + '" غير صالح لأن فيه نقطتين متتاليتين.',
        'The hostname "' + rawHost + '" is invalid due to consecutive dots.');
    }
    if (/^[.\-]|[.\-]$/.test(rawHost)) {
      formatError = true;
      addFinding('danger', 35,
        'خطأ في النطاق: يبدأ أو ينتهي بنقطة أو شرطة (-)',
        'Malformed Domain: Leading/Trailing Dot or Hyphen',
        'أسماء النطاقات الصحيحة لا تبدأ ولا تنتهي بنقطة أو شرطة.',
        'Valid domain names cannot start or end with a dot or hyphen.');
    }

    // Check invalid port
    if (rawPort) {
      details.port = rawPort;
      var portNum = parseInt(rawPort, 10);
      if (isNaN(portNum) || portNum < 1 || portNum > 65535) {
        formatError = true;
        addFinding('danger', 40,
          'منفذ (Port) غير صالح: :' + rawPort,
          'Invalid Port Number: :' + rawPort,
          'أرقام المنافذ الصحيحة بين 1 و 65535 فقط.',
          'Valid port numbers must be between 1 and 65535.');
      } else if (portNum !== 80 && portNum !== 443) {
        addFinding('warn', 22,
          'الرابط يستخدم منفذاً غير قياسي (:' + rawPort + ')',
          'Non-Standard Port (:' + rawPort + ')',
          'المواقع الرسمية تستخدم المنافذ القياسية (443 أو 80) فقط — المنافذ الأخرى قد تكون لخدمات مؤقتة أو خوادم تصيّد.',
          'Legitimate login sites almost always use ports 80 or 443. Unusual ports can indicate test or phishing servers.');
      }
    }

    // Check percent-encoding tricks in hostname (%2e, %40, etc.)
    if (/%[0-9a-fA-F]{2}/.test(rawHost)) {
      formatError = true;
      addFinding('danger', 40,
        'ترميز %XX مشبوه داخل اسم النطاق!',
        'Suspicious Percent-Encoding (%XX) Inside Hostname!',
        'يحتوي النطاق على رموز مشفّرة لإخفاء أحرف أو خداع الفاحصين.',
        'Percent-encoded bytes inside a hostname are often used to mask deceptive characters.');
    }

    // Parse with native URL constructor (after repairing missing scheme for inspection)
    var hasValidSchemePrefix = /^https?:\/\//i.test(input);
    var cleanedForParse = hasValidSchemePrefix
      ? input
      : input.replace(/^[a-zA-Z]+:(\/*|\\+)/, 'https://');
    if (!/^https?:\/\//i.test(cleanedForParse)) {
      cleanedForParse = 'https://' + cleanedForParse;
    }

    var parsed = null;
    try {
      parsed = new URL(cleanedForParse.replace(/\s+/g, ''));
    } catch (e) {
      formatError = true;
      details.rawHost = rawHost || input;
      addFinding('danger', 55,
        'رابط خاطئ وغير قابل للتحليل (صيغة تالفة)!',
        'Invalid / Unparseable URL Structure!',
        'هذا النص لا يطابق بنية رابط ويب صحيحة — تأكد من عدم وجود أخطاء أو أحرف غريبة فيه.',
        'This input does not conform to a valid URL structure. Do not open or trust it.');
      return finalizeResult(details, score, true, findings, rawHost || input.slice(0, 80));
    }

    var protocol = hasValidSchemePrefix ? parsed.protocol.toLowerCase() : (detectedScheme ? (detectedScheme + ':') : 'https: (missing)');
    var punyHost = parsed.hostname.toLowerCase();
    var baseDomain = extractBaseDomain(punyHost);
    var pathRaw = parsed.pathname || '/';
    var queryRaw = parsed.search || '';
    var pathLower = (pathRaw + queryRaw).toLowerCase();
    var tld = baseDomain.indexOf('.') !== -1 ? baseDomain.split('.').slice(-1)[0] : '';
    var isIp = /^(\d{1,3}\.){3}\d{1,3}$/.test(punyHost) || punyHost.indexOf(':') !== -1;
    var isEduJo = baseDomain.endsWith('.edu.jo') || baseDomain.endsWith('.gov.jo');

    details.protocol = protocol;
    details.rawHost = rawHost || punyHost;
    details.punyHost = punyHost;
    details.baseDomain = baseDomain;
    details.tld = tld;
    details.path = pathRaw;
    details.query = queryRaw;

    // 6. Missing dot in hostname (e.g. https://googlecom or http://notadomain)
    if (!isIp && punyHost.indexOf('.') === -1) {
      formatError = true;
      addFinding('danger', 55,
        'خطأ في النطاق: لا يحتوي على نقطة أو امتداد (مثل .com)!',
        'Invalid Domain: Missing Dot / Extension (e.g. .com)!',
        'الاسم "' + punyHost + '" ليس نطاق إنترنت صالحاً (ربما نسيت النقطة، مثل googlecom بدل google.com).',
        '"' + punyHost + '" is not a valid public domain name (missing a dot and extension like .com).');
    }

    // 7. Invalid / Typo / Non-existent TLD check
    if (!isIp && tld) {
      if (TLD_TYPOS[tld]) {
        formatError = true;
        addFinding('danger', 50,
          'امتداد نطاق خاطئ (.' + tld + ') — هل تقصد (.' + TLD_TYPOS[tld] + ')؟',
          'Misspelled Domain Extension (.' + tld + ') — Did you mean (.' + TLD_TYPOS[tld] + ')?',
          'الامتداد ".' + tld + '" خطأ إملائي شائع في الروابط المزيفة والمضلّلة!',
          'The TLD ".' + tld + '" is a common typo frequently exploited by phishing domains!');
      } else if (/^\d+$/.test(tld) || tld.length < 2) {
        formatError = true;
        addFinding('danger', 55,
          'امتداد نطاق غير صالح (.' + tld + ')!',
          'Invalid Domain Extension (.' + tld + ')!',
          'امتدادات الإنترنت الحقيقية لا تكون أرقاماً أو حرفاً واحداً فقط.',
          'Real top-level domains cannot be numeric or a single character.');
      } else if (!COMMON_VALID_TLDS.has(tld) && tld.indexOf('xn--') !== 0) {
        addFinding('warn', 20,
          'امتداد نطاق غير شائع أو غير معروف (.' + tld + ')',
          'Uncommon or Unrecognized TLD (.' + tld + ')',
          'تحقّق جيداً من هذا الامتداد؛ المواقع الرسمية والجامعات عادةً تستخدم .com أو .edu.jo أو .org.',
          'Verify this TLD carefully — official sites normally use well-known extensions.');
      }
    }

    // 8. Check @ userinfo deception
    if (hasAtTrick) {
      var fakePrefix = rawAuthority.split('@')[0];
      addFinding('danger', 50,
        'خدعة علامة (@) لإخفاء الموقع الحقيقي!',
        'Deceptive "@" Sign Hiding the Real Destination!',
        'الجزء "' + fakePrefix + '" قبل @ يتجاهله المتصفح كلياً — الرابط الفعلي يأخذك إلى: ' + baseDomain,
        'Everything before "@" ("' + fakePrefix + '") is ignored by browsers! Real destination: ' + baseDomain);
    }

    // 9. Homograph / Cyrillic / Greek / Punycode check
    var nonAsciiChars = [];
    for (var i = 0; i < details.rawHost.length; i++) {
      var ch = details.rawHost.charAt(i);
      if (!isAsciiSafeHostChar(ch) && ch !== ' ' && ch !== ',') {
        nonAsciiChars.push(ch);
      }
    }
    var hasPunycode = punyHost.indexOf('xn--') !== -1 || details.rawHost.indexOf('xn--') !== -1;
    if (nonAsciiChars.length > 0 || hasPunycode) {
      var hasLookalike = nonAsciiChars.some(function (c) { return isCyrillic(c) || isGreek(c); });
      addFinding('danger', 60,
        hasLookalike ? 'هجوم تمويه بصري بحروف مشابهة (Homograph Attack)!' : 'نطاق يحتوي على ترميز Punycode / أحرف غير إنجليزية!',
        hasLookalike ? 'Visual Homograph Spoofing Attack Detected!' : 'Punycode / Non-ASCII Domain Detected!',
        'النطاق يحتوي على أحرف أجنبية (مظلّلة بالأحمر أدناه) أو ترميز ' + punyHost + ' لتقليد موقع رسمي وخداع العين!',
        'Hostname uses non-ASCII lookalike chars (red below) or Punycode (' + punyHost + ') to impersonate a real site!');
    }

    // 10. Visual Leetspeak + Capital-I + Typosquatting (Damerau-Levenshtein) against known brands
    if (!isIp && baseDomain.indexOf('.') !== -1) {
      var hostLabels = punyHost.split('.');
      var baseMainLabel = baseDomain.split('.')[0];
      var deobf1 = deobfuscateLabel(baseMainLabel);
      var deobf2 = deobfuscateLabelI(baseMainLabel);
      var rawBaseMain = (details.rawHost.split('.').slice(-2)[0] || '');

      // Check for capital 'I' inside lowercase lookalike domain (e.g. appIe.com / paypaI.com)
      var rawInputHost = extractRawAuthority(input);
      if (/[a-z]I[a-z]/.test(rawInputHost) || /^[a-z]+I$/.test(rawInputHost.split('.')[0])) {
        addFinding('warn', 25,
          'اشتباه خدعة حرف (I) الكبير ليبدو مثل حرف (l) الصغير!',
          'Suspicious Capital "I" Used to Mimic Lowercase "l"!',
          'في كثير من الخطوط يبدو حرف I الكبير مطابقاً لحرف l الصغير (مثل appIe.com بدل apple.com).',
          'Capital "I" looks almost identical to lowercase "l" in many fonts (e.g., appIe.com vs apple.com).');
      }

      var matchedSpoofBrand = null;
      KNOWN_BRANDS.forEach(function (b) {
        var isOfficial = b.official.some(function (off) {
          return punyHost === off || punyHost.endsWith('.' + off);
        });
        if (isOfficial) return;

        // A) Brand appears inside subdomain or combo domain (e.g. google-login.com, login.microsoft.evil.xyz)
        if (punyHost.indexOf(b.name) !== -1 || (pathLower.indexOf(b.name) !== -1 && /(login|signin|verify|password|account)/.test(pathLower))) {
          matchedSpoofBrand = b.name;
          addFinding('danger', 50,
            'اشتباه انتحال اسم "' + b.name + '"!',
            'Brand Impersonation Detected ("' + b.name + '")!',
            'يظهر اسم "' + b.name + '" في الرابط، لكن النطاق الحقيقي هو "' + baseDomain + '" وليس الموقع الرسمي (' + b.official[0] + ')!',
            'The name "' + b.name + '" appears in this URL, but the REAL domain is "' + baseDomain + '", NOT ' + b.official[0] + '!');
          return;
        }

        // B) Leetspeak / visual trick (g00gle.com, g00gle-login.con, rnicrosoft.com, paypa1-verify.com, vvhatsapp.com)
        var deobfHost1 = deobfuscateLabel(punyHost);
        var deobfHost2 = deobfuscateLabelI(punyHost);
        if (deobf1 === b.name || deobf2 === b.name || rawBaseMain === b.name ||
            deobfHost1.indexOf(b.name) !== -1 || deobfHost2.indexOf(b.name) !== -1) {
          matchedSpoofBrand = b.name;
          addFinding('danger', 65,
            'تمويه بصري/رقمي خطير يقلّد "' + b.name + '"!',
            'Visual / Leetspeak Spoofing of "' + b.name + '"!',
            'النطاق "' + baseDomain + '" يستبدل حروفاً بأرقام أو أحرف مشابهة (مثل 0 بدل o أو 1 بدل l/i أو rn بدل m) ليبدو كأنه "' + b.official[0] + '"!',
            'Domain "' + baseDomain + '" swaps characters (like 0→o, 1→l/i, rn→m) to impersonate "' + b.official[0] + '"!');
          return;
        }

        // C) Typosquatting via Damerau-Levenshtein edit distance (googel.com, gogle.com, instgram.com, facebok.com)
        if (!COMMON_WORD_SAFELIST.has(baseMainLabel) && baseMainLabel !== b.name && baseMainLabel.length >= 3) {
          var maxDist = b.name.length >= 6 ? 2 : 1;
          var dist = Math.min(levenshtein(baseMainLabel, b.name), levenshtein(deobf1, b.name), levenshtein(deobf2, b.name));
          if (dist > 0 && dist <= maxDist) {
            matchedSpoofBrand = b.name;
            addFinding('danger', 58,
              'خطأ إملائي/انتحال مقصود (Typosquatting) للموقع "' + b.official[0] + '"!',
              'Possible Typosquatting of "' + b.official[0] + '"!',
              'النطاق "' + baseDomain + '" يشبه بشكل مريب "' + b.official[0] + '" (فرق ' + dist + ' حرف فقط!) — غالباً رابط تصيّد أو خطأ مطبعي خطير.',
              'Domain "' + baseDomain + '" is only ' + dist + ' edit(s) away from "' + b.official[0] + '" — classic typosquatting or a dangerous typo!');
          }
        }
      });

      if (matchedSpoofBrand) details.suspectedBrand = matchedSpoofBrand;

      // D) Check excessive hyphens (e.g., secure-portal-student-login-ju.com)
      var hyphenCount = (punyHost.match(/-/g) || []).length;
      if (hyphenCount >= 3 && !isEduJo) {
        addFinding('warn', 20,
          'شرطات (-) كثيرة في النطاق (' + hyphenCount + ')',
          'Excessive Hyphens in Hostname (' + hyphenCount + ')',
          'النطاقات المزيفة تكثر من الشرطات (مثل secure-account-login-verify.com).',
          'Phishing domains frequently stack many hyphens to sound official.');
      }

      // E) Excessive subdomains
      var dotCount = (punyHost.match(/\./g) || []).length;
      if (dotCount >= 4 && !isEduJo) {
        addFinding('warn', 22,
          'نطاقات فرعية كثيرة قد تُستخدم لإخفاء الموقع الأصلي',
          'Excessive Subdomains Detected',
          'النطاق الحقيقي فقط هو "' + baseDomain + '" — كل ما قبله يمكن تزويره بسهولة.',
          'The real registered domain is only "' + baseDomain + '". Everything before it can be freely forged.');
      }

      // F) Digits mixed aggressively in main domain
      var digitsInMain = (baseMainLabel.match(/\d/g) || []).length;
      if (digitsInMain >= 2 && /[a-z]/.test(baseMainLabel) && !matchedSpoofBrand) {
        addFinding('warn', 14,
          'أرقام كثيرة مدمجة داخل اسم النطاق (' + baseMainLabel + ')',
          'Multiple Digits Mixed Inside Domain Name (' + baseMainLabel + ')',
          'تحقّق أن هذا النطاق رسمي؛ المواقع المزيفة تستخدم أرقاماً لتقليد المواقع الأصلية أو الهروب من الحظر.',
          'Multiple digits inside a domain can indicate lookalikes or throwaway phishing sites.');
      }

      // Check empty label (extra protection)
      if (hostLabels.some(function (l) { return l.length === 0; }) && !formatError) {
        formatError = true;
        addFinding('danger', 45, 'بنية النطاق تالفة (جزء فارغ بين النقاط)', 'Broken Domain Structure (Empty Label)', 'تأكد من كتابة الرابط بشكل صحيح.', 'Check the domain spelling carefully.');
      }
    }

    // 11. Protocol encryption warning
    if (!hasValidSchemePrefix && !detectedScheme) {
      addFinding('info', 0,
        'لم يُكتب البروتوكول (https://) — تم التحليل بافتراض https://',
        'No Scheme Provided — Analyzed Assuming https://',
        'تأكد عند فتح أي موقع فعلياً أنه يبدأ بـ https://.',
        'Always verify the real site starts with https://.');
    } else if (protocol === 'http:') {
      addFinding('warn', 25,
        'اتصال غير مشفّر (HTTP)!',
        'Unencrypted Connection (HTTP)!',
        'أي كلمة مرور أو بيانات تُرسل على HTTP تكون مكشوفة لأي متنصت على الشبكة.',
        'Passwords or data entered over HTTP are sent in plaintext without encryption.');
    } else if (protocol === 'https:') {
      addFinding('info', 0,
        'يستخدم اتصالاً مشفّراً (HTTPS)',
        'Uses Encrypted Connection (HTTPS)',
        'تذكّر: علامة القفل / HTTPS تشفّر الاتصال فقط ولا تضمن أن الموقع رسمي — مواقع التصيّد تستخدم HTTPS أيضاً!',
        'Reminder: HTTPS only encrypts traffic — phishing sites also use HTTPS! Always verify the domain.');
    }

    // 12. Raw IP address
    if (isIp) {
      addFinding('danger', 40,
        'عنوان IP رقمي مباشر بدل اسم نطاق!',
        'Raw IP Address Instead of a Domain Name!',
        'المواقع الجامعية والبنوك والخدمات المعروفة لا تطلب تسجيل الدخول عبر عنوان IP مباشر.',
        'Official universities, banks, and services do not ask users to log in via a raw IP address.');
    }

    // 13. URL Shortener
    if (SHORTENERS.has(baseDomain) || SHORTENERS.has(punyHost)) {
      addFinding('warn', 30,
        'رابط مختصر يخفي الوجهة النهائية (' + baseDomain + ')',
        'Shortened URL Hiding Real Destination (' + baseDomain + ')',
        'لا يمكن معرفة الموقع الحقيقي من الرابط المختصر وحده — تجنب فتحه من مصادر غير موثوقة.',
        'You cannot see where a shortened link truly leads. Avoid clicking from untrusted senders.');
    }

    // 14. Risky TLD
    if (RISKY_TLDS.has(tld)) {
      addFinding('warn', 28,
        'امتداد نطاق عالي الخطورة (.' + tld + ')',
        'High-Risk Domain Extension (.' + tld + ')',
        'الامتداد .' + tld + ' يُستخدم بكثافة في التصيّد وروابط المنح والهدايا المزيفة.',
        'The .' + tld + ' extension is heavily abused in phishing and fake scholarship scams.');
    }

    // 15. Double file extension & risky downloads
    var cleanPath = pathRaw.toLowerCase();
    var riskyExt = RISKY_EXTENSIONS.find(function (ext) { return cleanPath.endsWith(ext); });
    if (riskyExt) {
      var withoutLast = cleanPath.slice(0, cleanPath.length - riskyExt.length);
      var disguisedDoc = SAFE_DOC_EXTENSIONS.find(function (de) { return withoutLast.endsWith(de); });
      if (disguisedDoc) {
        addFinding('danger', 60,
          'فخ امتداد مزدوج خطير جدا! (' + disguisedDoc + riskyExt + ')',
          'CRITICAL Double Extension Trap! (' + disguisedDoc + riskyExt + ')',
          'الملف يتظاهر بأنه مستند (' + disguisedDoc + ') لكنه في الحقيقة ملف تنفيذي/أرشيف (' + riskyExt + ') — لا تحمّله أبداً!',
          'This file pretends to be a document (' + disguisedDoc + ') but is actually ' + riskyExt + ' — DO NOT open or download!');
      } else {
        addFinding('danger', 35,
          'رابط مباشر لتحميل ملف قد يكون خطيراً (' + riskyExt + ')',
          'Direct Link to Risky File Type (' + riskyExt + ')',
          'لا تفتح ملفات ' + riskyExt + ' من روابط غير موثوقة — افحصها أولاً عبر VirusTotal.',
          'Never open ' + riskyExt + ' files from untrusted sources. Scan suspicious files on VirusTotal.');
      }
    }

    // 16. Open redirect / embedded URL in query params
    if (queryRaw) {
      var params = parsed.searchParams;
      REDIRECT_PARAMS.forEach(function (k) {
        var v = params.get(k);
        if (v && /^https?:\/\//i.test(v)) {
          try {
            var targetHost = extractBaseDomain(new URL(v).hostname);
            if (targetHost && targetHost !== baseDomain) {
              addFinding('warn', 28,
                'معامل إعادة توجيه خارجي (' + k + '= → ' + targetHost + ')',
                'External Redirect Parameter (' + k + '= → ' + targetHost + ')',
                'الرابط قد يعيد توجيهك من موقع موثوق إلى موقع خارجي مختلف تماماً: ' + targetHost,
                'This link may bounce you to a completely different external domain: ' + targetHost);
            }
          } catch (e) {}
        }
      });
    }

    // 17. Double slash in path containing http
    if (/\/\/https?:/i.test(pathRaw + queryRaw)) {
      addFinding('warn', 25,
        'وجود رابط مخفي داخل مسار الرابط!',
        'Embedded URL Hidden Inside Path!',
        'قد تُستخدم هذه الحيلة لتضليل القارئ أو إعادة التوجيه لموقع خبيث.',
        'Embedded URLs inside the path are often used for open-redirect phishing.');
    }

    // 18. Suspicious phishing keywords in host/path
    var phishKwMatch = (punyHost + ' ' + pathLower).match(/(verify|verification|suspended|locked|urgent|password|reset-pass|claim-reward|free-gift|scholarship|winner|confirm-account|webmail-login|update-card|billing-update|2fa-verify|منحه|جائزه|تحقق|تحديث|حسابك|مجاني)/i);
    if (phishKwMatch && !isEduJo && score > 0) {
      addFinding('warn', 12,
        'كلمات استعجال/تصيّد داخل الرابط ("' + phishKwMatch[0] + '")',
        'Phishing / Urgency Keyword in URL ("' + phishKwMatch[0] + '")',
        'المهاجمون يضعون كلمات مثل "' + phishKwMatch[0] + '" لإقناعك بالضغط بسرعة وإدخال بياناتك.',
        'Attackers commonly include words like "' + phishKwMatch[0] + '" to pressure you into clicking.');
    }

    // 19. Excessive URL length / heavy encoding
    if (input.length > 130) {
      addFinding('warn', 12,
        'رابط طويل جداً (' + input.length + ' حرفاً)',
        'Unusually Long URL (' + input.length + ' chars)',
        'الروابط الطويلة جداً تُستخدم أحياناً لإخفاء الجزء الخبيث عن عين المستخدم على شاشات الجوال.',
        'Very long URLs can hide the malicious part off-screen on mobile devices.');
    }
    var encCount = (pathRaw.match(/%[0-9a-fA-F]{2}/g) || []).length + (queryRaw.match(/%[0-9a-fA-F]{2}/g) || []).length;
    if (encCount >= 8) {
      addFinding('warn', 14,
        'نسبة ترميز (%XX) عالية جداً في الرابط (' + encCount + ')',
        'Heavy Percent-Encoding in URL (' + encCount + ' tokens)',
        'كثرة الرموز المرمّزة قد تخفي كلمات أو مسارات مشبوهة.',
        'Excessive URL encoding can obscure suspicious paths or payloads.');
    }

    // 20. Official .edu.jo / .gov.jo highlight (only if clean!)
    if (isEduJo && !formatError && !hasAtTrick && nonAsciiChars.length === 0 && !hasPunycode && score < 25) {
      findings.unshift({
        sev: 'ok',
        titleAr: 'نطاق جامعي / حكومي أردني رسمي (' + baseDomain + ')',
        titleEn: 'Official Academic / Gov Domain (' + baseDomain + ')',
        descAr: 'هذا النطاق ينتمي لمؤسسة تعليمية أو حكومية رسمية في الأردن (.edu.jo / .gov.jo) ولم تُرصد به أخطاء.',
        descEn: 'This domain belongs to an official Jordanian educational or government institution (.edu.jo / .gov.jo).'
      });
    }

    return finalizeResult(details, score, formatError, findings, details.rawHost || input.slice(0, 80));
  }

  function finalizeResult(details, rawScore, formatError, findings, xrayText) {
    var score = Math.min(100, Math.max(0, rawScore));
    var verdict = formatError && score >= 40
      ? 'error'
      : (score >= 45 ? 'high' : (score >= 18 ? 'warn' : 'low'));

    if (verdict === 'low' && !findings.some(function (f) { return f.sev === 'ok'; })) {
      findings.unshift({
        sev: 'ok',
        titleAr: 'لم تُكتشف أخطاء أو مؤشرات خداع في بنية الرابط',
        titleEn: 'No Structural Errors or Spoofing Indicators Found',
        descAr: 'تحقّق دائماً من هوية المُرسل قبل إدخال أي كلمة مرور أو تحميل أي ملف.',
        descEn: 'Still verify the sender before entering any password or downloading any file.'
      });
    }

    return {
      details: details,
      score: score,
      formatError: formatError,
      verdict: verdict,
      findings: findings,
      xrayChars: buildXrayChars(xrayText || '')
    };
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
    var d = res.details;

    var verdictClass = (res.verdict === 'high' || res.verdict === 'error')
      ? 'ec-danger'
      : (res.verdict === 'warn' ? 'ec-warn' : 'ec-ok');

    var verdictText = res.verdict === 'error'
      ? (ar ? '❌ رابط خاطئ / صيغة تالفة وخطيرة!' : '❌ Broken / Invalid & Risky Link!')
      : (res.verdict === 'high'
          ? (ar ? '🚨 خطر مرتفع — لا تفتحه!' : '🚨 High Risk — Do Not Open!')
          : (res.verdict === 'warn'
              ? (ar ? '⚠️ مشبوه — تحقّق قبل الفتح' : '⚠️ Suspicious — Verify First')
              : (ar ? '✅ خطورة منخفضة ظاهرياً' : '✅ Low Structural Risk')));

    var barColor = (res.verdict === 'high' || res.verdict === 'error') ? '#f87171' : (res.verdict === 'warn' ? '#f59e0b' : '#10b981');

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

    var techRows =
      '<div class="lx-meta-grid">' +
        '<div class="lx-meta-item"><span>' + (ar ? 'البروتوكول:' : 'Protocol:') + '</span><strong dir="ltr">' + esc(d.protocol || '—') + '</strong></div>' +
        '<div class="lx-meta-item"><span>' + (ar ? 'النطاق الحقيقي:' : 'Real Domain:') + '</span><strong dir="ltr">' + esc(d.baseDomain || '—') + '</strong></div>' +
        '<div class="lx-meta-item"><span>' + (ar ? 'الامتداد (TLD):' : 'Extension (TLD):') + '</span><strong dir="ltr">' + esc(d.tld ? ('.' + d.tld) : '—') + '</strong></div>' +
        '<div class="lx-meta-item"><span>' + (ar ? 'المنفذ (Port):' : 'Port:') + '</span><strong dir="ltr">' + esc(d.port || '—') + '</strong></div>' +
        (d.suspectedBrand
          ? '<div class="lx-meta-item" style="border-color:rgba(248,113,113,0.6);"><span>' + (ar ? 'الموقع المُشتبه بانتحاله:' : 'Suspected Target Brand:') + '</span><strong dir="ltr" style="color:#fca5a5;">' + esc(d.suspectedBrand) + '</strong></div>'
          : '') +
        (d.punyHost && d.punyHost !== d.rawHost
          ? '<div class="lx-meta-item" style="border-color:rgba(248,113,113,0.6);"><span>' + (ar ? 'الترجمة (Punycode):' : 'Decoded Punycode:') + '</span><strong dir="ltr" style="color:#fca5a5;">' + esc(d.punyHost) + '</strong></div>'
          : '') +
      '</div>';

    var countDanger = res.findings.filter(function (f) { return f.sev === 'danger'; }).length;
    var countWarn = res.findings.filter(function (f) { return f.sev === 'warn'; }).length;

    out.style.display = 'block';
    out.innerHTML =
      '<div class="lx-summary-card">' +
        '<div class="lx-summary-top">' +
          '<span class="ec-badge ' + verdictClass + '" style="font-size:0.88rem;padding:6px 14px;">' + verdictText + '</span>' +
          '<span class="lx-score-label">' +
            (ar
              ? ('مؤشر الخطر: ' + res.score + '/100 • ' + countDanger + ' خطر • ' + countWarn + ' تحذير')
              : ('Risk: ' + res.score + '/100 • ' + countDanger + ' critical • ' + countWarn + ' warning')) +
          '</span>' +
        '</div>' +
        '<div class="lx-meter"><div class="lx-meter-fill" style="width:' + Math.max(6, res.score) + '%;background:' + barColor + ';"></div></div>' +
        techRows +
      '</div>' +
      '<div class="lx-xray-box">' +
        '<div class="lx-xray-title">' + (ar ? '🔬 أشعة X-Ray لحروف النطاق (أي حرف غريب أو مسافة أو Unicode يظهر بالأحمر):' : '🔬 Hostname Character X-Ray (Any suspicious char, space, or Unicode turns red):') + '</div>' +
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
      if ('BarcodeDetector' in window) {
        try {
          var detector = new window.BarcodeDetector({ formats: ['qr_code'] });
          var barcodes = await detector.detect(img);
          if (barcodes && barcodes.length && barcodes[0].rawValue) decoded = barcodes[0].rawValue;
        } catch (e) {}
      }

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
        if (qrResult && qrResult.data) decoded = qrResult.data;
      }

      if (!decoded) {
        qrStatus.className = 'lx-qr-status lx-qr-warn';
        qrStatus.textContent = ar
          ? '⚠️ لم يتم العثور على رمز QR واضح في الصورة.'
          : '⚠️ No clear QR code detected in this image.';
        return;
      }

      if (input) input.value = decoded;
      qrStatus.className = 'lx-qr-status lx-qr-ok';
      qrStatus.textContent = ar
        ? '✅ تم استخراج الرابط من الـ QR وتحليله أدناه (لم يُفتح تلقائياً لأمانك!).'
        : '✅ QR decoded locally and analyzed below (NOT opened automatically for safety!).';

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
    if (t) t.textContent = ar ? '🔍 كاشف الروابط المموّهة والأخطاء ورموز QR' : '🔍 Link & QR Scam X-Ray';
    var d = document.getElementById('linkXrayDesc');
    if (d) d.textContent = ar
      ? 'محلّل أمني متقدّم يكشف الروابط الخاطئة والتالفة، الأخطاء الإملائية المقصودة (Typosquatting)، التمويه الرقمي (g00gle / rnicrosoft)، الحروف الروسية، خدعة @، والملفات ذات الامتداد المزدوج — 100% داخل متصفحك!'
      : 'Deep local URL inspector detecting broken/invalid URLs, typosquatting, leetspeak spoofing (g00gle / rnicrosoft), Cyrillic homographs, @ deception, open redirects & double extensions — 100% client-side!';
    var b = document.getElementById('linkXraySubmitBtn');
    if (b) b.textContent = ar ? '🔬 تحليل شامل' : '🔬 Deep Analyze';
    var clr = document.getElementById('linkXrayClearBtn');
    if (clr) clr.textContent = ar ? 'مسح' : 'Clear';
    var inp = document.getElementById('linkXrayInput');
    if (inp) inp.placeholder = ar ? 'الصق الرابط المشبوه أو الخاطئ هنا (مثال: https://g00gle.con)...' : 'Paste any suspicious or broken URL (e.g. https://g00gle.con)...';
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
        if (key === 'typo') btn.textContent = ar ? '🧪 تمويه رقمي (g00gle-login.con)' : '🧪 Demo: g00gle-login.con';
        if (key === 'visual') btn.textContent = ar ? '🧪 خدعة rn بدل m (rnicrosoft)' : '🧪 Demo: rnicrosoft.com';
        if (key === 'homograph') btn.textContent = ar ? '🧪 حروف روسية (аррӏе.com)' : '🧪 Demo: Homograph';
        if (key === 'atsign') btn.textContent = ar ? '🧪 خدعة @ + .pdf.exe' : '🧪 Demo: @ + .pdf.exe';
        if (key === 'broken') btn.textContent = ar ? '🧪 رابط خاطئ وتالف' : '🧪 Demo: Broken URL';
        if (key === 'official') btn.textContent = ar ? '🧪 جامعي رسمي (.edu.jo)' : '🧪 Demo: Official .edu.jo';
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
        if (qrInput.files && qrInput.files[0]) decodeQrFromFile(qrInput.files[0]);
      });
    }

    if (qrDrop) {
      qrDrop.addEventListener('dragover', function (e) { e.preventDefault(); qrDrop.classList.add('dragover'); });
      qrDrop.addEventListener('dragleave', function () { qrDrop.classList.remove('dragover'); });
      qrDrop.addEventListener('drop', function (e) {
        e.preventDefault();
        qrDrop.classList.remove('dragover');
        if (e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files[0]) {
          decodeQrFromFile(e.dataTransfer.files[0]);
        }
      });
    }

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
