window.PortalChatP2P = (function () {
  var activeThreadKey = null;
  var activePeer = null;
  var ownerSelectedThread = null;

  function render() {
    var sess = window.PortalAuth ? window.PortalAuth.getSession() : null;
    var memberView = document.getElementById('memberPrivateChatView');
    var ownerView = document.getElementById('ownerAdminDashboardView');
    var dbLabel = document.getElementById('dbEngineStatusLabel');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    if (dbLabel) {
      dbLabel.textContent = isAr
        ? '🗄️ قاعدة البيانات: متصلة محلياً (Local Browser DB)'
        : '🗄️ Database Mode: Local Browser Storage Active';
    }

    if (!sess) return;

    if (sess.isOwner) {
      if (memberView) memberView.style.display = 'none';
      if (ownerView) ownerView.style.display = 'block';
      renderOwnerDashboard();
    } else {
      if (memberView) memberView.style.display = 'block';
      if (ownerView) ownerView.style.display = 'none';
      renderMemberThreads(sess.username);
      renderMemberMessages(sess.username);
    }
  }

  function renderMemberThreads(myUsername) {
    var listEl = document.getElementById('memberThreadsList');
    if (!listEl) return;
    var threads = window.PortalDB.getThreadsForUser(myUsername);
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    if (!threads.length) {
      listEl.innerHTML = '<div style="font-size:0.82rem;color:var(--text-muted);">' +
        (isAr ? 'لا توجد محادثات بعد. أدخل @username بالأعلى للبدء.' : 'No conversations yet. Enter a @username above to start.') + '</div>';
      return;
    }

    listEl.innerHTML = threads.map(function (t) {
      return '<button type="button" class="thread-item-btn ' + (t.key === activeThreadKey ? 'active' : '') + '" data-thread-key="' + t.key + '" data-peer="' + t.peer + '">' +
        '<strong>' + t.peer + '</strong><div style="font-size:0.75rem;color:var(--text-muted);">' + t.messages.length + (isAr ? ' رسالة' : ' messages') + '</div></button>';
    }).join('');

    listEl.querySelectorAll('.thread-item-btn').forEach(function (btn) {
      btn.addEventListener('click', function () {
        activeThreadKey = btn.getAttribute('data-thread-key');
        activePeer = btn.getAttribute('data-peer');
        render();
      });
    });
  }

  function renderMemberMessages(myUsername) {
    var box = document.getElementById('memberMessagesBox');
    var title = document.getElementById('memberChatHeaderTitle');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    if (!box) return;

    if (!activeThreadKey) {
      if (title) title.textContent = isAr ? '💬 اختر محادثة أو ابدأ جديدة' : '💬 Select or Start a Direct Chat';
      box.innerHTML = '<div style="color:var(--text-muted);font-size:0.88rem;margin:auto;">' +
        (isAr ? 'أدخل @username لأي مستخدم مسجل لبدء المحادثة المباشرة.' : 'Enter any registered @username above to open a private chat.') + '</div>';
      return;
    }

    if (title) title.textContent = '💬 ' + activePeer;
    var msgs = window.PortalDB.getAllThreads()[activeThreadKey] || [];
    box.innerHTML = msgs.map(function (m) {
      var isSelf = m.sender === myUsername;
      return '<div class="chat-msg ' + (isSelf ? 'self' : 'other') + '">' +
        '<div class="chat-msg-meta">' + m.sender + ' • ' + m.time + '</div>' +
        '<div>' + m.text.replace(/</g, '&lt;') + '</div></div>';
    }).join('');
    box.scrollTop = box.scrollHeight;
  }

  function renderOwnerDashboard() {
    var tbody = document.getElementById('ownerUsersTableBody');
    var sidebar = document.getElementById('ownerThreadsSidebar');
    var msgBox = document.getElementById('ownerMessagesBox');
    var title = document.getElementById('ownerSelectedMemberTitle');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    var users = window.PortalDB.getUsers();
    if (tbody) {
      tbody.innerHTML = users.length
        ? users.map(function (u) {
            return '<tr><td><strong>' + u.username + '</strong></td><td>' + u.name + '</td><td>' + u.email + '</td><td>' + u.createdAt + '</td></tr>';
          }).join('')
        : '<tr><td colspan="4" style="text-align:center;color:var(--text-muted);">' + (isAr ? 'لا توجد حسابات مسجلة بعد.' : 'No registered accounts yet.') + '</td></tr>';
    }

    var allThreads = window.PortalDB.getAllThreads();
    var keys = Object.keys(allThreads);
    if (sidebar) {
      sidebar.innerHTML = keys.length
        ? keys.map(function (k) {
            return '<button type="button" class="thread-item-btn ' + (k === ownerSelectedThread ? 'active' : '') + '" data-owner-thread="' + k + '">' +
              '<strong>' + k.replace('__', ' ↔ ') + '</strong><div style="font-size:0.75rem;color:var(--text-muted);">' + allThreads[k].length + (isAr ? ' رسالة' : ' msgs') + '</div></button>';
          }).join('')
        : '<div style="font-size:0.84rem;color:var(--text-muted);">' + (isAr ? 'لا توجد محادثات مسجلة.' : 'No conversations yet.') + '</div>';

      sidebar.querySelectorAll('[data-owner-thread]').forEach(function (btn) {
        btn.addEventListener('click', function () {
          ownerSelectedThread = btn.getAttribute('data-owner-thread');
          renderOwnerDashboard();
        });
      });
    }

    if (msgBox) {
      if (!ownerSelectedThread || !allThreads[ownerSelectedThread]) {
        if (title) title.textContent = isAr ? 'اختر محادثة للمراقبة' : 'Select a conversation';
        msgBox.innerHTML = '';
      } else {
        if (title) title.textContent = ownerSelectedThread.replace('__', ' ↔ ');
        msgBox.innerHTML = allThreads[ownerSelectedThread].map(function (m) {
          var isOwner = m.sender === '@owner';
          return '<div class="chat-msg ' + (isOwner ? 'self' : 'other') + '">' +
            '<div class="chat-msg-meta">' + m.sender + ' • ' + m.time + '</div>' +
            '<div>' + m.text.replace(/</g, '&lt;') + '</div></div>';
        }).join('');
        msgBox.scrollTop = msgBox.scrollHeight;
      }
    }
  }

  function init() {
    var startForm = document.getElementById('startP2PChatForm');
    if (startForm) {
      startForm.addEventListener('submit', function (e) {
        e.preventDefault();
        var sess = window.PortalAuth.getSession();
        if (!sess) return;
        var target = window.PortalDB.normalizeUsername(document.getElementById('targetPeerUsernameInput').value);
        var fb = document.getElementById('p2pLookupFeedback');
        var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

        if (!target || target === sess.username) {
          if (fb) {
            fb.style.display = 'block';
            fb.style.color = 'var(--danger-color)';
            fb.textContent = isAr ? 'أدخل اسم مستخدم مختلف وصحيح.' : 'Please enter a valid different @username.';
          }
          return;
        }

        activePeer = target;
        activeThreadKey = window.PortalDB.makeThreadKey(sess.username, target);
        if (fb) {
          fb.style.display = 'block';
          fb.style.color = 'var(--success-color)';
          fb.textContent = (isAr ? 'تم فتح المحادثة المباشرة مع ' : 'Direct chat opened with ') + target;
        }
        render();
      });
    }

    var memberForm = document.getElementById('memberChatForm');
    if (memberForm) {
      memberForm.addEventListener('submit', function (e) {
        e.preventDefault();
        var sess = window.PortalAuth.getSession();
        var input = document.getElementById('memberMsgInput');
        if (!sess || !activeThreadKey || !input.value.trim()) return;
        window.PortalDB.addMessage(activeThreadKey, sess.username, input.value.trim());
        input.value = '';
        render();
      });
    }

    var shareBtn = document.getElementById('shareProgressToChatBtn');
    if (shareBtn) {
      shareBtn.addEventListener('click', function () {
        var sess = window.PortalAuth.getSession();
        if (!sess || !activeThreadKey) return;
        var pct = window.PortalChecklists ? window.PortalChecklists.getProgressPercent() : 0;
        var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
        var msg = isAr ? ('📊 نسبة إنجازي في قوائم الحماية الرقمية: ' + pct + '%') : ('📊 My Security Checklist Completion Score: ' + pct + '%');
        window.PortalDB.addMessage(activeThreadKey, sess.username, msg);
        render();
      });
    }

    var ownerReplyForm = document.getElementById('ownerReplyForm');
    if (ownerReplyForm) {
      ownerReplyForm.addEventListener('submit', function (e) {
        e.preventDefault();
        var input = document.getElementById('ownerReplyInput');
        if (!ownerSelectedThread || !input.value.trim()) return;
        window.PortalDB.addMessage(ownerSelectedThread, '@owner', input.value.trim());
        input.value = '';
        renderOwnerDashboard();
      });
    }

    var exportBtn = document.getElementById('exportDbJsonBtn');
    if (exportBtn) {
      exportBtn.addEventListener('click', function () {
        var blob = new Blob([window.PortalDB.exportAll()], { type: 'application/json' });
        var a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = 'cyber-portal-database.json';
        a.click();
      });
    }

    var refreshBtn = document.getElementById('refreshDbBtn');
    if (refreshBtn) refreshBtn.addEventListener('click', render);

    window.addEventListener('portal:authChanged', render);
    window.addEventListener('portal:langChanged', render);
    render();
  }

  return { init: init };
})();
