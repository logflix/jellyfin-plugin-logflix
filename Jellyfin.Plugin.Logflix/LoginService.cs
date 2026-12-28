using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Logflix;

/// <summary>Where a user's login stands.</summary>
/// <param name="Code">The code to allow in Logflix, or null when there is none waiting.</param>
/// <param name="Problem">Why the last login did not work: <c>denied</c>, <c>expired</c> or <c>unreachable</c>.</param>
public record LoginState(string? Code = null, string? Address = null, string? AddressWithCode = null, string? Problem = null);

/// <summary>Logs users in with a code, waiting in the background until they allow it.</summary>
public sealed class LoginService(AccountStore accounts, LogflixClient client, EventSender sender, TimeProvider time, ILogger<LoginService> logger) : IDisposable
{
    private readonly ConcurrentDictionary<Guid, (LoginState State, CancellationTokenSource Waiting)> _logins = new();

    public LoginState Get(Guid userId) => _logins.TryGetValue(userId, out var login) ? login.State : new LoginState();

    public async Task<LoginState> StartAsync(Guid userId, string serverUrl, CancellationToken cancellationToken)
    {
        Cancel(userId);
        DeviceCode code;
        try
        {
            code = await client.RequestCodeAsync(serverUrl, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not get a login code from {ServerUrl}", serverUrl);
            return new LoginState(Problem: "unreachable");
        }

        var state = new LoginState(code.UserCode, code.Address, code.AddressWithCode);
        var waiting = new CancellationTokenSource(TimeSpan.FromSeconds(code.ExpiresInSeconds), time);
        _logins[userId] = (state, waiting);
        _ = WaitAsync(userId, serverUrl, code, waiting);
        return state;
    }

    /// <summary>Returns whether there was a code that waited.</summary>
    public bool Cancel(Guid userId)
    {
        if (!_logins.TryRemove(userId, out var login))
        {
            return false;
        }

        login.Waiting.Cancel();
        return login.State.Code is not null;
    }

    public void Dispose()
    {
        foreach (var userId in _logins.Keys)
        {
            Cancel(userId);
        }
    }

    private async Task WaitAsync(Guid userId, string serverUrl, DeviceCode code, CancellationTokenSource waiting)
    {
        var interval = TimeSpan.FromSeconds(code.IntervalSeconds);
        var problem = "expired";
        try
        {
            while (true)
            {
                await Task.Delay(interval, time, waiting.Token).ConfigureAwait(false);
                try
                {
                    var signIn = await client.RedeemCodeAsync(serverUrl, code.Code, waiting.Token).ConfigureAwait(false);
                    if (!waiting.IsCancellationRequested)
                    {
                        accounts.Update(userId, account => account with
                        {
                            SignIn = signIn,
                            WatchedSync = account.WatchedSync is { } sync ? sync with { IsDue = true, NeedsLogin = false } : null,
                            Watchlist = account.Watchlist is { } watchlist ? watchlist.Ask() with { NeedsLogin = false } : null,
                        });
                        sender.StartOver(userId);
                    }

                    problem = null;
                    break;
                }
                catch (SignInException exception) when (exception.Error == "authorization_pending")
                {
                }
                catch (SignInException exception) when (exception.Error == "slow_down")
                {
                    interval += TimeSpan.FromSeconds(5);
                }
                catch (Exception exception) when (exception is HttpRequestException
                    || (exception is OperationCanceledException && !waiting.IsCancellationRequested))
                {
                    logger.LogWarning("Could not ask Logflix about a login, and will try again: {Reason}", exception.Message);
                }
            }
        }
        catch (SignInException exception)
        {
            problem = exception.Error == "access_denied" ? "denied" : "expired";
        }
        catch (OperationCanceledException)
        {
            // The code expired, or the login was cancelled and is no longer listed.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "A login to Logflix failed");
            problem = "unreachable";
        }

        // Only if it is still this login and not a newer one.
        if (_logins.TryGetValue(userId, out var login) && login.Waiting == waiting)
        {
            _logins.TryUpdate(userId, (new LoginState(Problem: problem), waiting), login);
        }
    }
}
