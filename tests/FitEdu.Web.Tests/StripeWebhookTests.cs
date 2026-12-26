using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Shouldly;
using Xunit;

namespace FitEdu.Web.Tests;

/// <summary>The payment webhook with a signing secret set: only a fresh body signed with that secret is accepted.</summary>
public class StripeWebhookTests(StripeWebhookTests.Factory factory) : IClassFixture<StripeWebhookTests.Factory>
{
    private const string Secret = "whsec_test";
    private const string Body = """{"type":"checkout.session.completed"}""";

    public sealed class Factory : CustomWebAppFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Payment:WebhookSecret", Secret);
        }
    }

    private static long Seconds(int minutesAgo = 0) => DateTimeOffset.UtcNow.AddMinutes(-minutesAgo).ToUnixTimeSeconds();

    private static string Sign(long timestamp, string body, string secret = Secret) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{body}"))).ToLowerInvariant();

    private async Task<HttpStatusCode> PostAsync(string? signature, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/subscriptions/webhook")
        {
            Content = content ?? new StringContent(Body, Encoding.UTF8, "application/json")
        };
        if (signature is not null)
            request.Headers.TryAddWithoutValidation("Stripe-Signature", signature);
        return (await factory.CreateClient().SendAsync(request)).StatusCode;
    }

    [Fact]
    public async Task SignedNow_IsAccepted()
    {
        var now = Seconds();
        (await PostAsync($"t={now},v1={Sign(now, Body)}")).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OneOfSeveralSignaturesMatches_IsAccepted()
    {
        // Stripe sends two while a secret is being replaced.
        var now = Seconds();
        (await PostAsync($"t={now},v1={Sign(now, Body, "old-secret")},v1={Sign(now, Body)}")).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task WrongSecretOldEventOrChangedBody_IsRefused()
    {
        var now = Seconds();
        var old = Seconds(minutesAgo: 6);
        (await PostAsync($"t={now},v1={Sign(now, Body, "other")}")).ShouldBe(HttpStatusCode.BadRequest);
        (await PostAsync($"t={old},v1={Sign(old, Body)}")).ShouldBe(HttpStatusCode.BadRequest);
        (await PostAsync($"t={now},v1={Sign(now, Body + " ")}")).ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("nonsense")]
    [InlineData("t=soon,v1=abc")]
    [InlineData("t=1700000000")]
    [InlineData("v1=abc")]
    public async Task MissingOrMalformedHeader_IsRefused(string? signature) =>
        (await PostAsync(signature)).ShouldBe(HttpStatusCode.BadRequest);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HugeBody_IsRefusedAsTooLarge(bool lengthIsKnown)
    {
        var bytes = new byte[1024 * 1024];
        HttpContent content = lengthIsKnown ? new ByteArrayContent(bytes) : new StreamContent(new UnknownLengthStream(bytes));
        content.Headers.ContentType = new("application/json");

        (await PostAsync("t=1,v1=abc", content)).ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }

    private sealed class UnknownLengthStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
    }
}
