using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Identity;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.ApiServices;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Web.Services;
using FitEdu.Shared.Resources.Messages;

namespace FitEdu.Web.Hubs;

/// <summary>
/// SignalR hub for real-time user-to-user chat: connection/group management and broadcasting
/// only. Validation and persistence live in <see cref="IChatCommandService"/> (Application).
/// Available to every authenticated, enabled user.
/// </summary>
[Authorize]
public partial class ChatHub : Hub
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IChatCommandService _chatCommandService;
    private readonly INotificationDispatcher _notifications;
    private readonly NotificationConnectionTracker _notificationTracker;
    private readonly LiveConnectionRegistry _liveConnections;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(
        UserManager<ApplicationUser> userManager,
        IChatCommandService chatCommandService,
        INotificationDispatcher notifications,
        NotificationConnectionTracker notificationTracker,
        LiveConnectionRegistry liveConnections,
        ILogger<ChatHub> logger)
    {
        _userManager = userManager;
        _chatCommandService = chatCommandService;
        _notifications = notifications;
        _notificationTracker = notificationTracker;
        _liveConnections = liveConnections;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (userId is not null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null || !user.IsEnabled)
            {
                LogConnectionRejected(_logger, userId);
                Context.Abort();
                return;
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
            // Registered last: a connect that throws above never runs OnDisconnectedAsync, so it must not stay listed.
            _liveConnections.Register(Context);
            LogUserConnected(_logger, userId);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _liveConnections.Unregister(Context);
        var userId = Context.UserIdentifier;
        if (userId is not null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId}");
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Send a message in an existing conversation.
    /// </summary>
    public async Task SendMessage(Guid conversationId, string content)
    {
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId) || string.IsNullOrWhiteSpace(content))
            return;

        // Build the sender's display name and role from the connection's claims (minted at
        // sign-in) instead of re-querying the identity store per message (PERF-7).
        var user = Context.User;
        var senderName = $"{user?.FindFirst("firstName")?.Value} {user?.FindFirst("lastName")?.Value}".Trim();
        var senderRole = user?.FindFirst(ClaimTypes.Role)?.Value ?? "User";

        var result = await _chatCommandService.SendMessageAsync(userId, senderName, senderRole, conversationId, content);
        if (!result.IsSuccess)
        {
            if (result.StatusCode == 400)
            {
                // Hard cap: 4 000 chars max per message. Prevents storage abuse and abnormally large payloads.
                await Clients.Caller.SendAsync("ChatError", result.ErrorMessage ?? ResourceFormat.Fill(ErrorMessagesRes.Chat_MessageTooLongFormat, ChatCommandService.MaxMessageLength));
            }
            // NotFound/Forbidden (unknown conversation or caller isn't a participant): silent no-op.
            return;
        }

        var (dto, recipientId) = result.Value!;

        // Send to both participants.
        await Clients.Group($"user_{userId}").SendAsync("ReceiveMessage", dto);
        await Clients.Group($"user_{recipientId}").SendAsync("ReceiveMessage", dto);

        // Send notification to recipient.
        var notification = new ChatNotificationDto(
            conversationId,
            dto.SenderName,
            dto.Content.Length > 80 ? dto.Content[..77] + "..." : dto.Content,
            dto.SentAt);

        await Clients.Group($"user_{recipientId}").SendAsync("ChatNotification", notification);

        // Only persist to the notification inbox when the recipient has no app tab open at all —
        // an active session already gets the live toast above, so this avoids flooding the inbox
        // during a back-and-forth conversation while still catching "you got a message while away".
        if (!_notificationTracker.IsOnline(recipientId))
        {
            await _notifications.DispatchAsync(
                recipientId,
                NotificationType.ChatMessage,
                "ChatMessageReceived",
                [dto.SenderName, userId], // the text shows the name; the id finds the row when the sender's account is deleted
                "/chat");
        }
    }

    /// <summary>
    /// Mark all messages in a conversation as read for the current user.
    /// </summary>
    public async Task MarkAsRead(Guid conversationId)
    {
        var userId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(userId))
            return;

        await _chatCommandService.MarkAsReadAsync(userId, conversationId);
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.

    [LoggerMessage(Level = LogLevel.Warning, Message = "Chat: Rejected connection for disabled/unknown user {UserId}.")]
    private static partial void LogConnectionRejected(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Chat: User {UserId} connected.")]
    private static partial void LogUserConnected(ILogger logger, string userId);
}
