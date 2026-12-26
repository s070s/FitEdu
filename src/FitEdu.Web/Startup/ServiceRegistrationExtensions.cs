using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OllamaSharp;
using FitEdu.Application.ApiInterfaces;
using FitEdu.Application.ApiServices;
using FitEdu.Application.Common;
using FitEdu.Infrastructure.ApiServices;
using FitEdu.Infrastructure.Configuration;
using FitEdu.Infrastructure.Data;
using FitEdu.Infrastructure.Seeding;
using FitEdu.Infrastructure.Services;
using FitEdu.Web.Consumers;
using FitEdu.Web.Hubs;
using FitEdu.Web.Interfaces;
using FitEdu.Web.OpenApi;
using FitEdu.Web.Services;

namespace FitEdu.Web.Startup;

/// <summary>
/// Application/infrastructure service registrations, typed HttpClient consumers, and
/// cross-cutting ASP.NET Core services (localization, SignalR, rate limiting, data protection,
/// Blazor SSR). Split out from authentication setup since none of this depends on it.
/// </summary>
public static class ServiceRegistrationExtensions
{
    /// <summary>Largest message the app's own hubs (chat, call, notifications) accept.</summary>
    public const int AppHubMessageLimitBytes = 32_000;

    /// <summary>
    /// Largest message the Blazor circuit hub accepts. The message that starts a circuit carries the
    /// prerendered page's persisted state, and Greek text grows about six-fold there (the JSON escapes
    /// each Greek letter as \uXXXX before the state is encrypted and base64-encoded): the Greek home
    /// page alone needs about 32 KB. A larger message closes the connection, so the page never turns
    /// interactive.
    /// </summary>
    public const int CircuitMessageLimitBytes = 128 * 1024;

    /// <summary>
    /// Greek as the site shows it: el-GR with a 24-hour clock ("21:00"), since the framework's Greek
    /// time pattern prints "9:00 μ.μ.", which Greek timetables do not use.
    /// </summary>
    public static CultureInfo CreateGreekCulture()
    {
        var greek = (CultureInfo)CultureInfo.GetCultureInfo("el-GR").Clone();
        greek.DateTimeFormat.ShortTimePattern = "HH:mm";
        greek.DateTimeFormat.LongTimePattern = "HH:mm:ss";
        return greek;
    }

