using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Novolis.IO.GitHub;

/// <summary>GitHub OAuth Device Authorization Grant client.</summary>
public sealed class GitHubDeviceAuth
{
    const int MaxHttpAttempts = 3;
    static readonly TimeSpan[] HttpRetryDelays =
    [
        TimeSpan.FromMilliseconds(150),
        TimeSpan.FromMilliseconds(500),
    ];
    static readonly Uri DeviceCodeEndpoint = new("https://github.com/login/device/code");
    static readonly Uri TokenEndpoint = new("https://github.com/login/oauth/access_token");
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    readonly HttpClient _http;

    /// <summary>Creates a client using a dedicated <see cref="HttpClient"/>.</summary>
    public GitHubDeviceAuth(HttpClient? httpClient = null)
    {
        // Android's native handler can dispose the Java response stream while
        // HttpClient is copying it. SocketsHttpHandler keeps this auth flow on the
        // managed implementation while preserving the injectable client for tests.
        _http = httpClient ?? new HttpClient(new SocketsHttpHandler());
        if (!_http.DefaultRequestHeaders.Accept.Any(h => h.MediaType == "application/json"))
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!_http.DefaultRequestHeaders.UserAgent.Any())
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("Novolis.IO.GitHub");
    }

    /// <summary>Requests a device/user code pair for <paramref name="clientId"/>.</summary>
    /// <remarks>
    /// OAuth Apps use <paramref name="scope"/> (e.g. <c>repo</c>).
    /// GitHub App client ids (<c>Iv1.</c>…) must not send scopes.
    /// </remarks>
    public async Task<DeviceCodeResponse> RequestDeviceCodeAsync(
        string clientId,
        string? scope = "repo",
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);

        var fields = new Dictionary<string, string> { ["client_id"] = clientId };
        var isGitHubApp = clientId.StartsWith("Iv", StringComparison.OrdinalIgnoreCase);
        if (!isGitHubApp && !string.IsNullOrWhiteSpace(scope))
            fields["scope"] = scope;

        var response = await PostFormAndReadAsync(DeviceCodeEndpoint, fields, cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Device code request failed ({response.StatusCode}): {response.Body}");

        var dto = JsonSerializer.Deserialize<DeviceCodeDto>(response.Body, JsonOptions)
            ?? throw new InvalidOperationException("Device code response was empty.");
        if (string.IsNullOrWhiteSpace(dto.DeviceCode) || string.IsNullOrWhiteSpace(dto.UserCode)
            || string.IsNullOrWhiteSpace(dto.VerificationUri))
            throw new InvalidOperationException($"Incomplete device code response: {response.Body}");

        var verify = new Uri(dto.VerificationUri);
        Uri complete;
        if (!string.IsNullOrWhiteSpace(dto.VerificationUriComplete)
            && Uri.TryCreate(dto.VerificationUriComplete, UriKind.Absolute, out var parsedComplete))
        {
            complete = parsedComplete;
        }
        else
        {
            var builder = new UriBuilder(verify)
            {
                Query = "user_code=" + Uri.EscapeDataString(dto.UserCode),
            };
            complete = builder.Uri;
        }

        return new DeviceCodeResponse
        {
            DeviceCode = dto.DeviceCode,
            UserCode = dto.UserCode,
            VerificationUri = verify,
            VerificationUriComplete = complete,
            Interval = TimeSpan.FromSeconds(Math.Max(1, dto.Interval)),
            ExpiresInSeconds = dto.ExpiresIn,
        };
    }

    /// <summary>Polls once for an access token.</summary>
    public async Task<DeviceTokenResult> PollForTokenAsync(
        string clientId,
        string deviceCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceCode);

        var response = await PostFormAndReadAsync(TokenEndpoint, new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["device_code"] = deviceCode,
            ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code",
        }, cancellationToken).ConfigureAwait(false);
        var dto = JsonSerializer.Deserialize<TokenDto>(response.Body, JsonOptions)
            ?? throw new InvalidOperationException("Token response was empty.");

        if (!string.IsNullOrWhiteSpace(dto.AccessToken))
            return new DeviceTokenResult(true, dto.AccessToken, null, null);

        return new DeviceTokenResult(false, null, dto.Error, dto.ErrorDescription);
    }

    /// <summary>
    /// Polls until a token is issued, the device code expires, or <paramref name="cancellationToken"/> fires.
    /// </summary>
    public async Task<string> WaitForAccessTokenAsync(
        string clientId,
        DeviceCodeResponse device,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(device);
        var deadline = DateTimeOffset.UtcNow.AddSeconds(Math.Max(1, device.ExpiresInSeconds));
        var interval = device.Interval;

        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DeviceTokenResult result;
            try
            {
                result = await PollForTokenAsync(clientId, device.DeviceCode, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (IsTransientHttpFailure(ex))
            {
                // Android drops the socket while the GitHub tab is in front. Keep polling
                // until the device code expires instead of abandoning a login that succeeded.
                await Task.Delay(interval, cancellationToken).ConfigureAwait(false);
                continue;
            }

            if (result.Success && !string.IsNullOrWhiteSpace(result.AccessToken))
                return result.AccessToken;

            if (!result.IsPending)
                throw new InvalidOperationException(result.ErrorDescription ?? result.Error ?? "Device authorization failed.");

            if (string.Equals(result.Error, "slow_down", StringComparison.OrdinalIgnoreCase))
                interval += TimeSpan.FromSeconds(5);

            await Task.Delay(interval, cancellationToken).ConfigureAwait(false);
        }

        throw new TimeoutException("GitHub device authorization timed out.");
    }

    async Task<HttpPostResult> PostFormAndReadAsync(
        Uri endpoint,
        IReadOnlyDictionary<string, string> fields,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var content = new FormUrlEncodedContent(fields);
                using var response = await _http.PostAsync(endpoint, content, cancellationToken)
                    .ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync(cancellationToken)
                    .ConfigureAwait(false);
                return new HttpPostResult(
                    response.IsSuccessStatusCode,
                    (int)response.StatusCode,
                    body);
            }
            catch (Exception exception) when (IsTransientHttpFailure(exception))
            {
                if (attempt + 1 >= MaxHttpAttempts)
                {
                    throw new HttpRequestException(
                        "GitHub connection failed while reading the response. Check your network and try again.",
                        exception);
                }

                await Task.Delay(HttpRetryDelays[attempt], cancellationToken).ConfigureAwait(false);
            }
        }
    }

    static bool IsTransientHttpFailure(Exception exception)
    {
        if (exception is OperationCanceledException)
            return false;

        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is HttpRequestException or IOException or ObjectDisposedException)
                return true;
        }

        return false;
    }

    readonly record struct HttpPostResult(bool IsSuccessStatusCode, int StatusCode, string Body);

    sealed class DeviceCodeDto
    {
        [JsonPropertyName("device_code")]
        public string? DeviceCode { get; set; }

        [JsonPropertyName("user_code")]
        public string? UserCode { get; set; }

        [JsonPropertyName("verification_uri")]
        public string? VerificationUri { get; set; }

        [JsonPropertyName("verification_uri_complete")]
        public string? VerificationUriComplete { get; set; }

        [JsonPropertyName("interval")]
        public int Interval { get; set; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }

    sealed class TokenDto
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("error_description")]
        public string? ErrorDescription { get; set; }
    }
}
