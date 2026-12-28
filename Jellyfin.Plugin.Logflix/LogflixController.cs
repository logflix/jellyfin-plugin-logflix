using System.Security.Claims;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.Logflix.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Jellyfin.Plugin.Logflix;

/// <summary>
/// The page where users connect their own account. Jellyfin opens the settings page of a plugin
/// for administrators only. This one holds nothing personal, and asks for the rest with the token
/// that Jellyfin's web app keeps in the browser.
/// </summary>
[Route("logflix")]
public class AccountPageController : ControllerBase
{
    [HttpGet]
    public FileStreamResult Get() =>
        File(typeof(Plugin).Assembly.GetManifestResourceStream($"{typeof(Plugin).Namespace}.Configuration.account.html")!, "text/html; charset=utf-8");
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

public record Library(Guid Id, string Name);

/// <param name="IsLinked">Whether the user is logged in to Logflix.</param>
/// <param name="Unsent">How many events wait to be sent.</param>
/// <param name="Libraries">The libraries the user can leave out.</param>
public record UserStatus(bool IsLinked, int Unsent, LoginState Login, UserOptions Options, IEnumerable<Library> Libraries);

/// <param name="IsLinked">Whether the user is logged in to Logflix.</param>
/// <param name="Unsent">How many events wait to be sent, which logging out would lose.</param>
public record LoginStatus(bool IsLinked, int Unsent, LoginState Login);

/// <summary>What both pages need besides the configuration.</summary>
[ApiController]
[Authorize]
[OwnAccount]
[Route("logflix/Users/{userId:guid}")]
public class LogflixController(AccountStore accounts, LoginService logins, IUserManager users, ILibraryManager library) : ControllerBase
{
    private static readonly Lock _saving = new();

    [HttpGet]
    public ActionResult<UserStatus> Get(Guid userId)
    {
        if (LibrariesOf(userId) is not { } libraries)
        {
            return NotFound();
        }

        var account = accounts.Get(userId);
        return new UserStatus(account.SignIn is not null, account.Queue.Count, logins.Get(userId), Plugin.Instance.Configuration.OptionsOf(userId), libraries);
    }

    [HttpPut("Options")]
    public ActionResult SaveOptions(Guid userId, UserOptions options)
    {
        if (LibrariesOf(userId) is not { } libraries)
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

    /// <summary>Forgets the sign-in, what was not sent, and a login that waits.</summary>
    [HttpDelete("Login")]
    [AdministratorsToo]
    public NoContentResult LogOut(Guid userId)
    {
        logins.Cancel(userId);
        accounts.Remove(userId);
        return NoContent();
    }

    /// <summary>The libraries with movies or shows that the user can open, or null if there is no such user.</summary>
    private List<Library>? LibrariesOf(Guid userId) =>
        users.GetUserById(userId) is not { } user
            ? null
            : [.. library.GetUserRootFolder().GetChildren(user, true)
                .Where(folder => folder is ICollectionFolder { CollectionType: null or CollectionType.movies or CollectionType.tvshows })
                .Select(folder => new Library(folder.Id, folder.Name))];
}
