using System.Security.Claims;
using Jellyfin.Plugin.Logflix.Configuration;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Jellyfin.Plugin.Logflix;

/// <summary>
/// Where users connect their own account: a dialog in Jellyfin's web app, and a page for when that is
/// not there. Jellyfin opens the settings page of a plugin for administrators only. These files hold
/// nothing personal, and ask for the rest with the token that the web app keeps in the browser.
/// </summary>
/// <remarks>No copies are kept, so that an update of the plugin never mixes old and new files.</remarks>
[ResponseCache(NoStore = true)]
[Route("logflix")]
public class AccountPageController : ControllerBase
{
    [HttpGet]
    public FileStreamResult Get() => Embedded("account.html", "text/html; charset=utf-8");

    /// <summary>The script that <see cref="MenuEntryFilter"/> adds to the web app.</summary>
    [HttpGet("menu.js")]
    public FileStreamResult GetMenuEntry() => Embedded("menu.js", "text/javascript; charset=utf-8");

    /// <summary>The form that the dialog and the page share.</summary>
    [HttpGet("account.js")]
    public FileStreamResult GetForm() => Embedded("account.js", "text/javascript; charset=utf-8");

    /// <summary>The icon of Logflix itself.</summary>
    [HttpGet("icon.svg")]
    public FileStreamResult GetIcon() => Embedded("icon.svg", "image/svg+xml");

    /// <summary>The font of the headings.</summary>
    [HttpGet("newsreader.woff2")]
    public FileStreamResult GetFont() => Embedded("newsreader.woff2", "font/woff2");

    private FileStreamResult Embedded(string name, string type) =>
        File(typeof(Plugin).Assembly.GetManifestResourceStream($"{typeof(Plugin).Namespace}.Configuration.{name}")!, type);
}

/// <summary>Lets administrators use an action for others too, because the settings page needs it.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AdministratorsTooAttribute : Attribute;

/// <summary>Lets users at their own account only, except where <see cref="AdministratorsTooAttribute"/> allows more.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class OwnAccountAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // An API key counts as an administrator without a user ID. It belongs to nobody, so it is refused.
        var user = context.HttpContext.User;
        var isAllowed = Guid.TryParse(user.FindFirstValue("Jellyfin-UserId"), out var callerId)
            && callerId != Guid.Empty
            && Guid.TryParse(context.RouteData.Values["userId"]?.ToString(), out var userId)
            && (callerId == userId
                || (user.IsInRole("Administrator") && context.ActionDescriptor.EndpointMetadata.OfType<AdministratorsTooAttribute>().Any()));
        if (!isAllowed)
        {
            context.Result = new ForbidResult();
        }
    }
}

/// <param name="ServerUrl">The Logflix the user is logged in to, or would log in to.</param>
/// <param name="IsLinked">Whether the user is logged in to Logflix.</param>
/// <param name="IsRevoked">Whether Logflix ended the user's sign-in, so that they have to log in again.</param>
/// <param name="IsFailing">Whether the last try to send did not work.</param>
/// <param name="Unsent">How many events wait to be sent.</param>
/// <param name="Import">The import that runs, or the result of the last one.</param>
/// <param name="WatchedSync">Null while the user has it off.</param>
/// <param name="Watchlist">Null while the user has it off.</param>
/// <param name="Owned">Null while the user has it off.</param>
/// <param name="Libraries">The libraries the user can leave out.</param>
public record UserStatus(string ServerUrl, bool IsLinked, bool IsRevoked, bool IsFailing, int Unsent, LastSent? LastSent, ImportStatus? Import, WatchedSyncStatus? WatchedSync, WatchlistStatus? Watchlist, OwnedStatus? Owned, LoginState Login, UserOptions Options, IEnumerable<Library> Libraries);

/// <summary>An import without its lists of items, which can be long.</summary>
/// <param name="Problem">Why it does not go on: "unreachable", "refused", or the status Logflix answered with.</param>
public record ImportStatus(bool IsPreview, bool IsStopped, int Total, int Remaining, int New, int Added, int Unchanged, int NotFound, string? Problem);

/// <param name="New">How many titles the user has to confirm.</param>
public record WatchedSyncStatus(bool IsConfirmed, bool IsDue, bool NeedsLogin, DateTimeOffset? CheckedAt, int New);

