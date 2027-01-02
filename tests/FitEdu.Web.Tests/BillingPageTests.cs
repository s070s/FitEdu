using System.Globalization;
using System.Net;
using System.Security.Claims;
using Bunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Entities;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;
using FitEdu.Shared.Resources.Messages;
using FitEdu.TestSupport;
using FitEdu.Web.Consumers;
using FitEdu.Web.Pages;
using FitEdu.Web.Shared.Components.Data;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// bUnit tests for the billing page's transaction list: the server writes each description in
/// English, so only the English page shows it; the type chip carries the meaning in Greek.
/// </summary>
public class BillingPageTests : BunitContext
{
    private const string EnglishDescription = "Upgraded from Plus to Pro";

    private readonly ISubscriptionConsumer _subscriptionConsumer = Substitute.For<ISubscriptionConsumer>();

    // Each test switches the thread culture, so the originals are put back after it.
    private readonly CultureScope _cultureScope = new();

    public BillingPageTests()
    {
        Services.AddSingleton(_subscriptionConsumer);
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        AddAuthorization();

        var upgrade = new BillingTransactionDto(Guid.NewGuid(), "Pro", SubscriptionTier.Pro, 19.99m, "eur",
            nameof(BillingTransactionType.Upgrade), EnglishDescription, StripeSessionId: null, DateTime.UtcNow);
        var overview = new BillingOverviewDto
        {
            CurrentSubscription = new UserSubscriptionStatusDto(SubscriptionTier.Pro, "Pro", DateTime.UtcNow, null, true, null),
            Transactions = new PagedResult<BillingTransactionDto>([upgrade], 1, 1, 10)
        };
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(overview);
    }

    private static void UseCulture(string name)
    {
        CultureInfo.CurrentCulture = new CultureInfo(name);
        CultureInfo.CurrentUICulture = new CultureInfo(name);
    }

    protected override void Dispose(bool disposing)
    {
        _cultureScope.Dispose();
        base.Dispose(disposing);
    }

    [Fact]
    public void EnglishReader_SeesTheTransactionDescription()
    {
        UseCulture("en");

        var page = Render<Billing>();

        page.WaitForAssertion(() => page.FindAll(".tx-type").Count.ShouldBe(1));
        page.Find(".tx-description").TextContent.ShouldBe(EnglishDescription);
    }

    [Fact]
    public void GreekReader_SeesTheTypeChipWithoutTheEnglishDescription()
    {
        UseCulture("el-GR");

        var page = Render<Billing>();

        page.WaitForAssertion(() => page.FindAll(".tx-type").Count.ShouldBe(1));
        page.Find(".tx-type").TextContent.ShouldBe("Αναβάθμιση");
        page.FindAll(".tx-description").ShouldBeEmpty();
        page.Markup.ShouldNotContain(EnglishDescription);
    }

    private void ReturnsAPlan(DateTime? cancelledAt)
    {
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(new BillingOverviewDto
            {
                CurrentSubscription = new UserSubscriptionStatusDto(SubscriptionTier.Pro, "Pro", new DateTime(2026, 4, 1),
                    new DateTime(2026, 5, 1, 9, 0, 0, DateTimeKind.Utc), true, null, cancelledAt)
            });
    }

    [Fact]
    public void LoadFails_SaysSoAndTriesAgain()
    {
        UseCulture("en-GB");
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns((BillingOverviewDto?)null);
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.ShouldBe(ErrorMessagesRes.FailedToLoadBilling));
        ReturnsAPlan(cancelledAt: null);

        page.Find("button.btn-secondary").Click();

