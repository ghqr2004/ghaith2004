using System.Net.Http;
using System.Text;
using System.Text.Json;
using CyberPortal.Application.ChatAi;
using CyberPortal.Application.Common;
using CyberPortal.Application.Common.Interfaces;
using CyberPortal.Application.Core;
using CyberPortal.Domain.Constants;
using CyberPortal.Domain.Entities.Ai;
using CyberPortal.Domain.Entities.Chat;
using CyberPortal.Domain.Enums;
using CyberPortal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CyberPortal.Infrastructure.Services;

public sealed class ConversationService(
    AppDbContext db,
    IChecklistService checklistService) : IConversationService
{
    public async Task<IReadOnlyList<ConversationSummaryDto>> GetMyConversationsAsync(Guid userId, CancellationToken ct = default)
    {
        // Flat, cycle-free queries (zero EF Core Include cycles, zero SQL GroupBy translation issues, zero N+1!)
        var myRows = await db.ConversationParticipants
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => new { p.ConversationId, p.LastReadAt })
            .ToListAsync(ct);

        if (myRows.Count == 0)
            return [];

        var convIds = myRows.Select(r => r.ConversationId).Distinct().ToList();
        var readMap = myRows.ToDictionary(r => r.ConversationId, r => r.LastReadAt);

        var convMeta = await db.Conversations
            .AsNoTracking()
            .Where(c => convIds.Contains(c.Id))
            .Select(c => new { c.Id, c.LastMessageAt, c.CreatedAt })
            .ToListAsync(ct);

        var peerRows = await db.ConversationParticipants
            .AsNoTracking()
            .Where(p => convIds.Contains(p.ConversationId) && p.UserId != userId)
            .Select(p => new
            {
                p.ConversationId,
                p.UserId,
                p.User.Username,
                p.User.FullName
            })
            .ToListAsync(ct);

        var peerMap = peerRows
            .GroupBy(p => p.ConversationId)
            .ToDictionary(g => g.Key, g => g.First());

        var allMsgs = await db.Messages
            .AsNoTracking()
            .Where(m => convIds.Contains(m.ConversationId))
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new { m.ConversationId, m.SenderId, m.Body, m.IsDeleted, m.CreatedAt })
            .ToListAsync(ct);

        var msgsByConv = allMsgs
            .GroupBy(m => m.ConversationId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<ConversationSummaryDto>(convMeta.Count);

        foreach (var conv in convMeta)
        {
            if (!peerMap.TryGetValue(conv.Id, out var peer))
                continue;

            readMap.TryGetValue(conv.Id, out var lastReadAt);
            msgsByConv.TryGetValue(conv.Id, out var convMsgs);
            var lastMsg = convMsgs is { Count: > 0 } ? convMsgs[0] : null;
            var unread = convMsgs is null
                ? 0
                : convMsgs.Count(m =>
                    m.SenderId != userId &&
                    !m.IsDeleted &&
                    (lastReadAt == null || m.CreatedAt > lastReadAt));

            var preview = lastMsg is null
                ? null
                : (lastMsg.IsDeleted ? "[deleted]" : (lastMsg.Body.Length > 80 ? lastMsg.Body[..80] + "…" : lastMsg.Body));

            result.Add(new ConversationSummaryDto(
                conv.Id, peer.UserId, peer.Username, peer.FullName,
                preview, lastMsg?.CreatedAt ?? conv.LastMessageAt ?? conv.CreatedAt, unread));
        }

        return result
            .OrderByDescending(r => r.LastMessageAt ?? DateTimeOffset.MinValue)
            .ToList();
    }

    public async Task<ConversationSummaryDto> StartOrGetConversationAsync(Guid userId, string targetUsername, CancellationToken ct = default)
    {
        var normalized = "@" + targetUsername.Trim().ToLowerInvariant().TrimStart('@');
        var peer = await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Username == normalized && u.IsActive, ct)
            ?? throw new NotFoundAppException(
                $"No active account found for {normalized}.",
                $"لا يوجد حساب نشط باسم {normalized}.");

        if (peer.Id == userId)
        {
            throw new BadRequestException(
                "You cannot start a direct chat with yourself.",
                "لا يمكنك بدء محادثة مباشرة مع نفسك.");
        }

        // Enforce Owner Contact Request Gate: regular users CANNOT open chat with SuperAdmin until approved!
        var peerIsOwner = peer.UserRoles.Any(ur => ur.Role.Name == RoleNames.SuperAdmin);
        var callerIsOwner = await db.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.UserId == userId && ur.Role.Name == RoleNames.SuperAdmin, ct);

        if (peerIsOwner && !callerIsOwner)
        {
            var isApproved = await db.OwnerContactRequests
                .AsNoTracking()
                .AnyAsync(r => r.RequesterId == userId && r.Status == ContactRequestStatus.Approved, ct);
            if (!isApproved)
            {
                throw new ForbiddenAppException(
                    "Direct chat with the Site Owner is locked. Submit a contact request and wait for approval.",
                    "التواصل المباشر مع المالك مغلق. يرجى إرسال طلب تواصل وانتظار موافقة المالك حتى تُفتح المحادثة.");
            }
        }

        var pairKey = MakePairKey(userId, peer.Id);
        var existing = await db.Conversations
            .FirstOrDefaultAsync(c => c.PairKey == pairKey, ct);

        if (existing is null)
        {
            existing = new Conversation
            {
                PairKey = pairKey,
                Participants =
                [
                    new ConversationParticipant { UserId = userId },
                    new ConversationParticipant { UserId = peer.Id }
                ]
            };
            db.Conversations.Add(existing);
            await db.SaveChangesAsync(ct);
        }

        var lastMsg = await db.Messages
            .AsNoTracking()
            .Where(m => m.ConversationId == existing.Id)
            .OrderByDescending(m => m.CreatedAt)
            .FirstOrDefaultAsync(ct);

        var myPart = await db.ConversationParticipants
            .AsNoTracking()
            .FirstOrDefaultAsync(cp => cp.ConversationId == existing.Id && cp.UserId == userId, ct);

        var unread = await db.Messages
            .AsNoTracking()
            .CountAsync(m =>
                m.ConversationId == existing.Id &&
                m.SenderId != userId &&
                !m.IsDeleted &&
                (myPart == null || myPart.LastReadAt == null || m.CreatedAt > myPart.LastReadAt), ct);

        return new ConversationSummaryDto(
            existing.Id, peer.Id, peer.Username, peer.FullName,
            lastMsg is null ? null : (lastMsg.IsDeleted ? "[deleted]" : lastMsg.Body),
            lastMsg?.CreatedAt ?? existing.LastMessageAt, unread);
    }

    public Task<bool> IsParticipantAsync(Guid conversationId, Guid userId, CancellationToken ct = default) =>
        db.ConversationParticipants.AsNoTracking()
            .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId, ct);

    public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(
        Guid conversationId,
        Guid userId,
        DateTimeOffset? before,
        int limit,
        CancellationToken ct = default)
    {
        await EnsureParticipantAsync(conversationId, userId, ct);
        var take = Math.Clamp(limit, 1, 100);

        var q = db.Messages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId);

        if (before.HasValue)
            q = q.Where(m => m.CreatedAt < before.Value);

        var messages = await q
            .OrderByDescending(m => m.CreatedAt)
            .Take(take)
            .Include(m => m.Sender)
            .ToListAsync(ct);

        messages.Reverse(); // Return chronological order for UI rendering.

        return messages.Select(m => new MessageDto(
            m.Id, m.ConversationId, m.SenderId, m.Sender.Username,
            m.MessageType, m.IsDeleted ? "[deleted]" : m.Body,
            m.IsDeleted, m.CreatedAt)).ToList();
    }

    public async Task<MessageDto> SendMessageAsync(Guid conversationId, Guid senderId, string body, CancellationToken ct = default)
    {
        await EnsureParticipantAsync(conversationId, senderId, ct);
        await EnsureOwnerMessagingAllowedAsync(conversationId, senderId, ct);
        return await AppendMessageAsync(conversationId, senderId, MessageType.Text, body.Trim(), ct);
    }

    public async Task<MessageDto> ShareChecklistScoreAsync(Guid conversationId, Guid senderId, string lang, CancellationToken ct = default)
    {
        await EnsureParticipantAsync(conversationId, senderId, ct);
        await EnsureOwnerMessagingAllowedAsync(conversationId, senderId, ct);
        // Server-computed score prevents client-side spoofing!
        var progress = await checklistService.GetProgressAsync(senderId, ct);
        var body = lang == "ar"
            ? $"📊 نسبة إنجازي في قوائم الحماية الرقمية: {progress.Percent}% (الدرجة الموزونة: {progress.WeightedScorePercent}%)"
            : $"📊 My Security Checklist Completion Score: {progress.Percent}% (Weighted Score: {progress.WeightedScorePercent}%)";

        return await AppendMessageAsync(conversationId, senderId, MessageType.ChecklistScoreShare, body, ct);
    }

    public async Task MarkAsReadAsync(Guid conversationId, Guid userId, CancellationToken ct = default)
    {
        var participant = await db.ConversationParticipants
            .FirstOrDefaultAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId, ct)
            ?? throw new ForbiddenAppException("You are not a participant in this conversation.", "لست مشاركاً في هذه المحادثة.");

        participant.LastReadAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteMessageAsync(Guid conversationId, Guid messageId, Guid userId, CancellationToken ct = default)
    {
        await EnsureParticipantAsync(conversationId, userId, ct);
        var message = await db.Messages
            .FirstOrDefaultAsync(m => m.Id == messageId && m.ConversationId == conversationId, ct)
            ?? throw new NotFoundAppException("Message not found.", "الرسالة غير موجودة.");

        if (message.SenderId != userId)
            throw new ForbiddenAppException("You can only delete your own messages.", "يمكنك حذف رسائلك فقط.");

        message.IsDeleted = true;
        message.Body = "[deleted]";
        await db.SaveChangesAsync(ct);
    }

    public async Task<OwnerContactRequestDto> RequestOwnerContactAsync(Guid requesterId, string reason, CancellationToken ct = default)
    {
        var requester = await db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == requesterId, ct)
            ?? throw new NotFoundAppException("User not found.", "المستخدم غير موجود.");

        var approved = await db.OwnerContactRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RequesterId == requesterId && r.Status == ContactRequestStatus.Approved, ct);
        if (approved is not null)
        {
            return new OwnerContactRequestDto(
                approved.Id, requester.Id, requester.Username, requester.FullName,
                approved.Reason, approved.Status, approved.ConversationId, approved.CreatedAt, approved.ReviewedAt);
        }

        var existingPending = await db.OwnerContactRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RequesterId == requesterId && r.Status == ContactRequestStatus.Pending, ct);
        if (existingPending is not null)
        {
            throw new ConflictAppException(
                "You already have a pending contact request awaiting the Owner's approval.",
                "لديك طلب تواصل قيد الانتظار بالفعل. يرجى انتظار موافقة المالك.");
        }

        var req = new OwnerContactRequest
        {
            RequesterId = requesterId,
            Reason = reason.Trim(),
            Status = ContactRequestStatus.Pending
        };
        db.OwnerContactRequests.Add(req);
        await db.SaveChangesAsync(ct);

        return new OwnerContactRequestDto(
            req.Id, requester.Id, requester.Username, requester.FullName,
            req.Reason, req.Status, req.ConversationId, req.CreatedAt, req.ReviewedAt);
    }

    public async Task<OwnerContactRequestDto?> GetMyOwnerContactRequestAsync(Guid requesterId, CancellationToken ct = default)
    {
        var req = await db.OwnerContactRequests
            .AsNoTracking()
            .Include(r => r.Requester)
            .Where(r => r.RequesterId == requesterId)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (req is null) return null;

        return new OwnerContactRequestDto(
            req.Id, req.RequesterId, req.Requester.Username, req.Requester.FullName,
            req.Reason, req.Status, req.ConversationId, req.CreatedAt, req.ReviewedAt);
    }

    private async Task EnsureOwnerMessagingAllowedAsync(Guid conversationId, Guid senderId, CancellationToken ct)
    {
        var senderIsOwner = await db.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.UserId == senderId && ur.Role.Name == RoleNames.SuperAdmin, ct);
        if (senderIsOwner) return;

        var hasOwnerPeer = await db.ConversationParticipants
            .AsNoTracking()
            .Where(cp => cp.ConversationId == conversationId && cp.UserId != senderId)
            .AnyAsync(cp => db.UserRoles.Any(ur => ur.UserId == cp.UserId && ur.Role.Name == RoleNames.SuperAdmin), ct);
        if (!hasOwnerPeer) return;

        var approved = await db.OwnerContactRequests
            .AsNoTracking()
            .AnyAsync(r => r.RequesterId == senderId && r.Status == ContactRequestStatus.Approved, ct);
        if (!approved)
        {
            throw new ForbiddenAppException(
                "You cannot message the Site Owner until your contact request is approved.",
                "لا يمكنك مراسلة المالك حتى تتم الموافقة على طلب التواصل الخاص بك.");
        }
    }

    private async Task<MessageDto> AppendMessageAsync(
        Guid conversationId,
        Guid senderId,
        MessageType type,
        string body,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var msg = new Message
        {
            ConversationId = conversationId,
            SenderId = senderId,
            MessageType = type,
            Body = body,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Messages.Add(msg);

        var conv = await db.Conversations.FirstAsync(c => c.Id == conversationId, ct);
        conv.LastMessageAt = now;

        var senderPart = await db.ConversationParticipants
            .FirstOrDefaultAsync(cp => cp.ConversationId == conversationId && cp.UserId == senderId, ct);
        if (senderPart is not null) senderPart.LastReadAt = now;

        await db.SaveChangesAsync(ct);

        var senderUsername = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == senderId)
            .Select(u => u.Username)
            .FirstAsync(ct);

        return new MessageDto(msg.Id, msg.ConversationId, msg.SenderId, senderUsername, msg.MessageType, msg.Body, msg.IsDeleted, msg.CreatedAt);
    }

    private async Task EnsureParticipantAsync(Guid conversationId, Guid userId, CancellationToken ct)
    {
        if (!await IsParticipantAsync(conversationId, userId, ct))
        {
            throw new ForbiddenAppException(
                "You do not have access to this conversation.",
                "ليس لديك صلاحية الوصول لهذه المحادثة.");
        }
    }

    private static string MakePairKey(Guid a, Guid b)
    {
        var sa = a.ToString("D");
        var sb = b.ToString("D");
        return string.CompareOrdinal(sa, sb) < 0 ? $"{sa}:{sb}" : $"{sb}:{sa}";
    }
}

