using System.Collections.Immutable;
using MediaBrowser.Controller.Entities;

namespace Jellyfin.Plugin.Logflix;

/// <summary>A movie or an episode the user watched, as Logflix lists it.</summary>
/// <param name="Id">A new one when they unmark the title there and mark it again.</param>
/// <param name="TmdbId">For an episode, that of its show, like the other IDs.</param>
/// <param name="LastWatchedOn">The last day in their diary, or null without one.</param>
public record WatchedTitle(int Id, string MediaType, int TmdbId, string? ImdbId, int? TvdbId, int? SeasonNumber, int? EpisodeNumber, DateOnly? LastWatchedOn);

/// <summary>An unplayed item that the user watched on Logflix.</summary>
/// <param name="TitleIds">More than one for a file with several episodes.</param>
public record WatchedItem(Play Play, IReadOnlyList<int> TitleIds);

/// <summary>
/// Marks what the user watched on Logflix as played here, once they confirmed what that would change. It never unmarks
/// anything, and marks nothing twice, so that a title they unmark stays that way. Users who did not turn it on have none.
/// </summary>
public record WatchedSync
{
    public bool IsConfirmed { get; init; }

    /// <summary>Whether it runs as soon as Logflix can be reached.</summary>
    public bool IsDue { get; init; } = true;

    /// <summary>Whether the user logged in before the plugin asked for the permission to read what they watched.</summary>
    public bool NeedsLogin { get; init; }

    public DateTimeOffset? CheckedAt { get; init; }

    /// <summary>What the user has to confirm.</summary>
    public ImmutableList<Play> New { get; init; } = [];

    /// <summary>The titles that need nothing anymore, by their ID on Logflix.</summary>
    public ImmutableHashSet<int> Handled { get; init; } = [];

    /// <summary>The items the user unmarked since the last run, which Logflix still lists.</summary>
    public ImmutableHashSet<Guid> Unmarked { get; init; } = [];

    public WatchedSync Confirm() => this with { IsConfirmed = true, IsDue = true, New = [] };

    public IReadOnlyList<Play> ToMark(IEnumerable<WatchedItem> items) =>
        [.. items.Where(item => !Handled.IsSupersetOf(item.TitleIds) && !Unmarked.Contains(item.Play.ItemId)).Select(item => item.Play)];

    /// <summary>The unplayed items the user watched. A file with several episodes counts once they watched all of them.</summary>
    public static IEnumerable<WatchedItem> Match(IEnumerable<BaseItem> unplayed, IEnumerable<WatchedTitle> watched, DateTimeOffset now)
    {
        var titles = watched
            .SelectMany(title => KeysOf(title).Select(key => (Key: key, Title: title)))
            .ToLookup(entry => entry.Key, entry => entry.Title);
        foreach (var item in unplayed)
        {
            var found = EventMapper.Describe(item)
                .Select(part => KeysOf(part).SelectMany(key => titles[key]).FirstOrDefault())
                .ToList();
            if (found.Count > 0 && !found.Contains(null))
            {
                yield return new(new Play(item.Id, MiddayOf(found.Max(title => title!.LastWatchedOn), now)), [.. found.Select(title => title!.Id)]);
            }
        }
    }

    internal static IEnumerable<(string MediaType, string Id, int? Season, int? Episode)> KeysOf(MediaItem item) =>
        item.MediaType == "episode"
            ? KeysOf(item.MediaType, item.ShowTmdbId, item.ShowImdbId, item.ShowTvdbId, item.SeasonNumber, item.EpisodeNumber)
            : KeysOf(item.MediaType, item.TmdbId, item.ImdbId, item.TvdbId);

    internal static IEnumerable<(string MediaType, string Id, int? Season, int? Episode)> KeysOf(WatchedTitle title) =>
        KeysOf(title.MediaType, title.TmdbId, title.ImdbId, $"{title.TvdbId}", title.SeasonNumber, title.EpisodeNumber);

    internal static IEnumerable<(string MediaType, string Id, int? Season, int? Episode)> KeysOf(SkippedTitle title) =>
        KeysOf("episode", title.TmdbId, title.ImdbId, $"{title.TvdbId}", title.SeasonNumber, title.EpisodeNumber);

    /// <summary>One for each ID the title has, the TMDB ID first.</summary>
    internal static IEnumerable<(string MediaType, string Id, int? Season, int? Episode)> KeysOf(string mediaType, int? tmdbId, string? imdbId, string? tvdbId, int? season = null, int? episode = null)
    {
        (string Source, string? Id)[] ids = [("tmdb", $"{tmdbId}"), ("imdb", imdbId), ("tvdb", tvdbId)];
        return ids.Where(id => !string.IsNullOrEmpty(id.Id)).Select(id => (mediaType, $"{id.Source} {id.Id}", season, episode));
    }

    /// <summary>The middle of the day in the server's time, so that it is the same day in most other zones too.</summary>
    private static DateTimeOffset? MiddayOf(DateOnly? day, DateTimeOffset now) =>
        day is { } date && new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0))) is var midday ? (midday < now ? midday : now.ToLocalTime()) : null;
}
