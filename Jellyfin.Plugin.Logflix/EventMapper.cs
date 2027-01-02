using System.Globalization;
using System.Text.RegularExpressions;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Turns what Jellyfin reports into events for Logflix.</summary>
public static partial class EventMapper
{
    public static IEnumerable<PlaybackEvent> FromStop(BaseItem item, bool finished, long? positionTicks, DateTimeOffset at)
    {
        if (finished)
        {
            return EventsFor(PlaybackEvent.Finished, item, at);
        }

        // A position in a file with several episodes does not tell how far into one of them it is.
        if (positionTicks is not { } position || item.RunTimeTicks is not { } runtime || item is Episode { IndexNumberEnd: not null })
        {
            return [];
        }

        return EventsFor(PlaybackEvent.Stopped, item, at).Select(stop => stop with
        {
            PositionSeconds = position / TimeSpan.TicksPerSecond,
            RuntimeSeconds = runtime / TimeSpan.TicksPerSecond,
        });
    }

    public static IEnumerable<PlaybackEvent> FromUserData(BaseItem item, UserItemData data, UserDataSaveReason reason, DateTimeOffset at) =>
        reason switch
        {
            UserDataSaveReason.TogglePlayed when data.Played => EventsFor(PlaybackEvent.MarkedPlayed, item, at),
            // Jellyfin gives this reason to the heart, and to the thumbs of older apps.
            UserDataSaveReason.UpdateUserRating when data.IsFavorite => EventsFor(PlaybackEvent.Favorite, item, at),
            _ => [],
        };

    public static IEnumerable<PlaybackEvent> FromPlay(BaseItem item, DateTimeOffset? at, bool isPreview) =>
        EventsFor(isPreview ? PlaybackEvent.ImportPreview : PlaybackEvent.Imported, item, at);

    /// <param name="item">A movie or a show.</param>
    public static PlaybackEvent FromLibrary(BaseItem item) => EventsFor(PlaybackEvent.Owned, item, null).Single();

    /// <summary>What to call an item in the user's status, such as "Severance S01E02".</summary>
    private static string NameOf(BaseItem item) =>
        item switch
        {
            Episode { ParentIndexNumber: { } season, IndexNumber: { } number } episode => $"{episode.SeriesName} S{season:00}E{number:00}",
            Episode episode => $"{episode.SeriesName}: {episode.Name}",
            { ProductionYear: { } year } => $"{item.Name} ({year})",
            _ => item.Name,
        };

    private static IEnumerable<PlaybackEvent> EventsFor(string type, BaseItem item, DateTimeOffset? at) =>
        // What is played is an episode, never a show as a whole.
        item is Series && type is not (PlaybackEvent.Favorite or PlaybackEvent.Owned)
            ? []
            : Describe(item).Select(described => new PlaybackEvent { Type = type, Item = described, Name = NameOf(item), At = at });

    internal static IEnumerable<MediaItem> Describe(BaseItem item)
    {
        switch (item)
        {
            case Movie or Series:
                yield return new MediaItem
                {
                    MediaType = item is Movie ? "movie" : "series",
                    TmdbId = TmdbIdOf(item),
                    ImdbId = ImdbIdOf(item),
                    TvdbId = TvdbIdOf(item),
                };
                break;

            case Episode episode:
                var described = new MediaItem
                {
                    MediaType = "episode",
                    ShowTmdbId = TmdbIdOf(episode.Series),
                    ShowImdbId = ImdbIdOf(episode.Series),
                    ShowTvdbId = TvdbIdOf(episode.Series),
                    SeasonNumber = episode.ParentIndexNumber,
                    EpisodeNumber = episode.IndexNumber,
                    ImdbId = ImdbIdOf(item),
                    TvdbId = TvdbIdOf(item),
                };
                yield return described;

                // One file can hold several episodes. The IDs are those of the first.
                for (var number = episode.IndexNumber + 1; number <= episode.IndexNumberEnd; number++)
                {
                    yield return described with { EpisodeNumber = number, ImdbId = null, TvdbId = null };
                }

                break;
        }
    }

    internal static int? TmdbIdOf(BaseItem? item) =>
        int.TryParse(item?.GetProviderId(MetadataProvider.Tmdb), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : null;

    private static string? ImdbIdOf(BaseItem? item) => IdOf(item, MetadataProvider.Imdb, ImdbPattern());

    private static string? TvdbIdOf(BaseItem? item) => IdOf(item, MetadataProvider.Tvdb, NumberPattern());

    /// <summary>The item's ID, unless someone typed something else there: Logflix would refuse the whole event.</summary>
    private static string? IdOf(BaseItem? item, MetadataProvider provider, Regex pattern) =>
        item?.GetProviderId(provider) is { } id && pattern.IsMatch(id) ? id : null;

    [GeneratedRegex(@"^tt[0-9]{1,10}\z")]
    private static partial Regex ImdbPattern();

    [GeneratedRegex(@"^[0-9]{1,10}\z")]
    private static partial Regex NumberPattern();
}
