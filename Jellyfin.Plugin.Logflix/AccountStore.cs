using System.Collections.Immutable;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Logflix;

/// <summary>A user's sign-in to Logflix.</summary>
/// <param name="ServerUrl">The Logflix it is for. The tokens are never sent anywhere else.</param>
public record SignIn(string ServerUrl, string AccessToken, string RefreshToken, DateTimeOffset RefreshedAt, DateTimeOffset ExpiresAt);

/// <summary>The last title that Logflix took, and when.</summary>
public record LastSent(string Name, DateTimeOffset At);

/// <summary>What the plugin keeps for one Jellyfin user.</summary>
/// <param name="SignIn">Null once Logflix ended it. The queue then waits for the next one.</param>
/// <param name="Queue">What Logflix has not taken yet, oldest first.</param>
/// <param name="Import">The last import of what they played before, also when it is over.</param>
/// <param name="WatchedSync">Null unless the user turned it on.</param>
/// <param name="Watchlist">Null unless the user turned it on.</param>
/// <param name="Owned">Null unless the user turned it on.</param>
public record Account(SignIn? SignIn, ImmutableList<PlaybackEvent> Queue, Import? Import = null, LastSent? LastSent = null, WatchedSync? WatchedSync = null, Watchlist? Watchlist = null, OwnedSync? Owned = null)
{
    public static readonly Account Empty = new(null, []);
}

/// <summary>Keeps the accounts on disk, one file per Jellyfin user, so that a restart loses nothing.</summary>
public class AccountStore
{
    private readonly Lock _lock = new();
    private readonly string _folder;
    private readonly Dictionary<Guid, Account> _accounts = [];

    public AccountStore(string folder, ILogger<AccountStore> logger)
    {
        _folder = folder;
        Directory.CreateDirectory(folder);
        foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
        {
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(file), out var userId))
            {
                continue;
            }

            try
            {
                _accounts[userId] = JsonSerializer.Deserialize<Account>(File.ReadAllText(file), JsonSerializerOptions.Web)!;
            }
            catch (JsonException exception)
            {
                logger.LogError(exception, "The Logflix sign-in of user {UserId} is unreadable, so they have to log in again", userId);
            }
        }
    }

    public IReadOnlyList<Guid> UserIds
    {
        get
        {
            lock (_lock)
            {
                return [.. _accounts.Keys];
            }
        }
    }

    public Account Get(Guid userId)
    {
        lock (_lock)
        {
            return _accounts.GetValueOrDefault(userId, Account.Empty);
        }
    }

    public void Update(Guid userId, Func<Account, Account> change)
    {
        lock (_lock)
        {
            var current = _accounts.GetValueOrDefault(userId, Account.Empty);
            var next = change(current);
            if (next == current)
            {
                return;
            }

            // Written aside and moved, so that a crash cannot leave half a file.
            var file = FileOf(userId);
            var temporary = file + ".tmp";
            File.Delete(temporary);
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            using (var stream = new FileStream(temporary, options))
            {
                JsonSerializer.Serialize(stream, next, JsonSerializerOptions.Web);
            }

            File.Move(temporary, file, overwrite: true);
            _accounts[userId] = next;
        }
    }

    public void Remove(Guid userId)
    {
        lock (_lock)
        {
            File.Delete(FileOf(userId));
            _accounts.Remove(userId);
        }
    }

    private string FileOf(Guid userId) => Path.Combine(_folder, $"{userId:N}.json");
}
