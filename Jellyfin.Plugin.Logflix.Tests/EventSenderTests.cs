using System.Net;
using System.Text.Json;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Plugin.Logflix.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using MediaBrowser.Model.Playlists;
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
    private readonly ILibraryManager _library = Substitute.For<ILibraryManager>();
    private readonly IPlaylistManager _playlists = Substitute.For<IPlaylistManager>();
    private readonly List<BaseItem> _items = [];
    private readonly IUserManager _users = Substitute.For<IUserManager>();
    private readonly AccountStore _accounts;
    private readonly WatchlistPlaylists _watchlists;
    private readonly LogflixClient _client;
    private readonly EventSender _sender;

    /// <summary>What Logflix answers. By default it takes every event.</summary>
    private Func<string, string, (HttpStatusCode Status, string Body)> _answer = (path, body) => (HttpStatusCode.OK, path == "/api/playback" ? Answer(body, _ => "done") : Tokens);

    public EventSenderTests()
    {
        _accounts = OpenStore();
        _accounts.Update(_userId, _ => new Account(new SignIn("https://logflix.test", "access", "refresh", _time.GetUtcNow(), _time.GetUtcNow().AddHours(1)), []));
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(this, disposeHandler: false));
        _watchlists = new WatchlistPlaylists(_accounts, _playlists, _library, Substitute.For<IProviderManager>(), Substitute.For<IFileSystem>(), _time);
        _client = new LogflixClient(factory, _time);
        _sender = new EventSender(_accounts, _client, new UserLibrary(_users, _library, Substitute.For<IUserDataManager>()), _watchlists, () => new PluginConfiguration(), _time, NullLogger<EventSender>.Instance);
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
    public async Task ImportsAPartAtATimeAfterWhatIsQueued()
    {
        var plays = StartImport(1200);
        var live = Queue(PlaybackEvent.Finished);

        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Equal([1, 500], _requests.Select(request => IdsIn(request.Body).Count));
        Assert.Equal(live, IdsIn(_requests[0].Body)[0]);
        Assert.Equal(plays.Skip(500), OpenStore().Get(_userId).Import!.Remaining);
        using var body = JsonDocument.Parse(_requests[1].Body);
        var first = body.RootElement.GetProperty("events")[0];
        Assert.Equal("imported", first.GetProperty("type").GetString());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("at").ValueKind);

        await _sender.SyncAsync(_userId, Cancellation);
        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Equal((false, 1200), (Account.Import!.IsRunning, Account.Import.Added));
    }

    [Fact]
    public async Task CountsWhatBecameOfAnImportAndTriesTheRestAgain()
    {
        var plays = StartImport(25);
        string[] answers = ["done", "unchanged", "retry"];
        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, id => IdsIn(body).IndexOf(id) is var index && index < 3 ? answers[index] : "unmatched"));
        // Deleted since the import started.
        _library.GetItemById(plays[24].ItemId).Returns((BaseItem?)null);

        await _sender.SyncAsync(_userId, Cancellation);

        var import = Account.Import!;
        Assert.Equal((1, 1), (import.Added, import.Unchanged));
        Assert.Equal(plays[3..24].Select(play => play.ItemId), import.NotFound);
        Assert.Equal(plays[2], Assert.Single(import.Remaining));

        // It waits only once a whole part was refused.
        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, _ => "retry"));
        await _sender.SyncAsync(_userId, Cancellation);
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Equal(2, _requests.Count);

        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, _ => "done"));
        _time.Advance(TimeSpan.FromSeconds(2));
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Equal((false, 2), (Account.Import!.IsRunning, Account.Import.Added));
    }

    [Fact]
    public async Task TriesAnImportAgainWithinSecondsAndThenTellsWhy()
    {
        var normal = _answer;
        StartImport(1);
        Queue(PlaybackEvent.Finished);
        _answer = (_, _) => (HttpStatusCode.BadGateway, "");
        foreach (var seconds in new[] { 2, 4, 8 })
        {
            Assert.Null(_sender.ImportProblem(_userId));
            await _sender.SyncAsync(_userId, Cancellation);
            _time.Advance(TimeSpan.FromSeconds(seconds));
        }

        Assert.Equal("502", _sender.ImportProblem(_userId));

        // What was played live still waits longer, and does not hold up the import.
        _answer = normal;
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Null(_sender.ImportProblem(_userId));
        Assert.Equal((1, 1), (Account.Import!.Added, Account.Queue.Count));
    }

    [Fact]
    public async Task ImportsWhatThePreviewFoundOnceConfirmed()
    {
        var plays = StartImport(4);
        _accounts.Update(_userId, account => account with { Import = account.Import! with { IsPreview = true } });
        string[] answers = ["unchanged", "done", "unmatched", "done"];
        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, id => answers[IdsIn(body).IndexOf(id)]));

        await _sender.SyncAsync(_userId, Cancellation);
        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Contains("importPreview", Assert.Single(_requests).Body, StringComparison.Ordinal);
        var preview = OpenStore().Get(_userId).Import!;
        Assert.Equal([plays[1], plays[3]], preview.New);
        Assert.Equal((false, 0, 1), (preview.IsRunning, preview.Added, preview.Unchanged));

        // The last one was marked as unplayed after the preview, and another one was played.
        _accounts.Update(_userId, account => account with { Import = account.Import!.Confirm([.. plays[..3], new Play(Guid.NewGuid(), null)]) });
        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, _ => "done"));
        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Single(IdsIn(_requests[1].Body));
        Assert.Contains("\"imported\"", _requests[1].Body, StringComparison.Ordinal);
        Assert.Equal((1, 1, false), (Account.Import!.Total, Account.Import.Added, Account.Import.IsRunning));
    }

    [Fact]
    public async Task AnImportThatWasStoppedStaysStopped()
    {
        StartImport(600);
        _answer = (_, body) =>
        {
            _accounts.Update(_userId, account => account with { Import = account.Import!.Stop() });
            return (HttpStatusCode.OK, Answer(body, _ => "done"));
        };

        await _sender.SyncAsync(_userId, Cancellation);
        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Single(_requests);
        Assert.Equal((true, false, 500), (Account.Import!.IsStopped, Account.Import.IsRunning, Account.Import.Added));
    }

    [Fact]
    public void ReadsAnAccountFromBeforeImports()
    {
        Queue(PlaybackEvent.Finished);
        var file = Assert.Single(Directory.GetFiles(_folder));
        var saved = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!.AsObject();
        Assert.True(saved.Remove("import"));
        File.WriteAllText(file, saved.ToJsonString());

        var reopened = OpenStore().Get(_userId);

        Assert.Null(reopened.Import);
        Assert.Single(reopened.Queue);
    }

    [Fact]
    public async Task RemembersTheLastTitleLogflixTook()
    {
        Queue(PlaybackEvent.Finished, "Alien (1979)");
        var unknown = Queue(PlaybackEvent.Finished, "Holiday 2019");
        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, id => id == unknown ? "unmatched" : "done"));

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Equal(new LastSent("Alien (1979)", _time.GetUtcNow()), OpenStore().Get(_userId).LastSent);
        Assert.DoesNotContain("Alien", _requests[0].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task KeepsNothingForAUserWhoLogsOutMeanwhile()
    {
        Queue(PlaybackEvent.Finished, "Alien (1979)");
        _answer = (_, body) =>
        {
            _accounts.Remove(_userId);
            return (HttpStatusCode.OK, Answer(body, _ => "done"));
        };

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Empty(_accounts.UserIds);
    }

    [Fact]
    public async Task IsFailingUntilATryWorksOrTheUserLogsInAgain()
    {
        var normal = _answer;
        Queue(PlaybackEvent.Finished);
        _answer = (_, _) => (HttpStatusCode.BadGateway, "");
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.True(_sender.IsFailing(_userId));

        _answer = normal;
        _time.Advance(TimeSpan.FromMinutes(1));
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.False(_sender.IsFailing(_userId));

        Queue(PlaybackEvent.Finished);
        _answer = (_, _) => (HttpStatusCode.BadGateway, "");
        await _sender.SyncAsync(_userId, Cancellation);
        _sender.StartOver(_userId);
        Assert.False(_sender.IsFailing(_userId));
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
    public async Task ReadsWhatWasWatchedOnceItIsDueAndAfterWhatIsQueued()
    {
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Empty(_requests);

        Queue(PlaybackEvent.Finished);
        _accounts.Update(_userId, account => account with { WatchedSync = new WatchedSync() });
        _answer = (_, body) => (HttpStatusCode.OK, body.Length > 0 ? Answer(body, _ => "done") : """{"watched":[{"id":1,"mediaType":"movie","tmdbId":603,"seasonNumber":null,"episodeNumber":null,"lastWatchedOn":"2026-12-27"}]}""");
        await _sender.SyncAsync(_userId, Cancellation);
        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Equal([true, false], _requests.Select(request => request.Body.Length > 0));
        // With nothing to mark there is nothing to confirm.
        Assert.True(OpenStore().Get(_userId).WatchedSync is { IsConfirmed: true, IsDue: false, CheckedAt: not null });
    }

    [Fact]
    public async Task ReadsWhatWasSkippedOnlyIfLogflixSendsIt()
    {
        _answer = (_, _) => (HttpStatusCode.OK, """{"watched":[],"watchlist":[]}""");
        Assert.Empty((await _client.GetTitlesAsync(Account.SignIn!, Cancellation)).Skipped);

        // It can also send what this version does not know.
        _answer = (_, _) => (HttpStatusCode.OK, """{"watched":[],"watchlist":[],"skipped":[{"tmdbId":1399,"imdbId":"tt0944947","tvdbId":null,"seasonNumber":2,"episodeNumber":null}],"other":[1]}""");
        Assert.Equal([new SkippedTitle(1399, "tt0944947", null, 2, null)], (await _client.GetTitlesAsync(Account.SignIn!, Cancellation)).Skipped);
    }

    [Fact]
    public async Task ASignInWithoutThePermissionToReadHasToBeRenewed()
    {
        _accounts.Update(_userId, account => account with { WatchedSync = new WatchedSync(), Watchlist = new Watchlist() });
        _answer = (_, _) => (HttpStatusCode.Forbidden, "");

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.True(Account is { WatchedSync: { NeedsLogin: true, IsDue: false }, Watchlist: { NeedsLogin: true, IsDue: false } });
        Assert.NotNull(Account.SignIn);
        Assert.False(_sender.IsFailing(_userId));
    }

    [Fact]
    public async Task WhatIsPlayedDoesNotWaitForAReadThatFails()
    {
        _accounts.Update(_userId, account => account with { WatchedSync = new WatchedSync() });
        _answer = (_, body) => body.Length > 0 ? (HttpStatusCode.OK, Answer(body, _ => "done")) : (HttpStatusCode.InternalServerError, "");
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.True(_sender.IsFailing(_userId));

        Queue(PlaybackEvent.Finished);
        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Empty(Account.Queue);
        Assert.True(Account.WatchedSync is { IsDue: true });
    }

    [Fact]
    public async Task AChangeWhileItReadsWins()
    {
        _accounts.Update(_userId, account => account with { WatchedSync = new WatchedSync { IsConfirmed = true } });
        _answer = (_, _) =>
        {
            _accounts.Update(_userId, account => account with { WatchedSync = null });
            return (HttpStatusCode.OK, """{"watched":[]}""");
        };

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Null(Account.WatchedSync);
    }

    [Fact]
    public async Task AnUpdateOfTheWatchlistThatFailsIsTriedAgain()
    {
        var playlist = new Playlist { Id = Guid.NewGuid() };
        _library.GetItemById(playlist.Id).Returns(playlist);
        _playlists.CreatePlaylist(Arg.Any<PlaylistCreationRequest>()).Returns(_ => throw new IOException(), _ => new PlaylistCreationResult($"{playlist.Id:N}"));
        _accounts.Update(_userId, account => account with { Watchlist = new Watchlist() });
        _answer = (_, _) => (HttpStatusCode.OK, """{"watched":[],"watchlist":[]}""");

        await _sender.SyncAsync(_userId, Cancellation);
        Assert.True(Account.Watchlist is { IsDue: true });
        Assert.True(_sender.IsFailing(_userId));

        _time.Advance(TimeSpan.FromMinutes(1));
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.True(Account.Watchlist is { IsDue: false, CheckedAt: not null } watchlist && watchlist.PlaylistId == playlist.Id);
        Assert.False(_sender.IsFailing(_userId));
    }

    [Fact]
    public async Task SendsWhatIsInTheLibraryOnce()
    {
        var (matrix, lost, holiday) = (Add(new Movie(), "603"), Add(new Series(), "4607"), Add(new Movie(), null));
        _accounts.Update(_userId, account => account with { Owned = new OwnedSync() });
        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, id => IdsIn(body).IndexOf(id) == 0 ? "done" : "retry"));

        await _sender.SyncAsync(_userId, Cancellation);

        using var first = JsonDocument.Parse(Assert.Single(_requests).Body);
        Assert.Equal(
            [("owned", "movie", 603), ("owned", "series", 4607)],
            first.RootElement.GetProperty("events").EnumerateArray().Select(sent => (sent.GetProperty("type").GetString(), sent.GetProperty("item").GetProperty("mediaType").GetString(), sent.GetProperty("item").GetProperty("tmdbId").GetInt32())));
        Assert.Equal([matrix.Id], OpenStore().Get(_userId).Owned!.Sent);
        Assert.True(_sender.IsFailing(_userId));

        _answer = (_, body) => (HttpStatusCode.OK, Answer(body, _ => "done"));
        _time.Advance(TimeSpan.FromMinutes(1));
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Single(IdsIn(_requests[1].Body));
        Assert.True(Account.Owned is { IsDue: false } owned && owned.Sent.SetEquals([matrix.Id, lost.Id]));

        // The next run has nothing new.
        _accounts.Update(_userId, account => account with { Owned = account.Owned! with { IsDue = true } });
        await _sender.SyncAsync(_userId, Cancellation);
        Assert.Equal(2, _requests.Count);
        Assert.DoesNotContain(holiday.Id, Account.Owned!.Sent);
    }

    [Fact]
    public async Task StopsSendingTheLibraryOnceItIsTurnedOff()
    {
        for (var id = 1; id <= 501; id++)
        {
            Add(new Movie(), $"{id}");
        }

        _accounts.Update(_userId, account => account with { Owned = new OwnedSync() });
        _answer = (_, body) =>
        {
            _accounts.Update(_userId, account => account with { Owned = null });
            return (HttpStatusCode.OK, Answer(body, _ => "done"));
        };

        await _sender.SyncAsync(_userId, Cancellation);

        Assert.Single(_requests);
        Assert.Null(Account.Owned);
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
        _watchlists.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        var body = request.Content is { } content ? await content.ReadAsStringAsync(cancellationToken) : "";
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

    /// <summary>Puts a title in the user's only library.</summary>
    private BaseItem Add(BaseItem item, string? tmdbId)
    {
        if (_items.Count == 0)
        {
            var user = new User("alice", "test", "test");
            var (root, folder) = (Substitute.For<Folder>(), new CollectionFolder { Id = Guid.NewGuid() });
            _users.GetUserById(_userId).Returns(user);
            _users.GetUserById(user.Id).Returns(user);
            _library.GetUserRootFolder().Returns(root);
            root.GetChildren(user, true).Returns([folder]);
            _library.GetItemList(Arg.Is<InternalItemsQuery>(query => query.ParentId == folder.Id && query.IsPlayed == null))
                .Returns(call => [.. _items.Skip(call.Arg<InternalItemsQuery>().StartIndex!.Value).Take(call.Arg<InternalItemsQuery>().Limit!.Value)]);
        }

        item.Id = Guid.NewGuid();
        if (tmdbId is not null)
        {
            item.SetProviderId(MetadataProvider.Tmdb, tmdbId);
        }

        _items.Add(item);
        return item;
    }

    private List<Play> StartImport(int count)
    {
        var plays = Enumerable.Range(0, count).Select(_ => new Play(Guid.NewGuid(), null)).ToList();
        foreach (var (index, play) in plays.Index())
        {
            var movie = new Movie { Name = $"Movie {index}", ProductionYear = 1999 };
            movie.SetProviderId(MetadataProvider.Tmdb, $"{index + 1}");
            _library.GetItemById(play.ItemId).Returns(movie);
        }

        _accounts.Update(_userId, account => account with { Import = new Import(count, [.. plays]) });
        return plays;
    }

    private string Queue(string type, string? name = null)
    {
        var queued = new PlaybackEvent { Type = type, Item = _movie, Name = name, At = _time.GetUtcNow() };
        _accounts.Update(_userId, account => account with { Queue = account.Queue.Add(queued) });
        return queued.Id;
    }
}
