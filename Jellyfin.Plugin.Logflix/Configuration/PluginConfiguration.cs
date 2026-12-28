using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.Logflix.Configuration;

/// <summary>What the settings page edits. Sign-ins are kept apart, in <see cref="AccountStore"/>.</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    public string ServerUrl { get; set; } = "https://logflix.eu";

    /// <summary>Whether the web app shows Logflix in the menu of each user.</summary>
    public bool ShowMenuEntry { get; set; } = true;

    public UserOptions[] Users { get; set; } = [];

    public UserOptions OptionsOf(Guid userId) =>
        Array.Find(Users, user => user.UserId == userId) ?? new UserOptions { UserId = userId };
}

public class UserOptions
{
    public Guid UserId { get; set; }

    public bool SyncMovies { get; set; } = true;

    public bool SyncShows { get; set; } = true;

    public Guid[] ExcludedLibraries { get; set; } = [];
}
