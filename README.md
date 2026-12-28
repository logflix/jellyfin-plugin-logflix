# Logflix for Jellyfin

Sends what you watch in [Jellyfin](https://jellyfin.org) to your [Logflix](https://logflix.eu) account.

- What you play to the end is marked as watched and added to your diary.
- What you stop halfway shows where you stopped.
- What you mark as played by hand is marked as watched, without a diary date.
- A heart becomes a like.
- Movies, shows and episodes get a link to Logflix.

Under **Import what you already watched**, you can also send what Jellyfin already has as played. The plugin first checks what is new for Logflix, and shows you the list before it adds anything. Each title goes to your diary on the day you last played it, unless Jellyfin does not know the day or you marked it by hand together with others. What you already watched in Logflix stays as it is, so you can import again at any time.

If Logflix cannot be reached, the plugin keeps what it has to send and tries again later, also after a restart. Your Logflix dialog shows the last title sent, how many wait, and what went wrong if sending does not work.

Titles are matched by their TMDB ID, or else by their IMDb or TVDB ID. For episodes, the show's IDs with a season and episode number are enough.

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

1. In Jellyfin's web app, open the menu under your picture and select **Logflix**. A dialog opens.
2. Select **Log in**, open the address it shows, and allow the code with your Logflix account. The code lasts 30 minutes.
3. Choose whether to sync movies and shows, and which libraries to leave out.

Administrators can do the same for any user under **Dashboard → Plugins → Logflix**.

The menu entry shows in a browser and in apps that load the web app from your server. Apps with an interface of their own, such as most TV apps, don't show it. The same options are at `/logflix` on your server, such as `https://jellyfin.example/logflix`, after signing in to Jellyfin in that browser.

Jellyfin has no official way for a plugin to add to that menu. This one adds a small script to the web app as the server sends it, and changes no files. An update of Jellyfin can make the entry disappear, but the address keeps working. To remove the entry, turn it off under **Dashboard → Plugins → Logflix**.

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
