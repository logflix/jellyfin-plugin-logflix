using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Entities;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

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
}
