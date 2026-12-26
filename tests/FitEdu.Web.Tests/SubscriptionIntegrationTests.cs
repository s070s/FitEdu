using System.Net;
using System.Net.Http.Json;
using FitEdu.Domain.Enums;
using FitEdu.Application.DTOs;
using FitEdu.Shared.Resources.Messages;
using FitEdu.Web.Consumers;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

public class SubscriptionIntegrationTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public SubscriptionIntegrationTests(CustomWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task GetPlans_Anonymous_Returns200()
    {
        var client = _factory.CreateClient();

        (await client.GetAsync("/api/subscriptions/plans")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SubscriptionConsumer_PassesTheLanguage_AndGetsTheSeededPlanDescriptionsInIt()
    {
        // Real chain: SubscriptionPlanSeeder (run at host start) -> service -> api/subscriptions/plans?lang=
        // -> the consumer the Pricing page uses.
        var consumer = new SubscriptionConsumer(_factory.CreateClient(), ConsumerTests.TokenProvider());

        var greek = await consumer.GetPlansAsync("el");
        var english = await consumer.GetPlansAsync("en");

        greek.Count.ShouldBe(3);
        greek.Single(plan => plan.Tier == SubscriptionTier.Free).Description.ShouldStartWith("Ξεκίνα δωρεάν");
        english.Single(plan => plan.Tier == SubscriptionTier.Free).Description.ShouldStartWith("Start free");
        greek.Select(plan => plan.Price).ShouldBe(english.Select(plan => plan.Price));
    }

    [Fact]
    public async Task GetStatus_Anonymous_Returns401()
    {
        var client = _factory.CreateClient();

        (await client.GetAsync("/api/subscriptions/status")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetStatus_FreshUser_ReturnsFreeTier()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.GetAsync("/api/subscriptions/status");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var status = await response.Content.ReadFromJsonAsync<UserSubscriptionStatusDto>();
        status!.Tier.ShouldBe(SubscriptionTier.Free);
    }

    [Fact]
    public async Task Checkout_UnknownPlan_Returns400()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.PostAsJsonAsync("/api/subscriptions/checkout", new CreateCheckoutRequest(Guid.NewGuid()));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Cancel_FreeUser_Returns400()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        var response = await client.PostAsync("/api/subscriptions/cancel", content: null);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task BuyThenCancelTwice_TheConsumerCarriesTheAnswersAndTheReasons()
    {
        // The test host is Development, where the mock payment assigns the plan at once.
        var client = await _factory.CreateAuthenticatedClientAsync("Student");
        var consumer = new SubscriptionConsumer(client, ConsumerTests.TokenProvider(client.DefaultRequestHeaders.Authorization!.Parameter));
        var pro = (await consumer.GetPlansAsync()).Single(plan => plan.Tier == SubscriptionTier.Pro);

        var unknownPlan = await consumer.CheckoutAsync(Guid.NewGuid());
        var tooEarly = await consumer.CancelAsync();
        var bought = await consumer.CheckoutAsync(pro.Id);
        var cancelled = await consumer.CancelAsync();
        var again = await consumer.CancelAsync();

        unknownPlan.Outcome.Detail.ShouldBe(ErrorMessagesRes.PlanNotAvailable);
        tooEarly.Outcome.Detail.ShouldBe(ErrorMessagesRes.AlreadyOnFreePlan);
        bought.Saved!.Status.ShouldBe("complete");
        cancelled.Saved!.Message.ShouldContain("Pro");
        again.Outcome.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var status = await consumer.GetStatusAsync();
        status!.Tier.ShouldBe(SubscriptionTier.Pro);
        status.CancelledAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task ImpersonatingAdmin_CannotBuyOrCancel()
    {
        var (client, _) = await _factory.CreateImpersonatingClientAsync();

        (await client.PostAsJsonAsync("/api/subscriptions/checkout", new CreateCheckoutRequest(Guid.NewGuid()))).StatusCode
            .ShouldBe(HttpStatusCode.Forbidden);
        (await client.PostAsync("/api/subscriptions/cancel", content: null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await client.GetAsync("/api/subscriptions/billing")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Billing_Authenticated_Returns200()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("Student");

        (await client.GetAsync("/api/subscriptions/billing")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Webhook_NoSigningSecretConfigured_FailsClosed()
    {
        // SEC-4: CustomWebAppFactory never sets Payment__WebhookSecret, so this exercises the
        // "secret unconfigured" branch — it must reject, not silently ack with 200.
        var client = _factory.CreateClient();

        var response = await client.PostAsync(
            "/api/subscriptions/webhook",
            JsonContent.Create(new { type = "checkout.session.completed" }));

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }
}
