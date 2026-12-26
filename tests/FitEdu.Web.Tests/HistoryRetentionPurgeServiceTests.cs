using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Infrastructure.Data;
using FitEdu.Shared.Resources;
using FitEdu.TestSupport;
using FitEdu.Web.Services;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>COMP-5: chat, call and self-assessment history is deleted after twelve months.</summary>
public class HistoryRetentionPurgeServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTime Cutoff = new(2025, 12, 26, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Expired = Cutoff.AddSeconds(-1);

    private static HistoryRetentionPurgeService Build(ApplicationDbContext db, RecordingLogger<HistoryRetentionPurgeService>? logger = null)
    {
        // Singleton: a scoped context would be disposed with the service's own scope, before the assertions.
        var services = new ServiceCollection().AddSingleton<IApplicationDbContext>(_ => db).BuildServiceProvider();
        return new HistoryRetentionPurgeService(services, new FixedTimeProvider(Now), logger ?? new RecordingLogger<HistoryRetentionPurgeService>());
    }

    private static ChatMessage Message(Guid conversationId, DateTime sentAt) =>
        new() { ConversationId = conversationId, SenderId = "a", Content = "Hello", SentAt = sentAt };

    private static ChatConversation Conversation(string otherId, DateTime lastMessageAt) =>
        new() { CreatorId = "a", ParticipantId = otherId, LastMessageContent = "Hello", LastMessageAt = lastMessageAt };

    [Fact]
    public async Task Purge_DeletesOldMessagesAndTheirPreview_AndKeepsTheConversation()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var silent = Conversation("b", Expired);
        var active = Conversation("c", Cutoff);
        var kept = Message(active.Id, Cutoff);
        db.AddRange(silent, active, Message(silent.Id, Expired), Message(active.Id, Expired), kept);
        await db.SaveChangesAsync();

        await Build(db).PurgeAsync(CancellationToken.None);

        (await db.ChatMessages.Select(m => m.Id).ToListAsync()).ShouldBe([kept.Id]);
        var conversations = await db.ChatConversations.AsNoTracking().ToDictionaryAsync(c => c.Id);
        conversations[silent.Id].LastMessageContent.ShouldBeNull();
        conversations[silent.Id].LastMessageAt.ShouldBeNull();
        conversations[active.Id].LastMessageContent.ShouldBe("Hello");
    }

    [Fact]
    public async Task Purge_DeletesOldCallsWithTheirParticipants_AndOldChatNotificationsOnly()
    {
        await using var db = DbContextFactory.CreateInMemory();
        var oldCall = new CallSession { InitiatorId = "a", StartedAt = Expired };
        var newCall = new CallSession { InitiatorId = "a", StartedAt = Cutoff };
        Notification Notice(NotificationType type, DateTime at) => new() { UserId = "a", Type = type, TitleKey = "x", CreatedAt = at };
        var recentChat = Notice(NotificationType.ChatMessage, Cutoff);
        var oldCertificate = Notice(NotificationType.CertificateIssued, Expired);
        db.AddRange(oldCall, newCall, new CallParticipant { CallSessionId = oldCall.Id, UserId = "b" }, new CallParticipant { CallSessionId = newCall.Id, UserId = "b" },
            Notice(NotificationType.ChatMessage, Expired), recentChat, oldCertificate);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        await Build(db).PurgeAsync(CancellationToken.None);

        (await db.CallSessions.SingleAsync()).Id.ShouldBe(newCall.Id);
        (await db.CallParticipants.SingleAsync()).CallSessionId.ShouldBe(newCall.Id);
        (await db.Notifications.Select(n => n.Id).ToListAsync()).ShouldBe([recentChat.Id, oldCertificate.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task Purge_DeletesOldSelfAssessments_MoreThanOneBatch_AndLogsTheCount()
    {
        await using var db = DbContextFactory.CreateInMemory();
        AssessmentSubmission Submission(DateTime at) => new() { Id = Guid.NewGuid(), UserId = "a", AnswersJson = "{}", SubmittedAt = at };
        var kept = Submission(Cutoff);
        var oldCount = HistoryRetentionPurgeService.BatchSize + 1;
        db.Add(kept);
        db.AddRange(Enumerable.Range(0, oldCount).Select(index => Submission(Expired.AddMinutes(-index))));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var logger = new RecordingLogger<HistoryRetentionPurgeService>();

        await Build(db, logger).PurgeAsync(CancellationToken.None);

        (await db.AssessmentSubmissions.Select(s => s.Id).ToListAsync()).ShouldBe([kept.Id]);
        logger.Information.ShouldHaveSingleItem().ShouldContain(oldCount.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Lets another request act just before the job's first save goes through.</summary>
    private sealed class BeforeFirstSave(Func<Task> otherRequest) : SaveChangesInterceptor
    {
        private bool _done;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (!_done)
            {
                _done = true;
                await otherRequest();
            }
            return result;
        }
    }

    private static async Task PurgeWhileAsync(DbContextOptions<ApplicationDbContext> options, Func<ApplicationDbContext, Task> otherRequest)
    {
        var interceptor = new BeforeFirstSave(async () =>
        {
            await using var other = new ApplicationDbContext(options);
            await otherRequest(other);
            await other.SaveChangesAsync();
        });
        var jobOptions = new DbContextOptionsBuilder<ApplicationDbContext>(options).AddInterceptors(interceptor).Options;
        var services = new ServiceCollection().AddScoped<IApplicationDbContext>(_ => new ApplicationDbContext(jobOptions)).BuildServiceProvider();
        await new HistoryRetentionPurgeService(services, new FixedTimeProvider(Now), new RecordingLogger<HistoryRetentionPurgeService>())
            .PurgeAsync(CancellationToken.None);
    }

    private static DbContextOptions<ApplicationDbContext> NewStore() =>
        new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options;

    [Fact]
    public async Task Purge_AMessageIsSentMeanwhile_ItsPreviewStays()
    {
        var options = NewStore();
        var conversation = Conversation("b", Expired);
        await using var db = new ApplicationDbContext(options);
        db.Add(conversation);
        await db.SaveChangesAsync();

        await PurgeWhileAsync(options, async other =>
        {
            var sent = Message(conversation.Id, Now.UtcDateTime);
            sent.Content = "Still there?";
            other.Add(sent);
            var row = await other.ChatConversations.SingleAsync();
            (row.LastMessageContent, row.LastMessageAt) = (sent.Content, sent.SentAt);
        });

        var after = await db.ChatConversations.AsNoTracking().SingleAsync();
        after.LastMessageContent.ShouldBe("Still there?");
        after.LastMessageAt.ShouldBe(Now.UtcDateTime);
    }

    [Fact]
    public async Task Purge_AMemberDeletesOneOfTheRecordsMeanwhile_TheRestAreStillDeleted()
    {
        var options = NewStore();
        var conversationId = Guid.NewGuid();
        await using var db = new ApplicationDbContext(options);
        var deletedByMember = Message(conversationId, Expired);
        db.AddRange(deletedByMember, Message(conversationId, Expired));
        await db.SaveChangesAsync();

        await PurgeWhileAsync(options, async other =>
            other.Remove(await other.ChatMessages.SingleAsync(m => m.Id == deletedByMember.Id)));

        (await db.ChatMessages.CountAsync()).ShouldBe(0);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("el")]
    public void PrivacyPage_NamesThePeriodTheJobUses(string culture)
    {
        var text = LegalRes.ResourceManager.GetString(nameof(LegalRes.PrivacyRetentionBody), new CultureInfo(culture));

        text.ShouldNotBeNull().ShouldContain($" {HistoryRetention.Months} ");
    }
}
