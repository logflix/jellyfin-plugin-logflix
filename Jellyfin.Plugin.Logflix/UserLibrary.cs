using System.Globalization;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.Logflix.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;

namespace Jellyfin.Plugin.Logflix;

public record Library(Guid Id, string Name);

/// <summary>What a user has in Jellyfin.</summary>
public class UserLibrary(IUserManager users, ILibraryManager library, IUserDataManager userData)
{
    private const int PageSize = 500;

    /// <summary>The libraries with movies or shows that the user can open, or null if there is no such user.</summary>
    public IReadOnlyList<Library>? LibrariesOf(Guid userId) =>
        users.GetUserById(userId) is not { } user
            ? null
            : [.. library.GetUserRootFolder().GetChildren(user, true)
                .Where(folder => folder is ICollectionFolder { CollectionType: null or CollectionType.movies or CollectionType.tvshows })
                .Select(folder => new Library(folder.Id, folder.Name))];

    public BaseItem? Find(Guid itemId) => library.GetItemById(itemId);

    /// <summary>What to call the items, movies first and then the episodes of each show in order.</summary>
    public IEnumerable<ImportTitle> TitlesOf(IEnumerable<Play> plays) =>
        plays.Select(play => (Item: Find(play.ItemId), Day: play.At?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
            .Select(play => (play.Item, play.Day, Episode: play.Item as Episode))
            .Where(play => play.Item is not null)
            .OrderBy(play => play.Episode?.SeriesName)
            .ThenBy(play => play.Episode?.ParentIndexNumber)
            .ThenBy(play => play.Episode?.IndexNumber)
            .ThenBy(play => play.Item!.SortName)
            .Select(play => play.Episode is { } episode
                ? new ImportTitle(episode.Series is { } series ? WithYear(series) : episode.SeriesName, NameOf(episode), play.Day)
                : new ImportTitle(null, WithYear(play.Item!), play.Day));

    private static string WithYear(BaseItem item) => item.ProductionYear is { } year ? $"{item.Name} ({year})" : item.Name;

    private static string NameOf(Episode episode) =>
        episode is { ParentIndexNumber: { } season, IndexNumber: { } number } ? $"S{season:00}E{number:00} {episode.Name}" : episode.Name;

    /// <summary>The movies and episodes the user played, of those they sync, oldest first.</summary>
    public IReadOnlyList<Play> PlaysOf(Guid userId, UserOptions options)
    {
        var user = users.GetUserById(userId)!;
        var plays = ItemsOf(user, options, BaseItemKind.Episode, isPlayed: true)
            .Chunk(PageSize)
            .SelectMany(items => userData.GetUserDataBatch(items, user) is var data
                ? items.Select(item => (Key: item.GetUserDataKeys()[0], Play: new Play(item.Id, LocalTimeOf(data.GetValueOrDefault(item.Id)?.LastPlayedDate))))
                : [])
            // Jellyfin shares what it knows between copies of a title.
            .DistinctBy(play => play.Key)
            .Select(play => play.Play)
            .OrderBy(play => play.At)
            .ToList();
        return WithoutClicks(plays);
    }

    /// <summary>What the user watched on Logflix but did not play here, of what they sync.</summary>
    public IReadOnlyList<WatchedItem> UnplayedOf(Guid userId, UserOptions options, IEnumerable<WatchedTitle> watched) =>
        users.GetUserById(userId) is { } user
            ? [.. WatchedSync.Match(ItemsOf(user, options, BaseItemKind.Episode, isPlayed: false), watched, DateTimeOffset.Now)]
            : [];

    /// <summary>The movies and shows in the libraries the user syncs, without those already sent or with no ID to find them by.</summary>
    public IEnumerable<BaseItem> OwnedOf(Guid userId, UserOptions options, IReadOnlySet<Guid> sent) =>
        users.GetUserById(userId) is { } user
            ? ItemsOf(user, options, BaseItemKind.Series).Where(item => !sent.Contains(item.Id) && EventMapper.Describe(item).SelectMany(WatchedSync.KeysOf).Any())
            : [];

    /// <summary>What the user can watch next of their watchlist, of what they sync: the movies, and one episode of each show.</summary>
    public IReadOnlyList<Guid> NextOf(Guid userId, UserOptions options, LogflixTitles titles)
    {
        if (users.GetUserById(userId) is not { } user)
        {
            return [];
        }

        var unplayed = ItemsOf(user, options, BaseItemKind.Series, isPlayed: false)
            .SelectMany(item => EventMapper.Describe(item).SelectMany(WatchedSync.KeysOf).Select(key => (Key: key, Item: item)))
            .ToLookup(entry => entry.Key, entry => entry.Item);
        var found = titles.Watchlist
            .Select(title => WatchedSync.KeysOf(title.MediaType, title.TmdbId, title.ImdbId, $"{title.TvdbId}").SelectMany(key => unplayed[key]).FirstOrDefault())
            .OfType<BaseItem>()
            .Select(item => item is Series ? EpisodesOf(user, item.Id) : [item])
            .ToList();
        var played = found.SelectMany(items => items).Chunk(PageSize)
            .SelectMany(items => userData.GetUserDataBatch(items, user))
            .Where(data => data.Value.Played)
            .Select(data => data.Key)
            .ToHashSet();
        return [.. NextOf(found, played, titles).Select(item => item.Id).Distinct()];
    }

    /// <summary>For each title, the first item left to watch after the last played one, or else the first before it.</summary>
    /// <param name="found">The items of each title in order: a movie, or the episodes of a show.</param>
    /// <param name="playedHere">The items the user played in Jellyfin.</param>
    /// <param name="titles">What the user watched and skipped on Logflix.</param>
    public static IEnumerable<BaseItem> NextOf(IEnumerable<IReadOnlyList<BaseItem>> found, IReadOnlySet<Guid> playedHere, LogflixTitles titles)
    {
        var watched = titles.Watched.SelectMany(WatchedSync.KeysOf).ToHashSet();
        var skipped = titles.Skipped.SelectMany(WatchedSync.KeysOf).ToHashSet();

        bool IsHidden(BaseItem item) =>
            EventMapper.Describe(item).SelectMany(WatchedSync.KeysOf).Any(key => skipped.Contains(key with { Episode = null }));

        // A file can hold several episodes.
        bool IsDone(BaseItem item) =>
            playedHere.Contains(item.Id) || EventMapper.Describe(item).All(part => WatchedSync.KeysOf(part).Any(key => watched.Contains(key) || skipped.Contains(key)));

        // One that was only skipped is done, but not played.
        bool IsPlayed(BaseItem item) =>
            playedHere.Contains(item.Id) || (IsDone(item) && EventMapper.Describe(item).SelectMany(WatchedSync.KeysOf).Any(watched.Contains));

        BaseItem? NextIn(IReadOnlyList<BaseItem> all)
        {
            var items = all.Where(item => !IsHidden(item)).ToList();
            var next = items.FindLastIndex(IsPlayed) + 1;
            return items.Skip(next).Concat(items.Take(next)).FirstOrDefault(item => !IsDone(item));
        }

        return found.Select(NextIn).OfType<BaseItem>();
    }

    public void MarkPlayed(Guid userId, IEnumerable<Play> plays, CancellationToken cancellationToken)
    {
        var user = users.GetUserById(userId)!;
        foreach (var play in plays)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Find(play.ItemId) is not { } item || userData.GetUserData(user, item) is not { Played: false } data)
            {
                continue;
            }

            data.Played = true;
            data.PlayCount = Math.Max(data.PlayCount, 1);
            data.PlaybackPositionTicks = 0;
            if (play.At?.UtcDateTime is { } date && !(data.LastPlayedDate > date))
            {
                data.LastPlayedDate = date;
            }

            // This reason tells it from what the user does, so that it is not sent to Logflix, nor by other plugins elsewhere.
            userData.SaveUserData(user, item, data, UserDataSaveReason.Import, cancellationToken);
        }
    }

