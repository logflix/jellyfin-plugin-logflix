using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Has <see cref="EventSender"/> look for what users watched on Logflix and their watchlists, and for what is new in their libraries. Administrators can change how often.</summary>
public class WatchedSyncTask(AccountStore accounts, EventSender sender) : IScheduledTask
{
    public string Name => "Sync what users watched on Logflix, their watchlists and what they own";

    public string Key => "LogflixWatchedSync";

    public string Description => "Only for users who turned it on in their Logflix dialog.";

    public string Category => "Logflix";

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() =>
        [new() { Type = TaskTriggerInfoType.IntervalTrigger, IntervalTicks = TimeSpan.FromHours(1).Ticks }];

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        foreach (var userId in accounts.UserIds)
        {
            accounts.Update(userId, account => account with
            {
                WatchedSync = account.WatchedSync is { IsConfirmed: true, NeedsLogin: false } sync ? sync with { IsDue = true } : account.WatchedSync,
                Watchlist = account.Watchlist?.Ask(),
                Owned = account.Owned is { } owned ? owned with { IsDue = true } : null,
            });
        }

        sender.Wake();
        return Task.CompletedTask;
    }
}
