using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using FitEdu.Web.Services;

namespace FitEdu.Web.Consumers;

/// <summary>
/// Shared HTTP helper methods for all typed API consumers.
///
/// Before every request the bearer token is attached from <see cref="ApiTokenProvider"/>, so calls
/// authenticate even inside the Blazor Server circuit where HttpContext (and therefore
/// <c>SsrApiHandler</c>) is unavailable. Without this, interactive calls went out unauthenticated,
/// the API answered 401, and these helpers silently returned default — appearing to the user as
/// blank/empty pages or no-op actions.
///
/// Every request also runs through <see cref="ExecuteAsync{T}"/> (AVAIL-3): a network-level failure
/// on the loopback call (connection refused/reset during a redeploy, or the request-level timeout
/// configured on the client) is caught and degraded to <c>default</c>/<c>false</c> instead of
/// propagating into the calling Razor component, which in Blazor Server would tear down the whole
/// circuit and show the generic "reload" error banner. Idempotent GETs additionally get a couple of
/// fast retries so a momentary connection blip recovers instead of blanking the page; non-idempotent
/// verbs are never retried (a POST that timed out may already have been processed server-side).
/// </summary>
public abstract class ApiClientBase
{
    private const int MaxGetAttempts = 3;

    private readonly ApiTokenProvider _tokenProvider;

    protected HttpClient Http { get; }

    protected ApiClientBase(HttpClient http, ApiTokenProvider tokenProvider)
    {
        Http = http;
        _tokenProvider = tokenProvider;
    }

