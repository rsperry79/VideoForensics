using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using VideoForensics.Providers.Ring.Contracts;

namespace VideoForensics.Providers.Ring
{
    /// <summary>
    /// Utility class for Http communication with the Ring API
    /// </summary>
    public class HttpUtility
    {
        #region Fields

        /// <summary>
        /// Keep one reusable instance of a HttpClient to avoid port exhaustion
        /// </summary>
        private readonly HttpClient _httpClient;

        /// <summary>
        /// Cookiecontainer to keep the cookies needed for the requests
        /// </summary>
        private readonly CookieContainer _cookieContainer;

        /// <summary>
        /// HttpClientHandler to use for the HttpClient requests
        /// </summary>
        private readonly HttpClientHandler _httpClientHandler;

        // Shared across every HttpUtility instance/Session in the process: once Ring returns a 429,
        // every caller (across all devices being pre-scanned/downloaded) needs to stop hitting the
        // API until the ban clears, not just the one call that got throttled. Without this, each
        // device's own independent per-call retry loop kept probing every few seconds, which - based
        // on observed behavior - looks like it resets/extends Ring's real punishment window rather
        // than waiting it out, so the account stayed throttled indefinitely across an entire batch.
        private static readonly object _throttleLock = new();
        private static DateTime? _throttledUntilUtc;
        private static int _consecutiveThrottles;
        private static readonly TimeSpan BaseThrottleCooldown = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan MaxThrottleCooldown = TimeSpan.FromMinutes(5);

        // If Ring is still 429ing after we've already waited out several escalating cooldowns, the
        // account is under a real ban well beyond what a short client-side backoff can wait through -
        // observed in practice as 429s recurring every 5 minutes for 30+ minutes straight. Continuing
        // to probe every few minutes at that point doesn't recover faster and may be exactly what's
        // resetting Ring's own punishment timer. Past this many consecutive throttles, stop sending
        // requests entirely for a long fixed cooldown instead of retrying - every call fails
        // immediately (no network round-trip at all) until it elapses.
        private const int HardBanThreshold = 3;
        private static readonly TimeSpan HardBanCooldown = TimeSpan.FromHours(1);
        private static DateTime? _hardBanUntilUtc;

        // The hard-ban timestamp is persisted to disk (not just kept in memory) because the actual
        // incident that motivated this was the user repeatedly closing and relaunching the app while
        // throttled: a fresh process has no memory of an in-progress ban, so it started probing Ring
        // again on every relaunch - almost certainly what kept the account locked out for 30+ minutes
        // straight instead of the ban ever getting a real, uninterrupted chance to expire.
        private static bool _hardBanStateLoaded;
        private const string HardBanStateFileName = "ring_hard_ban.txt";

        // Injectable persistence; defaults lazily to the file store in the application data directory.

        [AllowNull]
        private static IHardBanStateStore HardBanStateStore { get => field ??= new FileHardBanStateStore(); set; }

        /// <summary>
        /// Replaces the hard-ban persistence (or restores the default file store when null) and resets
        /// all in-memory throttle state. Intended for testing only.
        /// </summary>
        internal static void UseHardBanStateStoreForTesting(IHardBanStateStore? store)
        {
            lock (_throttleLock)
            {
                HardBanStateStore = store;
                _hardBanStateLoaded = false;
                _hardBanUntilUtc = null;
                _consecutiveThrottles = 0;
                _throttledUntilUtc = null;
            }
        }

        private static void EnsureHardBanStateLoaded()
        {
            if (_hardBanStateLoaded)
            {
                return;
            }

            lock (_throttleLock)
            {
                if (_hardBanStateLoaded)
                {
                    return;
                }

                DateTime? persisted = HardBanStateStore.Read();
                if (persisted.HasValue && persisted.Value > DateTime.UtcNow)
                {
                    _hardBanUntilUtc = persisted;
                }

                _hardBanStateLoaded = true;
            }
        }

