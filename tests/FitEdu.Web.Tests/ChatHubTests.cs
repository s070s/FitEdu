using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.ApiServices;
using FitEdu.TestSupport;
using FitEdu.Infrastructure.Data;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Web.Hubs;
using FitEdu.Web.Services;
using FitEdu.Domain.Identity;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

public class ChatHubTests
{
    private const string Me = "user-me";
    private const string Other = "user-other";

    private sealed class Harness
    {
        public required ChatHub Hub;
        public required ISingleClientProxy Caller;
        public required IClientProxy Group;
        public required HubCallerContext Context;
        public required IGroupManager Groups;
        public required UserManager<ApplicationUser> Um;
        public required INotificationDispatcher Notifications;
        public required NotificationConnectionTracker Tracker;
        public required LiveConnectionRegistry LiveConnections;
    }

    private static ApplicationUser AppUser(string id, bool enabled = true) =>
        new() { Id = id, UserName = id, Email = $"{id}@x.com", FirstName = "F", LastName = "L", IsEnabled = enabled };

    private static Harness BuildHub(ApplicationDbContext db, string? userId, bool isAdmin = false)
    {
        var caller = Substitute.For<ISingleClientProxy>();
        var group = Substitute.For<IClientProxy>();
        var context = Substitute.For<HubCallerContext>();
        context.UserIdentifier.Returns(userId);
        context.ConnectionId.Returns("conn-1");
        var claims = isAdmin ? new[] { new Claim(ClaimTypes.Role, "Admin") } : [];
        context.User.Returns(new ClaimsPrincipal(new ClaimsIdentity(claims, "test")));

        var clients = Substitute.For<IHubCallerClients>();
        clients.Caller.Returns(caller);
        clients.Group(Arg.Any<string>()).Returns(group);

        var groups = Substitute.For<IGroupManager>();
        var um = IdentityMocks.MockUserManager();
        var notifications = Substitute.For<INotificationDispatcher>();
        var tracker = new NotificationConnectionTracker();
        var liveConnections = new LiveConnectionRegistry();
        var commandService = new ChatCommandService(db);

        var hub = new ChatHub(um, commandService, notifications, tracker, liveConnections, NullLogger<ChatHub>.Instance)
        {
            Clients = clients,
            Context = context,
            Groups = groups
        };

        return new Harness
        {
            Hub = hub, Caller = caller, Group = group, Context = context, Groups = groups, Um = um,
            Notifications = notifications, Tracker = tracker, LiveConnections = liveConnections
        };
    }

    private static ChatConversation Conversation(string creator, string participant) =>
        new() { Id = Guid.NewGuid(), CreatorId = creator, ParticipantId = participant };

    [Fact]
    public async Task OnConnected_DisabledUser_Aborts()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var h = BuildHub(db, Me);
        h.Um.FindByIdAsync(Me).Returns(AppUser(Me, enabled: false));

        await h.Hub.OnConnectedAsync();

