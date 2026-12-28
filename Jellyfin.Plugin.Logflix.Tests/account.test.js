import { GlobalRegistrator } from "@happy-dom/global-registrator";
import { expect, test } from "bun:test";

GlobalRegistrator.register();
localStorage.setItem("jellyfin_credentials", JSON.stringify({ Servers: [{ Id: "server", AccessToken: "token", UserId: "user" }] }));
const { showAccount } = await import("../Jellyfin.Plugin.Logflix/Configuration/account.js");

const startImport = "Import what you already watched";
const turnOn = "Mark what I watched on Logflix";
const progress = { Total: 9, Remaining: 4, New: 3, Added: 0, Unchanged: 2 };
const code = { Code: "ABCD", Address: "https://logflix.test/device", AddressWithCode: "https://logflix.test/device?code=ABCD" };

// Like Jellyfin's answers, these leave out what is null.
test.each([
  ["logged out", { IsLinked: false }, ["Log in"]],
  ["connection ended", { IsLinked: false, IsRevoked: true }, ["Log in"]],
  ["code shown", { IsLinked: false, Login: code }, ["Cancel"]],
  ["sync off", {}, [startImport, turnOn, "Log out"]],
  ["sending fails", { IsFailing: true, Unsent: 2 }, [startImport, turnOn, "Log out"]],
  ["sync needs a login", { WatchedSync: { IsDue: true, NeedsLogin: true, New: 0 } }, [startImport, "Log in", "Cancel", "Log out"]],
  ["sync checking", { WatchedSync: { IsDue: true, New: 0 } }, [startImport, "Cancel", "Log out"]],
  ["sync list", { WatchedSync: { New: 2 } }, [startImport, "Mark 2 titles as played", "Cancel", "Log out"]],
  ["sync on", { WatchedSync: { IsConfirmed: true, CheckedAt: "2026-12-28T08:00:00Z", New: 0 } }, [startImport, "Sync now", "Turn off", "Log out"]],
  ["sync running", { WatchedSync: { IsConfirmed: true, IsDue: true, New: 0 } }, [startImport, "Turn off", "Log out"]],
  ["import checking", { Import: { ...progress, IsPreview: true } }, ["Cancel", turnOn, "Log out"]],
  ["import list", { Import: { ...progress, IsPreview: true, Remaining: 0 } }, ["Import 3 titles", "Cancel", turnOn, "Log out"]],
  ["nothing new", { Import: { ...progress, IsPreview: true, Remaining: 0, New: 0 } }, [startImport, turnOn, "Log out"]],
  ["importing", { Import: progress }, ["Stop", turnOn, "Log out"]],
  ["import stuck", { Import: { ...progress, Problem: "unreachable" } }, ["Try again", "Stop", turnOn, "Log out"]],
  ["imported", { Import: { ...progress, Remaining: 0 } }, [startImport, turnOn, "Log out"]],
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
