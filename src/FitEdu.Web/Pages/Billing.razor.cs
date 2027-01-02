using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using FitEdu.Shared.Resources.Messages;
using FitEdu.Web.Consumers;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;
using FitEdu.Web.Extensions;

namespace FitEdu.Web.Pages;

public partial class Billing
{
    private const string GreekLanguageCode = "el";
    private const int ReferenceLength = 20;

    [Inject] private ISubscriptionConsumer SubscriptionService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] private ILogger<Billing> _logger { get; set; } = default!;

    private BillingOverviewDto? _overview;
    private bool _loading = true;
    private bool _cancelling;
    private bool _isImpersonating;
    private bool _focusMessage;
    private ElementReference _messageElement;
    private bool _showCancelConfirm;
    private string? _error;
    private string? _cancelMessage;
    private bool _cancelSuccess;
    private int _page = 1;
    private int _latestRequest;
    private int _pageSize = 10;
    private static readonly int[] PageSizeOptions = [10, 25, 50];
    private string _sortBy = "createdat";
    private string _sortDir = "desc";

    /// <summary>
    /// The cancel button is gone after a cancellation, also one made in another window, so the keyboard
    /// focus moves to the message.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focusMessage || _showCancelConfirm || _cancelMessage is null)
            return;
        _focusMessage = false;
        await _messageElement.FocusAsync();
    }

    protected override async Task OnInitializedAsync()
    {
        var state = await AuthStateProvider.GetAuthenticationStateAsync();
        _isImpersonating = state.User.HasClaim(claim => claim.Type == UserClaimsBuilder.ImpersonatedByClaim);
        await LoadBillingOverviewAsync();
    }

    private async Task LoadBillingOverviewAsync()
    {
        var request = ++_latestRequest;
        _loading = true;
        _error = null;
        try
        {
            var overview = await SubscriptionService.GetBillingOverviewAsync(_page, _pageSize, _sortBy, _sortDir);
            if (request != _latestRequest) // a newer sort or page has been asked for since
                return;

            if (overview is null) // the client answers null when the API refused or could not be reached
                _error = ErrorMessagesRes.FailedToLoadBilling;
            else
                _overview = overview;
        }
        catch (Exception ex)
        {
            if (request == _latestRequest)
                _error = ErrorMessagesRes.FailedToLoadBilling;
            LogBillingLoadFailed(_logger, ex);
        }
        finally
        {
            if (request == _latestRequest)
                _loading = false;
        }
    }

    private async Task OnSort(string columnKey)
    {
        if (_sortBy == columnKey)
            _sortDir = _sortDir == "asc" ? "desc" : "asc";
        else
        {
            _sortBy = columnKey;
            _sortDir = "asc";
        }
        _page = 1;
        await LoadBillingOverviewAsync();
    }

    private async Task PreviousPage()
    {
        if (!_loading && _overview is { Transactions.HasPreviousPage: true })
        {
            _page = _overview.Transactions.Page - 1;
            await LoadBillingOverviewAsync();
        }
    }

    private async Task NextPage()
    {
        if (!_loading && _overview is { Transactions.HasNextPage: true })
        {
            _page = _overview.Transactions.Page + 1;
            await LoadBillingOverviewAsync();
        }
    }

    private async Task OnPageSizeChanged(int size)
    {
        _pageSize = size;
        _page = 1;
        await LoadBillingOverviewAsync();
    }

    private async Task CancelSubscription()
    {
        if (_cancelling) // a second click that was already on its way
            return;

        _cancelling = true;
        _cancelMessage = null;
        try
        {
            var result = await SubscriptionService.CancelAsync();
            _cancelSuccess = result.Outcome.Succeeded;
            _cancelMessage = result.Saved?.Message ?? result.Outcome.Detail ?? ErrorMessagesRes.FailedToCancel;
            if (_cancelSuccess)
                _page = 1;
            await LoadBillingOverviewAsync(); // after a refusal too: another window may have changed the plan
        }
        catch (Exception ex)
        {
            _cancelSuccess = false;
            _cancelMessage = ErrorMessagesRes.FailedToCancel;
            LogCancelSubscriptionFailed(_logger, ex);
        }
        finally
        {
            _cancelling = false;
            _showCancelConfirm = false;
            _focusMessage = true;
        }
    }

    private void RequestCancel() => _showCancelConfirm = true;

    private void CloseCancelDialog() => _showCancelConfirm = false;

    private void GoToPricing() => Navigation.NavigateTo("/pricing");

    /// <summary>The order of the rows on screen; a sort that is loading or failed has not changed it.</summary>
    private string ShownSortBy => _overview?.Transactions.SortBy ?? _sortBy;

    private string ShownSortDir => _overview?.Transactions.SortDir ?? _sortDir;

    /// <summary>The start of a payment reference, with "…" when something was cut off.</summary>
    private static string ShortReference(string reference) =>
        reference.Length <= ReferenceLength ? reference : $"{reference[..ReferenceLength]}…";

    /// <summary>How many courses the current plan lets the member run at once.</summary>
    private static string CourseLimitLabel(int maxCourses) =>
        CourseLimitText.Describe(maxCourses, BillingRes.UnlimitedCourses, BillingRes.OneCourse, BillingRes.CoursesCountFormat);

    /// <summary>The member cancelled; the plan runs on until its end.</summary>
    private bool IsCancelled => _overview?.CurrentSubscription?.CancelledAt is not null;

    /// <summary>The current plan's name in the member's language; empty while nothing is loaded.</summary>
    private string CurrentPlanName =>
        _overview?.CurrentSubscription is { } subscription ? TierLabels.Name(subscription.Tier) : string.Empty;

    /// <summary>Lime for Pro, teal for Plus, the neutral chip for Free.</summary>
    private static string TierChipClass(SubscriptionTier? tier) => tier switch
    {
        SubscriptionTier.Pro => "chip--lime",
        SubscriptionTier.Plus => "chip--teal",
        _ => string.Empty
    };

    /// <summary>
    /// The server writes each transaction description in English ("Upgraded from Plus to Pro").
    /// The type chip and the plan column already say the same, so the Greek page leaves it out.
    /// </summary>
    private static bool ShowTransactionDescription =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != GreekLanguageCode;

    /// <summary>The localized name of a transaction type; the API sends the enum name.</summary>
    private static string TransactionTypeLabel(string type)
    {
        if (!Enum.TryParse<BillingTransactionType>(type, ignoreCase: true, out var transactionType))
            return type;

        return transactionType switch
        {
            BillingTransactionType.Purchase => BillingRes.TxType_Purchase,
            BillingTransactionType.Upgrade => BillingRes.TxType_Upgrade,
            BillingTransactionType.Downgrade => BillingRes.TxType_Downgrade,
            BillingTransactionType.Renewal => BillingRes.TxType_Renewal,
            BillingTransactionType.Refund => BillingRes.TxType_Refund,
            BillingTransactionType.FreePlanAssignment => BillingRes.TxType_FreePlanAssignment,
            BillingTransactionType.PlanSwitch => BillingRes.TxType_PlanSwitch,
            BillingTransactionType.Expired => BillingRes.TxType_Expired,
            _ => type
        };
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to load billing overview.")]
    private static partial void LogBillingLoadFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failed to cancel subscription.")]
    private static partial void LogCancelSubscriptionFailed(ILogger logger, Exception exception);
}
