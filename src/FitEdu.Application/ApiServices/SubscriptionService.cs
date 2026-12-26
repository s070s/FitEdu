using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using FitEdu.Application.DTOs;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.Common;
using FitEdu.Application.Data;
using FitEdu.Application.Extensions;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Domain.Extensions;
using FitEdu.Shared.Resources;
using FitEdu.Shared.Resources.Messages;
using System.Globalization;
using System.Text.Json;

namespace FitEdu.Application.ApiServices;

/// <summary>
/// Subscription management service with stub Stripe integration.
/// All Stripe operations are mocked for test/development mode.
/// </summary>
public partial class SubscriptionService : ISubscriptionService
{
    private readonly IApplicationDbContext _db;
    private readonly ILogger<SubscriptionService> _logger;
    private readonly IMemoryCache _cache;
    private readonly INotificationDispatcher _notifications;
    private readonly TimeProvider _timeProvider;
    private readonly bool _mockPaymentEnabled;

    private static readonly TimeSpan StatusCacheTime = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions PlanFeaturesJsonOptions = new() { PropertyNameCaseInsensitive = true };

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    public SubscriptionService(
        IApplicationDbContext db, ILogger<SubscriptionService> logger, IMemoryCache cache,
        INotificationDispatcher notifications, IOptions<PaymentOptions> paymentOptions, IHostEnvironment environment,
        TimeProvider timeProvider)
    {
        _db = db;
        _logger = logger;
        _cache = cache;
        _notifications = notifications;
        _timeProvider = timeProvider;
        // BIZ-4: the mock-payment grant path must never run outside Development, regardless of
        // how Payment:MockEnabled is set — a config flag alone is one accidental copy-paste away
        // from granting free upgrades in a real environment.
        _mockPaymentEnabled = environment.IsDevelopment() && paymentOptions.Value.MockEnabled;
    }

    public async Task<List<SubscriptionPlanDto>> GetPlansAsync(string lang = "en", CancellationToken cancellationToken = default)
    {
        var isEl = Localized.IsEl(lang);
        var raw = await _db.SubscriptionPlans
            .AsNoTracking()
            .Where(sp => sp.IsActive)
            .OrderBy(sp => sp.Tier)
            .ThenBy(sp => sp.Price)
            .Select(sp => new
            {
                sp.Id,
                sp.Name,
                sp.Description,
                sp.DescriptionEl,
                sp.Price,
                sp.BillingPeriod,
                sp.Tier,
                sp.FeaturesJson,
                sp.IsActive
            })
            .ToListAsync(cancellationToken);

        var plans = raw.Select(sp => new SubscriptionPlanDto(
            sp.Id,
            sp.Name,
            Localized.Pick(isEl, sp.Description, sp.DescriptionEl),
            sp.Price,
            sp.BillingPeriod.ToString(),
            sp.Tier,
            DeserializeFeatures(sp.FeaturesJson, sp.Id, sp.Name),
            sp.IsActive
        )).ToList();

        return plans;
    }

    public async Task<UserSubscriptionStatusDto> GetUserStatusAsync(
        string userId, CancellationToken cancellationToken = default)
    {
        // Cached for a short while, never past the end of the paid period. Explicit invalidation occurs on plan change / cancellation.
        if (_cache.TryGetValue(SubscriptionCacheKeys.Status(userId), out UserSubscriptionStatusDto? cached) && cached is not null)
            return cached;

        // BIZ-1: IsActive alone isn't enough — a subscription past its ExpiresAt hasn't been
        // swept yet (SubscriptionExpirySweeper runs periodically, not instantly) and must not
        // grant paid access in the meantime.
        var now = UtcNow;
        var activeSub = await _db.UserSubscriptions
            .AsNoTracking()
            .Include(us => us.SubscriptionPlan)
            .CurrentlyActive(now)
            .Where(us => us.UserId == userId)
            .FirstOrDefaultAsync(cancellationToken);

        UserSubscriptionStatusDto status;

        if (activeSub is null)
        {
            status = new UserSubscriptionStatusDto(
                SubscriptionTier.Free,
                "Free",
                now,
                null,
                true,
                GetDefaultFreeFeatures()
            );
        }
        else
        {
            status = new UserSubscriptionStatusDto(
                activeSub.SubscriptionPlan.Tier,
                activeSub.SubscriptionPlan.Name,
                activeSub.StartedAt,
                activeSub.ExpiresAt,
                activeSub.IsActive,
                DeserializeFeatures(activeSub.SubscriptionPlan.FeaturesJson, activeSub.SubscriptionPlanId, activeSub.SubscriptionPlan.Name),
                activeSub.CancelledAt
            );
        }

        var cacheTime = activeSub?.ExpiresAt - now is { } remaining && remaining < StatusCacheTime ? remaining : StatusCacheTime;
        _cache.Set(SubscriptionCacheKeys.Status(userId), status, cacheTime);
        return status;
    }