        /// <summary>
        /// Current hard-ban expiry (UTC), if one is active, with no side effects - lets a caller
        /// check "are we banned right now" up front and bail out immediately with a clear message,
        /// instead of only finding out after grinding through every device's own retry loop first.
        /// </summary>
        public static DateTime? GetHardBanUntilUtc()
        {
            // If the hard-ban state file no longer exists, reset the cached state
            // (This supports test cleanup without requiring test-specific methods)
            lock (_throttleLock)
            {
                if (_hardBanStateLoaded && HardBanStateStore.Read() == null)
                {
                    _hardBanStateLoaded = false;
                    _hardBanUntilUtc = null;
                    _consecutiveThrottles = 0;
                }
            }

            EnsureHardBanStateLoaded();

            lock (_throttleLock)
            {
                return _hardBanUntilUtc.HasValue && _hardBanUntilUtc.Value > DateTime.UtcNow
                    ? _hardBanUntilUtc
                    : null;
            }
        }

        /// <summary>
        /// Resets the hard-ban state cache to force reloading from disk. Intended for testing purposes only.
        /// </summary>
        public static void ResetHardBanStateForTesting()
        {
            lock (_throttleLock)
            {
                _hardBanStateLoaded = false;
                _hardBanUntilUtc = null;
                _consecutiveThrottles = 0;
                _throttledUntilUtc = null;
            }
        }

        /// <summary>
        /// Explicitly lifts an active hard ban for one more attempt, at the caller's request (e.g. a
        /// user prompted "there's a ban expiring in N minutes, try anyway?" who chose yes). This does
        /// NOT mean Ring's own limit has actually cleared - the very next request can still come back
        /// 429, in which case RecordThrottled starts a fresh escalating cooldown from scratch (not an
        /// immediate new hard ban), giving the override a fair one-shot test rather than silently
        /// failing at this same gate a moment later.
        /// </summary>
        public static void OverrideHardBan()
        {
            lock (_throttleLock)
            {
                _hardBanUntilUtc = null;
                _consecutiveThrottles = 0;
            }

            PersistHardBanState();
        }

        private static void PersistHardBanState()
        {
            if (_hardBanUntilUtc.HasValue)
            {
                HardBanStateStore.Write(_hardBanUntilUtc.Value);
            }
            else
            {
                HardBanStateStore.Clear();
            }
        }

        #endregion

        #region Constructors

        /// <summary>
        /// Initializes a new HttpUtility helper. Cookies will be shared among all requests done in this instance.
        /// </summary>
        /// <param name="timeout">Default timeout in milliseconds to apply to the HTTP requests</param>
        /// <param name="messageHandler">Optional custom HttpMessageHandler for testing. If not provided, HttpClientHandler will be used.</param>
        public HttpUtility(int timeout = 60000, HttpMessageHandler messageHandler = null)
        {
            if (messageHandler != null)
            {
                _httpClientHandler = messageHandler as HttpClientHandler;
                _cookieContainer = _httpClientHandler?.CookieContainer ?? new CookieContainer();
            }
            else
            {
                _cookieContainer = new CookieContainer();
                _httpClientHandler = new HttpClientHandler { CookieContainer = _cookieContainer };
                messageHandler = _httpClientHandler;
            }

            _httpClient = new(messageHandler)
            {
                Timeout = TimeSpan.FromMilliseconds(timeout)
            };
        }

        #endregion

        #region Descructors

        /// <summary>
        /// Clean up resources
        /// </summary>
        ~HttpUtility()
        {
            _httpClientHandler?.Dispose();
            _httpClient?.Dispose();
        }

        #endregion

        /// <summary>
        /// Performs a GET request to the provided url to return the contents
        /// </summary>
        /// <param name="url">Url of the request to make</param>
        /// <param name="bearerToken">Bearer token to authenticate the request with. Leave out to not authenticate the session.</param>
        /// <returns>Contents of the result returned by the webserver</returns>
        /// <exception cref="Exceptions.ThrottledException">Thrown when the web server indicates too many requests have been made (HTTP 429).</exception>
        public async Task<string> GetContents(Uri url, string bearerToken = null, string hardwareId = null, CancellationToken cancellationToken = default)
        {
            ThrowIfHardBanned();
            await WaitOutActiveThrottleAsync(cancellationToken);

            // Construct the request
            var request = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
                RequestUri = url
            };

            // Check if the OAuth Bearer Authorization token should be added to the request
            if (!string.IsNullOrEmpty(bearerToken))
            {
                request.Headers.Add(HttpRequestHeader.Authorization.ToString(), $"Bearer {bearerToken}");
            }

