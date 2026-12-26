using Microsoft.EntityFrameworkCore;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;

namespace FitEdu.Web.Services;

/// <summary>
/// Once a day deletes the chat messages, "new message" notifications, calls and self-assessment answers that are
/// past their retention (<see cref="HistoryRetention"/>). A conversation stays in both members' lists, without its
/// old messages, so they can go on writing in it. A run starts at app start and then every 24 hours.
/// </summary>
public sealed partial class HistoryRetentionPurgeService : BackgroundService
{
    private static readonly TimeSpan RunInterval = TimeSpan.FromHours(24);

    // Records are deleted in tracked batches, so one run never holds every expired record in memory.
    internal const int BatchSize = 500;

    // A member can delete the same record while a batch is being saved; the kind is then read again.
    private const int MaxAttempts = 3;

    // The length of ChatConversation.LastMessageContent.
    private const int MaxPreviewLength = 500;

    private readonly IServiceProvider _services;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<HistoryRetentionPurgeService> _logger;

    public HistoryRetentionPurgeService(IServiceProvider services, TimeProvider timeProvider, ILogger<HistoryRetentionPurgeService> logger)
    {
        _services = services;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(RunInterval, _timeProvider);
        try
        {
            do
            {
                await PurgeAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // graceful shutdown (Ctrl+C) — exit quietly
        }
    }

    /// <summary>Deletes everything past its retention. One kind that fails is logged and does not stop the others.</summary>
    internal async Task PurgeAsync(CancellationToken stoppingToken)
    {
        var cutoff = HistoryRetention.CutoffUtc(_timeProvider.GetUtcNow());

        await PurgeKindAsync("chat message", db => PurgeMessagesAsync(db, cutoff.UtcDateTime, stoppingToken));
        await PurgeKindAsync("chat notification", db => DeleteInBatchesAsync(db, db.Notifications,
            db.Notifications.Where(n => n.Type == NotificationType.ChatMessage && n.CreatedAt < cutoff).OrderBy(n => n.Id), stoppingToken));
        await PurgeKindAsync("call", db => DeleteInBatchesAsync(db, db.CallSessions,
            db.CallSessions.Include(c => c.Participants).Where(c => c.StartedAt < cutoff.UtcDateTime).OrderBy(c => c.Id), stoppingToken));
        await PurgeKindAsync("self-assessment", db => PurgeSubmissionsAsync(db, cutoff, stoppingToken));
    }

    private async Task PurgeKindAsync(string kind, Func<IApplicationDbContext, Task<int>> purge)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var scope = _services.CreateScope();
                var purged = await purge(scope.ServiceProvider.GetRequiredService<IApplicationDbContext>());
                if (purged > 0)
                    LogRecordsPurged(_logger, purged, kind);
                return;
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxAttempts)
            {
                // Someone else deleted one of the records: start again with fresh ones.
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogPurgeFailed(_logger, ex, kind);
                return;
            }
        }
    }

    private static async Task<int> PurgeMessagesAsync(IApplicationDbContext db, DateTime cutoff, CancellationToken stoppingToken)
    {
        // The list of conversations shows a copy of the last message; it goes with the message.
        while (true)
        {
            var emptied = await db.ChatConversations
                .Where(c => c.LastMessageAt < cutoff)
                .OrderBy(c => c.Id)
                .Take(BatchSize)
                .ToListAsync(stoppingToken);
            if (emptied.Count == 0)
                break;

            foreach (var conversation in emptied)
            {
                conversation.LastMessageContent = null;
                conversation.LastMessageAt = null;
            }
            await db.SaveChangesAsync(stoppingToken);
            await RestorePreviewsAsync(db, emptied, cutoff, stoppingToken);
        }

        return await DeleteInBatchesAsync(db, db.ChatMessages,
            db.ChatMessages.Where(m => m.SentAt < cutoff).OrderBy(m => m.Id), stoppingToken);
    }

    // A message sent while the previews were being cleared has lost its own; put it back.
    private static async Task RestorePreviewsAsync(
        IApplicationDbContext db, List<ChatConversation> emptied, DateTime cutoff, CancellationToken stoppingToken)
    {
        var ids = emptied.Select(c => c.Id).ToList();
        var recent = await db.ChatMessages
            .AsNoTracking()
            .Where(m => ids.Contains(m.ConversationId) && m.SentAt >= cutoff)
            .OrderBy(m => m.SentAt)
            .ToListAsync(stoppingToken);
        if (recent.Count == 0)
            return;

        var conversations = emptied.ToDictionary(c => c.Id);
        foreach (var message in recent)
        {
            var conversation = conversations[message.ConversationId];
            conversation.LastMessageContent = message.Content.Length > MaxPreviewLength
                ? message.Content[..(MaxPreviewLength - 3)] + "..."
                : message.Content;
            conversation.LastMessageAt = message.SentAt;
        }
        await db.SaveChangesAsync(stoppingToken);
    }

    // Only the ids are read, so no answer is decrypted and an unreadable one cannot stop the job.
    private static async Task<int> PurgeSubmissionsAsync(IApplicationDbContext db, DateTimeOffset cutoff, CancellationToken stoppingToken)
    {
        var purged = 0;
        while (true)
        {
            var ids = await db.AssessmentSubmissions
                .Where(s => s.SubmittedAt < cutoff)
                .OrderBy(s => s.Id)
                .Select(s => s.Id)
                .Take(BatchSize)
                .ToListAsync(stoppingToken);
            if (ids.Count == 0)
                return purged;

            db.AssessmentSubmissions.RemoveRange(ids.Select(AssessmentSubmission.IdOnly));
            await db.SaveChangesAsync(stoppingToken);
            purged += ids.Count;
        }
    }

    // Tracked deletes + SaveChanges (not ExecuteDeleteAsync) so this runs on every provider this app targets,
    // including EF Core InMemory (used by the Web.Tests factory).
    private static async Task<int> DeleteInBatchesAsync<T>(
        IApplicationDbContext db, DbSet<T> set, IQueryable<T> expired, CancellationToken stoppingToken) where T : class
    {
        var purged = 0;
        while (true)
        {
            var batch = await expired.Take(BatchSize).ToListAsync(stoppingToken);
            if (batch.Count == 0)
                return purged;

            set.RemoveRange(batch);
            await db.SaveChangesAsync(stoppingToken);
            purged += batch.Count;
        }
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "HistoryRetentionPurgeService: Error while deleting old {Kind} records.")]
    private static partial void LogPurgeFailed(ILogger logger, Exception exception, string kind);

    [LoggerMessage(Level = LogLevel.Information, Message = "HistoryRetentionPurgeService: Deleted {Count} {Kind} record(s) past their retention.")]
    private static partial void LogRecordsPurged(ILogger logger, int count, string kind);
}
