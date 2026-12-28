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

        Assert.NotNull(typeof(Plugin).Assembly.GetManifestResourceInfo(page.EmbeddedResourcePath));
    }

    [Fact]
    public void ManifestNamesTheSamePlugin()
    {
        var manifest = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "build.yaml"));

        Assert.Contains($"guid: \"{_plugin.Id}\"", manifest, StringComparison.Ordinal);
        Assert.Contains($"version: \"{_plugin.Version}\"", manifest, StringComparison.Ordinal);
    }
}