    public static WebApplicationBuilder AddFitEduServices(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration;

        // --- HTML Sanitizer (XSS protection for rich-text content) ---
        builder.Services.AddSingleton<Ganss.Xss.IHtmlSanitizer>(_ => new Ganss.Xss.HtmlSanitizer());

        // --- API Services ---
        builder.Services.AddScoped<ITokenService, TokenService>();
        // One instance for the whole app (P05-18): it holds only singleton services (host environment, configuration,
        // a logger) and its constructor creates the uploads folder, which is not worth repeating on every request.
        builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
        // Email transport. SmtpEmailService (MailKit) is used whenever Email:Smtp:Host is configured —
        // point it at Papercut/Mailhog in Development or a real relay (SES/SendGrid SMTP/etc.) in prod.
        // With no SMTP host configured, Development falls back to StubEmailService (logs only); any other
        // environment fails fast so emails are never silently swallowed in production.
        // CFG-4: validate at startup so a typo'd SMTP port or timeout fails fast, not at the first email send.
        builder.Services.AddSingleton<IValidateOptions<EmailOptions>>(new EmailOptionsValidator(builder.Environment.IsDevelopment()));
        builder.Services.AddOptions<EmailOptions>()
            .Bind(config.GetSection(EmailOptions.SectionName))
            .ValidateOnStart();
        // CFG-5: bind the Payment section in one place (MockEnabled / WebhookSecret).
        builder.Services.Configure<PaymentOptions>(config.GetSection(PaymentOptions.SectionName));
        // The links in account emails start with App:BaseUrl; a bad value fails at startup, not at the first email.
        builder.Services.AddOptions<AppOptions>()
            .Bind(config.GetSection(AppOptions.SectionName))
            .Validate(o => o.HasValidBaseUrl,
                "App:BaseUrl must be an absolute http or https address without a query or fragment, for example https://fitedu.com.")
            .ValidateOnStart();
        if (!string.IsNullOrWhiteSpace(config["Email:Smtp:Host"]))
        {
            // P02-2: requests only queue an email (QueuedEmailService); EmailDispatcher sends it through
            // SmtpEmailService in the background, so a slow relay never holds up a sign-up or reset request.
            builder.Services.AddSingleton<EmailOutbox>();
            builder.Services.AddScoped<SmtpEmailService>();
            builder.Services.AddScoped<IEmailService, QueuedEmailService>();
            builder.Services.AddHostedService<EmailDispatcher>();
        }
        else if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddScoped<IEmailService, StubEmailService>();
        }
        else
        {
            throw new InvalidOperationException(
                "No email transport configured. Set Email:Smtp:Host (and credentials) for production.");
        }
        builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
        builder.Services.AddScoped<ICertificateService, CertificateService>();
        builder.Services.AddScoped<IBlogArticleService, BlogArticleService>();
        builder.Services.AddScoped<ITestimonialService, TestimonialService>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        // Depends on IAssistantRetrievalService, which is always resolvable (real or Disabled
        // impl) regardless of Assistant:Enabled — see the Disabled branch below.
        builder.Services.AddScoped<ISiteSearchService, SiteSearchService>();
        builder.Services.AddScoped<ICourseReviewService, CourseReviewService>();
        builder.Services.AddScoped<ILearningPathService, LearningPathService>();
        builder.Services.AddScoped<IScheduledSessionService, ScheduledSessionService>();
        // Web-layer dispatcher (needs IHubContext<NotificationHub>) so Application/Infrastructure
        // services can raise notifications through the framework-agnostic INotificationDispatcher.
        builder.Services.AddScoped<INotificationDispatcher, NotificationDispatcher>();
        // Tracks live NotificationHub connections (per-user refcount) — the hub connects globally
        // in MainLayout, so this doubles as an online/offline signal for dispatch decisions.
        builder.Services.AddSingleton<NotificationConnectionTracker>();
        // One instance, two ways in: the hubs register their connections on it, and the Application layer
        // closes them through ILiveConnectionCloser when an admin ends a member's sessions.
        builder.Services.AddSingleton<LiveConnectionRegistry>();
        builder.Services.AddSingleton<ILiveConnectionCloser>(services => services.GetRequiredService<LiveConnectionRegistry>());

