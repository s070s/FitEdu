using System.Globalization;
using System.Net;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;
using FitEdu.TestSupport;
using FitEdu.Web.Consumers;
using FitEdu.Web.Pages;
using FitEdu.Web.Shared.Components.Data;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// bUnit tests for the pricing page: the plans are asked for in the reader's language, prices are
/// euros in the reader's number format, and each card lists its own course access line.
/// </summary>
public class PricingPageTests : BunitContext
{
    // The tests switch culture; Dispose puts the runner's cultures back.
    private readonly CultureScope _cultureScope = new();

    private readonly ISubscriptionConsumer _subscriptionConsumer = Substitute.For<ISubscriptionConsumer>();

    public PricingPageTests()
    {
        Services.AddSingleton(_subscriptionConsumer);
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        AddAuthorization();

        _subscriptionConsumer.GetPlansAsync(Arg.Any<string>()).Returns(
        [
            Plan("Free", 0m, SubscriptionTier.Free, maxCourses: 1, assessments: false, certificates: false, prioritySupport: false),
            Plan("Plus", 9.99m, SubscriptionTier.Plus, maxCourses: 10, assessments: true, certificates: false, prioritySupport: false),
            Plan("Pro", 19.99m, SubscriptionTier.Pro, maxCourses: int.MaxValue, assessments: true, certificates: true, prioritySupport: true)
        ]);
    }

    private static SubscriptionPlanDto Plan(
        string name, decimal price, SubscriptionTier tier, int maxCourses, bool assessments, bool certificates, bool prioritySupport) =>
        new(Guid.NewGuid(), name, $"{name} description", price, nameof(BillingPeriod.Monthly), tier,
            new PlanFeaturesDto
            {
                MaxCourses = maxCourses,
                AssessmentAccess = assessments,
                CertificateAccess = certificates,
                PrioritySupport = prioritySupport
            },
            IsActive: true);

    private static void UseCulture(string name)
    {
        CultureInfo.CurrentCulture = new CultureInfo(name);
        CultureInfo.CurrentUICulture = new CultureInfo(name);
    }

