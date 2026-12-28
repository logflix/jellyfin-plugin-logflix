using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

// The classes in this collection replace a global of Jellyfin, so they take turns.
[Collection(nameof(ILibraryManager))]
public class ExternalUrlProviderTests
{
    [Fact]
    public void Paths()
    {
        var movie = new Movie();
        var series = new Series();
        Assert.Null(ExternalUrlProvider.PathOf(movie));

        movie.SetProviderId(MetadataProvider.Tmdb, "603");
        series.SetProviderId(MetadataProvider.Tmdb, "1396");
        Assert.Equal("movie/603", ExternalUrlProvider.PathOf(movie));
        Assert.Equal("tv/1396", ExternalUrlProvider.PathOf(series));
        Assert.Null(ExternalUrlProvider.PathOf(new Season()));
    }

    [Theory]
    [InlineData("1396", 0, 2, "tv/1396/seasons/0/episodes/2")]
    [InlineData("1396", 1, null, "tv/1396")]
    [InlineData("1396", null, 2, "tv/1396")]
    [InlineData(null, 1, 2, null)]
    public void EpisodePaths(string? showId, int? season, int? number, string? expected)
    {
        var series = new Series { Id = Guid.NewGuid() };
        if (showId is not null)
        {
            series.SetProviderId(MetadataProvider.Tmdb, showId);
        }

        BaseItem.LibraryManager = Substitute.For<ILibraryManager>();
        BaseItem.LibraryManager.GetItemById(series.Id).Returns(series);

        var episode = new Episode { SeriesId = series.Id, ParentIndexNumber = season, IndexNumber = number };

        Assert.Equal(expected, ExternalUrlProvider.PathOf(episode));
    }
}
