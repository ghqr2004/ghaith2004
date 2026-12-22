namespace CyberPortal.Application.ChatAi;

public interface IConversationService
{
    Task<IReadOnlyList<ConversationSummaryDto>> GetMyConversationsAsync(Guid userId, CancellationToken ct = default);
    Task<ConversationSummaryDto> StartOrGetConversationAsync(Guid userId, string targetUsername, CancellationToken ct = default);
    Task<bool> IsParticipantAsync(Guid conversationId, Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<MessageDto>> GetMessagesAsync(Guid conversationId, Guid userId, DateTimeOffset? before, int limit, CancellationToken ct = default);
    Task<MessageDto> SendMessageAsync(Guid conversationId, Guid senderId, string body, CancellationToken ct = default);
    Task<MessageDto> ShareChecklistScoreAsync(Guid conversationId, Guid senderId, string lang, CancellationToken ct = default);
    Task MarkAsReadAsync(Guid conversationId, Guid userId, CancellationToken ct = default);
    Task DeleteMessageAsync(Guid conversationId, Guid messageId, Guid userId, CancellationToken ct = default);
    Task<OwnerContactRequestDto> RequestOwnerContactAsync(Guid requesterId, string reason, CancellationToken ct = default);
    Task<OwnerContactRequestDto?> GetMyOwnerContactRequestAsync(Guid requesterId, CancellationToken ct = default);
}

public interface IAiAssistantService
{
    Task<AiSessionDto> CreateSessionAsync(Guid userId, string? title, CancellationToken ct = default);
    Task<IReadOnlyList<AiSessionDto>> GetMySessionsAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<AiMessageDto>> GetSessionMessagesAsync(Guid sessionId, Guid userId, CancellationToken ct = default);
    Task DeleteSessionAsync(Guid sessionId, Guid userId, CancellationToken ct = default);
    Task<AiChatResponse> ChatAsync(AiChatRequest request, Guid? userId, CancellationToken ct = default);

    Task<IReadOnlyList<AiKnowledgeEntryDto>> GetKnowledgeEntriesAsync(CancellationToken ct = default);
    Task<AiKnowledgeEntryDto> CreateKnowledgeEntryAsync(SaveAiKnowledgeRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<AiKnowledgeEntryDto> UpdateKnowledgeEntryAsync(Guid id, SaveAiKnowledgeRequest request, Guid actorUserId, CancellationToken ct = default);
    Task DeleteKnowledgeEntryAsync(Guid id, Guid actorUserId, CancellationToken ct = default);
}