    /// <summary>
    /// Attaches a freshly minted bearer token (or clears it when anonymous) to the consumer's
    /// <see cref="HttpClient"/> before a request. The token is identical for every call within a
    /// circuit, so mutating the default header is safe on the single-threaded circuit dispatcher.
    /// Call this from any bespoke method that uses <see cref="Http"/> directly instead of the
    /// helpers below.
    /// </summary>
    protected async Task EnsureAuthorizationAsync()
    {
        var token = await _tokenProvider.GetTokenAsync();
        Http.DefaultRequestHeaders.Authorization =
            string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>
    /// Sends a request and reads its response, degrading network failures to <paramref name="fallback"/>
    /// rather than letting them crash the circuit. <paramref name="retryable"/> should be true only for
    /// idempotent requests; retries fire on fast-failing connection errors, never on timeouts.
    /// </summary>
    private async Task<T?> ExecuteAsync<T>(
        Func<CancellationToken, Task<HttpResponseMessage>> send,
        Func<HttpResponseMessage, CancellationToken, Task<T?>> read,
        bool retryable,
        T? fallback,
        CancellationToken ct,
        bool readNotFound = false,
        bool readFailure = false)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await EnsureAuthorizationAsync();
                using var response = await send(ct);
                var isReadable = response.IsSuccessStatusCode
                    || readFailure
                    || (readNotFound && response.StatusCode == HttpStatusCode.NotFound);
                return isReadable ? await read(response, ct) : fallback;
            }
            catch (HttpRequestException) when (retryable && attempt < MaxGetAttempts)
            {
                // Connection refused/reset fails fast (no timeout wait) — a brief blip during a
                // redeploy usually clears within a retry or two.
                await Task.Delay(RetryDelay(attempt), ct);
            }
            catch (Exception ex) when (IsNetworkFailure(ex, ct))
            {
                // Final connection failure, or a request-level timeout (never retried, to avoid
                // stacking waits and re-issuing a possibly-applied write): degrade, don't crash.
                return fallback;
            }
        }
    }

    // A caller-cancellation surfaces as cancellation (rethrown); an HttpClient timeout raises a
    // TaskCanceledException whose token is the internal timeout token, not the caller's.
    private static bool IsNetworkFailure(Exception ex, CancellationToken ct) =>
        ex is HttpRequestException ||
        (ex is TaskCanceledException && !ct.IsCancellationRequested);

    private static TimeSpan RetryDelay(int attempt) =>
        TimeSpan.FromMilliseconds(100 * attempt + Random.Shared.Next(0, 50));

    /// <summary>
    /// Returns "&amp;name=value" with the value URL-escaped, or an empty string when the value is
    /// blank, so optional filters can be appended to a query string that already has a "?".
    /// </summary>
    protected static string OptionalQuery(string name, string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : $"&{name}={Uri.EscapeDataString(value)}";

    protected Task<T?> GetAsync<T>(string url, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.GetAsync(url, c),
            (r, c) => r.Content.ReadFromJsonAsync<T>(cancellationToken: c), retryable: true, fallback: default, ct);

    /// <summary>
    /// GET for one item that tells a 404 (<see cref="ApiLookup.NotFound{T}"/>) apart from a failed
    /// request (<see cref="ApiLookup.Failure{T}"/>), for callers that must not treat an outage as "missing".
    /// </summary>
    protected async Task<ApiLookup<T>> GetLookupAsync<T>(string url, CancellationToken ct = default) where T : class
    {
        var lookup = await ExecuteAsync(c => Http.GetAsync(url, c), ReadLookupAsync<T>,
            retryable: true, fallback: ApiLookup.Failure<T>(), ct, readNotFound: true, readFailure: true);
        return lookup ?? ApiLookup.Failure<T>();
    }

    private static async Task<ApiLookup<T>?> ReadLookupAsync<T>(HttpResponseMessage response, CancellationToken ct) where T : class
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
            return ApiLookup.NotFound<T>();

        if (response.StatusCode == HttpStatusCode.Forbidden)
            return ApiLookup.Forbidden<T>(await ReadProblemDetailAsync(response, ct));

        if (!response.IsSuccessStatusCode)
            return ApiLookup.Failure<T>();

        var item = await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
        return item is null ? ApiLookup.Failure<T>() : ApiLookup.Found(item);
    }

    protected Task<byte[]?> GetBytesAsync(string url, CancellationToken ct = default) =>
        ExecuteAsync<byte[]?>(c => Http.GetAsync(url, c),
            async (r, c) => await r.Content.ReadAsByteArrayAsync(c), retryable: true, fallback: null, ct);

    protected Task<T?> PostAsync<T>(string url, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.PostAsync(url, null, c),
            (r, c) => r.Content.ReadFromJsonAsync<T>(cancellationToken: c), retryable: false, fallback: default, ct);

    protected Task<bool> ActionAsync(string url, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.PostAsync(url, null, c),
            (_, _) => Task.FromResult(true), retryable: false, fallback: false, ct);

    protected Task<TResult?> PostJsonAsync<TBody, TResult>(string url, TBody body, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.PostAsJsonAsync(url, body, c),
            (r, c) => r.Content.ReadFromJsonAsync<TResult>(cancellationToken: c), retryable: false, fallback: default, ct);

    protected Task<bool> PostJsonActionAsync<TBody>(string url, TBody body, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.PostAsJsonAsync(url, body, c),
            (_, _) => Task.FromResult(true), retryable: false, fallback: false, ct);

    /// <summary>
    /// POSTs a JSON body and reports the outcome with the API's refusal reason, for a page that shows
    /// the reason (see <see cref="ApiActionResult"/>).
    /// </summary>
    protected Task<ApiActionResult> PostJsonResultAsync<TBody>(string url, TBody body, CancellationToken ct = default) =>
        SendForResultAsync(c => Http.PostAsJsonAsync(url, body, c), ct);

    /// <summary>PUTs a JSON body and reports the outcome with the API's refusal reason (see <see cref="ApiActionResult"/>).</summary>
    protected Task<ApiActionResult> PutJsonResultAsync<TBody>(string url, TBody body, CancellationToken ct = default) =>
        SendForResultAsync(c => Http.PutAsJsonAsync(url, body, c), ct);

    /// <summary>DELETEs and reports the outcome with the API's refusal reason (see <see cref="ApiActionResult"/>).</summary>
    protected Task<ApiActionResult> DeleteResultAsync(string url, CancellationToken ct = default) =>
        SendForResultAsync(c => Http.DeleteAsync(url, c), ct);

    /// <summary>DELETEs with a JSON body and reports the outcome with the API's refusal reason (see <see cref="ApiActionResult"/>).</summary>
    protected Task<ApiActionResult> DeleteJsonResultAsync<TBody>(string url, TBody body, CancellationToken ct = default) =>
        SendForResultAsync(async c =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, url) { Content = JsonContent.Create(body) };
            return await Http.SendAsync(request, c);
        }, ct);

    /// <summary>POSTs a JSON body and reports the outcome with the refusal reason and the saved item (see <see cref="ApiSaveResult{T}"/>).</summary>
    protected Task<ApiSaveResult<TResult>> PostJsonSavedAsync<TBody, TResult>(string url, TBody body, CancellationToken ct = default)
        where TResult : class =>
        SendForSavedAsync<TResult>(c => Http.PostAsJsonAsync(url, body, c), ct);

    /// <summary>POSTs without a body and reports the outcome with the refusal reason and the returned item (see <see cref="ApiSaveResult{T}"/>).</summary>
    protected Task<ApiSaveResult<TResult>> PostSavedAsync<TResult>(string url, CancellationToken ct = default)
        where TResult : class =>
        SendForSavedAsync<TResult>(c => Http.PostAsync(url, null, c), ct);

    /// <summary>PUTs a JSON body and reports the outcome with the refusal reason and the saved item (see <see cref="ApiSaveResult{T}"/>).</summary>
    protected Task<ApiSaveResult<TResult>> PutJsonSavedAsync<TBody, TResult>(string url, TBody body, CancellationToken ct = default)
        where TResult : class =>
        SendForSavedAsync<TResult>(c => Http.PutAsJsonAsync(url, body, c), ct);

    protected Task<TResult?> PutJsonAsync<TBody, TResult>(string url, TBody body, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.PutAsJsonAsync(url, body, c),
            (r, c) => r.Content.ReadFromJsonAsync<TResult>(cancellationToken: c), retryable: false, fallback: default, ct);

    protected Task<bool> DeleteAsync(string url, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.DeleteAsync(url, c),
            (_, _) => Task.FromResult(true), retryable: false, fallback: false, ct);

    private async Task<ApiActionResult> SendForResultAsync(Func<CancellationToken, Task<HttpResponseMessage>> send, CancellationToken ct)
    {
        var result = await ExecuteAsync(send, ReadActionResultAsync, retryable: false,
            fallback: ApiActionResult.Unreachable, ct, readFailure: true);
        return result ?? ApiActionResult.Unreachable;
    }

    private static async Task<ApiActionResult?> ReadActionResultAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return ApiActionResult.Success;

        return ApiActionResult.Refused(response.StatusCode, await ReadProblemDetailAsync(response, ct));
    }

    private async Task<ApiSaveResult<T>> SendForSavedAsync<T>(Func<CancellationToken, Task<HttpResponseMessage>> send, CancellationToken ct)
        where T : class
    {
        var result = await ExecuteAsync(send, ReadSaveResultAsync<T>, retryable: false,
            fallback: new ApiSaveResult<T>(ApiActionResult.Unreachable), ct, readFailure: true);
        return result ?? new ApiSaveResult<T>(ApiActionResult.Unreachable);
    }

    private static async Task<ApiSaveResult<T>?> ReadSaveResultAsync<T>(HttpResponseMessage response, CancellationToken ct)
        where T : class
    {
        if (!response.IsSuccessStatusCode)
            return new ApiSaveResult<T>(ApiActionResult.Refused(response.StatusCode, await ReadProblemDetailAsync(response, ct)));

        var saved = await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
        return saved is null ? new ApiSaveResult<T>(ApiActionResult.Unreachable) : new ApiSaveResult<T>(ApiActionResult.Success, saved);
    }

    // The detail of an RFC 7807 body (what ServiceResultExtensions sends for a refusal), or null for
    // any other body: a model-validation problem has no detail, a proxy may answer with HTML.
    private static async Task<string?> ReadProblemDetailAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken: ct);
            return string.IsNullOrWhiteSpace(problem?.Detail) ? null : problem.Detail;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return null;
        }
    }

    protected Task<TResult?> PostFormAsync<TResult>(string url, HttpContent form, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.PostAsync(url, form, c),
            (r, c) => r.Content.ReadFromJsonAsync<TResult>(cancellationToken: c), retryable: false, fallback: default, ct);

    protected Task<bool> PostFormActionAsync(string url, HttpContent form, CancellationToken ct = default) =>
        ExecuteAsync(c => Http.PostAsync(url, form, c),
            (_, _) => Task.FromResult(true), retryable: false, fallback: false, ct);
}
