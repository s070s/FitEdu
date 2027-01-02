using Microsoft.AspNetCore.Components;
using FitEdu.Web.Consumers;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;

namespace FitEdu.Web.Pages;

public partial class SubscriptionSuccess
{
    [Inject] private ISubscriptionConsumer SubscriptionService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ILogger<SubscriptionSuccess> _logger { get; set; } = default!;

    private UserSubscriptionStatusDto? _status;
    private bool _loading = true;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        _loading = true;
        UserSubscriptionStatusDto? status = null;
        try
        {
            status = await SubscriptionService.GetStatusAsync();
        }
        catch (Exception ex)
        {
            LogStatusLoadFailed(_logger, ex);
        }

        // Nothing was bought on Free, so there is nothing to confirm; the spinner stays until the page changes.
        if (status is { Tier: SubscriptionTier.Free })
        {
            Navigation.NavigateTo("/pricing", replace: true);
            return;
        }

        _status = status;
        _loading = false;
    }

    private void GoToCourses() => Navigation.NavigateTo("/courses");
    private void GoToPricing() => Navigation.NavigateTo("/pricing");

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to load subscription status on success page.")]
    private static partial void LogStatusLoadFailed(ILogger logger, Exception exception);
}