    [Fact]
    public void GreekReader_AsksForGreekPlansAndSeesGreekEuroPrices()
    {
        UseCulture("el-GR");

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.FindAll(".plan-card").Count.ShouldBe(3));
        _subscriptionConsumer.Received().GetPlansAsync("el");
        var prices = page.FindAll(".price-amount").Select(price => price.TextContent.Replace(' ', ' ')).ToList();
        prices.ShouldContain("9,99 €");
        page.Markup.ShouldContain(PricingRes.PeriodMonthly);
    }

    [Fact]
    public void EnglishReader_SeesEuroNotPounds()
    {
        UseCulture("en-GB");

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.FindAll(".price-amount").Select(price => price.TextContent).ShouldContain("€19.99"));
        _subscriptionConsumer.Received().GetPlansAsync("en");
        page.Markup.ShouldNotContain("£");
    }

    [Fact]
    public void EachCard_ListsItsOwnCourseAccessAndTheSharedRows()
    {
        UseCulture("en-GB");

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.FindAll(".plan-card").Count.ShouldBe(3));
        var firstRows = page.FindAll(".plan-card .plan-features")
            .Select(list => list.QuerySelector(".feature-item")!.TextContent.Trim())
            .ToList();
        firstRows.ShouldBe([PricingRes.FeatureCoursesFree, PricingRes.FeatureCoursesPlus, PricingRes.FeatureCoursesPro]);
        page.FindAll(".plan-features").ShouldAllBe(list =>
            list.TextContent.Contains(PricingRes.FeatureExerciseLibrary) && list.TextContent.Contains(PricingRes.FeatureLiveClasses));
    }

    [Theory]
    [InlineData("en-GB")]
    [InlineData("el-GR")]
    public void FreeCard_NamesItsSingleCourseInTheSingular(string cultureName)
    {
        UseCulture(cultureName);

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.FindAll(".plan-card").Count.ShouldBe(3));
        var limitRows = page.FindAll(".plan-card .plan-features")
            .Select(list => list.QuerySelectorAll(".feature-item")[1].TextContent.Trim())
            .ToList();
        limitRows.ShouldBe([
            PricingRes.OneCourseAtATime,
            PricingRes.UpToCoursesFormat.Replace("{0}", "10", StringComparison.Ordinal),
            PricingRes.UnlimitedCourses]);
    }

    [Fact]
    public void FreeCard_ShowsAZeroPriceInsteadOfRepeatingItsName()
    {
        UseCulture("en-GB");

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.FindAll(".plan-card").Count.ShouldBe(3));
        var freeCard = page.FindAll(".plan-card").Single(card => card.QuerySelector(".plan-name")!.TextContent == "Free");
        freeCard.QuerySelector(".price-amount")!.TextContent.ShouldBe("€0.00");
        freeCard.QuerySelector(".price-period")!.TextContent.ShouldBe(PricingRes.PeriodForever);
    }

    [Fact]
    public void MissingFeature_IsCrossedOutWithHiddenNotIncludedText()
    {
        UseCulture("en-GB");

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.FindAll(".plan-card").Count.ShouldBe(3));
        var freeCard = page.FindAll(".plan-card").Single(card => card.QuerySelector(".plan-name")!.TextContent == "Free");
        var disabledRows = freeCard.QuerySelectorAll(".feature-disabled");
        disabledRows.Length.ShouldBe(3);
        disabledRows.ShouldAllBe(row => row.QuerySelector(".visually-hidden")!.TextContent == PricingRes.FeatureNotIncluded);
    }

    [Fact]
    public void ProPlan_IsTheFeaturedCard()
    {
        UseCulture("en-GB");

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.Find(".plan-featured .plan-name").TextContent.ShouldBe("Pro"));
        page.Find(".plan-featured .plan-badge").TextContent.ShouldContain(PricingRes.MostPopular);
    }

    private static readonly UserSubscriptionStatusDto FreePlan =
        new(SubscriptionTier.Free, "Free", new DateTime(2026, 4, 1), null, true, null);

    private static UserSubscriptionStatusDto ProUntilMay(DateTime? cancelledAt = null) =>
        new(SubscriptionTier.Pro, "Pro", new DateTime(2026, 4, 1), new DateTime(2026, 5, 1, 9, 0, 0, DateTimeKind.Utc), true, null, cancelledAt);

    private IRenderedComponent<Pricing> RenderSignedIn(params Claim[] claims)
    {
        UseCulture("en-GB");
        AddAuthorization().SetAuthorized("maria@test.com").SetClaims(claims);
        var page = Render<Pricing>();
        page.WaitForAssertion(() => page.FindAll(".plan-card").Count.ShouldBe(3));
        return page;
    }

    [Theory]
    [InlineData("Payments aren't available yet.", "Payments aren't available yet.")]
    [InlineData(null, null)]
    public void Checkout_Refused_ShowsTheReasonAndKeepsThePlans(string? detail, string? expected)
    {
        _subscriptionConsumer.CheckoutAsync(Arg.Any<Guid>()).Returns(
            new ApiSaveResult<CheckoutSessionDto>(ApiActionResult.Refused(HttpStatusCode.ServiceUnavailable, detail)));
        _subscriptionConsumer.GetStatusAsync().Returns(FreePlan);
        var page = RenderSignedIn();

        page.Find(".btn-select, .btn-upgrade").Click();

        page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.ShouldContain(expected ?? PricingRes.CheckoutFailed));
        page.FindAll(".plan-card").Count.ShouldBe(3);
    }

    [Fact]
    public void Cancelled_ShowsTheEndDateAndNoSecondCancel()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay(cancelledAt: new DateTime(2026, 4, 10)));

        var page = RenderSignedIn();

        page.Find(".current-plan-banner").TextContent.ShouldContain("01/05/2026");
        page.FindAll(".btn-downgrade").ShouldBeEmpty();
    }

    [Fact]
    public void Cancelled_CanRenewTheSamePlanWithoutASecondQuestion()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay(cancelledAt: new DateTime(2026, 4, 10)));
        _subscriptionConsumer.CheckoutAsync(Arg.Any<Guid>()).Returns(
            new ApiSaveResult<CheckoutSessionDto>(ApiActionResult.Success,
                new CheckoutSessionDto("cs_test_1", "/subscription/success", "complete")));
        var page = RenderSignedIn();

        page.Find(".plan-current .btn-renew").Click();

        _subscriptionConsumer.Received(1).CheckoutAsync(Arg.Any<Guid>());
        page.FindAll(".btn-current").ShouldBeEmpty();
        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/subscription/success");
    }

    [Fact]
    public void RunningPlan_OffersNoRenewal()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay());

        var page = RenderSignedIn();

        page.FindAll(".btn-renew").ShouldBeEmpty();
        page.FindAll(".btn-current").Count.ShouldBe(1);
    }

    [Fact]
    public void Impersonating_ACancelledPlan_OffersNoRenewal()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay(cancelledAt: new DateTime(2026, 4, 10)));

        var page = RenderSignedIn(new Claim(UserClaimsBuilder.ImpersonatedByClaim, "admin-1"));

        page.FindAll(".btn-renew").ShouldBeEmpty();
    }

    [Fact]
    public void PaidPlan_OffersTheWayBackToFree()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay());

        RenderSignedIn().FindAll(".btn-downgrade").Count.ShouldBe(1);
    }

    [Fact]
    public void Impersonating_OffersNoPurchaseOrCancel()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay());

        var page = RenderSignedIn(new Claim(UserClaimsBuilder.ImpersonatedByClaim, "admin-1"));

        page.FindAll(".plan-card button").ShouldAllBe(button => button.HasAttribute("disabled"));
    }

    [Fact]
    public void PlansCannotBeLoaded_SaysSo()
    {
        UseCulture("en-GB");
        _subscriptionConsumer.GetPlansAsync(Arg.Any<string>()).Returns([]);

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.ShouldBe(PricingRes.FailedToLoadPlans));
        page.FindAll(".btn-retry").Count.ShouldBe(1);
    }

    [Fact]
    public void LowerPaidPlan_AsksBeforeItEndsTheRunningOne()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay());
        var page = RenderSignedIn();

        page.Find(".btn-select").Click();

        _subscriptionConsumer.DidNotReceive().CheckoutAsync(Arg.Any<Guid>());
        page.Find("[role=dialog]").TextContent.ShouldContain("Your Pro plan ends now and the Plus plan starts.");
    }

    [Fact]
    public void LowerPaidPlan_Confirmed_BuysIt()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay());
        _subscriptionConsumer.CheckoutAsync(Arg.Any<Guid>()).Returns(
            new ApiSaveResult<CheckoutSessionDto>(ApiActionResult.Success,
                new CheckoutSessionDto("cs_test_1", "/subscription/success", "complete")));
        var page = RenderSignedIn();
        page.Find(".btn-select").Click();

        page.Find("[role=dialog] .btn-warning").Click();

        _subscriptionConsumer.Received(1).CheckoutAsync(Arg.Any<Guid>());
        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/subscription/success");
    }

    [Fact]
    public void HigherPaidPlan_AlsoAsksBeforeItEndsTheRunningOne()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(
            new UserSubscriptionStatusDto(SubscriptionTier.Plus, "Plus", new DateTime(2026, 4, 1),
                new DateTime(2026, 5, 1, 9, 0, 0, DateTimeKind.Utc), true, null));
        var page = RenderSignedIn();

        page.Find(".btn-upgrade").Click();

        _subscriptionConsumer.DidNotReceive().CheckoutAsync(Arg.Any<Guid>());
        page.Find("[role=dialog]").TextContent.ShouldContain("Your Plus plan ends now and the Pro plan starts.");
    }

    [Fact]
    public void ASecondConfirm_BuysOnceAndLeavesTheDialogOpen()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay());
        _subscriptionConsumer.CheckoutAsync(Arg.Any<Guid>())
            .Returns(new TaskCompletionSource<ApiSaveResult<CheckoutSessionDto>>().Task);
        var page = RenderSignedIn();
        page.Find(".btn-select").Click();
        var confirm = page.FindComponent<ConfirmModal>().Instance.OnConfirm;

        page.InvokeAsync(() => { _ = confirm.InvokeAsync(); });
        page.InvokeAsync(() => { _ = confirm.InvokeAsync(); });

        _subscriptionConsumer.Received(1).CheckoutAsync(Arg.Any<Guid>());
        page.FindAll("[role=dialog]").Count.ShouldBe(1);
    }

    [Fact]
    public void Checkout_Refused_MovesTheFocusToTheReason()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(FreePlan);
        _subscriptionConsumer.CheckoutAsync(Arg.Any<Guid>()).Returns(
            new ApiSaveResult<CheckoutSessionDto>(ApiActionResult.Refused(HttpStatusCode.ServiceUnavailable, null)));
        var page = RenderSignedIn();

        page.Find(".btn-upgrade").Click();

        page.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke());
    }

    [Fact]
    public void ASecondCancel_IsNotSent()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(ProUntilMay());
        _subscriptionConsumer.CancelAsync()
            .Returns(new TaskCompletionSource<ApiSaveResult<CancelSubscriptionResultDto>>().Task);
        var page = RenderSignedIn();
        page.Find(".btn-downgrade").Click();
        var confirm = page.FindComponents<ConfirmModal>().Single(modal => modal.Instance.IsVisible).Instance.OnConfirm;

        page.InvokeAsync(() => { _ = confirm.InvokeAsync(); });
        page.InvokeAsync(() => { _ = confirm.InvokeAsync(); });

        _subscriptionConsumer.Received(1).CancelAsync();
    }

    [Fact]
    public void UnknownCurrentPlan_OffersNoPurchaseAndTriesAgain()
    {
        var page = RenderSignedIn(); // the status call answers null
        page.Find("[role=alert]").TextContent.ShouldContain(PricingRes.FailedToLoadStatus);
        page.FindAll(".plan-card button").ShouldBeEmpty();
        _subscriptionConsumer.GetStatusAsync().Returns(FreePlan);

        page.Find(".btn-retry").Click();

        page.WaitForAssertion(() => page.FindAll(".btn-upgrade").Count.ShouldBe(2));
    }

    [Fact]
    public void AnonymousVisitor_IsNotAskedForAStatus()
    {
        UseCulture("en-GB");

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.FindAll(".plan-card").Count.ShouldBe(3));
        _subscriptionConsumer.DidNotReceive().GetStatusAsync();
    }

    [Fact]
    public void EachPlanButton_IsDescribedByItsPlanName()
    {
        UseCulture("en-GB");

        var page = Render<Pricing>();

        page.WaitForAssertion(() => page.FindAll(".plan-card").Count.ShouldBe(3));
        foreach (var card in page.FindAll(".plan-card"))
        {
            card.QuerySelector("button")!.GetAttribute("aria-describedby").ShouldBe(card.QuerySelector(".plan-name")!.Id);
        }
    }

    protected override void Dispose(bool disposing)
    {
        _cultureScope.Dispose();
        base.Dispose(disposing);
    }
}