    public async Task<SubscriptionTier> GetUserTierAsync(
        string userId, CancellationToken cancellationToken = default)
    {
        var tier = await _db.UserSubscriptions
            .AsNoTracking()
            .CurrentlyActive(UtcNow)
            .Where(us => us.UserId == userId)
            .Select(us => (SubscriptionTier?)us.SubscriptionPlan.Tier)
            .FirstOrDefaultAsync(cancellationToken);

        return tier ?? SubscriptionTier.Free;
    }

    public async Task<ServiceResult<CheckoutSessionDto>> CreateCheckoutSessionAsync(
        string userId, Guid planId, CancellationToken cancellationToken = default)
    {
        var plan = await _db.SubscriptionPlans
            .FirstOrDefaultAsync(sp => sp.Id == planId && sp.IsActive, cancellationToken);

        if (plan is null)
            return ServiceResult<CheckoutSessionDto>.BadRequest(error: ErrorMessagesRes.PlanNotAvailable);

        // The way back to Free is cancelling, which keeps the period already paid for (BIZ-2).
        if (plan.Tier == SubscriptionTier.Free)
            return ServiceResult<CheckoutSessionDto>.BadRequest(error: ErrorMessagesRes.FreePlanNeedsNoCheckout);

        // NOTE
        // No real payment provider is integrated.
        // With MockEnabled off (production default) checkout cannot proceed and returns 503. With MockEnabled on (Development) the code below assigns the plan
        // immediately without any charge. Replace with real Stripe Checkout + webhook for production.
        if (!_mockPaymentEnabled)
        {
            LogCheckoutNotAvailable(_logger, userId, plan.Name);

            return new ServiceResult<CheckoutSessionDto>(null, 503, ErrorMessagesRes.PaymentNotAvailable);
        }

        var now = UtcNow;
        var mockSessionId = $"cs_test_{Guid.NewGuid():N}";

        // Fetch the current active plan (not just tier) so we can detect same-tier switches (e.g. monthly→yearly).
        var currentPlan = await _db.UserSubscriptions
            .AsNoTracking()
            .CurrentlyActive(now)
            .Where(us => us.UserId == userId)
            .Select(us => us.SubscriptionPlan)
            .FirstOrDefaultAsync(cancellationToken);

        var transactionType = currentPlan is null
            ? BillingTransactionType.Purchase
            : plan.Tier > currentPlan.Tier
                ? BillingTransactionType.Upgrade
                : plan.Tier < currentPlan.Tier
                    ? BillingTransactionType.Downgrade
                    : plan.Id == currentPlan.Id
                        ? BillingTransactionType.Renewal
                        : BillingTransactionType.PlanSwitch;

        await AssignPlanAsync(userId, planId, cancellationToken);

        _db.BillingTransactions.Add(new BillingTransaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SubscriptionPlanId = planId,
            Amount = plan.Price,
            Currency = BillingTransaction.DefaultCurrency,
            Type = transactionType,
            // BIZ-4: prefixed so a mock (unpaid) grant is never mistaken for a real charge in reporting.
            Description = $"[MOCK] {transactionType} to {plan.Name}",
            StripeSessionId = mockSessionId,
            CreatedAt = now
        });
        if (!await SaveSubscriptionAsync(userId, cancellationToken))
            return ServiceResult<CheckoutSessionDto>.Conflict(error: ErrorMessagesRes.SubscriptionJustChanged);

