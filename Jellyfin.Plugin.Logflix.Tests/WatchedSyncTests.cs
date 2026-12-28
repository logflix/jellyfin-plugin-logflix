using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

[Collection(nameof(ILibraryManager))]
public class WatchedSyncTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 28, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly _day = new(2026, 12, 20);

    [Fact]
    public void FindsWhatWasWatchedByItsTmdbId()
    {
        var (watched, other) = (MovieOf(603), MovieOf(604));

        var item = Assert.Single(WatchedSync.Match([watched, other, new Movie()], [new(1, "movie", 603, null, null, null, null, _day), new(2, "episode", 604, null, null, 1, 1, null)], _now));

        Assert.Equal(watched.Id, item.Play.ItemId);
        Assert.Equal(new DateTime(2026, 12, 20, 12, 0, 0), item.Play.At?.LocalDateTime);
        Assert.Equal([1], item.TitleIds);
    }

    [Theory]
    [InlineData(MetadataProvider.Imdb, "tt0133093")]
    [InlineData(MetadataProvider.Tvdb, "169")]
    public void FindsWhatWasWatchedByAnotherId(MetadataProvider provider, string id)
    {
        var movie = new Movie { Id = Guid.NewGuid() };
        movie.SetProviderId(provider, id);

        Assert.Single(WatchedSync.Match([movie], [new(1, "movie", 603, "tt0133093", 169, null, null, _day)], _now));
        Assert.Empty(WatchedSync.Match([movie], [new(1, "movie", 169, null, null, null, null, _day)], _now));
    }

    [Theory]
    [InlineData(MetadataProvider.Tmdb, "1399")]
    [InlineData(MetadataProvider.Tvdb, "121361")]
    public void AFileWithSeveralEpisodesNeedsAllOfThem(MetadataProvider provider, string id)
    {
        var series = new Series { Id = Guid.NewGuid() };
        series.SetProviderId(provider, id);
        var library = Substitute.For<ILibraryManager>();
        library.GetItemById(series.Id).Returns(series);
        BaseItem.LibraryManager = library;
        var file = new Episode { Id = Guid.NewGuid(), SeriesId = series.Id, ParentIndexNumber = 1, IndexNumber = 1, IndexNumberEnd = 2 };
        WatchedTitle first = new(1, "episode", 1399, "tt0944947", 121361, 1, 1, _day);

        Assert.Empty(WatchedSync.Match([file], [first], _now));
        Assert.Equal([1, 2], WatchedSync.Match([file], [first, first with { Id = 2, EpisodeNumber = 2 }], _now).Single().TitleIds);
    }

    [Fact]
    public void HasNoDateWithoutADiaryEntryAndNoneInTheFuture()
    {
        var movie = MovieOf(603);
        DateTimeOffset? DateOf(DateOnly? day) => WatchedSync.Match([movie], [new(1, "movie", 603, null, null, null, null, day)], _now).Single().Play.At;

        Assert.Null(DateOf(null));
        Assert.Equal(_now, DateOf(new DateOnly(2026, 12, 30)));
    }

    [Fact]
    public void LeavesAloneWhatWasHandledOrUnmarked()
    {
        WatchedItem ItemOf(int titleId) => new(new Play(Guid.NewGuid(), null), [titleId]);
        var (handled, unmarked, other) = (ItemOf(1), ItemOf(2), ItemOf(3));
        var sync = new WatchedSync { Handled = [1], Unmarked = [unmarked.Play.ItemId] };

        Assert.Equal([other.Play], sync.ToMark([handled, unmarked, other]));
        // Watched again on Logflix, it has a new ID there.
        Assert.Equal([handled.Play], sync.ToMark([handled with { TitleIds = [4] }]));
    }

    private static Movie MovieOf(int tmdbId)
    {
        var movie = new Movie { Id = Guid.NewGuid() };
        movie.SetProviderId(MetadataProvider.Tmdb, $"{tmdbId}");
        return movie;
    }
}
