using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Logflix;

public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.TryAddSingleton(TimeProvider.System);
        serviceCollection.AddSingleton(services =>
            new AccountStore(Path.Combine(Plugin.Instance.DataFolderPath, "accounts"), services.GetRequiredService<ILogger<AccountStore>>()));
        serviceCollection.AddSingleton(() => Plugin.Instance.Configuration);
        serviceCollection.AddSingleton<IStartupFilter, MenuEntryFilter>();
        serviceCollection.AddSingleton<LogflixClient>();
        serviceCollection.AddSingleton<UserLibrary>();
        serviceCollection.AddSingleton<WatchlistPlaylists>();
        serviceCollection.AddSingleton<LoginService>();
        serviceCollection.AddSingleton<EventSender>();
        serviceCollection.AddHostedService(services => services.GetRequiredService<EventSender>());
        serviceCollection.AddHostedService<PlaybackListener>();
    }
}