        LogMockCheckoutCreated(_logger, mockSessionId, userId, plan.Name);
        await NotifyPlanActivatedAsync(userId, plan.Name);

        return ServiceResult<CheckoutSessionDto>.Ok(new CheckoutSessionDto(
            mockSessionId,
            $"/subscription/success?session_id={mockSessionId}",
            "complete"));
    }

    /// <summary>
    /// Saves the staged change and drops the cached status. False when another request changed the member's
    /// subscription at the same moment (only one can be active, a unique index sees to it).
    /// </summary>
    private async Task<bool> SaveSubscriptionAsync(string userId, CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex)
        {
            LogSubscriptionSaveConflict(_logger, ex, userId);
            return false;
        }
        finally
        {
            _cache.Remove(SubscriptionCacheKeys.Status(userId));
        }
    }

    // The plan is already saved: a failed notification, or a caller who has gone away, must not turn it into an error.
    private async Task NotifyPlanActivatedAsync(string userId, string planName)
    {
        try
        {
            await _notifications.DispatchAsync(
                userId, NotificationType.SubscriptionActivated, "SubscriptionActivated", [planName], "/billing", CancellationToken.None);
        }
        catch (Exception ex)
        {
            LogActivationNotifyFailed(_logger, ex, userId);
        }
    }

    /// <summary>Stages the plan as the member's only active subscription; the caller saves.</summary>
    internal async Task AssignPlanAsync(
        string userId, Guid planId, CancellationToken cancellationToken = default)
    {
        var now = UtcNow;

        // Deactivate any existing active subscription
        var existingActive = await _db.UserSubscriptions
            .Where(us => us.UserId == userId && us.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var sub in existingActive)
        {
            sub.IsActive = false;
            sub.CancelledAt ??= now; // the member's own cancellation date stays
        }

        var plan = await _db.SubscriptionPlans
            .FirstOrDefaultAsync(sp => sp.Id == planId, cancellationToken)
            ?? throw new InvalidOperationException($"Plan {planId} not found");

        // Renewing the same plan early adds a period to the running one instead of throwing its rest away (BIZ-8).
        var running = existingActive.FirstOrDefault(sub => sub.SubscriptionPlanId == planId && sub.ExpiresAt > now);
        var expiresAt = PeriodEnd(running?.ExpiresAt ?? now, plan.BillingPeriod);

        var newSub = new UserSubscription
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SubscriptionPlanId = planId,
            StartedAt = now,
            ExpiresAt = expiresAt,
            IsActive = true
        };

        _db.UserSubscriptions.Add(newSub);
        // NOTE: SaveChangesAsync is intentionally NOT called here.
        // Callers are responsible for persisting — this allows them to add billing transactions
        // and commit everything atomically in a single SaveChangesAsync call.
        // Cache eviction is also the caller's responsibility (after SaveChangesAsync) so a
        // concurrent GetUserStatusAsync cannot re-cache stale data in the window before the commit.

        LogPlanAssignmentStaged(_logger, plan.Name, plan.Tier, userId);
    }

    private static DateTime? PeriodEnd(DateTime start, BillingPeriod period) => period switch
    {
        BillingPeriod.Quarterly => start.AddMonths(3),
        BillingPeriod.Yearly => start.AddYears(1),
        BillingPeriod.Lifetime => null,
        _ => start.AddMonths(1)
    };

    public async Task AssignFreePlanAsync(
        string userId, CancellationToken cancellationToken = default)
    {
        var freePlan = await _db.SubscriptionPlans
            .FirstOrDefaultAsync(sp => sp.Tier == SubscriptionTier.Free && sp.IsActive, cancellationToken);

        if (freePlan is null)
        {
            LogFreePlanMissing(_logger, userId);
            return;
        }

        await AssignPlanAsync(userId, freePlan.Id, cancellationToken);

        // Record initial free plan assignment
        _db.BillingTransactions.Add(new BillingTransaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SubscriptionPlanId = freePlan.Id,
            Amount = 0m,
            Currency = BillingTransaction.DefaultCurrency,
            Type = BillingTransactionType.FreePlanAssignment,
            Description = "Free plan assigned on registration",
            CreatedAt = UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        _cache.Remove(SubscriptionCacheKeys.Status(userId));
    }

    public async Task<ServiceResult<CancelSubscriptionResultDto>> CancelSubscriptionAsync(
        string userId, CancellationToken cancellationToken = default)
    {
        var now = UtcNow;
        var activeSub = await _db.UserSubscriptions
            .Include(us => us.SubscriptionPlan)
            .CurrentlyActive(now)
            .Where(us => us.UserId == userId)
            .FirstOrDefaultAsync(cancellationToken);

        if (activeSub is null || activeSub.SubscriptionPlan.Tier == SubscriptionTier.Free)
            return ServiceResult<CancelSubscriptionResultDto>.BadRequest(error: ErrorMessagesRes.AlreadyOnFreePlan);

        // BIZ-2: cancellation stops renewal, it does not forfeit the period already paid for.
        // Lifetime plans have no ExpiresAt to wait out, so they still downgrade immediately;
        // every other plan just gets stamped CancelledAt and keeps IsActive/tier intact —
        // SubscriptionExpirySweeper reverts it to Free at ExpiresAt like any natural expiry.
        if (activeSub.ExpiresAt is not { } expiresAt)
            return await CancelLifetimePlanAsync(activeSub, now, cancellationToken);

        var tierName = TierLabels.Name(activeSub.SubscriptionPlan.Tier);
        var lastDay = SiteClock.ToSiteTime(expiresAt).ToString("d", CultureInfo.CurrentCulture);
        if (activeSub.CancelledAt is not null)
        {
            return ServiceResult<CancelSubscriptionResultDto>.Conflict(
                error: ResourceFormat.Fill(ErrorMessagesRes.SubscriptionAlreadyCancelled, tierName, lastDay));
        }

        activeSub.CancelledAt = now;
        if (!await SaveSubscriptionAsync(userId, cancellationToken))
            return ServiceResult<CancelSubscriptionResultDto>.Conflict(error: ErrorMessagesRes.SubscriptionJustChanged);

        LogPlanCancelled(_logger, userId, activeSub.SubscriptionPlan.Name, expiresAt);

        return Cancelled(ResourceFormat.Fill(BillingRes.CancelledAccessUntil, tierName, lastDay));
    }

    private static ServiceResult<CancelSubscriptionResultDto> Cancelled(string message) =>
        ServiceResult<CancelSubscriptionResultDto>.Ok(new CancelSubscriptionResultDto(true, message));

    private async Task<ServiceResult<CancelSubscriptionResultDto>> CancelLifetimePlanAsync(
        UserSubscription activeSub, DateTime now, CancellationToken cancellationToken)
    {
        var userId = activeSub.UserId;
        var freePlan = await _db.SubscriptionPlans
            .FirstOrDefaultAsync(sp => sp.Tier == SubscriptionTier.Free && sp.IsActive, cancellationToken);

        if (freePlan is null)
        {
            LogFreePlanMissing(_logger, userId);
            return new ServiceResult<CancelSubscriptionResultDto>(null, 503, ErrorMessagesRes.FailedToCancel);
        }

        activeSub.CancelledAt = now;
        await AssignPlanAsync(userId, freePlan.Id, cancellationToken);

        var previousPlanName = activeSub.SubscriptionPlan.Name;
        _db.BillingTransactions.Add(new BillingTransaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SubscriptionPlanId = freePlan.Id,
            Amount = 0m,
            Currency = BillingTransaction.DefaultCurrency,
            Type = BillingTransactionType.Downgrade,
            Description = $"Cancelled {previousPlanName} — downgraded to Free",
            CreatedAt = now
        });

        if (!await SaveSubscriptionAsync(userId, cancellationToken))
            return ServiceResult<CancelSubscriptionResultDto>.Conflict(error: ErrorMessagesRes.SubscriptionJustChanged);

        LogLifetimePlanCancelled(_logger, userId, previousPlanName);

        return Cancelled(ResourceFormat.Fill(BillingRes.CancelledNowFree, TierLabels.Name(activeSub.SubscriptionPlan.Tier)));
    }

    public async Task<BillingOverviewDto> GetBillingOverviewAsync(
        string userId, int page = 1, int pageSize = 10, string sortBy = "createdat", string sortDir = "desc", CancellationToken cancellationToken = default)
    {
        (page, pageSize) = PagingParams.Normalize(page, pageSize);

        var status = await GetUserStatusAsync(userId, cancellationToken);

        var query = _db.BillingTransactions
            .AsNoTracking()
            .Include(bt => bt.SubscriptionPlan)
            .Where(bt => bt.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);

        var transactions = await query
            .ApplySort(sortBy, sortDir)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(bt => new BillingTransactionDto(
                bt.Id,
                bt.SubscriptionPlan.Name,
                bt.SubscriptionPlan.Tier,
                bt.Amount,
                bt.Currency,
                bt.Type.ToString(),
                bt.Description,
                bt.StripeSessionId,
                bt.CreatedAt
            ))
            .ToListAsync(cancellationToken);

        return new BillingOverviewDto
        {
            CurrentSubscription = status,
            Transactions = new PagedResult<BillingTransactionDto>(transactions, totalCount, page, pageSize, sortBy, sortDir)
        };
    }

    private PlanFeaturesDto? DeserializeFeatures(string? json, Guid? planId = null, string? planName = null)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            return JsonSerializer.Deserialize<PlanFeaturesDto>(json, PlanFeaturesJsonOptions);
        }
        catch (Exception ex)
        {
            // DQ-4: include which plan is corrupt — every subscriber on it silently drops to
            // null Features (GetUserStatusAsync callers then treat that as no-features/Free-like)
            // until the row is repaired, so an operator needs to know which plan to fix.
            LogPlanFeaturesDeserializeFailed(_logger, ex, planId, planName);
            return null;
        }
    }

    private static PlanFeaturesDto GetDefaultFreeFeatures() => new()
    {
        MaxCourses = 1,
        AssessmentAccess = false,
        CertificateAccess = false,
        PrioritySupport = false
    };

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Checkout attempted for user {UserId}, plan {PlanName} — payment not yet available in production.")]
    private static partial void LogCheckoutNotAvailable(ILogger logger, string userId, string planName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Mock checkout session created: {SessionId} for user {UserId}, plan {PlanName}")]
    private static partial void LogMockCheckoutCreated(ILogger logger, string sessionId, string userId, string planName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The subscription of user {UserId} changed at the same moment elsewhere; this change was not saved.")]
    private static partial void LogSubscriptionSaveConflict(ILogger logger, Exception exception, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The plan of user {UserId} is active, but the notification about it failed.")]
    private static partial void LogActivationNotifyFailed(ILogger logger, Exception exception, string userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Staged plan assignment {PlanName} (Tier: {Tier}) for user {UserId}")]
    private static partial void LogPlanAssignmentStaged(ILogger logger, string planName, SubscriptionTier tier, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Free plan not found in database. Skipping assignment for user {UserId}.")]
    private static partial void LogFreePlanMissing(ILogger logger, string userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} cancelled lifetime plan {PreviousPlan} and downgraded to Free immediately.")]
    private static partial void LogLifetimePlanCancelled(ILogger logger, string userId, string previousPlan);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} cancelled {PreviousPlan}; access remains until {ExpiresAt}.")]
    private static partial void LogPlanCancelled(ILogger logger, string userId, string previousPlan, DateTime? expiresAt);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to deserialize plan features JSON for plan {PlanId} ({PlanName}).")]
    private static partial void LogPlanFeaturesDeserializeFailed(ILogger logger, Exception exception, Guid? planId, string? planName);
}
