using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

// The classes in this collection replace a global of Jellyfin, so they take turns.
[Collection(nameof(ILibraryManager))]
public class EventMapperTests
{
    private static readonly DateTimeOffset _at = new(2026, 12, 28, 23, 30, 0, TimeSpan.FromHours(-3));
    private static readonly Series _series = WithIds(new Series { Id = Guid.NewGuid() }, tmdb: "1396", imdb: "tt0903747", tvdb: "81189");

    public EventMapperTests()
    {
        BaseItem.LibraryManager = Substitute.For<ILibraryManager>();
        BaseItem.LibraryManager.GetItemById(_series.Id).Returns(_series);
    }

    [Fact]
    public void FinishedMovie()
    {
        var sent = Assert.Single(EventMapper.FromStop(Movie(), finished: true, positionTicks: null, _at));

        Assert.Equal(PlaybackEvent.Finished, sent.Type);
        Assert.Equal(_at, sent.At);
        Assert.Equal(new MediaItem { MediaType = "movie", TmdbId = 603, ImdbId = "tt0133093" }, sent.Item);
        Assert.Null(sent.PositionSeconds);
    }

    [Fact]
    public void StoppedEpisode()
    {
        var sent = Assert.Single(EventMapper.FromStop(Episode(), finished: false, TimeSpan.FromMinutes(20).Ticks, _at));

        Assert.Equal(PlaybackEvent.Stopped, sent.Type);
        Assert.Equal(1200, sent.PositionSeconds);
        Assert.Equal(3000, sent.RuntimeSeconds);
        Assert.Equal(
            new MediaItem { MediaType = "episode", ShowTmdbId = 1396, ShowImdbId = "tt0903747", ShowTvdbId = "81189", SeasonNumber = 1, EpisodeNumber = 2, TvdbId = "349232" },
            sent.Item);
    }

    [Fact]
    public void FileWithSeveralEpisodes()
    {
        var file = Episode();
        file.IndexNumberEnd = 3;

        var items = EventMapper.FromStop(file, finished: true, positionTicks: null, _at).Select(sent => sent.Item).ToList();

        Assert.Equal([2, 3], items.Select(item => item.EpisodeNumber!.Value));
        Assert.Equal(["349232", null], items.Select(item => item.TvdbId));
        Assert.Empty(EventMapper.FromStop(file, finished: false, TimeSpan.FromMinutes(20).Ticks, _at));
    }

    [Fact]
    public void StopWithoutPosition() =>
        Assert.Empty(EventMapper.FromStop(Movie(), finished: false, positionTicks: null, _at));

    [Theory]
    [InlineData(UserDataSaveReason.TogglePlayed, true, false, PlaybackEvent.MarkedPlayed)]
    [InlineData(UserDataSaveReason.TogglePlayed, false, true, null)]
    [InlineData(UserDataSaveReason.UpdateUserRating, false, true, PlaybackEvent.Favorite)]
    [InlineData(UserDataSaveReason.UpdateUserRating, true, false, null)]
    [InlineData(UserDataSaveReason.PlaybackFinished, true, true, null)]
    [InlineData(UserDataSaveReason.PlaybackProgress, true, true, null)]
    [InlineData(UserDataSaveReason.Import, true, true, null)]
    public void UserData(UserDataSaveReason reason, bool played, bool favorite, string? expected)
    {
        var data = new UserItemData { Key = "key", Played = played, IsFavorite = favorite };

        Assert.Equal(expected, EventMapper.FromUserData(Movie(), data, reason, _at).SingleOrDefault()?.Type);
    }

    [Fact]
    public void OnlyAHeartCountsForAWholeShow()
    {
        var data = new UserItemData { Key = "key", Played = true, IsFavorite = true };

        Assert.Empty(EventMapper.FromUserData(_series, data, UserDataSaveReason.TogglePlayed, _at));
        var sent = Assert.Single(EventMapper.FromUserData(_series, data, UserDataSaveReason.UpdateUserRating, _at));
        Assert.Equal(new MediaItem { MediaType = "series", TmdbId = 1396, ImdbId = "tt0903747", TvdbId = "81189" }, sent.Item);
    }

    [Fact]
    public void OtherMediaIsIgnored() =>
        Assert.Empty(EventMapper.FromStop(new Audio(), finished: true, positionTicks: null, _at));

    [Fact]
    public void IdsOfTheWrongFormAreLeftOut()
    {
        var movie = WithIds(new Movie(), tmdb: "the-matrix", imdb: "0133093", tvdb: "12a");

        Assert.Equal(new MediaItem { MediaType = "movie" }, EventMapper.FromStop(movie, true, null, _at).Single().Item);
    }

    private static Movie Movie() => WithIds(new Movie(), tmdb: "603", imdb: "tt0133093");

    private static Episode Episode() => WithIds(
        new Episode { SeriesId = _series.Id, ParentIndexNumber = 1, IndexNumber = 2, RunTimeTicks = TimeSpan.FromMinutes(50).Ticks },
        tvdb: "349232");

    private static T WithIds<T>(T item, string? tmdb = null, string? imdb = null, string? tvdb = null)
        where T : BaseItem
    {
        foreach (var (provider, id) in new[] { (MetadataProvider.Tmdb, tmdb), (MetadataProvider.Imdb, imdb), (MetadataProvider.Tvdb, tvdb) })
        {
            if (id is not null)
            {
                item.SetProviderId(provider, id);
            }
        }

        return item;
    }
}