public record WatchlistStatus(bool IsDue, bool NeedsLogin, DateTimeOffset? CheckedAt);

public record OwnedStatus(bool IsDue);

/// <param name="Show">The show of an episode.</param>
/// <param name="Day">The day of the diary entry, or null for none.</param>
public record ImportTitle(string? Show, string Name, string? Day);

/// <param name="New">What the import would add.</param>
/// <param name="NotFound">What TMDB does not list.</param>
public record ImportTitles(IEnumerable<ImportTitle> New, IEnumerable<ImportTitle> NotFound);

/// <param name="IsLinked">Whether the user is logged in to Logflix.</param>
/// <param name="Unsent">How many events wait to be sent, which logging out would lose.</param>
public record LoginStatus(bool IsLinked, int Unsent, LoginState Login);

/// <summary>What both pages need besides the configuration.</summary>
[ApiController]
[Authorize]
[OwnAccount]
[Route("logflix/Users/{userId:guid}")]
public class LogflixController(AccountStore accounts, LoginService logins, EventSender sender, IUserManager users, UserLibrary library, WatchlistPlaylists watchlists) : ControllerBase
{
    private static readonly Lock _saving = new();

    [HttpGet]
    public ActionResult<UserStatus> Get(Guid userId)
    {
        if (library.LibrariesOf(userId) is not { } libraries)
        {
            return NotFound();
        }

        var watchlist = watchlists.Of(userId);
        var account = accounts.Get(userId);
        var configuration = Plugin.Instance.Configuration;
        return new UserStatus(
            account.SignIn?.ServerUrl ?? configuration.ServerUrl,
            IsLinked: account.SignIn is not null,
            // Logging out removes the account.
            IsRevoked: account.SignIn is null && accounts.UserIds.Contains(userId),
            sender.IsFailing(userId),
            account.Queue.Count,
            account.LastSent,
            StatusOf(account.Import, sender.ImportProblem(userId)),
            account.WatchedSync is { } sync ? new(sync.IsConfirmed, sync.IsDue, sync.NeedsLogin, sync.CheckedAt, sync.New.Count) : null,
            watchlist is null ? null : new(watchlist.IsDue, watchlist.NeedsLogin, watchlist.CheckedAt),
            account.Owned is { } owned ? new(owned.IsDue) : null,
            logins.Get(userId),
            configuration.OptionsOf(userId),
            libraries);
    }

    [HttpPut("Options")]
    public ActionResult SaveOptions(Guid userId, UserOptions options)
    {
        if (library.LibrariesOf(userId) is not { } libraries)
        {
            return NotFound();
        }

        options.UserId = userId;
        options.ExcludedLibraries = [.. libraries.Select(folder => folder.Id).Intersect(options.ExcludedLibraries)];
        lock (_saving)
        {
            var configuration = Plugin.Instance.Configuration;
            configuration.Users = [.. configuration.Users.Where(user => user.UserId != userId), options];
            Plugin.Instance.SaveConfiguration();
        }

        return NoContent();
    }

    [HttpGet("Login")]
    [AdministratorsToo]
    public LoginStatus GetLogin(Guid userId)
    {
        var account = accounts.Get(userId);
        return new(account.SignIn is not null, account.Queue.Count, logins.Get(userId));
    }

    [HttpPost("Login")]
    [AdministratorsToo]
    public async Task<ActionResult<LoginState>> LogIn(Guid userId, CancellationToken cancellationToken) =>
        users.GetUserById(userId) is null
            ? NotFound()
            : await logins.StartAsync(userId, Plugin.Instance.Configuration.ServerUrl, cancellationToken).ConfigureAwait(false);

    /// <summary>Cancels a login that waits. Without one, it forgets the sign-in and what was not sent.</summary>
    [HttpDelete("Login")]
    [AdministratorsToo]
    public async Task<NoContentResult> LogOut(Guid userId)
    {
        if (!logins.Cancel(userId))
        {
            await watchlists.TurnOffAsync(userId).ConfigureAwait(false);
            accounts.Remove(userId);
        }

        return NoContent();
    }

    [HttpGet("Import")]
    public ImportTitles GetImport(Guid userId)
    {
        var import = accounts.Get(userId).Import;
        return new(library.TitlesOf(import?.New ?? []), library.TitlesOf(import?.NotFound.Select(itemId => new Play(itemId, null)) ?? []));
    }

