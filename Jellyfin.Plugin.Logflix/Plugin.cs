using Jellyfin.Plugin.Logflix.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.Logflix;

public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths paths, IXmlSerializer serializer)
        : base(paths, serializer)
    {
        Instance = this;
    }

    /// <summary>Jellyfin creates the plugin before anything that uses this.</summary>
    public static Plugin Instance { get; private set; } = null!;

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
