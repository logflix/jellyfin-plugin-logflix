using MediaBrowser.Common.Configuration;
using MediaBrowser.Model.Serialization;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.Logflix.Tests;

public class PluginTests
{
    private readonly Plugin _plugin = new(Substitute.For<IApplicationPaths>(), Substitute.For<IXmlSerializer>());

    [Fact]
    public void SettingsPageIsEmbedded()
    {
        var page = Assert.Single(_plugin.GetPages());

        using var stream = typeof(Plugin).Assembly.GetManifestResourceStream(page.EmbeddedResourcePath);
        Assert.NotNull(stream);
        using var reader = new StreamReader(stream);
        // Jellyfin would replace it by a translation, also in a script.
        Assert.DoesNotContain("${", reader.ReadToEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public void ManifestNamesTheSamePlugin()
    {
        var manifest = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "build.yaml"));

        Assert.Contains($"guid: \"{_plugin.Id}\"", manifest, StringComparison.Ordinal);
        Assert.Contains($"version: \"{_plugin.Version}\"", manifest, StringComparison.Ordinal);
    }
}