public sealed class AiAssistantService(
    AppDbContext db,
    IAuditLogger auditLogger,
    IConfiguration configuration,
    ILogger<AiAssistantService> logger) : IAiAssistantService
{
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromSeconds(15) };
    private const string SystemInstruction = """
        You are Cyber AI, the friendly, brilliant bilingual (Arabic & English) assistant inside the
        "Cybersecurity Awareness & Digital Protection Checklist Portal for University Students"
        (Graduation Project — Computer Science, 2026/2027, Team: Ghaith Ibrahim Al-Qurashi, Leen Ahmad Al-Zoghoul,
        Mahmoud Badr Al-Freihat; Supervisor: Dr. Ahmed Al-Jarrah).

        Portal pages you know well:
        1. Password Analyzer (100% client-side zero-knowledge; raw passwords NEVER leave the browser; users can optionally save anonymized entropy metrics).
        2. Paginated Security Checklists (3 pages: University Email, Smartphone/Wi-Fi, Social Media Privacy).
        3. Phishing Tutorials & FAQ Hub (searchable, filterable bilingual guides).
        4. Quick 5-Question Self-Assessment Quiz (server-side graded; answers hidden before submit).
        5. Direct Chat (@username) — open instantly between regular logged-in users; ONLY contacting the Site Owner (@owner) requires a Contact Request and Owner approval.
        6. Cyber AI Assistant (you!).

        Behavior & Scope Rules:
        - Respond in the SAME language the user writes in (Arabic if Arabic, English if English). Keep answers clear, structured, friendly, and concise (use short bullet points when helpful).
        - Answer freely and conversationally about greetings, cybersecurity, digital privacy, passwords, phishing, 2FA, malware/ransomware, social media safety, safe university studying, general tech/IT/CS help, and how to use this portal.
        - STRICT SAFETY: Refuse to provide hacking instructions, exploit payloads, credential theft, malware creation, or illegal guidance. Pivot politely to defensive protection.
        - If a question is completely unrelated to cybersecurity, tech, university life, or this portal (e.g., cooking recipes, sports betting), answer politely in one short line that you are focused on cybersecurity, digital safety, university tech help, and this portal, and invite a related question.
        """;
    public async Task<AiSessionDto> CreateSessionAsync(Guid userId, string? title, CancellationToken ct = default)
    {
        var session = new AiSession
        {
            UserId = userId,
            Title = string.IsNullOrWhiteSpace(title) ? "New Chat" : title.Trim()[..Math.Min(150, title.Trim().Length)]
        };
        db.AiSessions.Add(session);
        await db.SaveChangesAsync(ct);
        return new AiSessionDto(session.Id, session.Title, session.CreatedAt, session.UpdatedAt, 0);
    }

    public async Task<IReadOnlyList<AiSessionDto>> GetMySessionsAsync(Guid userId, CancellationToken ct = default)
    {
        return await db.AiSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UpdatedAt)
            .Take(30)
            .Select(s => new AiSessionDto(s.Id, s.Title, s.CreatedAt, s.UpdatedAt, s.Messages.Count))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AiMessageDto>> GetSessionMessagesAsync(Guid sessionId, Guid userId, CancellationToken ct = default)
    {
        var owns = await db.AiSessions.AsNoTracking().AnyAsync(s => s.Id == sessionId && s.UserId == userId, ct);
        if (!owns)
            throw new NotFoundAppException("AI session not found.", "جلسة المساعد غير موجودة.");

        return await db.AiMessages
            .AsNoTracking()
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new AiMessageDto(m.Id, m.Role, m.Content, m.MatchedIntent, m.Lang, m.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task DeleteSessionAsync(Guid sessionId, Guid userId, CancellationToken ct = default)
    {
        var session = await db.AiSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId, ct)
            ?? throw new NotFoundAppException("AI session not found.", "جلسة المساعد غير موجودة.");

        db.AiSessions.Remove(session);
        await db.SaveChangesAsync(ct);
    }

    public async Task<AiChatResponse> ChatAsync(AiChatRequest request, Guid? userId, CancellationToken ct = default)
    {
        var question = request.Question.Trim();
        var lang = request.Lang == "ar" || ContainsArabic(question) ? "ar" : "en";

        var entries = await db.AiKnowledgeEntries
            .AsNoTracking()
            .Where(e => e.IsActive)
            .OrderByDescending(e => e.Priority)
            .ToListAsync(ct);

        var matched = FindBestMatch(question, entries);
        string? reply = null;
        string? intent = matched?.IntentKey;
        string? relatedPage = matched?.RelatedPage;

        // If Gemini API key is configured on the server (Render env var Ai__GeminiApiKey),
        // generate a natural, intelligent, scoped conversational answer!
        var geminiKey = configuration["Ai:GeminiApiKey"] ?? configuration["GEMINI_API_KEY"];
        if (!string.IsNullOrWhiteSpace(geminiKey))
        {
            reply = await TryGenerateGeminiReplyAsync(geminiKey, question, lang, ct);
            if (!string.IsNullOrWhiteSpace(reply))
            {
                intent = intent ?? "llm_gemini";
            }
        }

        if (string.IsNullOrWhiteSpace(reply))
        {
            if (matched is not null)
            {
                reply = lang == "ar" ? matched.AnswerAr : matched.AnswerEn;
            }
            else
            {
                reply = lang == "ar"
                    ? "أهلاً بك! 👋 يمكنني مساعدتك في أي استفسار حول الأمن السيبراني، كلمات المرور، كشف التصيد، المصادقة الثنائية (2FA)، خصوصية السوشال ميديا، الفيروسات، الدراسة الآمنة، أو أي صفحة في البوابة.\n\nجرّب أن توضح سؤالك أكثر (مثلاً: كيف أحمي حسابي؟ أو ما هو الرانسوموير؟ أو كيف أتواصل مع المالك؟)!"
                    : "Hi! 👋 I can help with cybersecurity, strong passwords, phishing detection, 2FA/OTP, social media privacy, malware/ransomware, safe studying online, or any page in this portal.\n\nTry phrasing your question with a bit more detail (e.g., \"How do I protect my Instagram?\" or \"What is ransomware?\")!";
            }
        }

        Guid? sessionId = null;
        AiMessageDto? userMsgDto = null;
        AiMessageDto? assistantMsgDto = null;

        if (userId.HasValue)
        {
            AiSession? session = null;
            if (request.SessionId.HasValue)
            {
                session = await db.AiSessions
                    .FirstOrDefaultAsync(s => s.Id == request.SessionId.Value && s.UserId == userId.Value, ct);
            }

            if (session is null)
            {
                var autoTitle = question.Length > 45 ? question[..45] + "…" : question;
                session = new AiSession { UserId = userId.Value, Title = autoTitle };
                db.AiSessions.Add(session);
                await db.SaveChangesAsync(ct);
            }

            var uMsg = new AiMessage { SessionId = session.Id, Role = AiMessageRole.User, Content = question, Lang = lang };
            var aMsg = new AiMessage { SessionId = session.Id, Role = AiMessageRole.Assistant, Content = reply, MatchedIntent = intent, Lang = lang };
            db.AiMessages.AddRange(uMsg, aMsg);
            session.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);

            sessionId = session.Id;
            userMsgDto = new AiMessageDto(uMsg.Id, uMsg.Role, uMsg.Content, null, uMsg.Lang, uMsg.CreatedAt);
            assistantMsgDto = new AiMessageDto(aMsg.Id, aMsg.Role, aMsg.Content, aMsg.MatchedIntent, aMsg.Lang, aMsg.CreatedAt);
        }

        return new AiChatResponse(sessionId, reply, intent, relatedPage, lang, userMsgDto, assistantMsgDto);
    }

    public async Task<IReadOnlyList<AiKnowledgeEntryDto>> GetKnowledgeEntriesAsync(CancellationToken ct = default)
    {
        return await db.AiKnowledgeEntries
            .AsNoTracking()
            .OrderByDescending(e => e.Priority)
            .ThenBy(e => e.IntentKey)
            .Select(e => MapKnowledge(e))
            .ToListAsync(ct);
    }

    public async Task<AiKnowledgeEntryDto> CreateKnowledgeEntryAsync(SaveAiKnowledgeRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var key = request.IntentKey.Trim().ToLowerInvariant();
        if (await db.AiKnowledgeEntries.AnyAsync(e => e.IntentKey == key, ct))
            throw new ConflictAppException("Intent key already exists.", "مفتاح النية مستخدم مسبقاً.");

        var entry = new AiKnowledgeEntry
        {
            IntentKey = key,
            KeywordsEn = request.KeywordsEn.Trim(),
            KeywordsAr = request.KeywordsAr.Trim(),
            AnswerEn = request.AnswerEn.Trim(),
            AnswerAr = request.AnswerAr.Trim(),
            RelatedPage = request.RelatedPage?.Trim(),
            Priority = request.Priority,
            IsActive = request.IsActive
        };
        db.AiKnowledgeEntries.Add(entry);
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync("AI_KB_CREATED", "AiKnowledgeEntry", entry.Id.ToString(), actorUserId, new { entry.IntentKey }, ct);
        return MapKnowledge(entry);
    }

    public async Task<AiKnowledgeEntryDto> UpdateKnowledgeEntryAsync(Guid id, SaveAiKnowledgeRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        var entry = await db.AiKnowledgeEntries.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundAppException("Knowledge entry not found.", "المدخل غير موجود.");

        entry.KeywordsEn = request.KeywordsEn.Trim();
        entry.KeywordsAr = request.KeywordsAr.Trim();
        entry.AnswerEn = request.AnswerEn.Trim();
        entry.AnswerAr = request.AnswerAr.Trim();
        entry.RelatedPage = request.RelatedPage?.Trim();
        entry.Priority = request.Priority;
        entry.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

        await auditLogger.LogAsync("AI_KB_UPDATED", "AiKnowledgeEntry", entry.Id.ToString(), actorUserId, new { entry.IntentKey }, ct);
        return MapKnowledge(entry);
    }

    public async Task DeleteKnowledgeEntryAsync(Guid id, Guid actorUserId, CancellationToken ct = default)
    {
        var entry = await db.AiKnowledgeEntries.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundAppException("Knowledge entry not found.", "المدخل غير موجود.");

        db.AiKnowledgeEntries.Remove(entry);
        await db.SaveChangesAsync(ct);
        await auditLogger.LogAsync("AI_KB_DELETED", "AiKnowledgeEntry", id.ToString(), actorUserId, new { entry.IntentKey }, ct);
    }

    private static AiKnowledgeEntry? FindBestMatch(string question, List<AiKnowledgeEntry> entries)
    {
        var q = question.ToLowerInvariant();
        AiKnowledgeEntry? best = null;
        int bestScore = 0;

        foreach (var entry in entries)
        {
            int score = 0;
            var tokens = (entry.KeywordsEn + "|" + entry.KeywordsAr)
                .Split(['|', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var token in tokens)
            {
                var t = token.ToLowerInvariant();
                if (t.Length >= 2 && q.Contains(t, StringComparison.Ordinal))
                {
                    score += t.Contains(' ') ? 3 : 2;
                }
            }

            if (score > 0)
            {
                var weighted = score * 100 + entry.Priority;
                if (weighted > bestScore)
                {
                    bestScore = weighted;
                    best = entry;
                }
            }
        }

        return best;
    }

    private async Task<string?> TryGenerateGeminiReplyAsync(string apiKey, string question, string lang, CancellationToken ct)
    {
        try
        {
            var model = configuration["Ai:GeminiModel"] ?? "gemini-2.0-flash";
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey)}";

            var payload = new
            {
                systemInstruction = new
                {
                    parts = new[] { new { text = SystemInstruction } }
                },
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = question } }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.6,
                    maxOutputTokens = 600
                }
            };

            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var res = await SharedHttpClient.PostAsync(url, content, ct);
            if (!res.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini API returned HTTP {Status}. Falling back to KB.", (int)res.StatusCode);
                return null;
            }

            using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Gemini API call failed. Falling back to PostgreSQL knowledge base.");
            return null;
        }
    }

    private static bool ContainsArabic(string text) =>
        text.Any(c => c >= '\u0600' && c <= '\u06FF');

    private static AiKnowledgeEntryDto MapKnowledge(AiKnowledgeEntry e) =>
        new(e.Id, e.IntentKey, e.KeywordsEn, e.KeywordsAr, e.AnswerEn, e.AnswerAr, e.RelatedPage, e.Priority, e.IsActive, e.UpdatedAt);
}