            _ = request.Headers.TryAddWithoutValidation("User-Agent", "android:com.ringapp");

            if (!string.IsNullOrEmpty(hardwareId))
            {
                request.Headers.Add("hardware_id", hardwareId);
            }

            // Send the request to the webserver
            HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            // Read the body up front (even on error responses) so it can be captured for diagnostics
            // before we potentially throw below.
            string responseFromServer = await response.Content.ReadAsStringAsync(cancellationToken);
            ApiRawLogger.Raise("GET", url.ToString(), (int)response.StatusCode, responseFromServer);

            switch (response.StatusCode)
            {
                case HttpStatusCode.TooManyRequests:
                    RecordThrottled();
                    throw new Exceptions.ThrottledException { StatusCode = response.StatusCode, ResponseBody = TruncateForLog(responseFromServer) };

                case HttpStatusCode.NotFound:
                    throw new Exceptions.DeviceUnknownException(url) { StatusCode = response.StatusCode, ResponseBody = TruncateForLog(responseFromServer) };
            }

            // A non-2xx response here (e.g. 401 from an expired token, or 403 from a scope the
            // legacy auth flow doesn't grant on newer endpoints like devices/v1/locations) was
            // previously deserialized as if it were a successful empty payload, silently turning
            // into "no devices/locations found" instead of a surfaced auth error.
            if (!response.IsSuccessStatusCode)
            {
                throw new Exceptions.UnexpectedOutcomeException(response.StatusCode) { ResponseBody = TruncateForLog(responseFromServer) };
            }

            ClearThrottle();
            return responseFromServer;
        }

        /// <summary>
        /// Fails immediately, with no network round-trip, while a hard ban cooldown is active - see
        /// HardBanThreshold. Checked before even waiting out the regular per-throttle cooldown below.
        /// </summary>
        /// <summary>
        /// Reads a 429 response's Retry-After header, as delta seconds or an HTTP date. Null when absent or unreadable, so the caller uses its default wait.
        /// </summary>
        internal static TimeSpan? ParseRetryAfter(HttpResponseMessage response)
        {
            System.Net.Http.Headers.RetryConditionHeaderValue? retryAfter = response.Headers.RetryAfter;
            if (retryAfter is null)
            {
                return null;
            }

            if (retryAfter.Delta is { } delta && delta > TimeSpan.Zero)
            {
                return delta;
            }

            if (retryAfter.Date is { } date)
            {
                TimeSpan untilDate = date - DateTimeOffset.UtcNow;
                return untilDate > TimeSpan.Zero ? untilDate : null;
            }

            return null;
        }

        private static void ThrowIfHardBanned()
        {
            EnsureHardBanStateLoaded();

            DateTime? hardBanUntil;
            lock (_throttleLock)
            {
                hardBanUntil = _hardBanUntilUtc;
            }

            if (hardBanUntil.HasValue)
            {
                if (HardBanFailure(hardBanUntil.Value, DateTime.UtcNow) is { } ban)
                {
                    throw ban;
                }

                lock (_throttleLock)
                {
                    _hardBanUntilUtc = null;
                    _consecutiveThrottles = 0;
                }

                PersistHardBanState();
            }
        }

        /// <summary>
        /// The failure a request gets while a hard ban runs until <paramref name="hardBanUntil"/>, or null once it has lifted.
        /// Pure, so the ban decision can be tested without the process-wide ban state.
        /// </summary>
        internal static Exceptions.ThrottledException? HardBanFailure(DateTime hardBanUntil, DateTime nowUtc)
        {
            if (nowUtc >= hardBanUntil)
            {
                return null;
            }

            TimeSpan remaining = hardBanUntil - nowUtc;
            return new Exceptions.ThrottledException(
                $"Ring has rate-limited this account for an extended period (this persists across app restarts). Stopping all requests until {hardBanUntil.ToLocalTime():t} local time (about {remaining.TotalMinutes:F0} more minute(s)) rather than continuing to retry.",

                isHardBan: true)
            {
                BlockedUntilUtc = hardBanUntil,
            };
        }

