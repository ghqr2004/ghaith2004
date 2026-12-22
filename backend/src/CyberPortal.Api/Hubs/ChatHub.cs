using CyberPortal.Application.ChatAi;
using CyberPortal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CyberPortal.Api.Hubs;

[Authorize]
public sealed class ChatHub(
    IConversationService conversationService,
    ICurrentUserService currentUser) : Hub
{
    public static string GroupName(Guid conversationId) => $"conv:{conversationId:D}";

    public async Task JoinConversation(Guid conversationId)
    {
        var userId = currentUser.UserId
            ?? throw new HubException("Authentication required.");

        var isMember = await conversationService.IsParticipantAsync(conversationId, userId, Context.ConnectionAborted);
        if (!isMember)
        {
            throw new HubException("Forbidden: you are not a participant in this conversation.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(conversationId));
    }

    public Task LeaveConversation(Guid conversationId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(conversationId));
}
