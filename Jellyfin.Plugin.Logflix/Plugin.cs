using Jellyfin.Plugin.Logflix.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.Logflix;

public class Plugin(IApplicationPaths paths, IXmlSerializer serializer)
    : BasePlugin<PluginConfiguration>(paths, serializer), IHasWebPages
{
    public override Guid Id => new("ec717851-2e41-4d8d-b417-60f3e6bf267e");

    public override string Name => "Logflix";

    public override string Description => "Sync what you watch to Logflix.";

    public IEnumerable<PluginPageInfo> GetPages() =>
    [
        new()
        {
            Name = Name,
            EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.config.html",
        },
    ];
}