        // --- Web Services ---
        // Singleton: the sign-in page's attempt counters must outlive each Blazor circuit.
        builder.Services.AddSingleton<IAuthAttemptLimiter>(_ => new AuthAttemptLimiter());
        // Scoped (one per circuit): the circuit handler sets it when the circuit opens, the limiter reads it.
        builder.Services.AddScoped<CircuitClientAddress>();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Scoped<CircuitHandler, ClientAddressCircuitHandler>());
        builder.Services.AddScoped<IAuthService, AuthService>();
        builder.Services.AddScoped<IAuthApiService, AuthApiService>();
        builder.Services.AddScoped<ICourseService, CourseService>();
        builder.Services.AddScoped<IExerciseService, ExerciseService>();
        builder.Services.AddScoped<IAdminCourseService, AdminCourseService>();
        builder.Services.AddScoped<ICategoryService, CategoryService>();
        builder.Services.AddScoped<IAdminCategoryService, AdminCategoryService>();
        builder.Services.AddScoped<IAdminUserService, AdminUserService>();
        builder.Services.AddScoped<IAdminAuditService, AdminAuditService>();
        builder.Services.AddScoped<IChatQueryService, ChatQueryService>();
        builder.Services.AddScoped<IChatCommandService, ChatCommandService>();
        builder.Services.AddScoped<ICallEventService, CallEventService>();
        builder.Services.AddScoped<ICallQueryService, CallQueryService>();
        builder.Services.AddSingleton<CallRegistry>();
        builder.Services.AddHostedService<CallRingMonitor>();
        builder.Services.AddHostedService<SessionStartMonitor>();
        builder.Services.AddHostedService<SubscriptionExpirySweeper>();
        builder.Services.AddHostedService<RefreshTokenPurgeService>();
        builder.Services.AddHostedService<BillingRetentionPurgeService>();
        builder.Services.AddHostedService<HistoryRetentionPurgeService>();
        builder.Services.AddOptions<WebRtcOptions>()
            .Bind(config.GetSection("WebRtc"))
            .ValidateDataAnnotations()   // CFG-4
            .ValidateOnStart();
        // Hub-only (no REST) — plain AddScoped, not AddHttpClient. Must be scoped (not transient
        // like ChatService) so CallOverlayHost and chat components share one instance/hub/state per circuit.
        builder.Services.AddScoped<ICallService, CallService>();
        // Scoped so it shares the circuit's single CallService hub connection for presence state.
        builder.Services.AddScoped<PresenceService>();
        builder.Services.AddScoped<IProfileService, ProfileService>();
        builder.Services.AddScoped<IHealthConsentService, HealthConsentService>();
        builder.Services.AddScoped<ILandingService, LandingService>();
        // The clock for date-based rules (the training streak); tests swap in a fixed one.
        builder.Services.TryAddSingleton(TimeProvider.System);
        // The members' time zone (Site:TimeZone): "today" and every shown date and time follow it,
        // not UTC or the server's own zone. An unknown zone id stops startup.
        var siteOptions = config.GetSection(SiteOptions.SectionName).Get<SiteOptions>() ?? new SiteOptions();
        SiteClock.UseTimeZone(siteOptions.TimeZone);
        builder.Services.AddScoped<IAssessmentService, AssessmentService>();
        builder.Services.AddScoped<AvatarChangedNotifier>();
        // Circuit-scoped bearer-token provider used by ApiClientBase so consumers authenticate
        // from inside the Blazor circuit (where HttpContext/SsrApiHandler is unavailable).
        builder.Services.AddScoped<ApiTokenProvider>();

        // --- AI Assistant ---
        // Local-only: an Ollama sidecar serves both the chat and embedding models behind
        // Microsoft.Extensions.AI abstractions (IChatClient / IEmbeddingGenerator), so nothing
        // outside this block references OllamaSharp directly — swapping model/runtime later is
        // config plus this one registration. AssistantIndexSignal is always registered (cheap,
        // no Ollama dependency) so the admin reindex endpoint never 500s; when disabled, IAssistantService
        // resolves to a no-op that reports unavailable instead of the real Ollama-backed pipeline —
        // that's what keeps Ollama out of test hosts entirely.
        builder.Services.AddOptions<AssistantOptions>()
            .Bind(config.GetSection(AssistantOptions.SectionName))
            .ValidateDataAnnotations()   // CFG-4
            .ValidateOnStart();
        var assistantOptions = config.GetSection(AssistantOptions.SectionName).Get<AssistantOptions>() ?? new AssistantOptions();
        builder.Services.AddSingleton<AssistantIndexSignal>();
        // Runtime availability (Disabled/Starting/OllamaUnreachable/DownloadingModels/Ready) is always
        // registered: OllamaBootstrapService writes it, status/chat/indexer read it. This is what
        // lets "enabled but Ollama missing" recover at runtime instead of needing a restart.
        // An enabled coach starts as "Starting", never "Disabled": the widget treats Disabled as final
        // and hides itself, so a status read before the bootstrap service runs must not say Disabled.
        builder.Services.AddSingleton(_ => new AssistantRuntimeState(
            assistantOptions.Enabled ? AssistantAvailability.Starting : AssistantAvailability.Disabled));
        if (assistantOptions.Enabled)
        {
            // UseFunctionInvocation wraps the Ollama client so ChatOptions.Tools are executed
            // in an agent loop, capped at MaxToolRounds iterations per request (guardrail
            // against pathological tool loops on a small model). ConfigureOptions sits inside it, so
            // every request in the loop gets the coach settings (thinking off, model kept loaded; see OllamaChatSettings).
            builder.Services.AddChatClient(_ =>
                    new OllamaApiClient(new Uri(assistantOptions.BaseUrl), assistantOptions.ChatModel))
                .UseFunctionInvocation(configure: client =>
                    client.MaximumIterationsPerRequest = assistantOptions.MaxToolRounds)
                .ConfigureOptions(OllamaChatSettings.Apply);
            builder.Services.AddEmbeddingGenerator(_ =>
                new OllamaApiClient(new Uri(assistantOptions.BaseUrl), assistantOptions.EmbeddingModel));

            builder.Services.AddSingleton<AssistantIndexVersion>();
            builder.Services.AddSingleton<AssistantChunkCache>();
            builder.Services.AddScoped<IAssistantIndexingService, AssistantIndexingService>();
            builder.Services.AddScoped<IAssistantRetrievalService, AssistantRetrievalService>();
            builder.Services.AddScoped<IAssistantService, AssistantService>();
            builder.Services.AddScoped<IAssistantTools, AssistantTools>();
            builder.Services.AddHostedService<OllamaBootstrapService>();
            builder.Services.AddHostedService<AssistantIndexer>();
        }
        else
        {
            builder.Services.AddScoped<IAssistantService, DisabledAssistantService>();
            // SiteSearchService depends on IAssistantRetrievalService unconditionally and falls
            // back to a title LIKE search on empty results — this keeps it resolvable either way.
            builder.Services.AddScoped<IAssistantRetrievalService, DisabledAssistantRetrievalService>();
        }

        // --- Background-service fault isolation + graceful shutdown (AVAIL-6, AVAIL-5) ---
        // The generic host also owns Kestrel, and the default BackgroundServiceExceptionBehavior
        // (StopHost) means an unhandled exception from ANY hosted service (CallRingMonitor,
        // AssistantIndexer, RefreshTokenPurgeService, the bulk seeder, Ollama bootstrap) would take
        // the whole web server down with it. None of these are critical to serving HTTP, so a
        // failing background job should log and stop — not end availability for everyone (AVAIL-6).
        // ShutdownTimeout is set explicitly (AVAIL-5) rather than left at the default so in-flight
        // requests and the ServerShuttingDown broadcast have a bounded, documented drain window.
        builder.Services.Configure<HostOptions>(options =>
        {
            options.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore;
            options.ShutdownTimeout = TimeSpan.FromSeconds(10);
        });

        // AVAIL-5: broadcasts a clean "server is stopping" notice to chat/call clients on shutdown.
        builder.Services.AddHostedService<GracefulShutdownNotifier>();

        // LOG-1: daily digest that surfaces the previous day's error count so logs aren't write-only.
        builder.Services.AddHostedService<LogErrorDigestService>();

        // --- Health checks (AVAIL-1) ---
        // "database" and "assistant" are tagged "ready" so /health/ready reflects both; the
        // assistant check reports Degraded (not Unhealthy) when Ollama is unreachable, since the
        // rest of the app serves fine without it — see AssistantHealthCheck.
        builder.Services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"])
            .AddCheck<AssistantHealthCheck>("assistant", tags: ["ready"]);

        // CLOUD-2: process X-Forwarded-Proto/For so scheme detection, HTTPS redirection, HSTS, and
        // Secure cookies work behind a TLS-terminating reverse proxy (requests otherwise arrive as
        // http, causing redirect loops and a refused auth cookie — the classic first-deploy failure).
        // Loopback (a same-host proxy) is trusted by default; a non-loopback load balancer's IPs go in
        // ForwardedHeaders:KnownProxies.
        // P03-6: a same-host proxy must send X-Forwarded-For, or its visitors look like loopback and are
        // never rate limited; outside Development the app logs one warning when it sees such a request.
        if (!builder.Environment.IsDevelopment())
            builder.Services.AddSingleton<IStartupFilter, LoopbackProxyWarning>();
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            foreach (var proxy in config.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
                if (IPAddress.TryParse(proxy, out var ip))
                    options.KnownProxies.Add(ip);
        });

        // --- SSR API Handler (attaches JWT from cookie claims for loopback HttpClient calls) ---
        builder.Services.AddTransient<SsrApiHandler>();

        AddConsumerHttpClients(builder);

        // --- Localization ---
        builder.Services.AddLocalization();
        builder.Services.Configure<RequestLocalizationOptions>(options =>
        {
            // The middleware hands out these very instances, so the Greek one's 24-hour clock is
            // what the pages format with.
            var english = new CultureInfo("en-GB");
            var greek = CreateGreekCulture();
            options.DefaultRequestCulture = new RequestCulture(english);
            options.SupportedCultures = [english, greek];
            options.SupportedUICultures = [english, greek];
        });

        // SCALE-7: this IMemoryCache is process-local. The short-TTL entries backed by it
        // (subscription status, assistant status, sitemap) are invalidated explicitly on change
        // within this process — correct for a single instance, but the invalidation would NOT
        // propagate to a second node. Keep TTLs short and move to a shared cache (Redis) before
        // scaling out; see the accepted-limitations note in the scalability audit (kept in the project's handoffs notes: handoffs/FitEdu/docs/plans/35-audit-scalability.md).
        // The landing overview ("landing:{lang}") and the exercise facets ("exercise-facets") are
        // not invalidated at all: each simply expires after 60 s, so every node is at most a
        // minute behind an admin's edit.
        builder.Services.AddMemoryCache();
        // The hub filter re-checks the account and its security stamp on every chat and call hub
        // call, so a call made on an open connection is refused once an admin disables the account or
        // changes its roles/password; LiveConnectionRegistry also closes those open connections right
        // away (chat, call and notifications). The filter is added per hub, not globally: a global
        // filter would also run on Blazor's own circuit hub, where a guest has no account (no user
        // id), so every guest circuit, the login page included, would be refused, and a stale
        // signed-in circuit would be killed instead of signed out.
        // NotificationHub has no client methods to filter.
        builder.Services.AddSignalR(o => o.MaximumReceiveMessageSize = AppHubMessageLimitBytes)
            .AddHubOptions<ChatHub>(o => o.AddFilter<ActiveSessionHubFilter>())
            .AddHubOptions<CallHub>(o => o.AddFilter<ActiveSessionHubFilter>());
        builder.Services.AddControllers();
        // Enables IProblemDetailsService, used by UseStatusCodePages() (bare-status error responses,
        // e.g. NotFound()/Forbid()/429 rate-limit rejections) and the production exception handler
        // below, so every error response follows the same RFC 7807 application/problem+json shape.
        builder.Services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier);
        });
        // Built-in OpenAPI document ("v1") + API metadata, JWT bearer scheme, and per-operation security.
        builder.Services.AddFitEduOpenApi();
        builder.Services.AddHostedService<BulkStudentSeedingService>();

        // SCALE-7: these are the in-process ASP.NET Core rate limiters, so their windows are
        // per-instance. On a single node the limits below are authoritative; behind a load
        // balancer with N nodes each partition's effective limit multiplies by N, weakening the
        // brute-force protection SEC relies on. Move the counters to a shared store (or the
        // fronting proxy) before running more than one instance.
        builder.Services.AddRateLimiter(options =>
        {
            // Per caller IP, so one caller who uses up its attempts cannot lock everyone else out (see AuthRateLimit).
            options.AddPolicy(AuthRateLimit.PolicyName, AuthRateLimit.PartitionFor);
            // Per-user so one chatty student can't starve everyone else's quota.
            options.AddPolicy("assistant", httpContext =>
            {
                var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(userId, _ =>
                    new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                    {
                        PermitLimit = assistantOptions.RequestsPerMinute,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
            });
            // SEC-3: default per-user limiter for authenticated, state-changing endpoints that
            // had no back-pressure at all (password change/reset, avatar upload, checkout,
            // assessment submission). Per-user (like "assistant") —
            // these are individual account actions, so a shared bucket would let one user's
            // burst lock out everyone else's legitimate change-password/checkout calls.
            options.AddPolicy("sensitive", httpContext =>
            {
                var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(userId, _ =>
                    new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
            });
            // Per caller IP on the anonymous reads; the app's own loopback calls are exempt (see PublicRateLimit).
            options.AddPolicy(PublicRateLimit.PolicyName, PublicRateLimit.PartitionFor);
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        });

        builder.Services.AddHttpContextAccessor();

        // LOG-4: lets services attribute admin-action audit logs to the acting user.
        builder.Services.AddScoped<ICurrentUserAccessor, HttpContextCurrentUserAccessor>();

        // NOTE (SCALE-4)
        // Keys are persisted to the shared SQL database (the same one every instance already
        // connects to) instead of the local filesystem — this fixes both single-instance problems
        // the old filesystem store had (keys lost on a redeploy/container rebuild onto a fresh
        // disk) and is what makes a *second* instance's cookies/auth-completion tickets valid too,
        // since they now all read the same key ring.
        // P03-2: the keys are protected at rest with the certificate from DataProtection:CertificatePath
        // (+ CertificatePassword) or DataProtection:CertificateThumbprint when one is configured; every
        // instance that has the certificate can read the shared keys, on any OS. Without one, Windows
        // falls back to DPAPI (only this Windows account on this machine can read the keys) and Linux
        // stores them unencrypted; outside Development that is logged once as a warning. Startup is not
        // refused, so the demo deployment keeps running without a certificate.
        var dpBuilder = builder.Services.AddDataProtection()
            .PersistKeysToDbContext<ApplicationDbContext>()
            .SetApplicationName("FitEdu");

        var keyCertificate = DataProtectionKeyProtection.LoadCertificate(config);
        DataProtectionKeyProtection.Protect(dpBuilder, keyCertificate);
        if (keyCertificate is null && !builder.Environment.IsDevelopment())
            builder.Services.AddHostedService<DataProtectionKeyRiskWarning>();

        // --- Blazor SSR ---
        // AddCascadingAuthenticationState registers the ServerAuthenticationStateProvider
        // which reads auth state from the Blazor Server circuit's connection principal.
        // Without this, AuthenticationState cascades as anonymous even when the auth
        // cookie is present, because the interactive circuit cannot access HttpContext.
        builder.Services.AddCascadingAuthenticationState();
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents(options =>
            {
                // SCALE-8: make circuit retention explicit and sized for this single-instance,
                // cohort-scale deployment instead of relying on the framework defaults (100
                // retained circuits / 3 min). Every disconnected circuit keeps its full
                // server-side UI state in RAM until reclaimed, so a tighter window bounds the
                // memory held for abandoned tabs while still allowing a real reconnect (dropped
                // Wi-Fi, laptop sleep). PERF-5 already removed the largest per-circuit payload
                // (base64 avatar data URLs).
                options.DisconnectedCircuitMaxRetained = 50;
                options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(2);
            })
            // Only the circuit hub gets the larger limit; the app's own hubs keep AppHubMessageLimitBytes.
            .AddHubOptions(options => options.MaximumReceiveMessageSize = CircuitMessageLimitBytes);

        // Suppress noisy info-level authorization logs
        builder.Logging.AddFilter("Microsoft.AspNetCore.Authorization", LogLevel.Warning);

        return builder;
    }

    // --- Consumer registrations (server-side HttpClient calling the same host) ---
    // NOTE
    // The Blazor server renders pages by
    // calling its OWN API over HTTP via these typed consumers. The localhost:7090 default is
    // correct for Development only. In production, SelfBaseUrl MUST point at the real bound base
    // address AND the loopback TLS certificate must be trusted by this in-process HttpClient —
    // otherwise every API-backed page silently renders empty (ApiClientBase swallows non-success
    // responses). Consider calling the application services in-process instead of over HTTP.
    /// <summary>
    /// Fail fast like Jwt:Key (StartupConfigValidation.cs) — an unset/localhost SelfBaseUrl
    /// outside Development means every API-backed page silently renders empty (ApiClientBase
    /// swallows non-success responses) instead of throwing at startup.
    /// </summary>
    public static string ResolveSelfBaseUrl(string? configuredValue, bool isDevelopment)
    {
        if (isDevelopment)
            return configuredValue ?? "https://localhost:7090";

        if (string.IsNullOrWhiteSpace(configuredValue) || configuredValue.Contains("localhost", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"SelfBaseUrl must be set to the application's real bound base address outside Development (configured value: '{configuredValue ?? "<unset>"}').");
        }

        return configuredValue;
    }

    private static void AddConsumerHttpClients(WebApplicationBuilder builder)
    {
        var selfBase = ResolveSelfBaseUrl(builder.Configuration["SelfBaseUrl"], builder.Environment.IsDevelopment());

        // A bounded per-request timeout (AVAIL-3) so a hung loopback call fails in seconds instead of
        // HttpClient's 100-second default; ApiClientBase catches the resulting TaskCanceledException and
        // degrades the page rather than crashing the circuit.
        void Configure(HttpClient c)
        {
            c.BaseAddress = new Uri(selfBase);
            c.Timeout = TimeSpan.FromSeconds(30);
        }

        // The assistant client streams a Server-Sent Events response that can legitimately run longer
        // than any request timeout, so it keeps the default (unbounded-enough) timeout — its bespoke
        // StreamChatAsync already catches connection failures itself.
        void ConfigureStreaming(HttpClient c) => c.BaseAddress = new Uri(selfBase);

        // File uploads can take longer than the 30 seconds above, so their client never times out by itself.
        void ConfigureUpload(HttpClient c)
        {
            c.BaseAddress = new Uri(selfBase);
            c.Timeout = Timeout.InfiniteTimeSpan;
        }

        // P03-1: outside Development the app calls itself at its public address, where the rate
        // limiters see an outside caller; the marker lets them recognise the app's own calls.
        builder.Services.AddSingleton(new SelfCallMarker(builder.Configuration[SelfCallMarker.SecretSetting], new Uri(selfBase)));
        builder.Services.AddTransient<SelfCallHandler>();

        // ConfigureHttpClientDefaults adds the handlers to every IHttpClientFactory client in the app,
        // not only the ones below. That is right today: every factory client calls this app's own API,
        // which then answers (messages, Identity errors) in the language of the page. The Ollama
        // assistant makes its own HttpClient, so it is not affected. A future factory client for an
        // outside service would send the member's language too; add it to the loopback clients by
        // name instead if that matters. SelfCallHandler needs no such care: it adds its secret header
        // only to requests for the app's own address, whatever the client.
        builder.Services.AddTransient<AcceptLanguageHandler>();
        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.AddHttpMessageHandler<AcceptLanguageHandler>();
            http.AddHttpMessageHandler<SelfCallHandler>();
        });

        // Loopback client without the auth handler; no page uses it since the dev buttons went (P02-6):
        // AcceptLanguageHandlerTests and LocalizedIdentityErrorDescriberTests call the API through it.
        builder.Services.AddHttpClient("SelfClient", Configure);

        builder.Services.AddHttpClient<ICourseConsumer, CourseConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        // Public library API (anonymous), so no SsrApiHandler — like the blog consumer.
        builder.Services.AddHttpClient<IExerciseConsumer, ExerciseConsumer>(Configure);
        builder.Services.AddHttpClient<IAssessmentConsumer, AssessmentConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<ISubscriptionConsumer, SubscriptionConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IProfileConsumer, ProfileConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminAnalyticsConsumer, AdminAnalyticsConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminUserConsumer, AdminUserConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminAuditConsumer, AdminAuditConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminCourseConsumer, AdminCourseConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<ICategoryConsumer, CategoryConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminCategoryConsumer, AdminCategoryConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminModuleConsumer, AdminModuleConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminLessonConsumer, AdminLessonConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        // A video upload runs for minutes, so this client has no client timeout; AdminLessonConsumer
        // bounds each upload with its own 30-minute cancellation instead (P05-4).
        builder.Services.AddHttpClient(AdminLessonConsumer.UploadClientName, ConfigureUpload)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminAssessmentConsumer, AdminAssessmentConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<ICertificateConsumer, CertificateConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IBlogConsumer, BlogConsumer>(Configure);
        builder.Services.AddHttpClient<IAdminBlogConsumer, AdminBlogConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<ITestimonialConsumer, TestimonialConsumer>(Configure);
        // Public home page API (anonymous), so no SsrApiHandler.
        builder.Services.AddHttpClient<ILandingConsumer, LandingConsumer>(Configure);
        builder.Services.AddHttpClient<IAdminTestimonialConsumer, AdminTestimonialConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IChatService, ChatService>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAssistantConsumer, AssistantConsumer>(ConfigureStreaming)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<INotificationConsumer, NotificationConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<ISearchConsumer, SearchConsumer>(Configure);
        builder.Services.AddHttpClient<IAdminCourseReviewConsumer, AdminCourseReviewConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IPathConsumer, PathConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminLearningPathConsumer, AdminLearningPathConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<ISessionConsumer, SessionConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
        builder.Services.AddHttpClient<IAdminSessionConsumer, AdminSessionConsumer>(Configure)
            .AddHttpMessageHandler<SsrApiHandler>();
    }
}