        h.Context.Received().Abort();
        await h.Groups.DidNotReceive().AddToGroupAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        h.LiveConnections.CloseAll(Me);
        h.Context.Received(1).Abort(); // only the refusal itself: a refused connection is never registered
    }

    [Fact]
    public async Task OnConnected_EnabledUser_RegistersTheConnection_AndDisconnectUnregistersIt()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var h = BuildHub(db, Me);
        h.Um.FindByIdAsync(Me).Returns(AppUser(Me));

        await h.Hub.OnConnectedAsync();
        h.LiveConnections.CloseAll(Me);
        h.Context.Received(1).Abort();

        await h.Hub.OnDisconnectedAsync(null);
        h.LiveConnections.CloseAll(Me);
        h.Context.Received(1).Abort();
    }

    [Fact]
    public async Task OnConnected_ThatFailsAfterTheChecks_LeavesNothingRegistered()
    {
        // SignalR does not run OnDisconnectedAsync for a connect that throws, so a registration made
        // before the failure would never be removed.
        await using var db = DbContextFactory.CreateInMemory();
        var h = BuildHub(db, Me);
        h.Um.FindByIdAsync(Me).Returns(AppUser(Me));
        h.Groups.AddToGroupAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("group store unavailable")));

        await Should.ThrowAsync<InvalidOperationException>(h.Hub.OnConnectedAsync);
        h.LiveConnections.CloseAll(Me);

        h.Context.DidNotReceive().Abort();
    }

    [Fact]
    public async Task OnConnected_EnabledUser_JoinsGroup()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var h = BuildHub(db, Me);
        h.Um.FindByIdAsync(Me).Returns(AppUser(Me));

        await h.Hub.OnConnectedAsync();

        await h.Groups.Received().AddToGroupAsync("conn-1", $"user_{Me}", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendMessage_EmptyContent_NoOp()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var h = BuildHub(db, Me, isAdmin: true);

        await h.Hub.SendMessage(Guid.NewGuid(), "   ");

        (await db.ChatMessages.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SendMessage_TooLong_SendsChatErrorToCaller()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var h = BuildHub(db, Me, isAdmin: true);

        await h.Hub.SendMessage(Guid.NewGuid(), new string('x', 4001));

        await h.Caller.Received().SendCoreAsync("ChatError", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
        (await db.ChatMessages.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SendMessage_FreeNonAdmin_PersistsAndBroadcasts()
    {
        // Chat is open to every authenticated user — no role or subscription needed.
        await using var db = DbContextFactory.CreateInMemory();
        var conv = Conversation(Me, Other);
        db.ChatConversations.Add(conv);
        await db.SaveChangesAsync();
        var h = BuildHub(db, Me, isAdmin: false);

        await h.Hub.SendMessage(conv.Id, "hello");

        (await db.ChatMessages.CountAsync()).ShouldBe(1);
        await h.Group.Received().SendCoreAsync("ReceiveMessage", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendMessage_ConversationMissing_NoOp()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var h = BuildHub(db, Me, isAdmin: true);

        await h.Hub.SendMessage(Guid.NewGuid(), "hello");

        (await db.ChatMessages.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SendMessage_NotParticipant_NoOp()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var conv = Conversation("x", "y");
        db.ChatConversations.Add(conv);
        await db.SaveChangesAsync();
        var h = BuildHub(db, Me, isAdmin: true);

        await h.Hub.SendMessage(conv.Id, "hello");

        (await db.ChatMessages.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SendMessage_Valid_PersistsAndBroadcasts()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var conv = Conversation(Me, Other);
        db.ChatConversations.Add(conv);
        await db.SaveChangesAsync();
        var h = BuildHub(db, Me, isAdmin: true);

        await h.Hub.SendMessage(conv.Id, "hello world");

        (await db.ChatMessages.CountAsync()).ShouldBe(1);
        (await db.ChatConversations.FirstAsync()).LastMessageContent.ShouldBe("hello world");
        await h.Group.Received().SendCoreAsync("ReceiveMessage", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
        await h.Group.Received().SendCoreAsync("ChatNotification", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendMessage_RecipientOffline_DispatchesPersistedNotification()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var conv = Conversation(Me, Other);
        db.ChatConversations.Add(conv);
        await db.SaveChangesAsync();
        var h = BuildHub(db, Me, isAdmin: true);
        // Recipient has no NotificationHub connection — Tracker starts empty, i.e. offline.

        await h.Hub.SendMessage(conv.Id, "hello");

        await h.Notifications.Received(1).DispatchAsync(
            Other, NotificationType.ChatMessage, "ChatMessageReceived", Arg.Is<IReadOnlyList<string>>(args => args.Count == 2 && args[1] == Me), "/chat", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SendMessage_RecipientOnline_SkipsPersistedNotification()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var conv = Conversation(Me, Other);
        db.ChatConversations.Add(conv);
        await db.SaveChangesAsync();
        var h = BuildHub(db, Me, isAdmin: true);
        h.Tracker.MarkConnected(Other); // recipient has the app open

        await h.Hub.SendMessage(conv.Id, "hello");

        await h.Notifications.DidNotReceiveWithAnyArgs().DispatchAsync(
            default!, default, default!, default, default, default);
    }

    [Fact]
    public async Task MarkAsRead_FlipsOthersUnreadMessages()
    {
        // MarkAsRead uses ExecuteUpdateAsync — unsupported on InMemory, so use SQLite.
        await using var db = DbContextFactory.CreateSqlite();
        // SQLite enforces FK constraints (InMemory does not) — the referenced users must exist.
        db.Users.AddRange(AppUser(Me), AppUser(Other));
        var conv = Conversation(Me, Other);
        db.ChatConversations.Add(conv);
        db.ChatMessages.AddRange(
            new ChatMessage { Id = Guid.NewGuid(), ConversationId = conv.Id, SenderId = Other, Content = "1", IsRead = false },
            new ChatMessage { Id = Guid.NewGuid(), ConversationId = conv.Id, SenderId = Me, Content = "mine", IsRead = false });
        await db.SaveChangesAsync();
        var h = BuildHub(db, Me, isAdmin: true);

        await h.Hub.MarkAsRead(conv.Id);

        (await db.ChatMessages.CountAsync(m => m.SenderId == Other && m.IsRead)).ShouldBe(1);
        (await db.ChatMessages.CountAsync(m => m.SenderId == Me && !m.IsRead)).ShouldBe(1);
    }
}
