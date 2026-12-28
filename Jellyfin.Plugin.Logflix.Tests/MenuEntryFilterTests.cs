using System.Text;
using Jellyfin.Plugin.Logflix.Configuration;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

public class MenuEntryFilterTests
{
    private const string Page = "<html><body>Olá</body></html>";
    private const string PageWithEntry = $"<html><body>Olá{MenuEntryFilter.Script}</body></html>";

    private readonly PluginConfiguration _configuration = new();

    [Theory]
    [InlineData("GET", "/web/", PageWithEntry)]
    [InlineData("GET", "/web/index.html", PageWithEntry)]
    [InlineData("GET", "/jellyfin/web/", PageWithEntry)]
    [InlineData("POST", "/web/", Page)]
    [InlineData("GET", "/web/main.html", Page)]
    [InlineData("GET", "/logflix", Page)]
    public async Task AddsTheScriptToTheWebAppOnly(string method, string path, string expected)
    {
        var (response, body) = await SendAsync(method, path, context => RespondAsync(context, Page));

        Assert.Equal(expected, body);
        Assert.Equal(Encoding.UTF8.GetByteCount(expected), response.ContentLength);
    }

    [Fact]
    public async Task AddsNothingWhenTurnedOff()
    {
        _configuration.ShowMenuEntry = false;

        var (_, body) = await SendAsync("GET", "/web/", context => RespondAsync(context, Page));

        Assert.Equal(Page, body);
    }

    [Theory]
    [InlineData(200, "text/html", "<html>")]
    [InlineData(200, "application/json", Page)]
    [InlineData(404, "text/html", Page)]
    public async Task LeavesOtherAnswersAlone(int status, string type, string content)
    {
        var (response, body) = await SendAsync("GET", "/web/", context => RespondAsync(context, content, status, type));

        Assert.Equal(content, body);
        Assert.Equal(status, response.StatusCode);
    }

    [Fact]
    public async Task ReplacesACopyWithoutTheScript()
    {
        var (response, _) = await SendAsync("GET", "/web/", context =>
        {
            Assert.False(context.Request.Headers.ContainsKey("If-None-Match"));
            Assert.False(context.Request.Headers.ContainsKey("Accept-Encoding"));
            return RespondAsync(context, Page);
        });

        Assert.False(response.Headers.ContainsKey("ETag"));
    }

    [Fact]
    public async Task LeavesAnErrorToJellyfin()
    {
        var context = new DefaultHttpContext();
        var body = context.Response.Body;
        context.Request.Method = "GET";
        context.Request.Path = "/web/";

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new MenuEntryFilter(() => _configuration).InvokeAsync(context, _ => throw new InvalidOperationException()));

        Assert.Same(body, context.Response.Body);
    }

    private async Task<(HttpResponse Response, string Body)> SendAsync(string method, string path, RequestDelegate next)
    {
        using var body = new MemoryStream();
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.Headers.IfNoneMatch = "\"page\"";
        context.Request.Headers.AcceptEncoding = "br";
        context.Response.Body = body;

        await new MenuEntryFilter(() => _configuration).InvokeAsync(context, next);

        return (context.Response, Encoding.UTF8.GetString(body.ToArray()));
    }

    private static Task RespondAsync(HttpContext context, string content, int status = 200, string type = "text/html")
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = type;
        context.Response.ContentLength = Encoding.UTF8.GetByteCount(content);
        context.Response.Headers.ETag = "\"page\"";
        return context.Response.WriteAsync(content);
    }
}
