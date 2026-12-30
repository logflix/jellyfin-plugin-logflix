using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MediaBrowser.Common.Net;

namespace Jellyfin.Plugin.Logflix;

public record DeviceCode(
    [property: JsonPropertyName("device_code")] string Code,
    [property: JsonPropertyName("user_code")] string UserCode,
    [property: JsonPropertyName("verification_uri")] string Address,
    [property: JsonPropertyName("verification_uri_complete")] string AddressWithCode,
    [property: JsonPropertyName("expires_in")] int ExpiresInSeconds,
    [property: JsonPropertyName("interval")] int IntervalSeconds);

/// <summary>What the plugin reads from Logflix.</summary>
/// <param name="Watchlist">The latest first.</param>
public record LogflixTitles(IReadOnlyList<WatchedTitle> Watched, IReadOnlyList<WatchlistTitle> Watchlist)
{
    /// <summary>Empty if Logflix does not send it yet.</summary>
    public IReadOnlyList<SkippedTitle> Skipped { get; init; } = [];
}

/// <summary>Logflix refused a sign-in request, and says why with a code of the OAuth standard.</summary>
public class SignInException(string error) : Exception($"Logflix refused the sign-in: {error}")
{
    public string Error { get; } = error;
}

/// <summary>The requests the plugin makes to Logflix.</summary>
public class LogflixClient(IHttpClientFactory httpClientFactory, TimeProvider time)
{
    private const string ClientId = "jellyfin";
    private const string Resource = "urn:logflix:playback";

    public Task<DeviceCode> RequestCodeAsync(string serverUrl, CancellationToken cancellationToken) =>
        PostFormAsync<DeviceCode>(serverUrl, "api/auth/device/code", new() { ["scope"] = "offline_access playback:write playback:read", ["resource"] = Resource }, cancellationToken);

    /// <summary>Asks whether the user allowed the code yet. Until then it throws <c>authorization_pending</c>.</summary>
    public Task<SignIn> RedeemCodeAsync(string serverUrl, string deviceCode, CancellationToken cancellationToken) =>
        RequestTokensAsync(serverUrl, new() { ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code", ["device_code"] = deviceCode }, cancellationToken);

    public Task<SignIn> RefreshAsync(SignIn signIn, CancellationToken cancellationToken) =>
        RequestTokensAsync(signIn.ServerUrl, new() { ["grant_type"] = "refresh_token", ["refresh_token"] = signIn.RefreshToken, ["resource"] = Resource }, cancellationToken);

    /// <summary>Returns the status Logflix gave each event, by the event's ID.</summary>
    public async Task<IReadOnlyDictionary<string, string>> SendAsync(SignIn signIn, IEnumerable<PlaybackEvent> events, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, AddressOf(signIn.ServerUrl, "api/playback"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", signIn.AccessToken);
        request.Content = JsonContent.Create(new { events = events.Select(sent => sent with { Name = null }) }, options: JsonSerializerOptions.Web);
        using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var answer = await response.Content.ReadFromJsonAsync<Answer>(cancellationToken).ConfigureAwait(false);
        return answer!.Results.ToDictionary(result => result.Id, result => result.Status);
    }

    public async Task<LogflixTitles> GetTitlesAsync(SignIn signIn, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, AddressOf(signIn.ServerUrl, "api/playback"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", signIn.AccessToken);
        using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LogflixTitles>(cancellationToken).ConfigureAwait(false))!;
    }

    private static Uri AddressOf(string serverUrl, string path) => new(new Uri(serverUrl.TrimEnd('/') + "/"), path);

    private async Task<SignIn> RequestTokensAsync(string serverUrl, Dictionary<string, string> form, CancellationToken cancellationToken)
    {
        var tokens = await PostFormAsync<Tokens>(serverUrl, "api/auth/oauth2/token", form, cancellationToken).ConfigureAwait(false);
        var now = time.GetUtcNow();
        return new SignIn(serverUrl, tokens.AccessToken, tokens.RefreshToken, now, now.AddSeconds(tokens.ExpiresInSeconds));
    }

    private async Task<T> PostFormAsync<T>(string serverUrl, string path, Dictionary<string, string> form, CancellationToken cancellationToken)
    {
        var address = AddressOf(serverUrl, path);
        using var request = new HttpRequestMessage(HttpMethod.Post, address);
        request.Content = new FormUrlEncodedContent(form.Append(new("client_id", ClientId)));
        // Logflix refuses a form without it, as one from a foreign website.
        request.Headers.Add("Origin", address.GetLeftPart(UriPartial.Authority));
        using var response = await SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
        {
            var refusal = await response.Content.ReadFromJsonAsync<Refusal>(cancellationToken).ConfigureAwait(false);
            throw new SignInException(refusal?.Error ?? "unknown");
        }

        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(cancellationToken).ConfigureAwait(false))!;
    }

    private Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        httpClientFactory.CreateClient(NamedClient.Default).SendAsync(request, cancellationToken);

    private record Tokens(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken,
        [property: JsonPropertyName("expires_in")] int ExpiresInSeconds);

    private record Refusal(string? Error);

    private record Answer(Result[] Results);

    private record Result(string Id, string Status);
}