    /// <summary>The episodes of a show in order, without its specials.</summary>
    private IReadOnlyList<BaseItem> EpisodesOf(User user, Guid seriesId) =>
        [.. Pages(user, seriesId, [BaseItemKind.Episode]).Where(episode => episode.ParentIndexNumber != 0).OrderBy(episode => episode.ParentIndexNumber).ThenBy(episode => episode.IndexNumber)];

    /// <param name="showKind">Whether to list the shows or their episodes.</param>
    private IEnumerable<BaseItem> ItemsOf(User user, UserOptions options, BaseItemKind showKind, bool? isPlayed = null)
    {
        BaseItemKind[] kinds = [.. options.SyncMovies ? [BaseItemKind.Movie] : Array.Empty<BaseItemKind>(), .. options.SyncShows ? [showKind] : Array.Empty<BaseItemKind>()];
        return kinds.Length == 0
            ? []
            : LibrariesOf(user.Id)!
                .Where(folder => !options.ExcludedLibraries.Contains(folder.Id))
                .SelectMany(folder => Pages(user, folder.Id, kinds, isPlayed));
    }

    /// <summary>Marking a season as played gives all its episodes the time of the click, which is not when they were watched.</summary>
    /// <param name="plays">The plays, oldest first.</param>
    public static IReadOnlyList<Play> WithoutClicks(IReadOnlyList<Play> plays) =>
        [.. plays.Select((play, index) => IsNear(plays, index, index - 1) || IsNear(plays, index, index + 1) ? play with { At = null } : play)];

    private IEnumerable<BaseItem> Pages(User user, Guid folderId, BaseItemKind[] kinds, bool? isPlayed = null)
    {
        for (var start = 0; ; start += PageSize)
        {
            var page = library.GetItemList(new InternalItemsQuery(user)
            {
                ParentId = folderId,
                Recursive = true,
                IncludeItemTypes = kinds,
                IsPlayed = isPlayed,
                IsVirtualItem = false,
                OrderBy = [(ItemSortBy.DatePlayed, SortOrder.Ascending), (ItemSortBy.SortName, SortOrder.Ascending)],
                StartIndex = start,
                Limit = PageSize,
            });
            foreach (var item in page)
            {
                yield return item;
            }

            if (page.Count < PageSize)
            {
                yield break;
            }
        }
    }

    private static bool IsNear(IReadOnlyList<Play> plays, int index, int other) =>
        other >= 0 && other < plays.Count && (plays[index].At - plays[other].At)?.Duration() < TimeSpan.FromMinutes(1);

    /// <summary>The server's local time, like that of the other events.</summary>
    private static DateTimeOffset? LocalTimeOf(DateTime? utc) =>
        utc is { } date && date > DateTime.UnixEpoch && date <= DateTime.UtcNow
            ? new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc)).ToLocalTime()
            : null;
}
