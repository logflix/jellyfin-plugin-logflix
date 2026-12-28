# Logflix for Jellyfin

Sends what you watch in [Jellyfin](https://jellyfin.org) to your [Logflix](https://logflix.eu) account.

- What you play to the end is marked as watched and added to your diary.
- What you stop halfway shows where you stopped.
- What you mark as played by hand is marked as watched, without a diary date.
- A heart becomes a like.
- Movies, shows and episodes get a link to Logflix. An episode links to its show.

If Logflix cannot be reached, the plugin keeps what it has to send and tries again later, also after a restart.

Titles are matched by their TMDB ID, so your library needs the TMDB metadata provider. Episodes also need a season and episode number.

## Requirements

Jellyfin 12.2 or later.

## Install

1. [Build](#build) the plugin.
2. Copy `artifacts/Jellyfin.Plugin.Logflix.dll` to a folder named `Logflix` in the `plugins` folder of your server.
3. Restart Jellyfin.

## Set up

Jellyfin shows plugin settings to administrators only, so an administrator does this for each user:

1. Open **Dashboard → Plugins → Logflix** and pick the user.
2. Select **Log in**, open the address it shows, and allow the code with the user's Logflix account.
3. Choose whether to sync movies and shows, and which libraries to leave out.

The plugin keeps each user's sign-in in the `Jellyfin.Plugin.Logflix/accounts` folder next to it. Anyone who can read that folder can add to their Logflix history. Logging out forgets the sign-in on this server. To end it everywhere, disconnect the plugin in Logflix.

## Build

You need the .NET 10 SDK. `mise.toml` pins the version, so `mise install` sets it up.

```sh
dotnet test
dotnet publish Jellyfin.Plugin.Logflix --configuration Release --output artifacts
```

`build.yaml` describes the package for the [Jellyfin plugin repository manager](https://github.com/oddstr13/jellyfin-plugin-repository-manager).

## License

[GPL-3.0](LICENSE)