        /// <summary>
        /// Blocks until any in-progress process-wide throttle cooldown (set by a prior 429 from any
        /// caller) has elapsed, so a device further along in a batch doesn't immediately re-trigger
        /// the same ban a different device just tripped seconds ago.
        /// </summary>
        private static async Task WaitOutActiveThrottleAsync(CancellationToken cancellationToken)
        {
            TimeSpan remaining;
            lock (_throttleLock)
            {
                remaining = _throttledUntilUtc.HasValue ? _throttledUntilUtc.Value - DateTime.UtcNow : TimeSpan.Zero;
            }

            if (remaining > TimeSpan.Zero)
            {
                await Task.Delay(remaining, cancellationToken);
            }
        }

        /// <summary>
        /// Extends the shared throttle cooldown with exponential backoff (30s, 60s, 120s, ... capped
        /// at 5 minutes) so repeated 429s across a batch back off progressively instead of every
        /// caller independently hammering the API every few seconds. Once HardBanThreshold
        /// consecutive throttles have happened - meaning even waiting out that escalating cooldown
        /// isn't getting past Ring's real ban - stop trying entirely for HardBanCooldown.
        /// </summary>
        private static void RecordThrottled()
        {
            bool justHardBanned = false;
            lock (_throttleLock)
            {
                _consecutiveThrottles++;

                if (_consecutiveThrottles >= HardBanThreshold)
                {
                    _hardBanUntilUtc = DateTime.UtcNow + HardBanCooldown;
                    _throttledUntilUtc = null;
                    justHardBanned = true;
                }
                else
                {
                    var cooldown = TimeSpan.FromTicks(Math.Min(
                        BaseThrottleCooldown.Ticks * (1L << Math.Min(_consecutiveThrottles - 1, 4)),
                        MaxThrottleCooldown.Ticks));
                    _throttledUntilUtc = DateTime.UtcNow + cooldown;
                }
            }

            if (justHardBanned)
            {
                PersistHardBanState();
            }
        }

        /// <summary>Truncates a response body to a bounded length before it's attached to an exception or persisted, so a pathological/verbose error page can't bloat the DB.</summary>
        private static string TruncateForLog(string body, int maxLength = 4000)
        {
            return body != null && body.Length > maxLength ? body[..maxLength] : body;
        }

        private static void ClearThrottle()
        {
            bool wasHardBanned;
            lock (_throttleLock)
            {
                wasHardBanned = _hardBanUntilUtc.HasValue;
                _consecutiveThrottles = 0;
                _throttledUntilUtc = null;
                _hardBanUntilUtc = null;
            }

            if (wasHardBanned)
            {
                PersistHardBanState();
            }
        }

        /// <summary>
        /// Sends a POST request for OAuth authentication with Basic Auth credentials
        /// </summary>
        /// <param name="url">Url to POST to</param>
        /// <param name="formFields">Dictionary with key/value pairs to send as form-encoded body</param>
        /// <param name="headerFields">NameValueCollection with the fields to add to the header sent to the server with the request</param>
        /// <returns>The website contents returned by the webserver after posting the data</returns>
        /// <exception cref="Exceptions.ThrottledException">Thrown when the web server indicates too many requests have been made (HTTP 429).</exception>
        /// <exception cref="Exceptions.TwoFactorAuthenticationIncorrectException">Thrown when the web server indicates the two-factor code was incorrect (HTTP 400).</exception>
        /// <exception cref="Exceptions.TwoFactorAuthenticationRequiredException">Thrown when the web server indicates two-factor authentication is required (HTTP 412).</exception>
        public async Task<string> OAuthPost(Uri url, Dictionary<string, string> formFields, NameValueCollection headerFields)
        {
            var request = new HttpRequestMessage
            {
                Method = HttpMethod.Post,
                RequestUri = url
            };

            if (headerFields != null)
            {
                foreach (string headerField in headerFields)
                {
                    request.Headers.Add(headerField, headerFields[headerField]);
                }
            }

            _ = request.Headers.TryAddWithoutValidation("User-Agent", "android:com.ringapp");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            string json = JsonSerializer.Serialize(formFields);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await _httpClient.SendAsync(request);

            if (response == null)
            {
                return null;
            }

            string responseText = await response.Content.ReadAsStringAsync();
            // Why: the body holds access and refresh tokens, and the raw log is written to disk. Log only the status.
            ApiRawLogger.Raise(request.Method.Method, url.ToString(), (int)response.StatusCode, "<authentication response redacted>");

            switch (response.StatusCode)
            {
                case HttpStatusCode.BadRequest:
                    if (responseText.Contains("Too many requests", StringComparison.InvariantCultureIgnoreCase))
                    {
                        ApiRawLogger.LogEvent("Auth", "Throttled (HTTP 429/400 too many requests)");
                        throw new Exceptions.ThrottledException() { RetryAfter = ParseRetryAfter(response) };
                    }

                    if (responseText.Contains("Verification Code is invalid or expired", StringComparison.InvariantCultureIgnoreCase))
                    {
                        ApiRawLogger.LogEvent("Auth", "Two-factor code incorrect or expired");
                        throw new Exceptions.TwoFactorAuthenticationIncorrectException();
                    }

                    break;

                case HttpStatusCode.PreconditionFailed:
                    ApiRawLogger.LogEvent("Auth", "Two-factor authentication required");
                    throw new Exceptions.TwoFactorAuthenticationRequiredException();

                case HttpStatusCode.Unauthorized:
                    ApiRawLogger.LogEvent("Auth", "Authentication failed (401 unauthorized)");
                    throw new Exceptions.AuthenticationFailedException();

                default:
                    if (!response.IsSuccessStatusCode)
                    {
                        // Why: status and response headers only, never the body. A successful body carries tokens,
                        // and headers (server, cf-ray) show whether Ring's edge or the API rejected the request.
                        ApiRawLogger.LogEvent("Auth", $"Authentication failed (HTTP {(int)response.StatusCode}) {OAuthErrorDiagnostics.DescribeHeaders(response)}");
                        throw new Exceptions.AuthenticationFailedException($"Ring API returned HTTP {(int)response.StatusCode} ({response.StatusCode}) [{OAuthErrorDiagnostics.DescribeHeaders(response)}]: {responseText}");
                    }

                    break;
            }

            return responseText ?? null;
        }

