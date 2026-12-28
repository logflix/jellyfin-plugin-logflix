using Jellyfin.Plugin.Logflix.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Entities;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Queues what the users with a sign-in play, heart and mark as played.</summary>
public class PlaybackListener(
    ISessionManager sessions,
    IUserDataManager userData,
    ILibraryManager library,
    AccountStore accounts,
    EventSender sender,
    Func<PluginConfiguration> configuration,
    ILogger<PlaybackListener> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        sessions.PlaybackStopped += OnPlaybackStopped;
        userData.UserDataSaved += OnUserDataSaved;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        sessions.PlaybackStopped -= OnPlaybackStopped;
        userData.UserDataSaved -= OnUserDataSaved;
        return Task.CompletedTask;
    }

    private void OnPlaybackStopped(object? source, PlaybackStopEventArgs stop)
    {
        foreach (var user in stop.Users)
        {
            Queue(user.Id, stop.Item, at => EventMapper.FromStop(stop.Item, stop.PlayedToCompletion, stop.PlaybackPositionTicks, at));
        }
    }

    private void OnUserDataSaved(object? source, UserDataSaveEventArgs saved)
    {
        if (saved is { SaveReason: UserDataSaveReason.TogglePlayed, UserData.Played: false, Item.Id: var itemId })
        {
            Guard(() => accounts.Update(saved.UserId, account => account.WatchedSync is { } sync
                ? account with { WatchedSync = sync with { Unmarked = sync.Unmarked.Add(itemId) } }
                : account));
        }

        // What the user watched leaves the playlist of their watchlist, and its next episode takes the place.
        if (saved is { Item: Movie or Episode } and ({ SaveReason: UserDataSaveReason.TogglePlayed } or { SaveReason: UserDataSaveReason.PlaybackFinished, UserData.Played: true }))
        {
            Guard(() => accounts.Update(saved.UserId, account => account with { Watchlist = account.Watchlist?.Ask() }));
            sender.Wake();
        }

        Queue(saved.UserId, saved.Item, at => EventMapper.FromUserData(saved.Item, saved.UserData, saved.SaveReason, at));
    }

    private void Queue(Guid userId, BaseItem? item, Func<DateTimeOffset, IEnumerable<PlaybackEvent>> map) => Guard(() =>
    {
        if (item is null || accounts.Get(userId).SignIn is null)
        {
            return;
        }

        var events = map(DateTimeOffset.Now).ToList();
        if (events.Count == 0 || !IsWanted(item, configuration().OptionsOf(userId)))
        {
            return;
        }

        accounts.Update(userId, account => account with { Queue = account.Queue.AddRange(events) });
        sender.Wake();
    });

    private void Guard(Action save)
    {
        try
        {
            save();
        }
        catch (Exception exception)
        {
            // Jellyfin is in the middle of saving, which must not fail because of this plugin.
            logger.LogError(exception, "Could not keep an event for Logflix");
        }
    }

    private bool IsWanted(BaseItem item, UserOptions options) =>
        (item is Movie ? options.SyncMovies : options.SyncShows)
        && !library.GetCollectionFolders(item).Any(folder => options.ExcludedLibraries.Contains(folder.Id));
}
