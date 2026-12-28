using MediaBrowser.Common.Api;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.Logflix;

/// <param name="IsLinked">Whether the user is logged in to Logflix.</param>
/// <param name="Unsent">How many events wait to be sent.</param>
public record UserStatus(bool IsLinked, int Unsent, LoginState Login);

/// <summary>What the settings page needs besides the configuration.</summary>
[ApiController]
[Authorize(Policy = Policies.RequiresElevation)]
[Route("Logflix/Users/{userId:guid}")]
public class LogflixController(AccountStore accounts, LoginService logins, IUserManager users) : ControllerBase
{
    [HttpGet]
    public UserStatus Get(Guid userId)
    {
        var account = accounts.Get(userId);
        return new UserStatus(account.SignIn is not null, account.Queue.Count, logins.Get(userId));
    }

    [HttpPost("Login")]
    public async Task<ActionResult<LoginState>> LogIn(Guid userId, CancellationToken cancellationToken) =>
        users.GetUserById(userId) is null
            ? NotFound()
            : await logins.StartAsync(userId, Plugin.Instance.Configuration.ServerUrl, cancellationToken).ConfigureAwait(false);

    /// <summary>Forgets the sign-in, what was not sent, and a login that waits.</summary>
    [HttpDelete("Login")]
    public NoContentResult LogOut(Guid userId)
    {
        logins.Cancel(userId);
        accounts.Remove(userId);
        return NoContent();
    }
}
