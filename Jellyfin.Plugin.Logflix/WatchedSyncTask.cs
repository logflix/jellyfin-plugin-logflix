using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Has <see cref="EventSender"/> look for what users watched on Logflix. Administrators can change how often.</summary>
public class WatchedSyncTask(AccountStore accounts, EventSender sender) : IScheduledTask
{
    public string Name => "Mark what users watched on Logflix as played";

    public string Key => "LogflixWatchedSync";

    public string Description => "Only for users who turned it on in their Logflix dialog.";

    public string Category => "Logflix";

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() =>
        [new() { Type = TaskTriggerInfoType.IntervalTrigger, IntervalTicks = TimeSpan.FromHours(1).Ticks }];

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        foreach (var userId in accounts.UserIds)
        {
            accounts.Update(userId, account => account.WatchedSync is { IsConfirmed: true, NeedsLogin: false } sync
                ? account with { WatchedSync = sync with { IsDue = true } }
                : account);
        }

        sender.Wake();
        return Task.CompletedTask;
    }
}
