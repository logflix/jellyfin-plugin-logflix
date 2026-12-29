using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

public class AccessTests
{
    private const string Alice = "0a0a0a0a0a0a0a0a0a0a0a0a0a0a0a0a";
    private const string Bob = "0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b";
    private const string Nobody = "00000000000000000000000000000000";

    [Theory]
    [InlineData(Alice, "User", Alice, true, true)]
    [InlineData(Alice, "User", Bob, false, false)]
    [InlineData(Alice, "Administrator", Alice, true, true)]
    [InlineData(Alice, "Administrator", Bob, false, true)]
    [InlineData(Nobody, "Administrator", Bob, false, false)]
    [InlineData(Nobody, "User", Nobody, false, false)]
    [InlineData(null, "Administrator", Bob, false, false)]
    [InlineData(Alice, "Administrator", null, false, false)]
    public void WhoMayUseAnAccount(string? caller, string role, string? account, bool isAllowed, bool isAllowedWithAdministrators)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, role) };
        if (caller is not null)
        {
            claims.Add(new Claim("Jellyfin-UserId", caller));
        }

        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) };
        var route = new RouteData(new RouteValueDictionary { ["userId"] = account });
        bool IsAllowed(params object[] metadata)
        {
            var context = new AuthorizationFilterContext(new ActionContext(http, route, new ActionDescriptor { EndpointMetadata = metadata }), []);
            new OwnAccountAttribute().OnAuthorization(context);
            return context.Result is null;
        }

        Assert.Equal(isAllowed, IsAllowed());
        Assert.Equal(isAllowedWithAdministrators, IsAllowed(new AdministratorsTooAttribute()));
    }

    [Fact]
    public void AdministratorsOnlyReachTheLoginOfOthers()
    {
        var open = typeof(LogflixController).GetMethods().Where(action => action.IsDefined(typeof(AdministratorsTooAttribute), false)).Select(action => action.Name);

        Assert.Equal([nameof(LogflixController.GetLogin), nameof(LogflixController.LogIn), nameof(LogflixController.LogOut)], open);
    }

    [Fact]
    public void EveryAccountRouteIsChecked()
    {
        // The filter reads the user from the route, so the whole controller has to have it there.
        Assert.NotEmpty(typeof(LogflixController).GetCustomAttributes(typeof(OwnAccountAttribute), true));
        Assert.Contains("{userId:guid}", typeof(LogflixController).GetCustomAttributes(typeof(RouteAttribute), true).Cast<RouteAttribute>().Single().Template, StringComparison.Ordinal);
    }

    [Fact]
    public void TheUserPageIsAtItsAddress()
    {
        Assert.Equal("logflix", typeof(AccountPageController).GetCustomAttributes(typeof(RouteAttribute), true).Cast<RouteAttribute>().Single().Template);

        var files = new AccountPageController();
        Assert.All([files.Get(), files.GetMenuEntry(), files.GetForm(), files.GetIcon(), files.GetFont()], file =>
        {
            using var stream = file.FileStream;
            Assert.True(stream.Length > 0);
        });
    }
}