    /// <summary>Starts to check what an import would add. An import or a check that runs already goes on.</summary>
    [HttpPost("Import")]
    public ActionResult PreviewImport(Guid userId) =>
        ChangeImport(userId, (import, plays) => import is { IsRunning: true } ? import : new Import(plays.Count, [.. plays]) { IsPreview = true });

    /// <summary>Imports what the check found.</summary>
    [HttpPost("Import/Confirm")]
    public ActionResult ConfirmImport(Guid userId) =>
        ChangeImport(userId, (import, plays) => import is { IsPreview: true, IsRunning: false } ? import.Confirm(plays) : import);

    /// <summary>Forgets a check, or stops an import and keeps what was added.</summary>
    [HttpDelete("Import")]
    public NoContentResult StopImport(Guid userId)
    {
        accounts.Update(userId, account => account.Import switch
        {
            { IsPreview: true } => account with { Import = null },
            { IsRunning: true } import => account with { Import = import.Stop() },
            _ => account,
        });
        return NoContent();
    }

    /// <summary>What the user would confirm.</summary>
    [HttpGet("WatchedSync")]
    public IEnumerable<ImportTitle> GetWatchedSync(Guid userId) => library.TitlesOf(accounts.Get(userId).WatchedSync?.New ?? []);

    /// <summary>Turns it on, which first finds out what it would change, or runs it now.</summary>
    [HttpPost("WatchedSync")]
    public ActionResult StartWatchedSync(Guid userId) =>
        ChangeWatchedSync(userId, sync => (sync ?? new()) with { IsDue = true });

    [HttpPost("WatchedSync/Confirm")]
    public ActionResult ConfirmWatchedSync(Guid userId) =>
        ChangeWatchedSync(userId, sync => sync is { IsConfirmed: false, IsDue: false } ? sync.Confirm() : sync);

    /// <summary>Turns it off. What was marked stays.</summary>
    [HttpDelete("WatchedSync")]
    public ActionResult StopWatchedSync(Guid userId) => ChangeWatchedSync(userId, _ => null);

    /// <summary>Turns it on, or updates the playlist now.</summary>
    [HttpPost("Watchlist")]
    public ActionResult StartWatchlist(Guid userId)
    {
        if (accounts.Get(userId).SignIn is null)
        {
            return NotFound();
        }

        // One whose playlist was deleted starts anew.
        _ = watchlists.Of(userId);
        accounts.Update(userId, account => account with { Watchlist = account.Watchlist?.Ask() ?? new() });
        sender.StartOver(userId);
        return NoContent();
    }

    [HttpDelete("Watchlist")]
    public async Task<NoContentResult> StopWatchlist(Guid userId)
    {
        await watchlists.TurnOffAsync(userId).ConfigureAwait(false);
        return NoContent();
    }

    [HttpPost("Owned")]
    public ActionResult StartOwned(Guid userId) => Change(userId, account => account with { Owned = account.Owned ?? new() });

    /// <summary>Turns it off. What was marked stays.</summary>
    [HttpDelete("Owned")]
    public ActionResult StopOwned(Guid userId) => Change(userId, account => account with { Owned = null });

    private ActionResult ChangeWatchedSync(Guid userId, Func<WatchedSync?, WatchedSync?> change) =>
        Change(userId, account => account with { WatchedSync = change(account.WatchedSync) });

    private ActionResult Change(Guid userId, Func<Account, Account> change)
    {
        if (accounts.Get(userId).SignIn is null)
        {
            return NotFound();
        }

        accounts.Update(userId, change);
        sender.StartOver(userId);
        return NoContent();
    }

    private ActionResult ChangeImport(Guid userId, Func<Import?, IReadOnlyList<Play>, Import?> change)
    {
        if (users.GetUserById(userId) is null || accounts.Get(userId).SignIn is null)
        {
            return NotFound();
        }

        var plays = library.PlaysOf(userId, Plugin.Instance.Configuration.OptionsOf(userId));
        accounts.Update(userId, account => account with { Import = change(account.Import, plays) });
        sender.StartOver(userId);
        return NoContent();
    }

    private static ImportStatus? StatusOf(Import? import, string? problem) =>
        import is null ? null : new(import.IsPreview, import.IsStopped, import.Total, import.Remaining.Count, import.New.Count, import.Added, import.Unchanged, import.NotFound.Count, problem);
}