        /// <summary>
        /// Sends a POST request with a raw JSON body string
        /// </summary>
        public async Task<string> JsonPostRaw(Uri url, string jsonBody, NameValueCollection headerFields)
        {
            var request = new HttpRequestMessage
            {
                Method = HttpMethod.Post,
                RequestUri = url
            };

            if (headerFields != null)
            {
                foreach (string headerField in headerFields)
                {
                    _ = request.Headers.TryAddWithoutValidation(headerField, headerFields[headerField]);
                }
            }

            _ = request.Headers.TryAddWithoutValidation("User-Agent", "android:com.ringapp");

            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await _httpClient.SendAsync(request);
            if (response == null)
            {
                return null;
            }

            string responseText = await response.Content.ReadAsStringAsync();
            ApiRawLogger.Raise(request.Method.Method, url.ToString(), (int)response.StatusCode, responseText);
            return responseText;
        }

        /// <summary>
        /// Sends a POST request using the url encoded form method
        /// </summary>
        /// <param name="url">Url to POST to</param>
        /// <param name="formFields">Dictonary with key/value pairs containing the forms data to POST to the webserver</param>
        /// <param name="headerFields">NameValueCollection with the fields to add to the header sent to the server with the request</param>
        /// <returns>The website contents returned by the webserver after posting the data</returns>
        /// <exception cref="Exceptions.ThrottledException">Thrown when the web server indicates too many requests have been made (HTTP 429).</exception>
        /// <exception cref="Exceptions.TwoFactorAuthenticationIncorrectException">Thrown when the web server indicates the two-factor code was incorrect (HTTP 400).</exception>
        /// <exception cref="Exceptions.TwoFactorAuthenticationRequiredException">Thrown when the web server indicates two-factor authentication is required (HTTP 412).</exception>
        public async Task<string> FormPost(Uri url, Dictionary<string, string> formFields, NameValueCollection headerFields)
        {
            // Construct the POST request which performs the login
            var request = new HttpRequestMessage
            {
                Method = HttpMethod.Post,
                RequestUri = url
            };

            if (headerFields != null)
            {
                foreach (string headerField in headerFields)
                {
                    request.Headers.Add(headerField, headerFields[headerField]);
                }
            }

            // Always add the User-Agent header
            _ = request.Headers.TryAddWithoutValidation("User-Agent", "android:com.ringapp");

            // Add Accept header for JSON responses
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            // Set the content for the HTTP request
            request.Content = new FormUrlEncodedContent(formFields);

            // Receive the response from the webserver
            HttpResponseMessage response = await _httpClient.SendAsync(request);

            // Make sure the webserver has sent a response
            if (response == null)
            {
                return null;
            }

            // Get the response body
            string responseText = await response.Content.ReadAsStringAsync();
            ApiRawLogger.Raise(request.Method.Method, url.ToString(), (int)response.StatusCode, responseText);

            switch (response.StatusCode)
            {
                case HttpStatusCode.BadRequest:
                    // Check if the response is HTTP 429 Too Many Requests throttling
                    if (responseText.Contains("Too many requests", StringComparison.InvariantCultureIgnoreCase))
                    {
                        throw new Exceptions.ThrottledException() { RetryAfter = ParseRetryAfter(response) };
                    }

                    // Check if the two factor authentication token was incorrect or has expired. HTTP 400 Bad Request.
                    if (responseText.Contains("Verification Code is invalid or expired", StringComparison.InvariantCultureIgnoreCase))
                    {
                        throw new Exceptions.TwoFactorAuthenticationIncorrectException();
                    }

                    break;

                case HttpStatusCode.PreconditionFailed:
                    // Multi factor authentication failed
                    throw new Exceptions.TwoFactorAuthenticationRequiredException();

                case HttpStatusCode.Unauthorized:
                    throw new Exceptions.AuthenticationFailedException();

                default:
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exceptions.AuthenticationFailedException($"Ring API returned HTTP {(int)response.StatusCode} ({response.StatusCode}) [{OAuthErrorDiagnostics.DescribeHeaders(response)}]: {responseText}");
                    }

                    break;
            }

