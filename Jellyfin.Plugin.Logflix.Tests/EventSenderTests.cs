using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

public sealed class EventSenderTests : HttpMessageHandler, IDisposable
{
    private static readonly MediaItem _movie = new() { MediaType = "movie", TmdbId = 603 };

    private readonly Guid _userId = Guid.NewGuid();
    private readonly string _folder = Directory.CreateTempSubdirectory("logflix").FullName;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));
    private readonly List<(string Path, string Body, string? Token, string? Origin)> _requests = [];
    private readonly AccountStore _accounts;
    private readonly EventSender _sender;

    /// <summary>What Logflix answers. By default it takes every event.</summary>
    private Func<string, string, (HttpStatusCode Status, string Body)> _answer = (path, body) => (HttpStatusCode.OK, path == "/api/playback" ? Answer(body, _ => "done") : Tokens);

    public EventSenderTests()
    {
        _accounts = OpenStore();
        _accounts.Update(_userId, _ => new Account(new SignIn("https://logflix.test", "access", "refresh", _time.GetUtcNow(), _time.GetUtcNow().AddHours(1)), []));
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(this, disposeHandler: false));
        _sender = new EventSender(_accounts, new LogflixClient(factory, _time), _time, NullLogger<EventSender>.Instance);
    }

    private static string Tokens => """{"access_token":"access 2","refresh_token":"refresh 2","expires_in":3600}""";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private Account Account => _accounts.Get(_userId);

    [Fact]
    public async Task SendsWhatIsQueued()
    {
        Queue(PlaybackEvent.Finished);

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Empty(Account.Queue);
        var request = Assert.Single(_requests);
        Assert.Equal("Bearer access", request.Token);
        using var body = JsonDocument.Parse(request.Body);
        var sent = Assert.Single(body.RootElement.GetProperty("events").EnumerateArray());
        Assert.Equal("finished", sent.GetProperty("type").GetString());
        Assert.Equal("2026-12-28T12:00:00+00:00", sent.GetProperty("at").GetString());
        Assert.False(sent.TryGetProperty("positionSeconds", out _));
        Assert.Equal(603, sent.GetProperty("item").GetProperty("tmdbId").GetInt32());
    }

    [Fact]
    public async Task SendsLongQueuesInOrderAndInParts()
    {
        var ids = Enumerable.Range(0, 120).Select(_ => Queue(PlaybackEvent.Finished)).ToList();

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Equal([50, 50, 20], _requests.Select(request => IdsIn(request.Body).Count));
        Assert.Equal(ids, _requests.SelectMany(request => IdsIn(request.Body)));
    }

    [Fact]
    public async Task KeepsOnlyWhatLogflixWantsAgain()
    {
        var (done, retry, unmatched, invalid) = (Queue(PlaybackEvent.Finished), Queue(PlaybackEvent.Finished), Queue(PlaybackEvent.Finished), Queue(PlaybackEvent.Finished));
        var statuses = new Dictionary<string, string> { [done] = "done", [retry] = "retry", [unmatched] = "unmatched", [invalid] = "invalid" };
        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, id => statuses[id]));

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Equal(retry, Assert.Single(Account.Queue).Id);
    }

    [Fact]
    public async Task DropsAStopOnceTheFinishAfterItArrived()
    {
        var stop = Queue(PlaybackEvent.Stopped);
        Queue(PlaybackEvent.Finished);
        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, id => id == stop ? "retry" : "done"));

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Empty(Account.Queue);
    }

    [Fact]
    public async Task WaitsLongerAfterEachFailure()
    {
        Queue(PlaybackEvent.Finished);
        _answer = (_, _) => (HttpStatusCode.BadGateway, "");

        foreach (var (minutes, tries) in new[] { (0, 1), (1, 2), (1, 2), (1, 3), (3, 3), (1, 4) })
        {
            _time.Advance(TimeSpan.FromMinutes(minutes));
            await _sender.SyncAsync(_userId, Cancellation);
            Assert.Equal(tries, _requests.Count);
        }

        Assert.Single(Account.Queue);
    }

    [Fact]
    public void TheQueueAndSignInSurviveARestart()
    {
        var id = Queue(PlaybackEvent.Stopped);

        var reopened = OpenStore().Get(_userId);

        Assert.Equal(id, Assert.Single(reopened.Queue).Id);
        Assert.Equal(Account.SignIn, reopened.SignIn);
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Assert.Single(Directory.GetFiles(_folder))));
        }
    }

    [Fact]
    public async Task RefreshesTheTokenBeforeItExpires()
    {
        _time.Advance(TimeSpan.FromMinutes(56));
        Queue(PlaybackEvent.Finished);

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Equal(["/api/auth/oauth2/token", "/api/playback"], _requests.Select(request => request.Path));
        Assert.Contains("grant_type=refresh_token&refresh_token=refresh&", _requests[0].Body, StringComparison.Ordinal);
        Assert.Equal("https://logflix.test", _requests[0].Origin);
        Assert.Equal("Bearer access 2", _requests[1].Token);
        Assert.Equal("refresh 2", OpenStore().Get(_userId).SignIn!.RefreshToken);
    }

    [Fact]
    public async Task KeepsAnIdleSignInAlive()
    {
        _time.Advance(TimeSpan.FromHours(23));
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Empty(_requests);

        _time.Advance(TimeSpan.FromHours(1));
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Equal("refresh 2", Account.SignIn!.RefreshToken);
    }

    [Fact]
    public async Task ARevokedSignInEndsAndKeepsTheQueue()
    {
        Queue(PlaybackEvent.Finished);
        _answer = (path, _) => path == "/api/playback" ? (HttpStatusCode.Unauthorized, "") : (HttpStatusCode.BadRequest, """{"error":"invalid_grant"}""");

        await _sender.SyncAsync(_userId, Cancellation);
        Assert.NotNull(Account.SignIn);
        _time.Advance(TimeSpan.FromMinutes(1));
        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Null(Account.SignIn);
        Assert.Single(Account.Queue);
    }

    [Fact]
    public async Task ARefreshThatFailsForAnotherReasonKeepsTheSignIn()
    {
        _time.Advance(TimeSpan.FromDays(2));
        _answer = (_, _) => (HttpStatusCode.InternalServerError, "");

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.NotNull(Account.SignIn);
    }

    void IDisposable.Dispose()
    {
        _sender.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        _requests.Add((path, body, request.Headers.Authorization?.ToString(), request.Headers.TryGetValues("Origin", out var origin) ? origin.Single() : null));
        var (status, answer) = _answer(path, body);
        return new HttpResponseMessage(status) { Content = new StringContent(answer, null, "application/json") };
    }

    private static string Answer(string body, Func<string, string> status) =>
        JsonSerializer.Serialize(new { results = IdsIn(body).Select(id => new { id, status = status(id) }) });

    private static List<string> IdsIn(string body)
    {
        using var document = JsonDocument.Parse(body);
        return [.. document.RootElement.GetProperty("events").EnumerateArray().Select(sent => sent.GetProperty("id").GetString()!)];
    }

    private AccountStore OpenStore() => new(_folder, NullLogger<AccountStore>.Instance);

    private string Queue(string type)
    {
        var queued = new PlaybackEvent { Type = type, Item = _movie, At = _time.GetUtcNow() };
        _accounts.Update(_userId, account => account with { Queue = account.Queue.Add(queued) });
        return queued.Id;
    }
}
