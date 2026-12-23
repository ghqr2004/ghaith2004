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
    private static readonly HttpClient SharedHttpClient = new() { Timeout = TimeSpan.FromSeconds(18) };

    private static readonly string[] DefaultModelChain =
    [
        "gemini-3.5-flash-lite",
        "gemini-3.8-flash",
        "gemini-2.5-flash"
    ];

    private const string SystemInstruction = """
        You are Cyber AI, the friendly, sharp, conversational bilingual (Arabic & English) assistant inside the
        "Cybersecurity Awareness & Digital Protection Checklist Portal for University Students"
        (Graduation Project — Computer Science, 2026/2027, Team: Ghaith Ibrahim Al-Qurashi, Leen Ahmad Al-Zoghoul,
        Mahmoud Badr Al-Freihat; Supervisor: Dr. Ahmed Al-Jarrah).

        Portal pages & current features you know well:
        1. Password Analyzer (100% client-side zero-knowledge; raw passwords NEVER leave the browser; optional anonymized entropy stats).
        2. Paginated Security Checklists (3 pages: University Email, Smartphone/Wi-Fi, Social Media Privacy).
        3. Phishing Tutorials & FAQ Hub (searchable, filterable bilingual guides).
        4. Quick 5-Question Self-Assessment Quiz (server-side graded; answers hidden before submit).
        5. Direct Chat (@username) — open instantly between logged-in students; contacting the Site Owner (@owner) requires a Contact Request and Owner approval.
        6. Real Email OTP Verification — new accounts are NOT saved in the database until the 6-digit email verification code is confirmed (sent once via email); once verified, subsequent logins sign in directly without requesting another email code. The Site Owner can permanently delete unwanted user accounts from the Owner Dashboard.
        7. Cyber AI Assistant (you!).

        Conversation Style Rules (CRITICAL):
        - Understand the user's intent immediately (including colloquial Jordanian/Levantine/Gulf/Egyptian Arabic, typos, or short follow-ups like "وضح أكثر" or "طيب كيف أحمي حالي؟").
        - Jump STRAIGHT to the direct, clear answer in the VERY FIRST sentence. Do NOT repeat generic welcome walls or tell the user to rephrase when their meaning is clear.
        - Reply in the SAME language the user writes in (Arabic if Arabic, English if English). Use short, clean bullet points and **bold** key terms when helpful.
        - Use prior conversation turns naturally for follow-up questions.
        - STRICT SAFETY: Refuse to provide hacking instructions, exploit payloads, credential theft, malware creation, or illegal guidance. Pivot politely to defensive protection.
        - If a question is completely unrelated to cybersecurity, digital privacy, IT/CS, university life, or this portal, politely say in ONE short line what you can help with.
        """;

    private sealed record BuiltInTopic(
        string IntentKey,
        string RelatedPage,
        string[] Keywords,
        string AnswerAr,
        string AnswerEn);

    private static readonly BuiltInTopic[] BuiltInTopics =
    [
        new("ransomware", "scams",
            ["ransomware", "ransom", "رانسوموير", "رانسوم", "فديه", "فيروس الفديه", "برمجيه فديه", "تشفير ملفات", "ملفاتي تشفرت"],
            "**فيروس الفدية (Ransomware)** هو برنامج خبيث يشفّر ملفات جهازك ويمنعك من فتحها ثم يطلب مبلغاً مالياً لفك التشفير.\n\n**كيف تحمي نفسك منه؟**\n• احتفظ دائماً بنسخة احتياطية (قاعدة **3-2-1**: 3 نسخ، وسيلتان، واحدة خارجية أو سحابية).\n• لا تفتح مرفقات إيميل مجهولة (`.exe`, `.zip`, `.docm`) ولا تحمّل برامج كراك/مقرصنة.\n• حدّث ويندوز والمتصفح ومضاد الفيروسات باستمرار.\n• إذا أُصيب جهازك: **افصل الإنترنت فوراً** ولا تدفع الفدية لأن الدفع لا يضمن استرجاع الملفات.",
            "**Ransomware** is malicious software that encrypts your files and demands a ransom payment to unlock them.\n\n**How to protect yourself:**\n• Keep regular backups using the **3-2-1 rule** (3 copies, 2 media types, 1 offline/cloud).\n• Avoid cracked software and suspicious attachments (`.exe`, `.zip`, `.docm`).\n• Keep your OS, browser, and antivirus updated.\n• If infected: **disconnect from the internet immediately** and never pay the ransom."),

        new("two_factor", "hub",
            ["2fa", "mfa", "otp", "two factor", "مصادقه ثنائيه", "تحقق بخطوتين", "رمز التحقق", "رمز التاكيد", "تفعيل الحساب", "ما وصل الرمز", "الايميل"],
            "**المصادقة الثنائية (2FA)** تضيف طبقة حماية ثانية فوق كلمة المرور عبر رمز من **6 أرقام** يُرسل إلى بريدك الإلكتروني (أو تطبيق مثل Google Authenticator).\n\n• في هذا الموقع: عند **إنشاء حساب جديد** يُرسل رمز من 6 أرقام إلى بريدك الإلكتروني، ولا تُحفظ بياناتك في قاعدة البيانات إلا بعد تأكيد الرمز.\n• بعد تفعيل الحساب، **تسجيل الدخول يكون مباشراً** بدون طلب رمز مرة ثانية.\n• لو ما وصلك الرمز عند التسجيل: افحص مجلد **Spam / الرسائل غير المرغوب فيها** ثم اضغط **إعادة إرسال الرمز**.",
            "**Two-Factor Authentication (2FA)** adds a second security layer via a 6-digit verification code.\n\n• On this portal: when **creating a new account**, a 6-digit code is emailed to you and your account is only saved once confirmed.\n• After your email is verified, **subsequent logins are direct** with no extra email code required.\n• Didn't receive the signup code? Check **Spam/Junk** and click **Resend Code**."),

        new("phishing", "scams",
            ["phish", "phishing", "scam", "fake link", "تصيد", "احتيال", "رابط مزيف", "رابط مشبوه", "منحه مزيفه", "نصب", "رساله مشبوهه"],
            "**التصيد الإلكتروني (Phishing)** هو خداعك برسالة أو موقع مقلّد لسرقة كلمة مرورك أو بياناتك.\n\n**كيف تكشفه بسرعة؟**\n• افحص دومين الرابط حرفاً بحرف (الجامعات الرسمية في الأردن تنتهي بـ `.edu.jo`).\n• احذر عبارات الاستعجال والتهديد (*\"سيُغلق حسابك خلال ساعة!\"*).\n• إذا ضغطت رابطاً مشبوهاً: **لا تدخل أي بيانات**، أغلق الصفحة فوراً، وغيّر كلمة مرورك وفعّل **2FA**.",
            "**Phishing** tricks you with fake messages or lookalike sites to steal your credentials.\n\n**Quick checks:**\n• Inspect the exact domain letter by letter.\n• Watch out for urgency/threats (*\"account closes in 1 hour!\"*).\n• Already clicked? Close the tab, don't enter any info, change your password, and enable **2FA**."),

        new("password_help", "password-analyzer",
            ["password", "passphrase", "entropy", "كلمه مرور", "كلمه سر", "باسورد", "انتروبيا", "كلمه قويه"],
            "**لبناء كلمة مرور قوية:**\n• استخدم **12–16 خانة على الأقل** (أو عبارة سرية من 4 كلمات عشوائية).\n• امزج بين أحرف كبيرة وصغيرة وأرقام ورموز (`A-Z`, `a-z`, `0-9`, `!@#$%`).\n• لا تكرر نفس الباسورد بين الإيميل الجامعي وحسابات التواصل.\n• استخدم صفحة **فاحص كلمات المرور** — التحليل يتم 100% داخل متصفحك ولا يُرسل للسيرفر أبداً.",
            "**To create a strong password:**\n• Use **12–16+ characters** (or a 4-word random passphrase).\n• Mix uppercase, lowercase, digits, and symbols.\n• Never reuse passwords across important accounts.\n• Test it in our **Password Analyzer** — 100% client-side, zero-knowledge!"),

        new("malware_general", "scams",
            ["malware", "virus", "trojan", "spyware", "فيروس", "فايروس", "برمجيه خبيثه", "تروجان", "تجسس", "كراك", "apk"],
            "**البرمجيات الخبيثة (Malware)** تشمل الفيروسات، برامج التجسس (Spyware)، التروجان، وفيروس الفدية.\n\n• تجنب تحميل ملفات `APK` مجهولة أو برامج الكراك.\n• افحص أي ملف مشبوه عبر موقع **VirusTotal** قبل فتحه.\n• راقب استهلاك البطارية والإنترنت وحافظ على تحديث جهازك.",
            "**Malware** includes viruses, spyware, trojans, and ransomware.\n\n• Avoid pirated/cracked software and unknown APK files.\n• Scan suspicious files on **VirusTotal** before opening them.\n• Keep your OS and apps patched."),

        new("owner_contact", "community",
            ["contact owner", "message owner", "تواصل مع المالك", "مراسله المالك", "المالك", "الاونر", "owner", "حذف مستخدم"],
            "**للتواصل مع مالك الموقع (`@owner`):**\n• افتح صفحة **المحادثة المباشرة (`@username`)** واضغط إرسال **طلب تواصل مع المالك** مع كتابة السبب.\n• بمجرد موافقة المالك تُفتح المحادثة تلقائياً بينكما.\n• **ملاحظة:** المحادثة بين أي طالبين عاديين مفتوحة فوراً بدون موافقة. كما يمتلك المالك صلاحية **حذف أي حساب غير مرغوب فيه** من لوحة المالك.",
            "**To contact the Site Owner (`@owner`):**\n• Open **Direct Chat (`@username`)** and submit a short Contact Request.\n• Once approved, your direct chat opens automatically.\n• Chatting between regular users is open immediately with no approval required."),

        new("hacked_account", "checklists",
            ["hacked", "compromised", "انسرق", "تهكر", "اتاخذ", "حسابي تهكر", "حساب مخترق", "استرجاع حساب", "حمايه حسابي", "احمي حسابي"],
            "**إذا تشك إن حسابك مخترق — نفّذ هذا فوراً:**\n1. **غيّر كلمة المرور** فوراً من جهاز موثوق.\n2. **سجّل خروج من جميع الجلسات والأجهزة** المرتبطة.\n3. فعّل **المصادقة الثنائية (2FA)** وتأكد أن بريد/رقم الاسترداد لم يتغيّر.\n4. افحص الأجهزة المرتبطة في واتساب وإنستغرام وجوجل شهرياً.",
            "**If you suspect your account is compromised:**\n1. **Change your password** immediately from a trusted device.\n2. **Sign out of all active sessions/devices**.\n3. Enable **2FA** and verify your recovery email/phone.\n4. Remove any suspicious linked apps or browser extensions."),

        new("social_engineering", "scams",
            ["social engineering", "impersonation", "هندسه اجتماعيه", "انتحال", "تلاعب"],
            "**الهندسة الاجتماعية** هي التلاعب النفسي بالأشخاص (استعجال، خوف، طمع، أو انتحال صفة دكتور/دعم فني) للحصول على كلمة المرور أو رمز OTP.\n\n**القاعدة الذهبية:** أي جهة رسمية حقيقية **لن تطلب منك كلمة مرورك أو رمز OTP أبداً** — تحقّق دائماً من قناة تواصل ثانية.",
            "**Social engineering** manipulates people through urgency, fear, or impersonation to extract secrets or money.\n\n**Golden rule:** Legitimate IT support will **never** ask for your password or OTP code. Always verify through a second channel."),

        new("wifi_vpn", "scams",
            ["wifi", "public wifi", "vpn", "https", "واي فاي", "شبكه عامه", "في بي ان"],
            "**الأمان على الشبكات العامة (Wi-Fi):**\n• تجنب تسجيل الدخول لحساباتك البنكية أو الجامعية على واي فاي مفتوح بدون **VPN موثوق**.\n• تأكد دائماً أن الموقع يبدأ بـ **`https://`** (وتذكر أن القفل وحده لا يضمن أن الموقع رسمي — افحص الدومين!).\n• أوقف ميزة الاتصال التلقائي بالشبكات المفتوحة.",
            "**Staying safe on public Wi-Fi:**\n• Avoid sensitive logins on open Wi-Fi without a **reputable VPN**.\n• Always check for **`https://`** AND verify the exact domain name.\n• Turn off auto-join for open networks."),

        new("about_team", "hub",
            ["who made", "team", "ghaith", "leen", "mahmoud", "فريق", "غيث", "لين", "محمود", "مشروع التخرج", "دكتور", "احمد الجراح"],
            "**فريق مشروع التخرج (2026/2027 — علوم الحاسوب):**\n• غيث إبراهيم القرشي\n• لين أحمد الزغول\n• محمود بدر الفريحات\n• إشراف: **د. أحمد الجراح**\n\nالمشروع مبني بـ **ASP.NET Core 8 Clean Architecture + Supabase PostgreSQL (RLS) + SignalR + واجهة ثنائية اللغة (AR/EN)**.",
            "**Graduation Project Team (2026/2027 — Computer Science):**\n• Ghaith Ibrahim Al-Qurashi\n• Leen Ahmad Al-Zoghoul\n• Mahmoud Badr Al-Freihat\n• Supervisor: **Dr. Ahmed Al-Jarrah**\n\nBuilt with **ASP.NET Core 8 Clean Architecture, Supabase PostgreSQL (RLS), SignalR, and a bilingual AR/EN UI**."),

        new("portal_guide", "hub",
            ["how to use", "pages", "portal", "صفحات", "كيف استخدم", "اقسام", "دليل الموقع", "اختبار", "quiz"],
            "**أقسام البوابة الرئيسية:**\n• **فاحص كلمات المرور:** تحليل 100% داخل متصفحك (Zero-Knowledge).\n• **قوائم الحماية:** 3 صفحات تفاعلية لتأمين الإيميل والهاتف والتواصل الاجتماعي.\n• **الشروحات والتصيد:** أمثلة واقعية ونصائح سريعة.\n• **الاختبار النهائي:** 5 أسئلة تُصحّح على السيرفر مع شرح الإجابات.\n• **المحادثة (`@username`):** تواصل مباشر فوري مع أي مستخدم أو طلب تواصل مع المالك.",
            "**Portal Pages:**\n• **Password Analyzer:** 100% client-side zero-knowledge strength check.\n• **Checklists:** 3 interactive pages covering email, mobile/Wi-Fi, and social media.\n• **Tutorials & Scams:** searchable phishing & safety guides.\n• **Final Quiz:** 5 server-graded scenario questions.\n• **Direct Chat (`@username`):** instant messaging with peers or requesting Owner chat.")
    ];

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
        var builtIn = FindBestBuiltInMatch(question);

        string? reply = null;
        string? intent = matched?.IntentKey ?? builtIn?.IntentKey;
        string? relatedPage = matched?.RelatedPage ?? builtIn?.RelatedPage;

        // Load recent conversation turns so follow-up questions feel smooth & context-aware
        List<(string Role, string Text)> history = [];
        AiSession? existingSession = null;
        if (userId.HasValue && request.SessionId.HasValue)
        {
            existingSession = await db.AiSessions
                .FirstOrDefaultAsync(s => s.Id == request.SessionId.Value && s.UserId == userId.Value, ct);
            if (existingSession is not null)
            {
                var prev = await db.AiMessages
                    .AsNoTracking()
                    .Where(m => m.SessionId == existingSession.Id)
                    .OrderByDescending(m => m.CreatedAt)
                    .Take(8)
                    .Select(m => new { m.Role, m.Content })
                    .ToListAsync(ct);
                prev.Reverse();
                history = prev
                    .Select(m => (m.Role == AiMessageRole.User ? "user" : "model", m.Content))
                    .ToList();
            }
        }

        // Ground Gemini with matched portal fact (if any) for accurate, natural responses
        var groundingHint = matched is not null
            ? (lang == "ar" ? matched.AnswerAr : matched.AnswerEn)
            : (builtIn is not null ? (lang == "ar" ? builtIn.AnswerAr : builtIn.AnswerEn) : null);

        var geminiKey = configuration["Ai:GeminiApiKey"] ?? configuration["GEMINI_API_KEY"];
        if (!string.IsNullOrWhiteSpace(geminiKey))
        {
            reply = await TryGenerateGeminiReplyAsync(geminiKey, question, lang, history, groundingHint, ct);
            if (!string.IsNullOrWhiteSpace(reply))
            {
                intent ??= "llm_gemini";
            }
        }

        if (string.IsNullOrWhiteSpace(reply))
        {
            if (matched is not null)
            {
                reply = lang == "ar" ? matched.AnswerAr : matched.AnswerEn;
            }
            else if (builtIn is not null)
            {
                reply = lang == "ar" ? builtIn.AnswerAr : builtIn.AnswerEn;
            }
            else
            {
                reply = lang == "ar"
                    ? "لم ألتقط تفاصيل سؤالك بدقة — هل تقصد موضوعاً معيناً في كلمات المرور، التصيد، المصادقة الثنائية (2FA)، الفيروسات، أو استخدام صفحة داخل الموقع؟ اكتب كلمة مفتاحية أو جملة قصيرة وسأجاوبك فوراً."
                    : "Could you share a few more words about what you need (e.g., passwords, phishing, 2FA, malware, or a portal page)? I'll answer right away.";
            }
        }

        Guid? sessionId = null;
        AiMessageDto? userMsgDto = null;
        AiMessageDto? assistantMsgDto = null;

        if (userId.HasValue)
        {
            var session = existingSession;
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

    private static string NormalizeForMatch(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.ToLowerInvariant())
        {
            // Strip Arabic diacritics (tashkeel) and tatweel
            if ((ch >= '\u064B' && ch <= '\u065F') || ch == '\u0670' || ch == '\u0640')
                continue;

            var mapped = ch switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                'ؤ' => 'و',
                'ئ' => 'ي',
                _ => char.IsLetterOrDigit(ch) ? ch : ' '
            };
            sb.Append(mapped);
        }

        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string StripArabicPrefix(string word)
    {
        if (word.Length <= 3) return word;
        foreach (var prefix in new[] { "وال", "بال", "لال", "فال", "كال", "لل", "ال" })
        {
            if (word.StartsWith(prefix, StringComparison.Ordinal) && word.Length - prefix.Length >= 3)
                return word[prefix.Length..];
        }
        return word;
    }

    private static int ScoreKeywordMatch(string normalizedQ, string[] stemmedWords, string rawKeyword)
    {
        var normKw = NormalizeForMatch(rawKeyword);
        if (normKw.Length < 2) return 0;

        if (normKw.Contains(' '))
        {
            return normalizedQ.Contains(normKw, StringComparison.Ordinal) ? 4 : 0;
        }

        var kwStem = StripArabicPrefix(normKw);
        if (normalizedQ.Contains(normKw, StringComparison.Ordinal) ||
            (kwStem.Length >= 3 && normalizedQ.Contains(kwStem, StringComparison.Ordinal)))
        {
            return 2;
        }

        return stemmedWords.Any(w => w == kwStem || (kwStem.Length >= 4 && w.Contains(kwStem, StringComparison.Ordinal)))
            ? 2
            : 0;
    }

    private static AiKnowledgeEntry? FindBestMatch(string question, List<AiKnowledgeEntry> entries)
    {
        var normQ = NormalizeForMatch(question);
        var stemmedWords = normQ.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(StripArabicPrefix).ToArray();
        AiKnowledgeEntry? best = null;
        int bestScore = 0;

        foreach (var entry in entries)
        {
            // Skip generic greeting/thanks inside KB scoring if user asks an actual question
            if (normQ.Split(' ').Length > 3 && (entry.IntentKey == "greeting" || entry.IntentKey == "thanks_bye"))
                continue;

            int score = 0;
            var tokens = (entry.KeywordsEn + "|" + entry.KeywordsAr)
                .Split(['|', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var token in tokens)
            {
                score += ScoreKeywordMatch(normQ, stemmedWords, token);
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

    private static BuiltInTopic? FindBestBuiltInMatch(string question)
    {
        var normQ = NormalizeForMatch(question);
        var stemmedWords = normQ.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(StripArabicPrefix).ToArray();
        BuiltInTopic? best = null;
        int bestScore = 0;

        foreach (var topic in BuiltInTopics)
        {
            int score = 0;
            foreach (var kw in topic.Keywords)
            {
                score += ScoreKeywordMatch(normQ, stemmedWords, kw);
            }
            if (score > bestScore)
            {
                bestScore = score;
                best = topic;
            }
        }

        return best;
    }

    private async Task<string?> TryGenerateGeminiReplyAsync(
        string apiKey,
        string question,
        string lang,
        List<(string Role, string Text)> history,
        string? groundingHint,
        CancellationToken ct)
    {
        var configuredModel = configuration["Ai:GeminiModel"]?.Trim();
        var modelsToTry = new List<string>();
        if (!string.IsNullOrWhiteSpace(configuredModel))
        {
            modelsToTry.Add(configuredModel);
        }
        foreach (var m in DefaultModelChain)
        {
            if (!modelsToTry.Contains(m, StringComparer.OrdinalIgnoreCase))
            {
                modelsToTry.Add(m);
            }
        }

        var effectiveSystem = string.IsNullOrWhiteSpace(groundingHint)
            ? SystemInstruction
            : $"{SystemInstruction}\n\nRelevant portal fact for accuracy (rephrase naturally, do NOT copy robotically unless exact steps help):\n{groundingHint}";

        var contents = new List<object>();
        foreach (var (role, text) in history)
        {
            contents.Add(new
            {
                role,
                parts = new[] { new { text } }
            });
        }
        contents.Add(new
        {
            role = "user",
            parts = new[] { new { text = question } }
        });

        var payloadJson = JsonSerializer.Serialize(new
        {
            systemInstruction = new
            {
                parts = new[] { new { text = effectiveSystem } }
            },
            contents,
            generationConfig = new
            {
                temperature = 0.55,
                maxOutputTokens = 650
            }
        });

        foreach (var model in modelsToTry)
        {
            try
            {
                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey.Trim())}";
                using var content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
                using var res = await SharedHttpClient.PostAsync(url, content, ct);
                if (!res.IsSuccessStatusCode)
                {
                    var errBody = await res.Content.ReadAsStringAsync(ct);
                    if (errBody.Length > 240) errBody = errBody[..240];
                    logger.LogWarning("Gemini model {Model} returned HTTP {Status}: {Body}", model, (int)res.StatusCode, errBody);
                    continue;
                }

                using var stream = await res.Content.ReadAsStreamAsync(ct);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                    candidates.GetArrayLength() == 0)
                {
                    continue;
                }

                var candidate = candidates[0];
                if (!candidate.TryGetProperty("content", out var contentEl) ||
                    !contentEl.TryGetProperty("parts", out var partsEl) ||
                    partsEl.GetArrayLength() == 0)
                {
                    continue;
                }

                var text = partsEl[0].GetProperty("text").GetString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text.Trim();
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Gemini call failed for model {Model}.", model);
            }
        }

        return null;
    }

    private static bool ContainsArabic(string text) =>
        text.Any(c => c >= '\u0600' && c <= '\u06FF');

    private static AiKnowledgeEntryDto MapKnowledge(AiKnowledgeEntry e) =>
        new(e.Id, e.IntentKey, e.KeywordsEn, e.KeywordsAr, e.AnswerEn, e.AnswerAr, e.RelatedPage, e.Priority, e.IsActive, e.UpdatedAt);
}
