using CyberPortal.Domain.Common;
using CyberPortal.Domain.Entities.Identity;
using CyberPortal.Domain.Enums;

namespace CyberPortal.Domain.Entities.Chat;

public sealed class Conversation : BaseEntity
{
    // Deterministic sorted pair "{userIdA}:{userIdB}" ensures a single private thread per pair.
    public string PairKey { get; set; } = string.Empty;
    public DateTimeOffset? LastMessageAt { get; set; }

    public ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public sealed class ConversationParticipant
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastReadAt { get; set; }
}

public sealed class Message : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public Guid SenderId { get; set; }
    public User Sender { get; set; } = null!;

    public MessageType MessageType { get; set; } = MessageType.Text;
    public string Body { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
}

public sealed class OwnerContactRequest : BaseEntity
{
    public Guid RequesterId { get; set; }
    public User Requester { get; set; } = null!;

    public string Reason { get; set; } = string.Empty;
    public ContactRequestStatus Status { get; set; } = ContactRequestStatus.Pending;

    public Guid? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }

    public Guid? ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
}
