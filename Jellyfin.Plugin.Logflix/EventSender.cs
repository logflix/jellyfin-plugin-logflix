using System.Net;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Sends the queued events of every user, and keeps their sign-ins alive.</summary>
public class EventSender(AccountStore accounts, LogflixClient client, TimeProvider time, ILogger<EventSender> logger) : BackgroundService
{
    /// <summary>The most events Logflix takes at once.</summary>
    private const int BatchSize = 50;

    private static readonly TimeSpan _checkEvery = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan _longestWait = TimeSpan.FromHours(1);

    private readonly SemaphoreSlim _wake = new(0, 1);
    private readonly Dictionary<Guid, (int Failures, DateTimeOffset NextTry)> _waiting = [];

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

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            foreach (var userId in accounts.UserIds)
            {
                await SyncAsync(userId, stoppingToken).ConfigureAwait(false);
            }

            await _wake.WaitAsync(_checkEvery, stoppingToken).ConfigureAwait(false);
        }
    }

    internal async Task SyncAsync(Guid userId, CancellationToken cancellationToken)
    {
        var (failures, nextTry) = _waiting.GetValueOrDefault(userId);
        if (time.GetUtcNow() < nextTry)
        {
            return;
        }

        bool complete;
        try
        {
            complete = await SendQueueAsync(userId, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // All of them, because one that escapes would stop Jellyfin.
            logger.LogWarning(exception, "Could not sync user {UserId} with Logflix, and will try again", userId);
            complete = false;
        }

        if (complete)
        {
            _waiting.Remove(userId);
            return;
        }

        var wait = TimeSpan.FromMinutes(Math.Pow(2, Math.Min(failures, 6)));
        _waiting[userId] = (failures + 1, time.GetUtcNow() + (wait < _longestWait ? wait : _longestWait));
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

            IReadOnlyDictionary<string, string> statuses;
            try
            {
                statuses = await client.SendAsync(signIn, batch, cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
            {
                // Revoked, or the user is banned for now. The next try asks for a new token, which tells.
                accounts.Update(userId, account => account.SignIn == signIn ? account with { SignIn = signIn with { ExpiresAt = default } } : account);
                return false;
            }

            var settled = batch.Where((sent, index) => IsSettled(sent, statuses, batch.Skip(index + 1))).Select(sent => sent.Id).ToHashSet();
            accounts.Update(userId, account => account with { Queue = account.Queue.RemoveAll(queued => settled.Contains(queued.Id)) });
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

    /// <summary>Whether an event needs no second try.</summary>
    private static bool IsSettled(PlaybackEvent sent, IReadOnlyDictionary<string, string> statuses, IEnumerable<PlaybackEvent> later) =>
        statuses.GetValueOrDefault(sent.Id, "retry") != "retry"
        // Sent after the finish that followed it, a stop would bring the title back to Continue watching.
        || (sent.Type == PlaybackEvent.Stopped && later.Any(other => other.Item == sent.Item && statuses.GetValueOrDefault(other.Id) == "done"));

    private async Task<SignIn?> GetFreshSignInAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (accounts.Get(userId).SignIn is not { } signIn)
        {
            return null;
        }

        var now = time.GetUtcNow();
        var isNeeded = !accounts.Get(userId).Queue.IsEmpty && signIn.ExpiresAt - now < TimeSpan.FromMinutes(5);
        // Logflix ends a sign-in that is not renewed for 30 days, also when nothing is played.
        if (!isNeeded && now - signIn.RefreshedAt < TimeSpan.FromDays(1))
        {
            return signIn;
        }

        try
        {
            var refreshed = await client.RefreshAsync(signIn, cancellationToken).ConfigureAwait(false);
            // Unless the user logged out or in again meanwhile.
            accounts.Update(userId, account => account.SignIn == signIn ? account with { SignIn = refreshed } : account);
            return accounts.Get(userId).SignIn;
        }
        catch (SignInException exception) when (exception.Error == "invalid_grant")
        {
            logger.LogWarning("The Logflix sign-in of user {UserId} was revoked or expired, so they have to log in again", userId);
            accounts.Update(userId, account => account.SignIn == signIn ? account with { SignIn = null } : account);
            return null;
        }
    }

    public override void Dispose()
    {
        _wake.Dispose();
        base.Dispose();
        GC.SuppressFinalize(this);
    }
}
