import { GlobalRegistrator } from "@happy-dom/global-registrator";
import { expect, test } from "bun:test";

GlobalRegistrator.register();
localStorage.setItem("jellyfin_credentials", JSON.stringify({ Servers: [{ Id: "server", AccessToken: "token", UserId: "user" }] }));
const { showAccount } = await import("../Jellyfin.Plugin.Logflix/Configuration/account.js");

const startImport = "Import what you already watched";
const turnOn = "Mark what I watched on Logflix";
const showWatchlist = "Show my Logflix watchlist";
const checked = { CheckedAt: "2026-12-28T08:00:00Z" };
const progress = { Total: 9, Remaining: 4, New: 3, Added: 0, Unchanged: 2 };
const code = { Code: "ABCD", Address: "https://logflix.test/device", AddressWithCode: "https://logflix.test/device?code=ABCD" };

// Like Jellyfin's answers, these leave out what is null.
test.each([
  ["logged out", { IsLinked: false }, ["Log in"]],
  ["connection ended", { IsLinked: false, IsRevoked: true }, ["Log in"]],
  ["code shown", { IsLinked: false, Login: code }, ["Cancel"]],
  ["sync off", {}, [startImport, turnOn, showWatchlist, "Log out"]],
  ["sending fails", { IsFailing: true, Unsent: 2 }, [startImport, turnOn, showWatchlist, "Log out"]],
  ["sync needs a login", { WatchedSync: { IsDue: true, NeedsLogin: true, New: 0 } }, [startImport, "Log in", "Cancel", showWatchlist, "Log out"]],
  ["sync checking", { WatchedSync: { IsDue: true, New: 0 } }, [startImport, "Cancel", showWatchlist, "Log out"]],
  ["sync list", { WatchedSync: { New: 2 } }, [startImport, "Mark 2 titles as played", "Cancel", showWatchlist, "Log out"]],
  ["sync on", { WatchedSync: { IsConfirmed: true, New: 0, ...checked } }, [startImport, "Sync now", "Turn off", showWatchlist, "Log out"]],
  ["sync running", { WatchedSync: { IsConfirmed: true, IsDue: true, New: 0 } }, [startImport, "Turn off", showWatchlist, "Log out"]],
  ["watchlist needs a login", { Watchlist: { NeedsLogin: true } }, [startImport, turnOn, "Log in", "Cancel", "Log out"]],
  ["watchlist checking", { Watchlist: { IsDue: true } }, [startImport, turnOn, "Cancel", "Log out"]],
  ["watchlist on", { Watchlist: checked }, [startImport, turnOn, "Sync now", "Turn off", "Log out"]],
  ["watchlist updating", { Watchlist: { ...checked, IsDue: true } }, [startImport, turnOn, "Turn off", "Log out"]],
  ["watchlist fails", { IsFailing: true, Watchlist: { ...checked, IsDue: true } }, [startImport, turnOn, "Turn off", "Log out"]],
  ["both on", { WatchedSync: { IsConfirmed: true, New: 0, ...checked }, Watchlist: checked }, [startImport, "Sync now", "Turn off", "Sync now", "Turn off", "Log out"]],
  ["both need a login", { WatchedSync: { NeedsLogin: true, New: 0 }, Watchlist: { NeedsLogin: true } }, [startImport, "Log in", "Cancel", "Log in", "Cancel", "Log out"]],
  ["import checking", { Import: { ...progress, IsPreview: true } }, ["Cancel", turnOn, showWatchlist, "Log out"]],
  ["import list", { Import: { ...progress, IsPreview: true, Remaining: 0 } }, ["Import 3 titles", "Cancel", turnOn, showWatchlist, "Log out"]],
  ["nothing new", { Import: { ...progress, IsPreview: true, Remaining: 0, New: 0 } }, [startImport, turnOn, showWatchlist, "Log out"]],
  ["importing", { Import: progress }, ["Stop", turnOn, showWatchlist, "Log out"]],
  ["import stuck", { Import: { ...progress, Problem: "unreachable" } }, ["Try again", "Stop", turnOn, showWatchlist, "Log out"]],
  ["imported", { Import: { ...progress, Remaining: 0 } }, [startImport, turnOn, showWatchlist, "Log out"]],
])("shows the right buttons: %s", async (_, status, buttons) => {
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

  const visible = [...root.querySelectorAll("button")].filter((button) => !button.closest("[hidden]") && button.textContent);
  expect(visible.map((button) => button.textContent)).toEqual([...buttons, "Save"]);
  expect(root.querySelector('[data-part="message"]').textContent).toBe("");
});
