using CyberPortal.Domain.Enums;

namespace CyberPortal.Application.ChatAi;

// ---------------- DIRECT P2P CHAT ----------------
public sealed record ConversationSummaryDto(
    Guid Id,
    Guid PeerUserId,
    string PeerUsername,
    string PeerFullName,
    string? LastMessagePreview,
    DateTimeOffset? LastMessageAt,
    int UnreadCount);

public sealed record MessageDto(
    Guid Id,
    Guid ConversationId,
    Guid SenderId,
    string SenderUsername,
    MessageType MessageType,
    string Body,
    bool IsDeleted,
    DateTimeOffset CreatedAt);

public sealed record StartConversationRequest(string TargetUsername);

public sealed record SendMessageRequest(string Body);

public sealed record ShareScoreRequest(string Lang = "en");

public sealed record CreateOwnerContactRequest(string Reason);

public sealed record OwnerContactRequestDto(
    Guid Id,
    Guid RequesterId,
    string RequesterUsername,
    string RequesterFullName,
    string Reason,
    ContactRequestStatus Status,
    Guid? ConversationId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);

// ---------------- CYBER AI ASSISTANT ----------------
public sealed record AiSessionDto(
    Guid Id,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int MessageCount);

public sealed record AiMessageDto(
    Guid Id,
    AiMessageRole Role,
    string Content,
    string? MatchedIntent,
    string Lang,
    DateTimeOffset CreatedAt);

public sealed record AiChatRequest(
    Guid? SessionId,
    string Question,
    string Lang = "en");

public sealed record AiChatResponse(
    Guid? SessionId,
    string Reply,
    string? MatchedIntent,
    string? RelatedPage,
    string Lang,
    AiMessageDto? UserMessage,
    AiMessageDto? AssistantMessage);

public sealed record AiKnowledgeEntryDto(
    Guid Id,
    string IntentKey,
    string KeywordsEn,
    string KeywordsAr,
    string AnswerEn,
    string AnswerAr,
    string? RelatedPage,
    int Priority,
    bool IsActive,
    DateTimeOffset UpdatedAt);

public sealed record SaveAiKnowledgeRequest(
    string IntentKey,
    string KeywordsEn,
    string KeywordsAr,
    string AnswerEn,
    string AnswerAr,
    string? RelatedPage = null,
    int Priority = 10,
    bool IsActive = true);
