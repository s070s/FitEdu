using FitEdu.Application.DTOs;

namespace FitEdu.Web.Consumers;

/// <summary>
/// HTTP consumer for the subscription API.
/// </summary>
public class SubscriptionConsumer(HttpClient http, FitEdu.Web.Services.ApiTokenProvider tokenProvider) : ApiClientBase(http, tokenProvider), ISubscriptionConsumer
{
    public async Task<List<SubscriptionPlanDto>> GetPlansAsync(string lang = "en")
        => await GetAsync<List<SubscriptionPlanDto>>($"api/subscriptions/plans?lang={Uri.EscapeDataString(lang)}") ?? [];

    public Task<UserSubscriptionStatusDto?> GetStatusAsync()
        => GetAsync<UserSubscriptionStatusDto>("api/subscriptions/status");

    public Task<ApiSaveResult<CheckoutSessionDto>> CheckoutAsync(Guid planId)
        => PostJsonSavedAsync<CreateCheckoutRequest, CheckoutSessionDto>(
               "api/subscriptions/checkout", new CreateCheckoutRequest(planId));

    public Task<ApiSaveResult<CancelSubscriptionResultDto>> CancelAsync()
        => PostSavedAsync<CancelSubscriptionResultDto>("api/subscriptions/cancel");

    public Task<BillingOverviewDto?> GetBillingOverviewAsync(int page = 1, int pageSize = 10, string sortBy = "createdat", string sortDir = "desc")
        => GetAsync<BillingOverviewDto>($"api/subscriptions/billing?page={page}&pageSize={pageSize}&sortBy={Uri.EscapeDataString(sortBy)}&sortDir={Uri.EscapeDataString(sortDir)}");
}
