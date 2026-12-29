import { GlobalRegistrator } from "@happy-dom/global-registrator";
import { expect, test } from "bun:test";

GlobalRegistrator.register();
localStorage.setItem("jellyfin_credentials", JSON.stringify({ Servers: [{ Id: "server", AccessToken: "token", UserId: "user" }] }));
const { showAccount } = await import("../Jellyfin.Plugin.Logflix/Configuration/account.js");

const logIn = "Log in to Logflix";
const startImport = "Import what you already watched";
const turnOn = "Mark what I watched on Logflix";
const showWatchlist = "Show my Logflix watchlist";
const checked = { CheckedAt: "2026-12-28T08:00:00Z" };
const progress = { Total: 9, Remaining: 4, New: 3, Added: 0, Unchanged: 2 };
const code = { Code: "ABCD", Address: "https://logflix.test/device", AddressWithCode: "https://logflix.test/device?code=ABCD" };

// Like Jellyfin's answers, these leave out what is null.
test.each([
  ["logged out", "Watch here, and Logflix remembers", { IsLinked: false }, [logIn]],
  ["connection ended", "Logflix ended the connection", { IsLinked: false, IsRevoked: true }, [logIn]],
  ["code shown", "Allow this code on Logflix", { IsLinked: false, Login: code }, ["Cancel"]],
  ["sync off", "Everything is synced", {}, [startImport, turnOn, showWatchlist, "Log out", "Save"]],
  ["sending fails", "2 changes are waiting", { IsFailing: true, Unsent: 2 }, [startImport, turnOn, showWatchlist, "Log out", "Save"]],
  ["sync needs a login", "Logflix needs your permission", { WatchedSync: { IsDue: true, NeedsLogin: true, New: 0 } }, [startImport, logIn, "Cancel", showWatchlist, "Log out", "Save"]],
  ["sync checking", "Syncing now", { WatchedSync: { IsDue: true, New: 0 } }, [startImport, "Cancel", showWatchlist, "Log out", "Save"]],
  ["sync list", "Everything is synced", { WatchedSync: { New: 2 } }, [startImport, "Mark 2 titles as played", "Cancel", showWatchlist, "Log out", "Save"]],
  ["sync on", "Everything is synced", { WatchedSync: { IsConfirmed: true, New: 0, ...checked } }, [startImport, "Sync now", "Turn off", showWatchlist, "Log out", "Save"]],
  ["sync running", "Syncing now", { WatchedSync: { IsConfirmed: true, IsDue: true, New: 0 } }, [startImport, "Turn off", showWatchlist, "Log out", "Save"]],
  ["watchlist needs a login", "Logflix needs your permission", { Watchlist: { NeedsLogin: true } }, [startImport, turnOn, logIn, "Cancel", "Log out", "Save"]],
  ["watchlist checking", "Syncing now", { Watchlist: { IsDue: true } }, [startImport, turnOn, "Cancel", "Log out", "Save"]],
  ["watchlist on", "Everything is synced", { Watchlist: checked }, [startImport, turnOn, "Sync now", "Turn off", "Log out", "Save"]],
  ["watchlist updating", "Syncing now", { Watchlist: { ...checked, IsDue: true } }, [startImport, turnOn, "Turn off", "Log out", "Save"]],
  ["watchlist fails", "Not everything is synced", { IsFailing: true, Watchlist: { ...checked, IsDue: true } }, [startImport, turnOn, "Turn off", "Log out", "Save"]],
  ["both on", "Everything is synced", { WatchedSync: { IsConfirmed: true, New: 0, ...checked }, Watchlist: checked }, [startImport, "Sync now", "Turn off", "Sync now", "Turn off", "Log out", "Save"]],
  ["both need a login", "Logflix needs your permission", { WatchedSync: { NeedsLogin: true, New: 0 }, Watchlist: { NeedsLogin: true } }, [startImport, logIn, "Cancel", logIn, "Cancel", "Log out", "Save"]],
  ["import checking", "Syncing now", { Import: { ...progress, IsPreview: true } }, ["Cancel", turnOn, showWatchlist, "Log out", "Save"]],
  ["import list", "Everything is synced", { Import: { ...progress, IsPreview: true, Remaining: 0 } }, ["Import 3 titles", "Cancel", turnOn, showWatchlist, "Log out", "Save"]],
  ["nothing new", "Everything is synced", { Import: { ...progress, IsPreview: true, Remaining: 0, New: 0 } }, [startImport, turnOn, showWatchlist, "Log out", "Save"]],
  ["importing", "Importing what you watched", { Import: progress }, ["Stop", turnOn, showWatchlist, "Log out", "Save"]],
  ["import stuck", "The import is waiting", { Import: { ...progress, Problem: "unreachable" } }, ["Try again", "Stop", turnOn, showWatchlist, "Log out", "Save"]],
  ["imported", "Everything is synced", { Import: { ...progress, Remaining: 0 } }, [startImport, turnOn, showWatchlist, "Log out", "Save"]],
])("shows the right status and buttons: %s", async (_, headline, status, buttons) => {
  const answers = {
    "/System/Info/Public": { Id: "server" },
    "/Users/user": { IsLinked: true, Unsent: 0, Login: {}, Options: { ExcludedLibraries: [] }, Libraries: [], ...status },
    "/Users/user/Import": { New: [], NotFound: [] },
    "/Users/user/WatchedSync": [],
  };
  globalThis.fetch = async ({ href }) => Response.json(Object.entries(answers).find(([path]) => href.endsWith(path))[1]);
  const root = document.body.appendChild(document.createElement("main"));

  await showAccount(root);
  root.remove();

  const form = root.shadowRoot;
  const visible = [...form.querySelectorAll("button")].filter((button) => !button.closest("[hidden]") && button.textContent);
  expect(visible.map((button) => button.textContent)).toEqual(buttons);
  expect(form.querySelector("h1").textContent).toBe(headline);
  expect(form.querySelector('[data-part="message"]').textContent).toBe("");
});
