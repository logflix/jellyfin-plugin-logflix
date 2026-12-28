using System.Globalization;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Plugin.Logflix.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;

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
        BaseItemKind[] kinds = [.. options.SyncMovies ? [BaseItemKind.Movie] : Array.Empty<BaseItemKind>(), .. options.SyncShows ? [BaseItemKind.Episode] : Array.Empty<BaseItemKind>()];
        if (kinds.Length == 0)
        {
            return [];
        }

        var plays = LibrariesOf(userId)!
            .Where(folder => !options.ExcludedLibraries.Contains(folder.Id))
            .SelectMany(folder => Pages(user, folder.Id, kinds))
            // Jellyfin shares what it knows between copies of a title.
            .DistinctBy(play => play.Key)
            .Select(play => play.Play)
            .OrderBy(play => play.At)
            .ToList();
        return WithoutClicks(plays);
    }

    /// <summary>Marking a season as played gives all its episodes the time of the click, which is not when they were watched.</summary>
    /// <param name="plays">The plays, oldest first.</param>
    public static IReadOnlyList<Play> WithoutClicks(IReadOnlyList<Play> plays) =>
        [.. plays.Select((play, index) => IsNear(plays, index, index - 1) || IsNear(plays, index, index + 1) ? play with { At = null } : play)];

    private IEnumerable<(string Key, Play Play)> Pages(User user, Guid folderId, BaseItemKind[] kinds)
    {
        for (var start = 0; ; start += PageSize)
        {
            var page = library.GetItemList(new InternalItemsQuery(user)
            {
                ParentId = folderId,
                Recursive = true,
                IncludeItemTypes = kinds,
                IsPlayed = true,
                IsVirtualItem = false,
                OrderBy = [(ItemSortBy.DatePlayed, SortOrder.Ascending), (ItemSortBy.SortName, SortOrder.Ascending)],
                StartIndex = start,
                Limit = PageSize,
            });
            var data = userData.GetUserDataBatch(page, user);
            foreach (var item in page)
            {
                yield return (item.GetUserDataKeys()[0], new Play(item.Id, LocalTimeOf(data.GetValueOrDefault(item.Id)?.LastPlayedDate)));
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
