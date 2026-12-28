using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Links movies, shows and episodes to their page on Logflix.</summary>
public class ExternalUrlProvider : IExternalUrlProvider
{
    public string Name => "Logflix";

    public IEnumerable<string> GetExternalUrls(BaseItem item)
    {
        var path = PathOf(item);
        return path is null ? [] : [$"{Plugin.Instance.Configuration.ServerUrl.TrimEnd('/')}/tmdb/{path}"];
    }

    internal static string? PathOf(BaseItem item) => item switch
    {
        Movie when EventMapper.TmdbIdOf(item) is { } id => $"movie/{id}",
        Series when EventMapper.TmdbIdOf(item) is { } id => $"tv/{id}",
        Episode { Series: { } series, ParentIndexNumber: { } season, IndexNumber: { } episode } when PathOf(series) is { } show =>
            $"{show}/seasons/{season}/episodes/{episode}",
        // Without its numbers, the closest is the show.
        Episode { Series: { } series } => PathOf(series),
        _ => null,
    };
}
