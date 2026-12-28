using Jellyfin.Plugin.Logflix.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Jellyfin.Plugin.Logflix;

/// <summary>
/// Adds the script of the menu entry to Jellyfin's web app. Plugins cannot add to the menu of a user,
/// so this changes the page on its way out and leaves the files of the web app alone.
/// </summary>
public class MenuEntryFilter(Func<PluginConfiguration> configuration) : IStartupFilter
{
    internal const string Script = """<script src="../logflix/menu.js" defer></script>""";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(InvokeAsync);
        next(app);
    };

    internal async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var (request, response) = (context.Request, context.Response);
        if (!HttpMethods.IsGet(request.Method) || !IsWebApp(request.Path) || !configuration().ShowMenuEntry)
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        // Ask for the whole page as plain text, also when the browser has a copy without the script.
        foreach (var header in (string[])["Accept-Encoding", "Range", "If-Range", "If-None-Match", "If-Modified-Since"])
        {
            request.Headers.Remove(header);
        }

        var body = response.Body;
        using var page = new MemoryStream();
        response.Body = page;
        try
        {
            await next(context).ConfigureAwait(false);
        }
        finally
        {
            response.Body = body;
        }

        var html = page.GetBuffer().AsMemory(0, (int)page.Length);
        var end = response.StatusCode == StatusCodes.Status200OK && response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true
            ? html.Span.LastIndexOf("</body>"u8)
            : -1;
        if (end < 0)
        {
            await body.WriteAsync(html, context.RequestAborted).ConfigureAwait(false);
            return;
        }

        // Without these, a browser keeps no copy that outlives the switch or the plugin.
        response.Headers.Remove("ETag");
        response.Headers.Remove("Last-Modified");
        response.Headers.Remove("Accept-Ranges");
        response.ContentLength = html.Length + Script.Length;
        await body.WriteAsync(html[..end], context.RequestAborted).ConfigureAwait(false);
        await response.WriteAsync(Script, context.RequestAborted).ConfigureAwait(false);
        await body.WriteAsync(html[end..], context.RequestAborted).ConfigureAwait(false);
    }

    /// <summary>The path can start with the base URL of the server.</summary>
    private static bool IsWebApp(PathString path) =>
        path.Value is { } value
        && (value.EndsWith("/web/", StringComparison.OrdinalIgnoreCase) || value.EndsWith("/web/index.html", StringComparison.OrdinalIgnoreCase));
}