        page.WaitForAssertion(() => page.FindAll(".current-plan-card").Count.ShouldBe(1));
    }

    [Fact]
    public void Cancel_ShowsTheApisWordsThenTheEndDateWithoutASecondCancel()
    {
        UseCulture("en-GB");
        ReturnsAPlan(cancelledAt: null);
        _subscriptionConsumer.CancelAsync().Returns(new ApiSaveResult<CancelSubscriptionResultDto>(
            ApiActionResult.Success, new CancelSubscriptionResultDto(true, "Your Pro plan has been cancelled.")));
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find(".btn-cancel-plan"));
        page.Find(".btn-cancel-plan").Click();
        ReturnsAPlan(cancelledAt: new DateTime(2026, 4, 10));

        page.Find(".btn-warning").Click();

        page.WaitForAssertion(() => page.Find(".cancel-msg[role=status]").TextContent.ShouldContain("has been cancelled"));
        page.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke()); // the button that had the focus is gone
        page.Find(".plan-dates").TextContent.ShouldContain(BillingRes.AccessUntil);
        page.FindAll(".btn-cancel-plan").ShouldBeEmpty();
    }

    [Fact]
    public void Cancel_Refused_ShowsTheReason()
    {
        UseCulture("en-GB");
        ReturnsAPlan(cancelledAt: null);
        _subscriptionConsumer.CancelAsync().Returns(new ApiSaveResult<CancelSubscriptionResultDto>(
            ApiActionResult.Refused(HttpStatusCode.Conflict, ErrorMessagesRes.SubscriptionJustChanged)));
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find(".btn-cancel-plan"));
        page.Find(".btn-cancel-plan").Click();

        page.Find(".btn-warning").Click();

        page.WaitForAssertion(() => page.Find(".cancel-msg[role=alert]").TextContent.ShouldContain(ErrorMessagesRes.SubscriptionJustChanged));
        page.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke());
    }

    [Fact]
    public void ExpiringPlan_SaysWhenAccessEndsAndPromisesNoRenewal()
    {
        UseCulture("en-GB");
        ReturnsAPlan(cancelledAt: null);

        var page = Render<Billing>();

        page.WaitForAssertion(() => page.Find(".plan-dates").TextContent.ShouldContain(BillingRes.AccessUntil));
        page.Find(".plan-dates").TextContent.ShouldNotContain("renewal", Case.Insensitive);
    }

    [Fact]
    public void Cancel_ThenTheReloadFails_KeepsThePlanAndTheMessage()
    {
        UseCulture("en-GB");
        ReturnsAPlan(cancelledAt: null);
        _subscriptionConsumer.CancelAsync().Returns(new ApiSaveResult<CancelSubscriptionResultDto>(
            ApiActionResult.Success, new CancelSubscriptionResultDto(true, "Your Pro plan has been cancelled.")));
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find(".btn-cancel-plan"));
        page.Find(".btn-cancel-plan").Click();
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns((BillingOverviewDto?)null);

        page.Find(".btn-warning").Click();

        page.WaitForAssertion(() => page.Find(".cancel-msg[role=status]").TextContent.ShouldContain("has been cancelled"));
        page.Markup.ShouldContain(ErrorMessagesRes.FailedToLoadBilling);
        page.FindAll(".current-plan-card").Count.ShouldBe(1);
    }

    [Fact]
    public void Sorting_KeepsTheTableWhileTheNewRowsLoad()
    {
        UseCulture("en-GB");
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find("th[tabindex]"));
        var pending = new TaskCompletionSource<BillingOverviewDto?>();
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(pending.Task);

        page.Find("th[tabindex]").Click();

        page.FindAll(".transactions-table").Count.ShouldBe(1);
    }

    [Fact]
    public void ALateAnswer_DoesNotReplaceANewerOne()
    {
        UseCulture("en-GB");
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find("th[tabindex]"));
        var older = new TaskCompletionSource<BillingOverviewDto?>();
        var newer = new TaskCompletionSource<BillingOverviewDto?>();
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(older.Task, newer.Task);
        page.Find("th[tabindex]").Click();
        page.Find("th[tabindex]").Click();

        newer.SetResult(new BillingOverviewDto());
        older.SetResult(null);

        page.WaitForAssertion(() => page.Markup.ShouldContain(BillingRes.NoTransactions));
        page.Markup.ShouldNotContain(ErrorMessagesRes.FailedToLoadBilling);
    }

    [Fact]
    public void ShortReference_IsShownWhole()
    {
        UseCulture("en-GB");
        var purchase = new BillingTransactionDto(Guid.NewGuid(), "Pro", SubscriptionTier.Pro, 19.99m, "eur",
            nameof(BillingTransactionType.Purchase), EnglishDescription, StripeSessionId: "cs_test_1", DateTime.UtcNow);
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(new BillingOverviewDto { Transactions = new PagedResult<BillingTransactionDto>([purchase], 1, 1, 10) });

        var page = Render<Billing>();

        page.WaitForAssertion(() => page.Find(".tx-ref code").TextContent.ShouldBe("cs_test_1"));
    }

    private void ReturnsPages(int page, Task<BillingOverviewDto?>? next = null)
    {
        var shown = new BillingOverviewDto
        {
            Transactions = new PagedResult<BillingTransactionDto>([], 50, page, 10, "createdat", "desc")
        };
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(Task.FromResult<BillingOverviewDto?>(shown), next ?? Task.FromResult<BillingOverviewDto?>(shown));
    }

    [Fact]
    public void Paging_WaitsForTheRowsThatAreLoading()
    {
        UseCulture("en-GB");
        ReturnsPages(page: 2, next: new TaskCompletionSource<BillingOverviewDto?>().Task);
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find("th[tabindex]"));
        page.Find("th[tabindex]").Click(); // still loading from here on
        _subscriptionConsumer.ClearReceivedCalls();
        var toolbar = page.FindComponent<AdminPaginationToolbar>().Instance;

        page.InvokeAsync(() => { _ = toolbar.OnNextPage.InvokeAsync(); });
        page.InvokeAsync(() => { _ = toolbar.OnPreviousPage.InvokeAsync(); });

        _subscriptionConsumer.DidNotReceive()
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public void AFailedSort_SaysSoByTheTableAndKeepsTheShownOrder()
    {
        UseCulture("en-GB");
        var purchase = new BillingTransactionDto(Guid.NewGuid(), "Pro", SubscriptionTier.Pro, 19.99m, "eur",
            nameof(BillingTransactionType.Purchase), EnglishDescription, StripeSessionId: null, DateTime.UtcNow);
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns(new BillingOverviewDto
            {
                Transactions = new PagedResult<BillingTransactionDto>([purchase], 1, 1, 10, "createdat", "desc")
            });
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find("th[tabindex]"));
        _subscriptionConsumer
            .GetBillingOverviewAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>())
            .Returns((BillingOverviewDto?)null);

        page.FindAll("th[tabindex]")[2].Click(); // amount

        var history = page.Find("[aria-labelledby=billing-history]");
        history.QuerySelector("[role=alert]")!.TextContent.ShouldBe(ErrorMessagesRes.FailedToLoadBilling);
        page.FindAll("th[tabindex]")[0].GetAttribute("aria-sort").ShouldBe("descending");
        page.FindAll("th[tabindex]")[2].GetAttribute("aria-sort").ShouldBe("none");
    }

    [Fact]
    public void ASecondCancel_IsNotSent()
    {
        UseCulture("en-GB");
        ReturnsAPlan(cancelledAt: null);
        _subscriptionConsumer.CancelAsync()
            .Returns(new TaskCompletionSource<ApiSaveResult<CancelSubscriptionResultDto>>().Task);
        var page = Render<Billing>();
        page.WaitForAssertion(() => page.Find(".btn-cancel-plan"));
        page.Find(".btn-cancel-plan").Click();
        var confirm = page.FindComponent<ConfirmModal>().Instance.OnConfirm;

        page.InvokeAsync(() => { _ = confirm.InvokeAsync(); });
        page.InvokeAsync(() => { _ = confirm.InvokeAsync(); });

        _subscriptionConsumer.Received(1).CancelAsync();
    }

    [Fact]
    public void Impersonating_OffersNoCancel()
    {
        UseCulture("en-GB");
        ReturnsAPlan(cancelledAt: null);
        AddAuthorization().SetAuthorized("maria@test.com").SetClaims(new Claim(UserClaimsBuilder.ImpersonatedByClaim, "admin-1"));

        var page = Render<Billing>();

        page.WaitForAssertion(() => page.FindAll(".current-plan-card").Count.ShouldBe(1));
        page.FindAll(".btn-cancel-plan").ShouldBeEmpty();
    }
}
