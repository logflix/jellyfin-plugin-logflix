# Logflix for Jellyfin

Sends what you watch in [Jellyfin](https://jellyfin.org) to your [Logflix](https://logflix.eu) account.

- What you play to the end is marked as watched and added to your diary.
- What you stop halfway shows where you stopped.
- What you mark as played by hand is marked as watched, without a diary date.
- A heart becomes a like.
- Movies, shows and episodes get a link to Logflix.

If Logflix cannot be reached, the plugin keeps what it has to send and tries again later, also after a restart.

Titles are matched by their TMDB ID, so your library needs the TMDB metadata provider. Episodes also need a season and episode number.

## Requirements

Jellyfin 12.2 or a later 12.x. Older versions refuse to load the plugin.

## Install

1. [Build](#build) the plugin. The only file you need is `artifacts/Jellyfin.Plugin.Logflix.dll`.
2. In the `plugins` folder of your server, create a folder named `Logflix` and copy the file into it:

   | Jellyfin | `plugins` folder |
   | --- | --- |
   | Linux package | `/var/lib/jellyfin/plugins` |
   | `jellyfin/jellyfin` container | `/config/plugins` |
   | `linuxserver/jellyfin` container | `/config/data/plugins` |

   The user that runs Jellyfin must be able to read the file and to write to the `plugins` folder.
3. Restart Jellyfin. **Dashboard → Plugins** then lists Logflix as active.

To update, stop Jellyfin, replace the file and start Jellyfin again.

## Set up

Each user connects their own account. They don't need to be an administrator:

1. Sign in to Jellyfin in a browser, then open `/logflix` on the same server, such as `https://jellyfin.example/logflix`.
2. Select **Log in**, open the address it shows, and allow the code with your Logflix account. The code lasts 30 minutes.
3. Choose whether to sync movies and shows, and which libraries to leave out.

Administrators can do the same for any user under **Dashboard → Plugins → Logflix**.

Jellyfin has no menu entry for a page like this, so send your users the address. You can also add it to the menu of the web app, in the `config.json` of its folder. An update of Jellyfin can replace that file.

```json
"menuLinks": [{ "name": "Logflix", "icon": "sync", "url": "/logflix" }]
```

The plugin keeps each user's sign-in in the `Jellyfin.Plugin.Logflix/accounts` folder next to it. Anyone who can read that folder can add to their Logflix history. Logging out forgets the sign-in on this server. To end it everywhere, disconnect the plugin in Logflix.

## Build

You need the .NET 10 SDK. With [mise](https://mise.jdx.dev), `mise install` sets up the pinned version.

```sh
dotnet test
dotnet publish Jellyfin.Plugin.Logflix --configuration Release --output artifacts
```

`build.yaml` describes the package for the [Jellyfin plugin repository manager](https://github.com/oddstr13/jellyfin-plugin-repository-manager).

## License

[GPL-3.0](LICENSE)
