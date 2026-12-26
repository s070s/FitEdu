using FitEdu.Application.DTOs;

namespace FitEdu.Web.Consumers;

/// <summary>
/// Client consumer for subscription-related API operations.
/// </summary>
public interface ISubscriptionConsumer
{
    /// <summary>Active plans with the description in <paramref name="lang"/> ("en" or "el").</summary>
    Task<List<SubscriptionPlanDto>> GetPlansAsync(string lang = "en");
    Task<UserSubscriptionStatusDto?> GetStatusAsync();

    /// <summary>Buys a plan; a refusal carries the API's reason for the page to show.</summary>
    Task<ApiSaveResult<CheckoutSessionDto>> CheckoutAsync(Guid planId);

    /// <summary>Cancels the current plan; a refusal carries the API's reason for the page to show.</summary>
    Task<ApiSaveResult<CancelSubscriptionResultDto>> CancelAsync();
    Task<BillingOverviewDto?> GetBillingOverviewAsync(int page = 1, int pageSize = 10, string sortBy = "createdat", string sortDir = "desc");
}
