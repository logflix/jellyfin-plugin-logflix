using System.Globalization;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;
using MediaBrowser.Model.Playlists;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

public sealed class WatchlistTests : IDisposable
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _a = Guid.NewGuid();
    private readonly Guid _b = Guid.NewGuid();
    private readonly Guid _c = Guid.NewGuid();
    private readonly Guid _own = Guid.NewGuid();
    private readonly string _folder = Directory.CreateTempSubdirectory("logflix").FullName;
    private readonly Playlist _playlist = new() { Id = Guid.NewGuid() };
    private readonly ILibraryManager _library = Substitute.For<ILibraryManager>();
    private readonly IPlaylistManager _playlists = Substitute.For<IPlaylistManager>();
    private readonly AccountStore _accounts;
    private readonly WatchlistPlaylists _watchlists;

    public WatchlistTests()
    {
        _library.GetItemById(_playlist.Id).Returns(_playlist);
        _playlists.CreatePlaylist(Arg.Any<PlaylistCreationRequest>()).Returns(new PlaylistCreationResult($"{_playlist.Id:N}"));
        _library.GetItemById(Arg.Is<Guid>(id => id != _playlist.Id)).Returns(call => new Movie { Id = call.Arg<Guid>() });
        _accounts = new AccountStore(_folder, NullLogger<AccountStore>.Instance);
        _accounts.Update(_userId, account => account with { Watchlist = new() });
        _watchlists = new WatchlistPlaylists(_accounts, _playlists, _library, Substitute.For<IProviderManager>(), Substitute.For<IFileSystem>(), new FakeTimeProvider());
    }

    private List<Guid> Entries
    {
        get => [.. _playlist.LinkedChildren.Select(entry => entry.ItemId!.Value)];
        set => _playlist.LinkedChildren = [.. value.Select(itemId => new LinkedChild { ItemId = itemId })];
    }

    [Fact]
    public async Task CreatesOnePlaylistThatOnlyTheUserSees()
    {
        await UpdateAsync(_a, _b);
        await UpdateAsync(_a, _b);

        Assert.Equal([_a, _b], Entries);
        await _playlists.Received(1).CreatePlaylist(Arg.Is<PlaylistCreationRequest>(request => request.UserId == _userId && request.Public == false));
        await _library.Received(1).UpdateItemAsync(_playlist, Arg.Any<BaseItem>(), Arg.Any<ItemUpdateType>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangesOnlyWhatItAdded()
    {
        await UpdateAsync(_a, _b);
        Entries = [_own, _a, _b, _c];

        // The user added the third one before it came on their watchlist.
        await UpdateAsync(_b, _c);
        Assert.Equal([_own, _b, _c], Entries);

        await UpdateAsync();
        Assert.Equal([_own, _c], Entries);
    }

    [Fact]
    public async Task DoesNotPutBackWhatTheUserTookOut()
    {
        await UpdateAsync(_a, _b);
        Entries = [_b];

        await UpdateAsync(_a, _b);
        Assert.Equal([_b], Entries);

        // Off the watchlist and on it again.
        await UpdateAsync(_b);
        await UpdateAsync(_a, _b);
        Assert.Equal([_a, _b], Entries);
    }

    [Fact]
    public async Task DeletingThePlaylistTurnsItOff()
    {
        await UpdateAsync(_a);
        _library.GetItemById(_playlist.Id).Returns((BaseItem?)null);

        await UpdateAsync(_a, _b);

        Assert.Null(_watchlists.Of(_userId));
        await _playlists.Received(1).CreatePlaylist(Arg.Any<PlaylistCreationRequest>());
    }

    [Fact]
    public async Task AnUpdateAskedForDuringAnotherIsNotLost()
    {
        _accounts.Update(_userId, account => account with { Watchlist = account.Watchlist!.Ask() });

        await UpdateAsync(_a);

        Assert.True(_accounts.Get(_userId).Watchlist is { IsDue: true });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TurningItOffKeepsThePlaylistOnlyForWhatTheUserAdded(bool hasOwn)
    {
        await UpdateAsync(_a, _b);
        Entries = hasOwn ? [_a, _own, _b] : [_a, _b];

        await _watchlists.TurnOffAsync(_userId);

        Assert.Null(_accounts.Get(_userId).Watchlist);
        _library.Received(hasOwn ? 0 : 1).DeleteItem(_playlist, Arg.Any<DeleteOptions>(), true);
        Assert.Equal(hasOwn ? [_own] : [_a, _b], Entries);
    }

    [Fact]
    public async Task InsertsEachItemAfterTheOneBeforeIt()
    {
        var (next, first) = (Guid.NewGuid(), Guid.NewGuid());
        await UpdateAsync(_a, _b, _c);
        Entries = [_own, _a, _b, _c];

        // The next episode of the second title, and a new title at the top.
        await UpdateAsync(first, _a, next, _c);

        Assert.Equal([first, _own, _a, next, _c], Entries);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("1", 2)]
    [InlineData("1 2 4", 5)]
    [InlineData("2 5", 1)]
    [InlineData("1 2 3 4 5", null)]
    public void GoesOnAfterTheLastPlayedEpisode(string played, int? next)
    {
        var episodes = Enumerable.Range(1, 5).Select(number => new Episode { Id = Guid.NewGuid(), IndexNumber = number }).ToList();
        var playedIds = played.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(number => episodes[int.Parse(number, CultureInfo.InvariantCulture) - 1].Id).ToHashSet();

        Assert.Equal(next, UserLibrary.NextOf(episodes, playedIds)?.IndexNumber);
    }

    public void Dispose()
    {
        _watchlists.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private Task UpdateAsync(params Guid[] wanted) => _watchlists.UpdateAsync(_userId, 1, wanted, TestContext.Current.CancellationToken);
}
