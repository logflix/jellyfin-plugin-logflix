# Logflix for Jellyfin

Sends what you watch in [Jellyfin](https://jellyfin.org) to your [Logflix](https://logflix.eu) account.

- What you play to the end is marked as watched and added to your diary.
- What you stop halfway shows where you stopped.
- What you mark as played by hand is marked as watched, without a diary date.
- A heart becomes a like.
- Movies, shows and episodes get a link to Logflix.
- Your watchlist can show as a playlist.
- What is in your libraries can be marked as owned.

![The Logflix dialog in Jellyfin. It says that everything is synced, and has switches for what goes to Logflix and what comes back.](.github/screenshots/dialog-desktop.png)

<p>
  <img src=".github/screenshots/dialog-phone-login.png" width="32%" alt="Logging in on a phone, with a code to allow on Logflix" />
  <img src=".github/screenshots/dialog-phone.png" width="32%" alt="The dialog on a phone, with both directions below each other" />
  <img src=".github/screenshots/dialog-phone-import.png" width="32%" alt="An import on a phone, with its progress" />
</p>

Next to **Import what you already watched**, select **Find titles** to also send what Jellyfin already has as played. The plugin first checks what is new for Logflix, and shows you the list before it adds anything. Each title goes to your diary on the day you last played it, unless Jellyfin does not know the day or you marked it by hand together with others. What you already watched in Logflix stays as it is, so you can import again at any time.

**Mark as owned** marks the movies and shows in the libraries you sync as owned on Logflix, in digital form. It is off until you turn it on, and then looks for new titles every hour. What you already own there keeps its format. Nothing is ever unmarked, also not when you delete a title or turn this off, and a mark you remove on Logflix does not come back, unless you turn this off and on again.

The other way around, **Mark as played** marks the movies and episodes you watched there as played in Jellyfin. It is off until you turn it on, and you see the list before anything changes. After that it runs every hour, or when you select **Sync now**. Administrators can change how often under **Dashboard → Scheduled Tasks**. Each title gets the last day in your diary, or no date without one. What is played already stays as it is, and nothing is ever marked as unplayed. A title you mark as unplayed in Jellyfin stays that way, unless you unmark it on Logflix too and watch it again. Where you stopped is not synced in this direction.

**Watchlist as a playlist** adds a playlist named `Logflix watchlist` that only you see. It has the movies on your watchlist that are in your libraries, and the next episode of each show, the latest added first. Episodes you skipped on Logflix and seasons you hid there are passed over. What you watched leaves the playlist, here or on Logflix, but stays on your watchlist. The playlist changes when you finish something, every hour, and when you select **Sync now**. Nothing you change in it changes Logflix: a title you add stays, and one you take out does not come back. To stop it, turn the switch off or delete the playlist. Turning it off and **Log out** delete it too, unless you added titles of your own, which stay.

If Logflix cannot be reached, the plugin keeps what it has to send and tries again later, also after a restart. Your Logflix dialog shows the last title sent, how many wait, and what went wrong if sending does not work.

Titles are matched by their TMDB ID, or else by their IMDb or TVDB ID. For episodes, the show's IDs with a season and episode number are enough.

## Requirements

Jellyfin 12.2 or a later 12.x. Older versions refuse to load the plugin.

## Install

1. In Jellyfin, open **Dashboard → Plugins → Manage Repositories** and add a repository named `Logflix` with this address:

   ```text
   https://github.com/logflix/jellyfin-plugin-logflix/releases/latest/download/manifest.json
   ```

2. Go back to **Plugins**, choose **Available**, select **Logflix** and install it.
3. Restart Jellyfin.

Jellyfin looks for updates once a day and when it starts. An update takes effect at the next restart, and keeps everyone's sign-in and options.

### By hand

1. [Build](#build) the plugin. The only file you need is `artifacts/Jellyfin.Plugin.Logflix.dll`.
2. In the `plugins` folder of your server, create a folder named `Logflix` and copy the file into it:

   | Jellyfin | `plugins` folder |
   | --- | --- |
   | Linux package | `/var/lib/jellyfin/plugins` |
   | `jellyfin/jellyfin` container | `/config/plugins` |
   | `linuxserver/jellyfin` container | `/config/data/plugins` |

   The user that runs Jellyfin must be able to read the file and to write to the `plugins` folder.
3. Restart Jellyfin. **Dashboard → Plugins** then lists Logflix as active.

Jellyfin does not update a plugin that was installed by hand. To update it, stop Jellyfin, replace the file and start Jellyfin again. To get updates from the repository instead, uninstall the plugin under **Dashboard → Plugins**, install it from the repository and restart Jellyfin. Sign-ins and options stay.

## Set up

Each user connects their own account. They don't need to be an administrator:

1. In Jellyfin's web app, open the menu under your picture and select **Logflix**. A dialog opens.
2. Select **Log in to Logflix**, then **Open Logflix**, and allow the code with your Logflix account. The code lasts 30 minutes.
3. Choose whether to sync movies and shows, and which libraries. Each change is saved at once.

Administrators can do the same for any user under **Dashboard → Plugins → Logflix**. That page doesn't show what someone watched or imported.

The menu entry shows in a browser and in apps that load the web app from your server. Apps with an interface of their own, such as most TV apps, don't show it. The same options are at `/logflix` on your server, such as `https://jellyfin.example/logflix`, after signing in to Jellyfin in that browser.

Jellyfin has no official way for a plugin to add to that menu. This one adds a small script to the web app as the server sends it, and changes no files. An update of Jellyfin can make the entry disappear, but the address keeps working. To remove the entry, turn it off under **Dashboard → Plugins → Logflix**.

## Privacy

The plugin only talks to Logflix, and only for users who connected their account. It sends:

- what they finish, stop halfway, mark as played by hand or make a favorite, unless they left out that library or kind of title. Each comes with the TMDB, IMDb and TVDB IDs, the season and episode number, the time, and where they stopped. Names of titles, files, libraries and users are not sent.
- everything they have as played, when they select **Import what you already watched**. Logflix compares it to their history, and adds nothing before they confirm.
- the IDs of the movies and shows in the libraries they sync, while **Mark as owned** is on.

With **Mark as played** or **Watchlist as a playlist** on, it reads from Logflix the user's watched titles, the days in their diary, their watchlist, and the episodes and seasons they skipped.

On your server, it keeps these in the `plugins` folder:

- `Jellyfin.Plugin.Logflix/accounts` has a file per user, with their sign-in, what still has to be sent, and what the import and the options they turned on need. **The sign-in is not encrypted.** Only the user that runs Jellyfin can read these files on Linux, but anyone who gets a copy, such as from a backup, can see and add to that user's Logflix history.
- `configurations/Jellyfin.Plugin.Logflix.xml` has the options.

Logging out deletes the user's file. To end the sign-in everywhere, also in copies of that file, select **Revoke** in Logflix under [Settings → Connected apps](https://logflix.eu/settings/connected-apps).

## Remove

1. Have each user select **Log out** in their Logflix dialog, or do it for them under **Dashboard → Plugins → Logflix**. This also deletes the watchlist playlist, unless they added titles to it.
2. Uninstall the plugin under **Dashboard → Plugins** and restart Jellyfin.
3. To remove the options too, delete the `Jellyfin.Plugin.Logflix` folder and `configurations/Jellyfin.Plugin.Logflix.xml` in the `plugins` folder.

What was sent to Logflix stays there.

## Build

You need the .NET 10 SDK, and [Bun](https://bun.sh) for the tests of the dialog. With [mise](https://mise.jdx.dev), `mise install` sets up the pinned versions.

```sh
dotnet test
bun install && bun test
dotnet publish Jellyfin.Plugin.Logflix --configuration Release --output artifacts
```

## Release

1. Set the new version in `build.yaml` and `Directory.Build.props`, and describe what changed under `changelog` in `build.yaml`. Users see that text in Jellyfin. Commit and push.
2. Tag the commit with the version and push the tag, such as `git tag v0.1.0.0 && git push origin v0.1.0.0`.

The release workflow then runs `scripts/release.sh` and publishes the two files it builds: the package, and the manifest that lists this version and all earlier ones. The repository address always leads to the manifest of the latest release.

Without GitHub Actions, run the same from the tagged commit. `mise install` also sets up the [Jellyfin plugin repository manager](https://github.com/oddstr13/jellyfin-plugin-repository-manager), which the script uses:

```sh
mise exec -- scripts/release.sh
gh release create v0.1.0.0 artifacts/release/* --verify-tag --generate-notes
```

Don't replace the package of a published version. Jellyfin refuses a file that doesn't match the checksum in the manifest. Release a new version instead.

## License

[GPL-3.0](LICENSE). The [Newsreader](https://github.com/productiontype/Newsreader) font has its own license, the [SIL Open Font License](Jellyfin.Plugin.Logflix/Configuration/newsreader.LICENSE).