            // Make sure the response content is available
            return responseText ?? null;
        }

        /// <summary>
        /// The HTTP status Ring returned for a download, with the body bytes and any Retry-After wait.
        /// </summary>
        /// <param name="Status">The real HTTP status code of the response.</param>
        /// <param name="Bytes">The response body, whatever the status.</param>
        /// <param name="RetryAfter">The Retry-After wait from the response, when present.</param>
        public sealed record DownloadResult(HttpStatusCode Status, byte[] Bytes, TimeSpan? RetryAfter);

        /// <summary>
        /// Downloads the file from the provided Url
        /// </summary>
        /// <param name="url">Url to download the file from</param>
        /// <param name="bearerToken">Bearer token to authenticate the request with. Leave out to not authenticate the session.</param>
        /// <returns>Byte array with the file download</returns>
        /// <exception cref="Exceptions.ThrottledException">Thrown when Ring responds with HTTP 429. Carries the Retry-After wait.</exception>
        /// <exception cref="Exceptions.DownloadFailedException">Thrown for any other non-2xx response, so an error page is never returned as file data.</exception>
        public async Task<byte[]> DownloadFile(Uri url, string bearerToken = null, CancellationToken cancellationToken = default)
        {
            DownloadResult result = await DownloadFileWithStatus(url, bearerToken, cancellationToken);

            return result.Status == (HttpStatusCode)429
                ? throw new Exceptions.ThrottledException { StatusCode = result.Status, RetryAfter = result.RetryAfter }
                : !IsSuccessStatus(result.Status)
                ? throw new Exceptions.DownloadFailedException(url.ToString()) { StatusCode = result.Status }
                : result.Bytes;
        }

        /// <summary>
        /// True for HTTP 2xx status codes.
        /// </summary>
        private static bool IsSuccessStatus(HttpStatusCode status)
        {
            int code = (int)status;
            return code is >= 200 and <= 299;
        }

        /// <summary>
        /// Downloads the file from the provided Url and returns the real HTTP status alongside the body. Does not throw on non-success statuses.
        /// </summary>
        /// <param name="url">Url to download the file from</param>
        /// <param name="bearerToken">Bearer token to authenticate the request with. Leave out to not authenticate the session.</param>
        /// <returns>The status, body bytes and Retry-After wait of the response</returns>
        public async Task<DownloadResult> DownloadFileWithStatus(Uri url, string bearerToken = null, CancellationToken cancellationToken = default)
        {
            // The snapshot image read: no request while Ring holds a hard ban, so each probe does not count against the account.
            ThrowIfHardBanned();
            // Construct the request
            var request = new HttpRequestMessage
            {
                Method = HttpMethod.Get,
                RequestUri = url,
                Headers =
                {
                    { HttpRequestHeader.Accept.ToString(), "*/*" },
                    //{ HttpRequestHeader.Range.ToString(), "bytes 0" }
                }
            };

            request.Headers.Range = new RangeHeaderValue(0, null);

            // Check if the OAuth Bearer Authorization token should be added to the request
            if (!string.IsNullOrEmpty(bearerToken))
            {
                request.Headers.Add(HttpRequestHeader.Authorization.ToString(), $"Bearer {bearerToken}");
            }

            // Receive the response from the webserver
            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
            byte[] bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            ApiRawLogger.Raise("GET", url.ToString(), (int)response.StatusCode, $"<binary content, {bytes.Length} bytes>");
            return new DownloadResult(response.StatusCode, bytes, ParseRetryAfter(response));
        }

        /// <summary>
        /// Performs a HTTP request expecting a certain status code to be returned by the server
        /// </summary>
        /// <param name="url">Url of the request to make</param>
        /// <param name="httpMethod">The HTTP method to use to call the provided Url</param>
        /// <param name="expectedStatusCode">The expected HTTP status code to be replied by the Ring API. An exception will be thrown if the expectation was wrong. Leave NULL to just require any success (2xx) status rather than an exact match.</param>
        /// <param name="bodyContent">Content to send along with the request in the body. Leave NULL to not send along any content.</param>
        /// <param name="bearerToken">Bearer token to authenticate the request with. Leave out to not authenticate the session.</param>
        /// <exception cref="Exceptions.UnexpectedOutcomeException">Thrown if the actual HTTP response is different from what was expected (or, with no specific expectation, wasn't a success)</exception>
        public async Task SendRequestWithExpectedStatusOutcome(Uri url, HttpMethod httpMethod, HttpStatusCode? expectedStatusCode, string bodyContent = null, string bearerToken = null, CancellationToken cancellationToken = default)
        {
            // Carries the snapshot update PUT: no request while Ring holds a hard ban.
            ThrowIfHardBanned();
            using var request = new HttpRequestMessage(httpMethod, url);

            // Check if the OAuth Bearer Authorization token should be added to the request
            if (!string.IsNullOrEmpty(bearerToken))
            {
                request.Headers.Add(HttpRequestHeader.Authorization.ToString(), $"Bearer {bearerToken}");
            }

            if (bodyContent != null)
            {
                request.Content = new StringContent(bodyContent, Encoding.UTF8, "application/json");
            }

            // Send the HTTP request
            HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            // Read the body up front (even on error responses) so it can be captured for diagnostics
            // before we potentially throw below. This is the request-body counterpart of the
            // response-body captured by GetContents/SendRequest - previously this method (used by
            // every device-control/setter call: SetLight, SetSiren, SetVolume, SetMotionZones,
            // SetGroupLights, SetLocationMode, UpdateSnapshot, etc.) never surfaced anything through
            // ApiRawLogger, leaving a large blind spot in the raw traffic log.
            string responseFromServer = await response.Content.ReadAsStringAsync(cancellationToken);
            ApiRawLogger.Raise(httpMethod.Method, url.ToString(), (int)response.StatusCode,
                bodyContent == null ? responseFromServer : $"REQUEST: {bodyContent}\nRESPONSE: {responseFromServer}");

            // Validate the resulting HTTP status against the expected status. A caller that didn't
            // provide one still gets checked against "any success" - every call site using this
            // method (SetLight, SetSiren, SetVolume, SetMotionDetection, SetChimeType,
            // SetDoNotDisturb, SetNightMode, SetLocationMode) used to pass NULL and get no
            // validation at all, silently treating a 404/422/500 error response as success.
            if (expectedStatusCode.HasValue)
            {
                if (response.StatusCode != expectedStatusCode.Value)
                {
                    throw new Exceptions.UnexpectedOutcomeException(response.StatusCode, expectedStatusCode.Value) { ResponseBody = TruncateForLog(responseFromServer) };
                }
            }
            else if (!response.IsSuccessStatusCode)
            {
                throw new Exceptions.UnexpectedOutcomeException(response.StatusCode) { ResponseBody = TruncateForLog(responseFromServer) };
            }
        }

        /// <summary>
        /// Form-encoded (application/x-www-form-urlencoded) counterpart of
        /// <see cref="SendRequestWithExpectedStatusOutcome"/>, for legacy clients_api endpoints such as
        /// PUT doorbots/{id} that reject JSON bodies with HTTP 422. Same bearer-token handling and
        /// status validation.
        /// </summary>
        /// <param name="url">Url of the request to make</param>
        /// <param name="httpMethod">The HTTP method to use to call the provided Url</param>
        /// <param name="formFields">Form fields to send as the request body</param>
        /// <param name="bearerToken">Bearer token to authenticate the request with. Leave out to not authenticate the session.</param>
        /// <exception cref="Exceptions.UnexpectedOutcomeException">Thrown if the response wasn't a success (2xx)</exception>
        public async Task SendFormRequestWithExpectedStatusOutcome(Uri url, HttpMethod httpMethod, Dictionary<string, string> formFields, string bearerToken = null, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(httpMethod, url);

            if (!string.IsNullOrEmpty(bearerToken))
            {
                request.Headers.Add(HttpRequestHeader.Authorization.ToString(), $"Bearer {bearerToken}");
            }

            request.Content = new FormUrlEncodedContent(formFields);
            string requestBody = await request.Content.ReadAsStringAsync(cancellationToken);

            HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
            string responseFromServer = await response.Content.ReadAsStringAsync(cancellationToken);
            ApiRawLogger.Raise(httpMethod.Method, url.ToString(), (int)response.StatusCode, $"REQUEST: {requestBody}\nRESPONSE: {responseFromServer}");

            if (!response.IsSuccessStatusCode)
            {
                throw new Exceptions.UnexpectedOutcomeException(response.StatusCode) { ResponseBody = TruncateForLog(responseFromServer) };
            }
        }

        /// <summary>
        /// Sends a HttpRequest to the Ring API server
        /// </summary>
        /// <typeparam name="T">Type of entity to try to parse the result from the Ring API in</typeparam>
        /// <param name="url">Url of the request to make</param>
        /// <param name="httpMethod">The HTTP method to use to call the provided Url</param>
        /// <param name="bodyContent">Content to send along with the request in the body. Leave NULL to not send along any content.</param>
        /// <param name="bearerToken">Bearer token to authenticate the request with. Leave out to not authenticate the session.</param>
        /// <returns>Contents of the result returned by the Ring API parsed in the type T provided</returns>
        public async Task<T> SendRequest<T>(Uri url, HttpMethod httpMethod, string bodyContent, string bearerToken = null, CancellationToken cancellationToken = default)
        {
            // Make the request and get the body contents of the response
            string response = await SendRequest(url, httpMethod, bodyContent, bearerToken, cancellationToken);

            // Try parsing the response to the type provided with this method
            T responseEntity = JsonSerializer.Deserialize<T>(response);
            return responseEntity;
        }

        /// <summary>
        /// Sends a HttpRequest to the Ring API server
        /// </summary>
        /// <param name="url">Url of the request to make</param>
        /// <param name="httpMethod">The HTTP method to use to call the provided Url</param>
        /// <param name="bodyContent">Content to send along with the request in the body. Leave NULL to not send along any content.</param>
        /// <param name="bearerToken">Bearer token to authenticate the request with. Leave out to not authenticate the session.</param>
        /// <param name="cancellationToken">Cancellation token to allow cancelling the request</param>
        /// <returns>Contents of the result returned by the Ring API</returns>
        public async Task<string> SendRequest(Uri url, HttpMethod httpMethod, string bodyContent, string bearerToken = null, CancellationToken cancellationToken = default)
        {
            using var request = new HttpRequestMessage(httpMethod, url);

            // Check if the OAuth Bearer Authorization token should be added to the request
            if (!string.IsNullOrEmpty(bearerToken))
            {
                request.Headers.Add(HttpRequestHeader.Authorization.ToString(), $"Bearer {bearerToken}");
            }

            if (bodyContent != null)
            {
                request.Content = new StringContent(bodyContent, Encoding.UTF8, "application/json");
            }

            // Send the HTTP request
            HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);

            // Get the response body and return it
            string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            ApiRawLogger.Raise(httpMethod.Method, url.ToString(), (int)response.StatusCode, responseBody);
            return responseBody;
        }
    }
}
