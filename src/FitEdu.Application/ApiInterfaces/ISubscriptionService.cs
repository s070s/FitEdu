using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;

namespace FitEdu.Application.ApiInterfaces;

/// <summary>
/// Service for subscription management and entitlement checks.
/// </summary>
public interface ISubscriptionService
{
    /// <summary>
    /// Get all active subscription plans, with the description in <paramref name="lang"/>
    /// ("el" picks Greek, falling back to English).
    /// </summary>
    Task<List<SubscriptionPlanDto>> GetPlansAsync(string lang = "en", CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the current user's subscription status.
    /// Returns Free tier if no active subscription exists.
    /// </summary>
    Task<UserSubscriptionStatusDto> GetUserStatusAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the current user's subscription tier.
    /// </summary>
    Task<SubscriptionTier> GetUserTierAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Buy a paid plan. No payment provider is connected: with the Development mock on, the plan is assigned at
    /// once without a charge; otherwise the answer is 503. An unknown plan or the Free plan is refused with 400.
    /// </summary>
    Task<ServiceResult<CheckoutSessionDto>> CreateCheckoutSessionAsync(string userId, Guid planId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Assign the Free plan to a new user. Called during registration; when no Free plan is stored it only
    /// logs a warning (a member without a subscription counts as Free).
    /// </summary>
    Task AssignFreePlanAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancel the current paid subscription. The plan runs on until the end of the paid period and then reverts
    /// to Free; a lifetime plan has no end, so it reverts at once.
    /// </summary>
    Task<ServiceResult<CancelSubscriptionResultDto>> CancelSubscriptionAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get the user's billing overview (current plan + paged transaction history).
    /// </summary>
    Task<BillingOverviewDto> GetBillingOverviewAsync(string userId, int page = 1, int pageSize = 10, string sortBy = "createdat", string sortDir = "desc", CancellationToken cancellationToken = default);
}
