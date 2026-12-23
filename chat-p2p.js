/* ============================================================================
   Direct Chat (@username) & SuperAdmin Governance Panel (Phase 6)
   - Backed by ASP.NET Core 8 + PostgreSQL (Supabase)
   - ALL dynamic strings strictly escaped via PortalApi.escapeHtml() (XSS-safe!)
   - Calls URL.revokeObjectURL on JSON export
   ============================================================================ */
window.PortalChatP2P = (function () {
  var activeConvId = null;
  var activePeer = null;
  var ownerSelectedConvId = null;
  var ownerSelectedTitle = '';
  var dbConnected = false;
  var pollTimer = null;

  function isCommunityVisible() {
    var sec = document.getElementById('community');
    return Boolean(sec && !sec.classList.contains('portal-section-hidden'));
  }

  function startAutoPoll() {
    if (pollTimer) clearInterval(pollTimer);
    pollTimer = setInterval(function () {
      var sess = window.PortalAuth ? window.PortalAuth.getSession() : null;
      if (!sess || document.hidden) return;
      if (sess.isOwner) {
        if (isCommunityVisible()) renderOwnerDashboard();
      } else {
        // Keep the user's Owner-request notification live even outside the chat tab
        renderMyOwnerRequestStatus();
        if (isCommunityVisible()) {
          renderMemberThreads();
          if (activeConvId) renderMemberMessages(sess.username);
        }
      }
    }, 5000);
  }

  function formatTime(iso) {
    try {
      return new Date(iso).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
    } catch (e) {
      return '';
    }
  }

  async function checkDbStatus() {
    var dbLabel = document.getElementById('dbEngineStatusLabel');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    try {
      var res = await window.PortalApi.get('/health/db', { skipAuth: true });
      dbConnected = Boolean(res && res.isConnected);
      if (dbLabel) {
        dbLabel.textContent = isAr
          ? ('🗄️ قاعدة البيانات: PostgreSQL (Supabase) متصلة • ' + (res.latencyMs || 0) + 'ms')
          : ('🗄️ Database: PostgreSQL (Supabase) Connected • ' + (res.latencyMs || 0) + 'ms');
      }
    } catch (e) {
      dbConnected = false;
      if (dbLabel) {
        dbLabel.textContent = isAr
          ? '🗄️ قاعدة البيانات: الخادم غير متصل (شغّل الباك إند على localhost:5080)'
          : '🗄️ Database: API Offline (start backend on localhost:5080)';
      }
    }
  }

  async function render() {
    var sess = window.PortalAuth ? window.PortalAuth.getSession() : null;
    var memberView = document.getElementById('memberPrivateChatView');
    var ownerView = document.getElementById('ownerAdminDashboardView');

    await checkDbStatus();
    if (!sess) return;

    if (sess.isOwner) {
      var gBanner = document.getElementById('globalOwnerRequestBanner');
      if (gBanner) gBanner.style.display = 'none';
      if (memberView) memberView.style.display = 'none';
      if (ownerView) ownerView.style.display = 'block';
      await renderOwnerDashboard();
    } else {
      if (memberView) memberView.style.display = 'block';
      if (ownerView) ownerView.style.display = 'none';
      await renderMemberThreads();
      await renderMemberMessages(sess.username);
      await renderMyOwnerRequestStatus();
    }
  }

  function isPendingStatus(s) { return s === 1 || s === 'Pending'; }
  function isApprovedStatus(s) { return s === 2 || s === 'Approved'; }
  function isRejectedStatus(s) { return s === 3 || s === 'Rejected'; }

  var approvedOwnerConvId = null;
  var latestOwnerReqId = null;

  function seenKeyForUser(userId) {
    return 'cp_seen_owner_req_' + (userId || 'anon');
  }

  function hasSeenRequestStatus(userId, reqId, status) {
    try {
      return localStorage.getItem(seenKeyForUser(userId)) === (reqId + ':' + status);
    } catch (e) {
      return false;
    }
  }

  function markRequestStatusSeen(userId, reqId, status) {
    try {
      if (userId && reqId) {
        localStorage.setItem(seenKeyForUser(userId), reqId + ':' + status);
      }
    } catch (e) {}
  }

  async function renderMyOwnerRequestStatus() {
    var form = document.getElementById('ownerContactRequestForm');
    var gBanner = document.getElementById('globalOwnerRequestBanner');
    var gText = document.getElementById('globalOwnerRequestText');
    var gBtn = document.getElementById('globalOpenOwnerChatBtn');
    var dBtn = document.getElementById('dismissOwnerBannerBtn');
    var quickBtn = document.getElementById('quickRequestOwnerBtn');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

    var sess = window.PortalAuth ? window.PortalAuth.getSession() : null;
    if (!sess || sess.isOwner) {
      if (gBanner) gBanner.style.display = 'none';
      if (quickBtn) quickBtn.style.display = 'none';
      return;
    }

    try {
      var req = await window.PortalApi.get('/conversations/my-owner-request');
      approvedOwnerConvId = (req && req.conversationId) || null;
      latestOwnerReqId = (req && req.id) || null;

      if (!req) {
        if (gBanner) gBanner.style.display = 'none';
        if (quickBtn) {
          quickBtn.style.display = 'inline-flex';
          quickBtn.textContent = isAr ? '📩 طلب التواصل مع المالك' : '📩 Request Owner Chat';
        }
        return;
      }

      if (isPendingStatus(req.status)) {
        if (form) form.style.display = 'none';
        if (quickBtn) quickBtn.style.display = 'none';
        if (gBanner) {
          gBanner.style.display = 'flex';
          gBanner.style.borderColor = 'var(--warning-color)';
        }
        if (gText) {
          gText.textContent = isAr
            ? '⏳ تم استلام طلب المراسلة مع المالك بنجاح — بانتظار موافقته لفتح المحادثة.'
            : '⏳ Your request to message the Site Owner was received — awaiting approval to open the chat.';
        }
        if (gBtn) gBtn.style.display = 'none';
        if (dBtn) dBtn.style.display = 'none';
      } else if (isApprovedStatus(req.status)) {
        if (form) form.style.display = 'none';
        if (quickBtn) quickBtn.style.display = 'none';
        // One-time notification: hide automatically once user opens the chat or dismisses it!
        if (hasSeenRequestStatus(sess.id, req.id, 'Approved')) {
          if (gBanner) gBanner.style.display = 'none';
          return;
        }
        if (gBanner) {
          gBanner.style.display = 'flex';
          gBanner.style.borderColor = 'var(--success-color)';
        }
        if (gText) {
          gText.textContent = isAr
            ? '✅ وصلت موافقة المالك على طلب المراسلة! تم فتح المحادثة في أرشيف المحادثات.'
            : '✅ The Site Owner approved your request! Your chat is now open in the Conversations Archive.';
        }
        if (gBtn) {
          gBtn.style.display = 'inline-flex';
          gBtn.textContent = isAr ? '💬 فتح المحادثة الآن' : '💬 Open Chat Now';
        }
        if (dBtn) dBtn.style.display = 'inline-flex';
      } else if (isRejectedStatus(req.status)) {
        if (quickBtn) {
          quickBtn.style.display = 'inline-flex';
          quickBtn.textContent = isAr ? '📩 إعادة طلب التواصل مع المالك' : '📩 Request Owner Chat Again';
        }
        if (hasSeenRequestStatus(sess.id, req.id, 'Rejected')) {
          if (gBanner) gBanner.style.display = 'none';
          return;
        }
        if (gBanner) {
          gBanner.style.display = 'flex';
          gBanner.style.borderColor = 'var(--danger-color)';
        }
        if (gText) {
          gText.textContent = isAr
            ? '❌ تم رفض طلب المراسلة السابق مع المالك.'
            : '❌ Your previous contact request was rejected.';
        }
        if (gBtn) gBtn.style.display = 'none';
        if (dBtn) dBtn.style.display = 'inline-flex';
      }
    } catch (e) {
      if (gBanner) gBanner.style.display = 'none';
    }
  }

  async function renderMemberThreads() {
    var listEl = document.getElementById('memberThreadsList');
    if (!listEl) return;
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    var esc = window.PortalApi.escapeHtml;

    try {
      var threads = await window.PortalApi.get('/conversations');
      if (!threads || !threads.length) {
        listEl.innerHTML = '<div style="font-size:0.82rem;color:var(--text-muted);">' +
          (isAr ? 'لا توجد محادثات بعد. أدخل @username بالأعلى للبدء.' : 'No conversations yet. Enter a @username above to start.') + '</div>';
        return;
      }

      listEl.innerHTML = threads.map(function (t) {
        var activeCls = t.id === activeConvId ? 'active' : '';
        var unreadBadge = t.unreadCount > 0 ? (' <span class="entropy-badge" style="color:var(--secondary-color);border-color:var(--secondary-color);">' + t.unreadCount + (isAr ? ' جديد' : ' new') + '</span>') : '';
        var timeTxt = t.lastMessageAt ? formatTime(t.lastMessageAt) : '';
        var previewTxt = t.lastMessagePreview || (isAr ? 'محادثة مفتوحة — أرسل أول رسالة' : 'Open chat — send the first message');
        return '<button type="button" class="thread-item-btn ' + activeCls + '" data-conv-id="' + esc(t.id) + '" data-peer="' + esc(t.peerUsername) + '">' +
          '<div style="display:flex;justify-content:space-between;align-items:center;gap:6px;">' +
            '<strong>' + esc(t.peerUsername) + '</strong>' + unreadBadge +
          '</div>' +
          (t.peerFullName ? '<div style="font-size:0.74rem;color:var(--primary-color);margin-top:2px;">' + esc(t.peerFullName) + '</div>' : '') +
          '<div style="display:flex;justify-content:space-between;gap:8px;font-size:0.75rem;color:var(--text-muted);margin-top:4px;">' +
            '<span style="overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">' + esc(previewTxt) + '</span>' +
            (timeTxt ? '<span style="flex-shrink:0;">' + esc(timeTxt) + '</span>' : '') +
          '</div></button>';
      }).join('');

      listEl.querySelectorAll('.thread-item-btn').forEach(function (btn) {
        btn.addEventListener('click', async function () {
          activeConvId = btn.getAttribute('data-conv-id');
          activePeer = btn.getAttribute('data-peer');
          try { await window.PortalApi.post('/conversations/' + activeConvId + '/read', {}); } catch (e) {}
          await render();
        });
      });
    } catch (err) {
      listEl.textContent = err.message;
    }
  }

  async function renderMemberMessages(myUsername) {
    var box = document.getElementById('memberMessagesBox');
    var title = document.getElementById('memberChatHeaderTitle');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    var esc = window.PortalApi.escapeHtml;
    if (!box) return;

    if (!activeConvId) {
      if (title) title.textContent = isAr ? '💬 اختر محادثة أو ابدأ جديدة' : '💬 Select or Start a Direct Chat';
      box.innerHTML = '<div style="color:var(--text-muted);font-size:0.88rem;margin:auto;">' +
        (isAr ? 'أدخل @username لأي مستخدم مسجل لبدء المحادثة المباشرة.' : 'Enter any registered @username above to open a private chat.') + '</div>';
      return;
    }

    if (title) title.textContent = '💬 ' + activePeer;
    try {
      var msgs = await window.PortalApi.get('/conversations/' + activeConvId + '/messages?limit=50');
      if (!msgs || !msgs.length) {
        box.innerHTML = '<div style="color:var(--text-muted);font-size:0.88rem;margin:auto;">' +
          (isAr ? 'ابدأ المحادثة بأول رسالة!' : 'Send the first message to start chatting!') + '</div>';
        return;
      }
      var wasNearBottom = (box.scrollHeight - box.scrollTop - box.clientHeight) < 80;
      box.innerHTML = msgs.map(function (m) {
        var isSelf = m.senderUsername === myUsername;
        return '<div class="chat-msg ' + (isSelf ? 'self' : 'other') + '">' +
          '<div class="chat-msg-meta">' + esc(m.senderUsername) + ' • ' + esc(formatTime(m.createdAt)) + '</div>' +
          '<div>' + esc(m.body) + '</div></div>';
      }).join('');
      if (wasNearBottom) box.scrollTop = box.scrollHeight;
    } catch (err) {
      box.textContent = err.message;
    }
  }

  async function renderOwnerDashboard() {
    var tbody = document.getElementById('ownerUsersTableBody');
    var sidebar = document.getElementById('ownerThreadsSidebar');
    var msgBox = document.getElementById('ownerMessagesBox');
    var title = document.getElementById('ownerSelectedMemberTitle');
    var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';
    var esc = window.PortalApi.escapeHtml;

    // Incoming Owner Contact Requests — ONLY show when there are actual PENDING requests!
    var reqSection = document.getElementById('ownerContactRequestsSection');
    var reqListEl = document.getElementById('ownerContactRequestsList');
    if (reqListEl && reqSection) {
      try {
        var reqs = await window.PortalApi.get('/admin/contact-requests?status=Pending');
        if (!reqs || !reqs.length) {
          reqSection.style.display = 'none';
          reqListEl.innerHTML = '';
        } else {
          reqSection.style.display = 'block';
          reqListEl.innerHTML = reqs.map(function (r) {
            return '<div class="privacy-lock-banner" style="margin-bottom:0;border-color:var(--warning-color);">' +
              '<div class="privacy-lock-text">' +
                '<strong>' + esc(r.requesterUsername) + '</strong> (' + esc(r.requesterFullName) + ') ' +
                '<span class="entropy-badge" style="color:var(--warning-color);">' + (isAr ? 'بانتظار الموافقة' : 'Pending') + '</span>' +
                '<div style="font-size:0.84rem;color:var(--text-muted);margin-top:4px;">' + esc(r.reason) + '</div>' +
              '</div>' +
              '<div style="display:flex;gap:8px;flex-wrap:wrap;">' +
                '<button type="button" class="btn-primary" style="padding:6px 14px;font-size:0.82rem;" data-approve-req="' + esc(r.id) + '">' + (isAr ? '✅ موافقة وفتح المحادثة' : '✅ Approve & Open Chat') + '</button>' +
                '<button type="button" class="btn-reset" style="padding:6px 14px;font-size:0.82rem;color:var(--danger-color);" data-reject-req="' + esc(r.id) + '">' + (isAr ? '✕ رفض' : '✕ Reject') + '</button>' +
              '</div></div>';
          }).join('');

          reqListEl.querySelectorAll('[data-approve-req]').forEach(function (btn) {
            btn.addEventListener('click', async function () {
              try {
                var res = await window.PortalApi.post('/admin/contact-requests/' + btn.getAttribute('data-approve-req') + '/approve', {});
                if (res && res.conversationId) {
                  ownerSelectedConvId = res.conversationId;
                  ownerSelectedTitle = res.requesterUsername;
                }
                await renderOwnerDashboard();
              } catch (err) { alert(err.message); }
            });
          });
          reqListEl.querySelectorAll('[data-reject-req]').forEach(function (btn) {
            btn.addEventListener('click', async function () {
              try {
                await window.PortalApi.post('/admin/contact-requests/' + btn.getAttribute('data-reject-req') + '/reject', {});
                await renderOwnerDashboard();
              } catch (err) { alert(err.message); }
            });
          });
        }
      } catch (err) {
        reqSection.style.display = 'none';
      }
    }

    try {
      var usersPage = await window.PortalApi.get('/admin/users?page=1&pageSize=50');
      var users = (usersPage && usersPage.items) || [];
      var mySession = window.PortalAuth ? window.PortalAuth.getSession() : null;
      if (tbody) {
        tbody.innerHTML = users.length
          ? users.map(function (u) {
              var isSuper = Array.isArray(u.roles) && u.roles.indexOf('SuperAdmin') !== -1;
              var isSelf = Boolean(mySession && mySession.id === u.id);
              var actionHtml = (isSuper || isSelf)
                ? '<span class="entropy-badge" style="font-size:0.74rem;">' + (isAr ? '👑 المالك' : '👑 Owner') + '</span>'
                : '<button type="button" class="btn-reset" style="padding:5px 10px;font-size:0.78rem;color:var(--danger-color);border-color:rgba(248,113,113,0.4);" ' +
                  'data-delete-user="' + esc(u.id) + '" ' +
                  'data-delete-username="' + esc(u.username) + '" ' +
                  'data-delete-email="' + esc(u.email) + '">' +
                  (isAr ? '🗑️ حذف' : '🗑️ Delete') + '</button>';

              return '<tr><td><strong>' + esc(u.username) + '</strong></td>' +
                '<td>' + esc(u.fullName) + '</td>' +
                '<td>' + esc(u.email) + '</td>' +
                '<td>' + esc(new Date(u.createdAt).toLocaleString()) + '</td>' +
                '<td style="text-align:center;">' + actionHtml + '</td></tr>';
            }).join('')
          : '<tr><td colspan="5" style="text-align:center;color:var(--text-muted);">' +
            (isAr ? 'لا توجد حسابات مسجلة بعد.' : 'No registered accounts yet.') + '</td></tr>';

        tbody.querySelectorAll('[data-delete-user]').forEach(function (btn) {
          btn.addEventListener('click', async function () {
            var uid = btn.getAttribute('data-delete-user');
            var uname = btn.getAttribute('data-delete-username') || '';
            var uemail = btn.getAttribute('data-delete-email') || '';
            var confirmMsg = isAr
              ? ('هل أنت متأكد من حذف الحساب ' + uname + ' (' + uemail + ') نهائياً؟\nسيتم حذف بياناته ومحادثاته وتقدمه بالكامل ولا يمكن التراجع.')
              : ('Are you sure you want to permanently delete ' + uname + ' (' + uemail + ')?\nAll their data, progress, and chats will be permanently removed.');
            if (!window.confirm(confirmMsg)) return;

            btn.disabled = true;
            btn.textContent = isAr ? '⏳...' : '⏳...';
            try {
              await window.PortalApi.del('/admin/users/' + uid);
              // Clear selected conversation if it belonged to the deleted user
              if (ownerSelectedTitle && ownerSelectedTitle.indexOf(uname) !== -1) {
                ownerSelectedConvId = null;
                ownerSelectedTitle = '';
              }
              await renderOwnerDashboard();
            } catch (err) {
              btn.disabled = false;
              btn.textContent = isAr ? '🗑️ حذف' : '🗑️ Delete';
              alert(err.message || (isAr ? 'تعذّر حذف المستخدم.' : 'Failed to delete user.'));
            }
          });
        });
      }
    } catch (err) {
      if (tbody) tbody.innerHTML = '<tr><td colspan="5">' + esc(err.message) + '</td></tr>';
    }

    try {
      var convs = await window.PortalApi.get('/admin/conversations');
      if (sidebar) {
        sidebar.innerHTML = (convs && convs.length)
          ? convs.map(function (c) {
              var label = (c.participantUsernames || []).join(' ↔ ');
              var cls = c.id === ownerSelectedConvId ? 'active' : '';
              return '<button type="button" class="thread-item-btn ' + cls + '" data-owner-conv="' + esc(c.id) + '" data-owner-label="' + esc(label) + '">' +
                '<strong>' + esc(label) + '</strong>' +
                '<div style="font-size:0.75rem;color:var(--text-muted);">' + c.messageCount + (isAr ? ' رسالة' : ' msgs') + '</div></button>';
            }).join('')
          : '<div style="font-size:0.84rem;color:var(--text-muted);">' +
            (isAr ? 'لا توجد محادثات مسجلة.' : 'No conversations yet.') + '</div>';

        sidebar.querySelectorAll('[data-owner-conv]').forEach(function (btn) {
          btn.addEventListener('click', function () {
            ownerSelectedConvId = btn.getAttribute('data-owner-conv');
            ownerSelectedTitle = btn.getAttribute('data-owner-label');
            renderOwnerDashboard();
          });
        });
      }
    } catch (err) {
      if (sidebar) sidebar.textContent = err.message;
    }

    if (msgBox) {
      if (!ownerSelectedConvId) {
        if (title) title.textContent = isAr ? 'اختر محادثة للمراقبة' : 'Select a conversation';
        msgBox.innerHTML = '';
        return;
      }
      if (title) title.textContent = ownerSelectedTitle;
      try {
        var msgs = await window.PortalApi.get('/admin/conversations/' + ownerSelectedConvId + '/messages');
        msgBox.innerHTML = msgs.map(function (m) {
          var isSystem = m.messageType === 3 || m.messageType === 'SystemNotice';
          return '<div class="chat-msg ' + (isSystem ? 'self' : 'other') + '">' +
            '<div class="chat-msg-meta">' + esc(m.senderUsername) + ' • ' + esc(formatTime(m.createdAt)) + '</div>' +
            '<div>' + esc(m.body) + '</div></div>';
        }).join('');
        msgBox.scrollTop = msgBox.scrollHeight;
      } catch (err) {
        msgBox.textContent = err.message;
      }
    }
  }

  function init() {
    var startForm = document.getElementById('startP2PChatForm');
    if (startForm) {
      startForm.addEventListener('submit', async function (e) {
        e.preventDefault();
        var fb = document.getElementById('p2pLookupFeedback');
        var input = document.getElementById('targetPeerUsernameInput');
        var target = input.value.trim();
        var isAr = window.PortalThemeLang && window.PortalThemeLang.getLang() === 'ar';

        try {
          var conv = await window.PortalApi.post('/conversations', { targetUsername: target });
          var reqFormOnOk = document.getElementById('ownerContactRequestForm');
          if (reqFormOnOk) reqFormOnOk.style.display = 'none';
          activeConvId = conv.id;
          activePeer = conv.peerUsername;
          if (fb) {
            fb.style.display = 'block';
            fb.style.color = 'var(--success-color)';
            fb.textContent = (isAr ? 'تم فتح المحادثة المباشرة مع ' : 'Direct chat opened with ') + conv.peerUsername;
          }
          input.value = '';
          await render();
        } catch (err) {
          if (fb) {
            fb.style.display = 'block';
            fb.style.color = 'var(--danger-color)';
            fb.textContent = err.message;
          }
          // If server returned 403 (locked Owner chat), reveal the Contact Request form!
          if (err && err.status === 403) {
            var reqForm = document.getElementById('ownerContactRequestForm');
            if (reqForm) reqForm.style.display = 'flex';
            await renderMyOwnerRequestStatus();
          }
        }
      });
    }

    var ownerReqForm = document.getElementById('ownerContactRequestForm');
    if (ownerReqForm) {
      ownerReqForm.addEventListener('submit', async function (e) {
        e.preventDefault();
        var reasonInput = document.getElementById('ownerReqReasonInput');
        var reason = reasonInput.value.trim();
        if (!reason) return;
        try {
          await window.PortalApi.post('/conversations/request-owner', { reason: reason });
          reasonInput.value = '';
          ownerReqForm.style.display = 'none';
          await renderMyOwnerRequestStatus();
        } catch (err) {
          var fb = document.getElementById('p2pLookupFeedback');
          if (fb) {
            fb.style.display = 'block';
            fb.style.color = 'var(--danger-color)';
            fb.textContent = err.message;
          }
        }
      });
    }

    var quickReqBtn = document.getElementById('quickRequestOwnerBtn');
    if (quickReqBtn && ownerReqForm) {
      quickReqBtn.addEventListener('click', function () {
        ownerReqForm.style.display = ownerReqForm.style.display === 'none' ? 'flex' : 'none';
      });
    }

    var gOpenBtn = document.getElementById('globalOpenOwnerChatBtn');
    if (gOpenBtn) {
      gOpenBtn.addEventListener('click', async function () {
        var sess = window.PortalAuth ? window.PortalAuth.getSession() : null;
        if (sess && latestOwnerReqId) {
          markRequestStatusSeen(sess.id, latestOwnerReqId, 'Approved');
        }
        var gBanner = document.getElementById('globalOwnerRequestBanner');
        if (gBanner) gBanner.style.display = 'none';
        if (window.PortalNavigation) window.PortalNavigation.openLocation('community');
        if (approvedOwnerConvId) {
          activeConvId = approvedOwnerConvId;
          activePeer = '@owner';
        }
        await render();
      });
    }

    var dBannerBtn = document.getElementById('dismissOwnerBannerBtn');
    if (dBannerBtn) {
      dBannerBtn.addEventListener('click', function () {
        var sess = window.PortalAuth ? window.PortalAuth.getSession() : null;
        if (sess && latestOwnerReqId) {
          markRequestStatusSeen(sess.id, latestOwnerReqId, 'Approved');
          markRequestStatusSeen(sess.id, latestOwnerReqId, 'Rejected');
        }
        var gBanner = document.getElementById('globalOwnerRequestBanner');
        if (gBanner) gBanner.style.display = 'none';
      });
    }

    var memberForm = document.getElementById('memberChatForm');
    if (memberForm) {
      memberForm.addEventListener('submit', async function (e) {
        e.preventDefault();
        var input = document.getElementById('memberMsgInput');
        var body = input.value.trim();
        if (!activeConvId || !body) return;
        try {
          await window.PortalApi.post('/conversations/' + activeConvId + '/messages', { body: body });
          input.value = '';
          var sess = window.PortalAuth.getSession();
          if (sess) await renderMemberMessages(sess.username);
          await renderMemberThreads();
        } catch (err) {
          alert(err.message);
        }
      });
    }

    var shareBtn = document.getElementById('shareProgressToChatBtn');
    if (shareBtn) {
      shareBtn.addEventListener('click', async function () {
        if (!activeConvId) return;
        var lang = window.PortalThemeLang ? window.PortalThemeLang.getLang() : 'en';
        try {
          await window.PortalApi.post('/conversations/' + activeConvId + '/share-checklist-score', { lang: lang });
          var sess = window.PortalAuth.getSession();
          if (sess) await renderMemberMessages(sess.username);
        } catch (err) {
          alert(err.message);
        }
      });
    }

    var ownerReplyForm = document.getElementById('ownerReplyForm');
    if (ownerReplyForm) {
      ownerReplyForm.addEventListener('submit', async function (e) {
        e.preventDefault();
        var input = document.getElementById('ownerReplyInput');
        var body = input.value.trim();
        if (!ownerSelectedConvId || !body) return;
        try {
          await window.PortalApi.post('/admin/conversations/' + ownerSelectedConvId + '/messages', { body: body });
          input.value = '';
          await renderOwnerDashboard();
        } catch (err) {
          alert(err.message);
        }
      });
    }

    var exportBtn = document.getElementById('exportDbJsonBtn');
    if (exportBtn) {
      exportBtn.addEventListener('click', async function () {
        try {
          var res = await window.PortalApi.raw('/admin/export/json');
          var blob = await res.blob();
          var url = URL.createObjectURL(blob);
          var a = document.createElement('a');
          a.href = url;
          a.download = 'cyber-portal-database.json';
          document.body.appendChild(a);
          a.click();
          a.remove();
          setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
        } catch (err) {
          alert(err.message);
        }
      });
    }

    var refreshBtn = document.getElementById('refreshDbBtn');
    if (refreshBtn) refreshBtn.addEventListener('click', render);

    window.addEventListener('portal:authChanged', function () {
      activeConvId = null;
      activePeer = null;
      ownerSelectedConvId = null;
      ownerSelectedTitle = '';
      render();
    });
    window.addEventListener('portal:langChanged', render);

    render();
    startAutoPoll();
  }

  return { init: init, refresh: render };
})();
