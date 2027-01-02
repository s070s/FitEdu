using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using FitEdu.Web.Consumers;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;
using FitEdu.Web.Extensions;
using System.Globalization;

namespace FitEdu.Web.Pages;

public partial class Pricing
{
    [Inject] private ISubscriptionConsumer SubscriptionService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] private ILogger<Pricing> _logger { get; set; } = default!;

    private List<SubscriptionPlanDto> _plans = [];
    private UserSubscriptionStatusDto? _currentStatus;
    private bool _loading = true;
    private bool _processing;
    private bool _isSignedIn;
    private bool _isImpersonating;
    private Guid? _processingPlanId;
    private SubscriptionPlanDto? _switchTarget;
    private bool _focusMessage;
    private ElementReference _messageElement;
    private bool _showCancelConfirm;
    private string? _error;
    private string? _actionMessage;
    private bool _actionSucceeded;

    private static string CurrentLang =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "el" ? "el" : "en";

    /// <summary>The second line of every plan card: how many courses can run at once.</summary>
    private static string CourseLimitLabel(int maxCourses) =>
        CourseLimitText.Describe(maxCourses, PricingRes.UnlimitedCourses, PricingRes.OneCourseAtATime, PricingRes.UpToCoursesFormat);

    /// <summary>The member's current plan name in their language; empty while nothing is loaded.</summary>
    private string CurrentPlanName =>
        _currentStatus is null ? string.Empty : TierLabels.Name(_currentStatus.Tier);

    /// <summary>A tick for an included feature, a cross for one the plan lacks.</summary>
    private static string FeatureIcon(bool included) => included ? "bi-check-lg" : "bi-x-lg";

    /// <summary>Pro is the highlighted plan: lime border, badge, and first in the list on phones.</summary>
    private static bool IsFeatured(SubscriptionPlanDto plan) => plan.Tier == SubscriptionTier.Pro;

    /// <summary>Which courses the tier opens, the first line of every plan card.</summary>
    private static string CourseAccessLabel(SubscriptionTier tier) => tier switch
    {
        SubscriptionTier.Plus => PricingRes.FeatureCoursesPlus,
        SubscriptionTier.Pro => PricingRes.FeatureCoursesPro,
        _ => PricingRes.FeatureCoursesFree
    };

    /// <summary>The "/ month" suffix after a price; the API sends the BillingPeriod enum name.</summary>
    private static string PeriodLabel(string billingPeriod)
    {
        if (!Enum.TryParse<BillingPeriod>(billingPeriod, ignoreCase: true, out var period))
            return string.Empty;

        return period switch
        {
            BillingPeriod.Quarterly => PricingRes.PeriodQuarterly,
            BillingPeriod.Yearly => PricingRes.PeriodYearly,
            BillingPeriod.Lifetime => PricingRes.PeriodLifetime,
            _ => PricingRes.PeriodMonthly
        };
    }

    /// <summary>A signed-in member whose own plan could not be loaded.</summary>
    private bool IsStatusUnknown => _isSignedIn && _currentStatus is null;

    /// <summary>
    /// A cancelled plan can be bought again before it ends: a period is added and the cancellation is undone.
    /// </summary>
    private bool CanRenew => !_isImpersonating && _currentStatus is { CancelledAt: not null };

    /// <summary>
    /// Another paid plan replaces the running one at once and its remaining time is not credited,
    /// so the member confirms it first.
    /// </summary>
    private bool ReplacesARunningPaidPlan(SubscriptionPlanDto plan) =>
        _currentStatus is { Tier: > SubscriptionTier.Free } current
        && plan.Tier > SubscriptionTier.Free
        && plan.Name != current.PlanName;

    /// <summary>
    /// The message sits under the plan cards, and the cancel button is gone after a cancellation, so the
    /// keyboard focus (and with it the view) moves to the message.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focusMessage || _showCancelConfirm || _switchTarget is not null || _actionMessage is null)
            return;
        _focusMessage = false;
        await _messageElement.FocusAsync();
    }

    protected override async Task OnInitializedAsync()
    {
        var state = await AuthStateProvider.GetAuthenticationStateAsync();
        _isSignedIn = state.User.Identity?.IsAuthenticated == true;
        _isImpersonating = state.User.HasClaim(claim => claim.Type == UserClaimsBuilder.ImpersonatedByClaim);
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _error = null;
        try
        {
            _plans = await SubscriptionService.GetPlansAsync(CurrentLang);
            if (_plans.Count == 0) // the client answers an empty list when the API could not be reached
                _error = PricingRes.FailedToLoadPlans;
            if (_isSignedIn)
                _currentStatus = await SubscriptionService.GetStatusAsync();
        }
        catch (Exception ex)
        {
            _error = PricingRes.FailedToLoadPlans;
            LogPlansLoadFailed(_logger, ex);
        }
        finally
        {
            _loading = false;
        }
    }

    private Task SelectPlan(SubscriptionPlanDto plan)
    {
        if (!ReplacesARunningPaidPlan(plan))
            return Checkout(plan.Id);

        _switchTarget = plan;
        return Task.CompletedTask;
    }

    private async Task ConfirmSwitch()
    {
        if (_processing || _switchTarget is not { } plan) // a second click must not close the busy dialog
            return;

        await Checkout(plan.Id);
        _switchTarget = null;
    }

    private void CloseSwitchDialog() => _switchTarget = null;

    private async Task Checkout(Guid planId)
    {
        if (_processing) // a second click that was already on its way
            return;

        _processing = true;
        _processingPlanId = planId;
        _actionSucceeded = false;
        _actionMessage = null;
        try
        {
            var result = await SubscriptionService.CheckoutAsync(planId);
            if (!result.Outcome.Succeeded)
                _actionMessage = result.Outcome.Detail ?? PricingRes.CheckoutFailed;
            else if (!string.IsNullOrEmpty(result.Saved?.CheckoutUrl))
                Navigation.NavigateTo(result.Saved.CheckoutUrl, forceLoad: false);
            else
                _currentStatus = await SubscriptionService.GetStatusAsync();
        }
        catch (Exception ex)
        {
            _actionMessage = PricingRes.CheckoutFailed;
            LogCheckoutFailed(_logger, ex, planId);
        }
        finally
        {
            _processing = false;
            _processingPlanId = null;
            _focusMessage = _actionMessage is not null;
        }
    }

    private async Task CancelSubscription()
    {
        if (_processing) // a second click that was already on its way
            return;

        _processing = true;
        _actionMessage = null;
        try
        {
            var result = await SubscriptionService.CancelAsync();
            _actionSucceeded = result.Outcome.Succeeded;
            _actionMessage = result.Saved?.Message ?? result.Outcome.Detail ?? PricingRes.FailedToCancel;
            _currentStatus = await SubscriptionService.GetStatusAsync() ?? _currentStatus;
        }
        catch (Exception ex)
        {
            _actionSucceeded = false;
            _actionMessage = PricingRes.FailedToCancel;
            LogCancelSubscriptionFailed(_logger, ex);
        }
        finally
        {
            _processing = false;
            _showCancelConfirm = false;
            _focusMessage = true;
        }
    }

    private void RequestCancel() => _showCancelConfirm = true;

    private void CloseCancelDialog() => _showCancelConfirm = false;

    private void NavigateToRegister()
    {
        Navigation.NavigateTo("/register");
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to load pricing plans.")]
    private static partial void LogPlansLoadFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Checkout failed for plan {PlanId}.")]
    private static partial void LogCheckoutFailed(ILogger logger, Exception exception, Guid planId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to cancel subscription.")]
    private static partial void LogCancelSubscriptionFailed(ILogger logger, Exception exception);
}
