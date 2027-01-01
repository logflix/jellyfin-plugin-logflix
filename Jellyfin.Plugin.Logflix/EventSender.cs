using System.Collections.Concurrent;
using System.Net;
using Jellyfin.Plugin.Logflix.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Syncs every user with Logflix, in both directions, and keeps their sign-ins alive.</summary>
public class EventSender(
    AccountStore accounts,
    LogflixClient client,
    UserLibrary library,
    WatchlistPlaylists watchlists,
    Func<PluginConfiguration> configuration,
    TimeProvider time,
    ILogger<EventSender> logger) : BackgroundService
{
    private const int BatchSize = 50;

    /// <summary>The most events Logflix takes at once.</summary>
    private const int ImportBatchSize = 500;

    /// <summary>The failed tries of an import after which the user is told, a few seconds in.</summary>
    private const int QuietFailures = 3;

    private static readonly TimeSpan _checkEvery = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan _longestWait = TimeSpan.FromHours(1);
    private static readonly TimeSpan _longestImportWait = TimeSpan.FromMinutes(1);

    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly ConcurrentDictionary<Guid, Wait> _waiting = [];
    private readonly ConcurrentDictionary<Guid, Wait> _importWaiting = [];
    private readonly ConcurrentDictionary<Guid, Wait> _readWaiting = [];
    private readonly ConcurrentDictionary<Guid, Wait> _ownedWaiting = [];

    /// <summary>Sends soon instead of at the next check. A user whose last try failed still waits.</summary>
    public void Wake()
    {
        try
        {
            _wake.Release();
        }
        catch (SemaphoreFullException)
        {
            // It is about to run anyway.
        }
    }

    /// <summary>Whether the last try did not send everything, so that another one follows.</summary>
    public bool IsFailing(Guid userId) => _waiting.ContainsKey(userId) || _readWaiting.ContainsKey(userId) || _ownedWaiting.ContainsKey(userId);

    /// <summary>Why the import does not go on, or null while it does.</summary>
    public string? ImportProblem(Guid userId) =>
        _importWaiting.TryGetValue(userId, out var wait) && wait.Failures >= QuietFailures ? wait.Problem : null;

    /// <summary>Sends soon for a user who asked for something, whatever happened before.</summary>
    public void StartOver(Guid userId)
    {
        _waiting.TryRemove(userId, out _);
        _importWaiting.TryRemove(userId, out _);
        _readWaiting.TryRemove(userId, out _);
        _ownedWaiting.TryRemove(userId, out _);
        Wake();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            foreach (var userId in accounts.UserIds)
            {
                await SyncAsync(userId, stoppingToken).ConfigureAwait(false);
            }

            // The user waits for an import, so its next try is not left for the next check.
            var now = time.GetUtcNow();
            var pause = accounts.UserIds
                .Select(userId => _importWaiting.TryGetValue(userId, out var wait) ? wait.NextTry - now : _checkEvery)
                .Append(_checkEvery)
                .Min();
            await _wake.WaitAsync(pause > TimeSpan.Zero ? pause : TimeSpan.Zero, stoppingToken).ConfigureAwait(false);
        }
    }

    internal async Task SyncAsync(Guid userId, CancellationToken cancellationToken)
    {
        await TryAsync(userId, _waiting, SendQueueAsync, LongWait, cancellationToken).ConfigureAwait(false);
        await TryAsync(userId, _importWaiting, SendImportAsync, failures => Doubled(TimeSpan.FromSeconds(2), failures, _longestImportWait), cancellationToken).ConfigureAwait(false);
        await TryAsync(userId, _readWaiting, ReadTitlesAsync, LongWait, cancellationToken).ConfigureAwait(false);
        await TryAsync(userId, _ownedWaiting, SendOwnedAsync, LongWait, cancellationToken).ConfigureAwait(false);
    }

    private static TimeSpan LongWait(int failures) => Doubled(TimeSpan.FromMinutes(1), failures, _longestWait);

    private static TimeSpan Doubled(TimeSpan first, int times, TimeSpan longest) =>
        first * Math.Pow(2, Math.Min(times, 6)) is var wait && wait < longest ? wait : longest;

    private async Task TryAsync(
        Guid userId,
        ConcurrentDictionary<Guid, Wait> waiting,
        Func<Guid, CancellationToken, Task<bool>> send,
        Func<int, TimeSpan> waitAfter,
        CancellationToken cancellationToken)
    {
        var failures = 0;
        if (waiting.TryGetValue(userId, out var last))
        {
            if (time.GetUtcNow() < last.NextTry)
            {
                return;
            }

            failures = last.Failures;
        }

        var problem = "refused";
        try
        {
            if (await send(userId, cancellationToken).ConfigureAwait(false))
            {
                waiting.TryRemove(userId, out _);
                return;
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // All of them, because one that escapes would stop Jellyfin.
            logger.LogWarning(exception, "Could not sync user {UserId} with Logflix, and will try again", userId);
            problem = exception is HttpRequestException { StatusCode: { } status } ? $"{(int)status}" : "unreachable";
        }

        waiting[userId] = new(failures + 1, time.GetUtcNow() + waitAfter(failures), problem);
    }

    /// <summary>Returns whether nothing is left to try again.</summary>
    private async Task<bool> SendQueueAsync(Guid userId, CancellationToken cancellationToken)
    {
        while (await GetFreshSignInAsync(userId, cancellationToken).ConfigureAwait(false) is { } signIn)
        {
            var batch = accounts.Get(userId).Queue.Take(BatchSize).ToList();
            if (batch.Count == 0)
            {
                return true;
            }

            if (await SendAsync(userId, signIn, batch, cancellationToken).ConfigureAwait(false) is not { } statuses)
            {
                return false;
            }

            var settled = batch.Where((sent, index) => IsSettled(sent, statuses, batch.Skip(index + 1))).Select(sent => sent.Id).ToHashSet();
            var name = batch.LastOrDefault(sent => statuses.GetValueOrDefault(sent.Id) == "done")?.Name;
            accounts.Update(userId, account => account with
            {
                Queue = account.Queue.RemoveAll(queued => settled.Contains(queued.Id)),
                // Nothing is kept for a user who logged out meanwhile.
                LastSent = name is null || account.SignIn is null ? account.LastSent : new LastSent(name, time.GetUtcNow()),
            });
            foreach (var refused in batch.Where(sent => statuses.GetValueOrDefault(sent.Id) is "unmatched" or "invalid"))
            {
                logger.LogWarning("Logflix does not know the title of a {Type} event, so it is dropped: {Item}", refused.Type, refused.Item);
            }

            if (settled.Count < batch.Count)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Sends a part of the user's import, so that what they and others play meanwhile does not wait for all of it.</summary>
    private async Task<bool> SendImportAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (accounts.Get(userId).Import is not { IsRunning: true } import
            || await GetFreshSignInAsync(userId, cancellationToken).ConfigureAwait(false) is not { } signIn)
        {
            return true;
        }

        var batch = import.Remaining.Take(ImportBatchSize)
            .Select(play => (Play: play, Events: library.Find(play.ItemId) is { } item ? EventMapper.FromPlay(item, play.At, import.IsPreview).ToList() : []))
            .ToList();
        var statuses = new Dictionary<string, string>();
        // More than one part only when files hold several episodes.
        foreach (var events in batch.SelectMany(play => play.Events).Chunk(ImportBatchSize))
        {
            if (await SendAsync(userId, signIn, events, cancellationToken).ConfigureAwait(false) is not { } answered)
            {
                return false;
            }

            foreach (var (id, status) in answered)
            {
                statuses[id] = status;
            }
        }

        var sent = batch
            .Select(play => (play.Play, StatusOf(play.Events.Select(played => statuses.GetValueOrDefault(played.Id, "retry")))))
            .ToList();
        accounts.Update(userId, account =>
            account.Import == import ? account with { Import = import.After(sent) }
            // The user stopped it meanwhile, but these did arrive.
            : account.Import == import.Stop() ? account with { Import = import.After(sent).Stop() }
            : account);
        if (accounts.Get(userId).Import is { IsRunning: true })
        {
            Wake();
        }

        // Titles that Logflix refuses must not hold up the others, so it waits only when a whole part was refused.
        return sent.Any(play => play.Item2 != "retry");
    }

    /// <summary>Sends what is in the user's libraries and was not sent before.</summary>
    private async Task<bool> SendOwnedAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (accounts.Get(userId).Owned is not { IsDue: true, Sent: var sent }
            || await GetFreshSignInAsync(userId, cancellationToken).ConfigureAwait(false) is not { } signIn)
        {
            return true;
        }

        void Update(Func<OwnedSync, OwnedSync> change) =>
            accounts.Update(userId, account => account.Owned is { } current ? account with { Owned = change(current) } : account);

        var isRefused = false;
        foreach (var items in library.OwnedOf(userId, configuration().OptionsOf(userId)).Where(item => !sent.Contains(item.Id)).Chunk(ImportBatchSize))
        {
            if (accounts.Get(userId).Owned is null)
            {
                // The user turned it off or logged out meanwhile.
                return true;
            }

            var events = items.SelectMany(item => EventMapper.FromLibrary(item).Select(owned => (ItemId: item.Id, Event: owned))).ToList();
            if (await SendAsync(userId, signIn, events.Select(owned => owned.Event), cancellationToken).ConfigureAwait(false) is not { } statuses)
            {
                return false;
            }

            // One that Logflix does not know can get other IDs in Jellyfin, so the next run sends it again.
            Update(current => current with { Sent = current.Sent.Union(events.Where(owned => statuses.GetValueOrDefault(owned.Event.Id) == "done").Select(owned => owned.ItemId)) });
            isRefused |= events.Any(owned => statuses.GetValueOrDefault(owned.Event.Id, "retry") == "retry");
        }

        if (!isRefused)
        {
            Update(current => current with { IsDue = false });
        }

        return !isRefused;
    }

    /// <summary>Reads what the user watched on Logflix and their watchlist, for what they turned on.</summary>
    private async Task<bool> ReadTitlesAsync(Guid userId, CancellationToken cancellationToken)
    {
        // It waits until Logflix knows what was played here, or it could mark again what the user unmarked since.
        if (accounts.Get(userId) is not { Queue.IsEmpty: true, Import: not { IsRunning: true } } account
            || account is not ({ WatchedSync.IsDue: true } or { Watchlist.IsDue: true })
            || await GetFreshSignInAsync(userId, cancellationToken).ConfigureAwait(false) is not { } signIn)
        {
            return true;
        }

        LogflixTitles? titles;
        try
        {
            titles = await RequestAsync(userId, signIn, () => client.GetTitlesAsync(signIn, cancellationToken)).ConfigureAwait(false);
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Forbidden)
        {
            accounts.Update(userId, current => current with
            {
                WatchedSync = current.WatchedSync is { } sync ? sync with { NeedsLogin = true, IsDue = false } : null,
                Watchlist = current.Watchlist is { } watchlist ? watchlist with { NeedsLogin = true } : null,
            });
            return true;
        }

        if (titles is null)
        {
            return false;
        }

        if (account.WatchedSync is { IsDue: true } due)
        {
            SyncWatched(userId, due, titles.Watched, cancellationToken);
        }

        if (account.Watchlist is { IsDue: true, Asked: var asked })
        {
            await watchlists.UpdateAsync(userId, asked, library.NextOf(userId, configuration().OptionsOf(userId), titles), cancellationToken).ConfigureAwait(false);
        }

        return true;
    }

    /// <summary>Marks what the user watched on Logflix as played, or finds out what that would change.</summary>
    private void SyncWatched(Guid userId, WatchedSync sync, IReadOnlyList<WatchedTitle> watched, CancellationToken cancellationToken)
    {
        void Update(Func<WatchedSync, WatchedSync> change) =>
            accounts.Update(userId, account => account.WatchedSync is { } current ? account with { WatchedSync = change(current) with { IsDue = false } } : account);

        var items = library.UnplayedOf(userId, configuration().OptionsOf(userId), watched);
        if (accounts.Get(userId).WatchedSync != sync)
        {
            // The user turned it off or unmarked something meanwhile. If it is still due, it runs again.
            Wake();
            return;
        }

        var plays = sync.ToMark(items);
        if (!sync.IsConfirmed)
        {
            Update(current => current with { New = [.. plays], IsConfirmed = plays.Count == 0, CheckedAt = time.GetUtcNow() });
            return;
        }

        library.MarkPlayed(userId, plays, cancellationToken);
        Update(current => current with
        {
            Handled = sync.Handled.Intersect(watched.Select(title => title.Id)).Union(items.SelectMany(item => item.TitleIds)),
            Unmarked = current.Unmarked.Except(sync.Unmarked),
            CheckedAt = time.GetUtcNow(),
        });
    }

    /// <summary>One status for a file with several episodes: the one that matters most to the user.</summary>
    private static string? StatusOf(IEnumerable<string> statuses) =>
        statuses.MinBy(status => Array.IndexOf(["retry", "done", "unmatched", "invalid", "unchanged"], status));

    private Task<IReadOnlyDictionary<string, string>?> SendAsync(Guid userId, SignIn signIn, IEnumerable<PlaybackEvent> events, CancellationToken cancellationToken) =>
        RequestAsync(userId, signIn, () => client.SendAsync(signIn, events, cancellationToken));

    /// <summary>Returns null when Logflix refuses the token.</summary>
    private async Task<T?> RequestAsync<T>(Guid userId, SignIn signIn, Func<Task<T>> request)
        where T : class
    {
        try
        {
            return await request().ConfigureAwait(false);
        }
        catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            // Revoked, or the user is banned for now. The next try asks for a new token, which tells.
            accounts.Update(userId, account => account.SignIn == signIn ? account with { SignIn = signIn with { ExpiresAt = default } } : account);
            return null;
        }
    }

    /// <summary>Whether an event needs no second try.</summary>
    private static bool IsSettled(PlaybackEvent sent, IReadOnlyDictionary<string, string> statuses, IEnumerable<PlaybackEvent> later) =>
        statuses.GetValueOrDefault(sent.Id, "retry") != "retry"
        // Sent after the finish that followed it, a stop would bring the title back to Continue watching.
        || (sent.Type == PlaybackEvent.Stopped && later.Any(other => other.Item == sent.Item && statuses.GetValueOrDefault(other.Id) == "done"));

    private async Task<SignIn?> GetFreshSignInAsync(Guid userId, CancellationToken cancellationToken)
    {
        var account = accounts.Get(userId);
        if (account.SignIn is not { } signIn)
        {
            return null;
        }

        var now = time.GetUtcNow();
        var isNeeded = (!account.Queue.IsEmpty || account.Import is { IsRunning: true } || account.WatchedSync is { IsDue: true } || account.Watchlist is { IsDue: true } || account.Owned is { IsDue: true }) && signIn.ExpiresAt - now < TimeSpan.FromMinutes(5);
        // Logflix ends a sign-in that is not renewed for 30 days, also when nothing is played.
        if (!isNeeded && now - signIn.RefreshedAt < TimeSpan.FromDays(1))
        {
            return signIn;
        }

        try
        {
            var refreshed = await client.RefreshAsync(signIn, cancellationToken).ConfigureAwait(false);
            // Unless the user logged out or in again meanwhile.
            accounts.Update(userId, current => current.SignIn == signIn ? current with { SignIn = refreshed } : current);
            return accounts.Get(userId).SignIn;
        }
        catch (SignInException exception) when (exception.Error == "invalid_grant")
        {
            logger.LogWarning("The Logflix sign-in of user {UserId} was revoked or expired, so they have to log in again", userId);
            accounts.Update(userId, current => current.SignIn == signIn ? current with { SignIn = null } : current);
            return null;
        }
    }

    private record Wait(int Failures, DateTimeOffset NextTry, string Problem);

    public override void Dispose()
    {
        _wake.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
