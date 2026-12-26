using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using FitEdu.Application.Common;
using FitEdu.Application.DTOs;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Web.Extensions;
using FitEdu.Web.Startup;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;


namespace FitEdu.Web.Controllers;

/// <summary>
/// Subscription management endpoints.
/// Plans listing is public; status and checkout require authentication.
/// </summary>
[ApiController]
[Route("api/subscriptions")]
[Authorize]
[Tags("Subscriptions")]
[Produces("application/json", "application/problem+json")]
[ProducesResponseType(StatusCodes.Status400BadRequest)]
public partial class SubscriptionController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly ILogger<SubscriptionController> _logger;
    private readonly PaymentOptions _paymentOptions;
    private readonly TimeProvider _timeProvider;

    // Far above a Stripe event for a subscription; the endpoint is open to anyone, so a body has to have a limit.
    private const int MaxWebhookBytes = 256 * 1024;

    private static readonly TimeSpan MaxWebhookAge = TimeSpan.FromMinutes(5);

    public SubscriptionController(
        ISubscriptionService subscriptionService,
        ILogger<SubscriptionController> logger,
        IOptions<PaymentOptions> paymentOptions,
        TimeProvider timeProvider)
    {
        _subscriptionService = subscriptionService;
        _logger = logger;
        _paymentOptions = paymentOptions.Value;
        _timeProvider = timeProvider;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("User ID not found in claims");

    /// <summary>
    /// Get all active subscription plans with features.
    /// Public endpoint for pricing page.
    /// </summary>
    [HttpGet("plans")]
    [AllowAnonymous]
    [EnableRateLimiting(PublicRateLimit.PolicyName)]
    public async Task<ActionResult<List<SubscriptionPlanDto>>> GetPlans(
        [FromQuery] string lang = "en", CancellationToken cancellationToken = default)
    {
        var plans = await _subscriptionService.GetPlansAsync(lang, cancellationToken);
        return Ok(plans);
    }

    /// <summary>
    /// Get current user's subscription status.
    /// </summary>
    [HttpGet("status")]
    public async Task<ActionResult<UserSubscriptionStatusDto>> GetStatus(CancellationToken cancellationToken)
    {
        var status = await _subscriptionService.GetUserStatusAsync(UserId, cancellationToken);
        return Ok(status);
    }

    /// <summary>
    /// Buy a plan. No payment provider is connected, so this answers 503; only the Development mock
    /// (Payment:MockEnabled) assigns the plan, at once and without a charge.
    /// </summary>
    [HttpPost("checkout")]
    [EnableRateLimiting("sensitive")]
    [NotWhileImpersonating]
    public async Task<ActionResult<CheckoutSessionDto>> CreateCheckout(
        [FromBody] CreateCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.CreateCheckoutSessionAsync(UserId, request.PlanId, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Stripe webhook handler.
    /// Verifies the HMAC-SHA256 signature from the Stripe-Signature header before processing.
    /// Fails closed (SEC-4) when Payment:WebhookSecret is not configured — this endpoint is
    /// [AllowAnonymous], so skipping verification would let anyone POST a "verified" 200 ack;
    /// harmless today only because event dispatch below is not yet implemented. The body is read last and only
    /// up to a limit (413 beyond it).
    /// </summary>
    [HttpPost("webhook")]
    [AllowAnonymous]
    [Consumes("application/json")]
    public async Task<IActionResult> HandleWebhook(CancellationToken cancellationToken)
    {
        var webhookSecret = _paymentOptions.WebhookSecret;
        if (string.IsNullOrWhiteSpace(webhookSecret))
        {
            LogWebhookSecretMissing(_logger);
            return Problem(
                detail: "Webhook signing secret is not configured.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var signatureHeader = Request.Headers["Stripe-Signature"].ToString();
        if (string.IsNullOrEmpty(signatureHeader))
        {
            LogWebhookSignatureHeaderMissing(_logger);
            return Problem(detail: "Missing Stripe-Signature header.", statusCode: StatusCodes.Status400BadRequest);
        }

        var rawBody = await ReadWebhookBodyAsync(cancellationToken);
        if (rawBody is null)
        {
            LogWebhookTooLarge(_logger);
            return Problem(detail: "Webhook body is too large.", statusCode: StatusCodes.Status413PayloadTooLarge);
        }

        if (!VerifyStripeSignature(rawBody, signatureHeader, webhookSecret, out var timestamp))
        {
            LogWebhookSignatureInvalid(_logger);
            return Problem(detail: "Invalid webhook signature.", statusCode: StatusCodes.Status400BadRequest);
        }

        // Reject replayed events
        var eventAge = _timeProvider.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(timestamp);
        if (eventAge > MaxWebhookAge)
        {
            LogWebhookEventTooOld(_logger, eventAge.TotalMinutes);
            return Problem(detail: "Webhook event timestamp is too old.", statusCode: StatusCodes.Status400BadRequest);
        }

        // NOTE: signature verification is implemented,
        // but event dispatch is not. Until it is, a real Stripe payment would be verified here and
        // then NOT activate any plan. Implement before going live:
        //   checkout.session.completed        → assign the paid plan (as the mock checkout does)
        //   customer.subscription.updated     → update tier
        //   customer.subscription.deleted     → revert to Free
        LogWebhookVerified(_logger);
        return Ok(new StripeWebhookAckDto(true));
    }

    // The whole body, or null when it is longer than the limit.
    private async Task<byte[]?> ReadWebhookBodyAsync(CancellationToken cancellationToken)
    {
        if (Request.ContentLength > MaxWebhookBytes)
            return null;

        // One byte more than allowed, so a longer body of unknown length shows itself.
        var buffer = new byte[(int)(Request.ContentLength ?? MaxWebhookBytes) + 1];
        var length = await Request.Body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken);
        return length > MaxWebhookBytes ? null : buffer[..length];
    }

    // Implements Stripe's HMAC-SHA256 signature scheme:
    // https://stripe.com/docs/webhooks/signatures
    private static bool VerifyStripeSignature(byte[] rawBody, string signatureHeader, string secret, out long timestamp)
    {
        timestamp = 0;

        // Header format: "t=<unix_ts>,v1=<hex_sig>[,v1=<hex_sig>...]"
        string? timestampStr = null;
        var v1Signatures = new List<string>();

        foreach (var part in signatureHeader.Split(','))
        {
            var kv = part.Split('=', 2);
            if (kv.Length != 2)
                continue;
            if (kv[0] == "t")
                timestampStr = kv[1];
            else if (kv[0] == "v1")
                v1Signatures.Add(kv[1]);
        }

        if (timestampStr is null || !long.TryParse(timestampStr, out timestamp) || v1Signatures.Count == 0)
            return false;

        byte[] signedPayload = [.. Encoding.UTF8.GetBytes($"{timestampStr}."), .. rawBody];
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var computed = Convert.ToHexString(hmac.ComputeHash(signedPayload)).ToLowerInvariant();

        return v1Signatures.Any(sig =>
            CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(sig)));
    }

    /// <summary>
    /// Cancel the current paid subscription. It runs on until the end of the paid period, then reverts to Free;
    /// a lifetime plan reverts at once.
    /// </summary>
    [HttpPost("cancel")]
    [EnableRateLimiting("sensitive")]
    [NotWhileImpersonating]
    public async Task<ActionResult<CancelSubscriptionResultDto>> CancelSubscription(CancellationToken cancellationToken)
    {
        var result = await _subscriptionService.CancelSubscriptionAsync(UserId, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Get billing overview: current plan + paged transaction history.
    /// </summary>
    [HttpGet("billing")]
    public async Task<ActionResult<BillingOverviewDto>> GetBillingOverview(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string sortBy = "createdat",
        [FromQuery] string sortDir = "desc",
        CancellationToken cancellationToken = default)
    {
        var overview = await _subscriptionService.GetBillingOverviewAsync(UserId, page, pageSize, sortBy, sortDir, cancellationToken);
        return Ok(overview);
    }

    // Source-generated log methods (LoggerMessage) avoid the CA1848/CA1873 analyzer warnings.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Stripe webhook received but Payment:WebhookSecret is not configured — rejecting.")]
    private static partial void LogWebhookSecretMissing(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stripe webhook received without Stripe-Signature header.")]
    private static partial void LogWebhookSignatureHeaderMissing(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stripe webhook body is over the size limit — rejecting.")]
    private static partial void LogWebhookTooLarge(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stripe webhook signature verification failed.")]
    private static partial void LogWebhookSignatureInvalid(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stripe webhook event is too old ({Age:F0} min) — possible replay attack.")]
    private static partial void LogWebhookEventTooOld(ILogger logger, double age);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stripe webhook verified. Event processing not yet implemented.")]
    private static partial void LogWebhookVerified(ILogger logger);
}
