using System.Collections.Immutable;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;
using MediaBrowser.Model.Playlists;

namespace Jellyfin.Plugin.Logflix;

/// <summary>A movie or a show on the user's watchlist, as Logflix lists it.</summary>
public record WatchlistTitle(string MediaType, int TmdbId, string? ImdbId, int? TvdbId);

/// <summary>An episode the user skipped on Logflix, or a season they hid there. The IDs are those of the show.</summary>
/// <param name="EpisodeNumber">Null for a season.</param>
public record SkippedTitle(int TmdbId, string? ImdbId, int? TvdbId, int SeasonNumber, int? EpisodeNumber);

/// <summary>The playlist that shows a user their Logflix watchlist. Users who did not turn it on have none.</summary>
public record Watchlist
{
    /// <summary>How many updates were asked for. A count, so that one asked for during another is not lost.</summary>
    public int Asked { get; init; } = 1;

    /// <summary>The last of them that is done.</summary>
    public int Done { get; init; }

    /// <summary>Whether it is updated as soon as Logflix can be reached.</summary>
    public bool IsDue => Asked != Done && !NeedsLogin;

    /// <summary>Whether the user logged in before the plugin asked for the permission to read their watchlist.</summary>
    public bool NeedsLogin { get; init; }

    public DateTimeOffset? CheckedAt { get; init; }

    /// <summary>Null until the first update creates it.</summary>
    public Guid? PlaylistId { get; init; }

    /// <summary>What the plugin put in the playlist and still belongs there, so one that the user took out is not put back.</summary>
    public ImmutableHashSet<Guid> Added { get; init; } = [];

    public Watchlist Ask() => this with { Asked = Asked + 1 };
}

/// <summary>Keeps those playlists. It never touches another one, nor what users add to theirs.</summary>
public sealed class WatchlistPlaylists(AccountStore accounts, IPlaylistManager playlists, ILibraryManager library, IProviderManager providers, IFileSystem files, TimeProvider time) : IDisposable
{
    /// <summary>So that a playlist is not updated while its user turns it off.</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>The user's watchlist, or null while it is off. Deleting the playlist turns it off.</summary>
    public Watchlist? Of(Guid userId)
    {
        if (accounts.Get(userId).Watchlist is { PlaylistId: { } playlistId } && Find(playlistId) is null)
        {
            accounts.Update(userId, account => account with { Watchlist = null });
        }

        return accounts.Get(userId).Watchlist;
    }

    /// <param name="asked">The update that this is.</param>
    /// <param name="wanted">The items that belong in the playlist, in order.</param>
    public async Task UpdateAsync(Guid userId, int asked, IReadOnlyList<Guid> wanted, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (Of(userId) is not { } watchlist)
            {
                return;
            }

            void Update(Func<Watchlist, Watchlist> change) =>
                accounts.Update(userId, account => account.Watchlist is { } current ? account with { Watchlist = change(current) } : account);

            if (watchlist.PlaylistId is not { } playlistId)
            {
                var created = await playlists.CreatePlaylist(new() { Name = "Logflix watchlist", UserId = userId, MediaType = MediaType.Video, Public = false }).ConfigureAwait(false);
                playlistId = Guid.Parse(created.Id);
                Update(current => current with { PlaylistId = playlistId });
            }

            var playlist = Find(playlistId)!;
            var missing = wanted.Except(watchlist.Added).Except(playlist.LinkedChildren.Select(entry => entry.ItemId).OfType<Guid>()).ToHashSet();
            var entries = Without(playlist, watchlist.Added.Except(wanted));
            var next = 0;
            foreach (var itemId in wanted)
            {
                // Each new item follows the one before it, wherever the user moved that.
                if (entries.FindIndex(entry => entry.ItemId == itemId) is >= 0 and var index)
                {
                    next = index + 1;
                }
                else if (missing.Contains(itemId) && library.GetItemById(itemId) is { } item)
                {
                    entries.Insert(next++, LinkedChild.Create(item));
                }
            }

            await SaveAsync(playlist, entries, cancellationToken).ConfigureAwait(false);
            Update(current => current with { Added = watchlist.Added.Intersect(wanted).Union(missing), Done = asked, CheckedAt = time.GetUtcNow() });
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Turns it off. The playlist goes too, unless the user added something to it.</summary>
    public async Task TurnOffAsync(Guid userId)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (Of(userId) is { PlaylistId: { } playlistId, Added: var added })
            {
                var playlist = Find(playlistId)!;
                var own = Without(playlist, added);
                if (own.Count == 0)
                {
                    library.DeleteItem(playlist, new DeleteOptions { DeleteFileLocation = true }, notifyParentItem: true);
                }
                else
                {
                    await SaveAsync(playlist, own, CancellationToken.None).ConfigureAwait(false);
                }
            }

            accounts.Update(userId, account => account with { Watchlist = null });
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private Playlist? Find(Guid playlistId) => library.GetItemById(playlistId) as Playlist;

    private static List<LinkedChild> Without(Playlist playlist, IReadOnlySet<Guid> itemIds) =>
        [.. playlist.LinkedChildren.Where(entry => entry.ItemId is not { } itemId || !itemIds.Contains(itemId))];

    /// <summary>Saves all changes at once. With the playlist manager each would be one of its own, and Jellyfin logs an error when two overlap.</summary>
    private async Task SaveAsync(Playlist playlist, List<LinkedChild> entries, CancellationToken cancellationToken)
    {
        if (entries.SequenceEqual(playlist.LinkedChildren))
        {
            return;
        }

        playlist.LinkedChildren = [.. entries];
        await library.UpdateItemAsync(playlist, playlist.GetParent(), ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
        // For its image.
        providers.QueueRefresh(playlist.Id, new(new DirectoryService(files)) { ForceSave = true }, RefreshPriority.High);
    }
}
