using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using FitEdu.Application.DTOs;
using FitEdu.Domain.Enums;
using FitEdu.Shared.Resources;
using FitEdu.Web.Consumers;
using FitEdu.Web.Pages;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>
/// bUnit tests for the page after a purchase: it confirms a paid plan only, and a failed load can be tried again.
/// </summary>
public class SubscriptionSuccessPageTests : BunitContext
{
    private readonly ISubscriptionConsumer _subscriptionConsumer = Substitute.For<ISubscriptionConsumer>();

    public SubscriptionSuccessPageTests()
    {
        Services.AddSingleton(_subscriptionConsumer);
        Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
    }

    private static UserSubscriptionStatusDto Status(SubscriptionTier tier, DateTime? expiresAt) =>
        new(tier, tier.ToString(), new DateTime(2026, 4, 1), expiresAt, true, null);

    [Fact]
    public void PaidPlan_IsConfirmedWithTheEndOfTheAccess()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(Status(SubscriptionTier.Pro, new DateTime(2026, 5, 1, 9, 0, 0, DateTimeKind.Utc)));

        var page = Render<SubscriptionSuccess>();

        page.WaitForAssertion(() => page.Find(".plan-details").TextContent.ShouldContain(BillingRes.AccessUntil));
    }

    [Fact]
    public void FreeMember_IsSentToThePlans()
    {
        _subscriptionConsumer.GetStatusAsync().Returns(Status(SubscriptionTier.Free, expiresAt: null));

        var page = Render<SubscriptionSuccess>();

        page.WaitForAssertion(() => Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/pricing"));
        page.FindAll(".plan-details").ShouldBeEmpty();
    }

    [Fact]
    public void LoadFails_HasAHeadingAndTriesAgain()
    {
        var page = Render<SubscriptionSuccess>(); // the status call answers null
        page.Find("h1").TextContent.ShouldBe(SubscriptionSuccessRes.UnableToLoad);
        _subscriptionConsumer.GetStatusAsync().Returns(Status(SubscriptionTier.Plus, expiresAt: null));

        page.Find(".btn-retry").Click();

        page.WaitForAssertion(() => page.FindAll(".plan-details").Count.ShouldBe(1));
    }
}
