# Logflix for Jellyfin

Sends what you watch in [Jellyfin](https://jellyfin.org) to your [Logflix](https://logflix.eu) account.

> The plugin is not finished yet. For now it only loads and shows an empty settings page.

## Requirements

Jellyfin 12.2 or later.

## Install

1. [Build](#build) the plugin.
2. Copy `artifacts/Jellyfin.Plugin.Logflix.dll` to a folder named `Logflix` in the `plugins` folder of your server.
3. Restart Jellyfin.

The plugin is then listed under **Dashboard → Plugins**.

## Build

You need the .NET 10 SDK. `mise.toml` pins the version, so `mise install` sets it up.

```sh
dotnet test
dotnet publish Jellyfin.Plugin.Logflix --configuration Release --output artifacts
```

`build.yaml` describes the package for the [Jellyfin plugin repository manager](https://github.com/oddstr13/jellyfin-plugin-repository-manager).

## License

[GPL-3.0](LICENSE)
