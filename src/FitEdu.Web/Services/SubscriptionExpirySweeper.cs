using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;

namespace FitEdu.Web.Services;

/// <summary>
/// Polls for <see cref="UserSubscription"/> rows whose <c>ExpiresAt</c> has passed while still
/// <c>IsActive</c>, reverts each to the Free plan, and records an <see cref="BillingTransactionType.Expired"/>
/// transaction (BIZ-1). <c>SubscriptionService</c>'s status/tier reads already exclude
/// expired-but-unswept rows, so this sweep is about correcting the stored state and notifying
/// the user — not a prerequisite for correct access control.
///
/// Uses a plain Task.Delay loop, matching <see cref="CallRingMonitor"/>'s convention. A billing
/// period is measured in months, so being off by a few minutes is immaterial. Each subscription is
/// reverted and saved on its own, so one that fails does not hold up the others.
/// </summary>
public sealed partial class SubscriptionExpirySweeper : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(15);

    private readonly IServiceProvider _services;
    private readonly ILogger<SubscriptionExpirySweeper> _logger;
    private readonly TimeProvider _timeProvider;

    public SubscriptionExpirySweeper(IServiceProvider services, ILogger<SubscriptionExpirySweeper> logger, TimeProvider timeProvider)
    {
        _services = services;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepExpiredSubscriptionsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                LogSweepFailed(_logger, ex);
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break; // graceful shutdown (Ctrl+C) — exit the loop quietly
            }
        }
    }

    internal async Task SweepExpiredSubscriptionsAsync(CancellationToken stoppingToken)
    {
        List<Guid> expiredIds;
        SubscriptionPlan? freePlan;
        await using (var scope = _services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            expiredIds = await db.UserSubscriptions
                .Where(us => us.IsActive && us.ExpiresAt != null && us.ExpiresAt <= now)
                .Select(us => us.Id)
                .ToListAsync(stoppingToken);

            if (expiredIds.Count == 0)
                return;

            freePlan = await db.SubscriptionPlans
                .AsNoTracking()
                .FirstOrDefaultAsync(sp => sp.Tier == SubscriptionTier.Free && sp.IsActive, stoppingToken);
        }

        if (freePlan is null)
        {
            LogFreePlanMissing(_logger, expiredIds.Count);
            return;
        }

        var reverted = 0;
        foreach (var subscriptionId in expiredIds)
        {
            try
            {
                if (await RevertToFreeAsync(subscriptionId, freePlan.Id, stoppingToken))
                    reverted++;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // The next pass tries it again.
                LogRevertFailed(_logger, ex, subscriptionId);
            }
        }

        LogRevertedToFree(_logger, reverted);
    }

    // False when the member renewed or changed the plan since the pass began.
    private async Task<bool> RevertToFreeAsync(Guid subscriptionId, Guid freePlanId, CancellationToken stoppingToken)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var expired = await db.UserSubscriptions
            .Include(us => us.SubscriptionPlan)
            .FirstOrDefaultAsync(us => us.Id == subscriptionId && us.IsActive, stoppingToken);
        if (expired is null)
            return false;

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var userId = expired.UserId;
        var planName = expired.SubscriptionPlan.Name;
        expired.IsActive = false;

        db.UserSubscriptions.Add(new UserSubscription
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SubscriptionPlanId = freePlanId,
            StartedAt = now,
            ExpiresAt = null,
            IsActive = true
        });

        db.BillingTransactions.Add(new BillingTransaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SubscriptionPlanId = freePlanId,
            Amount = 0m,
            Currency = BillingTransaction.DefaultCurrency,
            Type = BillingTransactionType.Expired,
            Description = $"{planName} expired — downgraded to Free",
            CreatedAt = now
        });

        await db.SaveChangesAsync(stoppingToken);
        scope.ServiceProvider.GetRequiredService<IMemoryCache>().Remove(SubscriptionCacheKeys.Status(userId));

        try
        {
            await scope.ServiceProvider.GetRequiredService<INotificationDispatcher>().DispatchAsync(
                userId, NotificationType.SubscriptionExpiring, "SubscriptionExpired", [planName], "/pricing", stoppingToken);
        }
        catch (Exception ex)
        {
            // Best effort: the stored state is already correct.
            LogExpiryNotifyFailed(_logger, ex, userId);
        }

        return true;
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "SubscriptionExpirySweeper: Error during sweep.")]
    private static partial void LogSweepFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "SubscriptionExpirySweeper: Free plan not found — cannot revert {Count} expired subscription(s) this pass.")]
    private static partial void LogFreePlanMissing(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "SubscriptionExpirySweeper: Failed to revert subscription {SubscriptionId}; the next pass tries again.")]
    private static partial void LogRevertFailed(ILogger logger, Exception exception, Guid subscriptionId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "SubscriptionExpirySweeper: Failed to notify user {UserId} of expiry.")]
    private static partial void LogExpiryNotifyFailed(ILogger logger, Exception exception, string userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "SubscriptionExpirySweeper: Reverted {Count} expired subscription(s) to Free.")]
    private static partial void LogRevertedToFree(ILogger logger, int count);
}
