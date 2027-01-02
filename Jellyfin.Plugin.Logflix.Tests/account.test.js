import { GlobalRegistrator } from "@happy-dom/global-registrator";
import { afterEach, expect, test } from "bun:test";

GlobalRegistrator.register();
localStorage.setItem("jellyfin_credentials", JSON.stringify({ Servers: [{ Id: "server", AccessToken: "token", UserId: "user" }] }));
const { showAccount } = await import("../Jellyfin.Plugin.Logflix/Configuration/account.js");

const logIn = "Log in to Logflix";
const synced = "Everything is synced";
const syncing = "Syncing now";
const needsPermission = "Logflix needs your permission";
const watched = "Mark as played";
const watchlist = "Watchlist as a playlist";
const owned = "Mark as owned";
const idle = ["Find titles", "Log out"];
const checked = { CheckedAt: "2026-12-28T08:00:00Z" };
const progress = { Total: 9, Remaining: 4, New: 3, Added: 0, Unchanged: 2 };
const code = { Code: "ABCD", Address: "https://logflix.test/device", AddressWithCode: "https://logflix.test/device?code=ABCD" };

// The form stops asking for the status once it is gone.
afterEach(() => document.body.replaceChildren());

/** Shows the form with this status. Other requests get no content, or fail. */
async function open(status, { fails = false } = {}) {
  const answers = {
    "/System/Info/Public": { Id: "server" },
    "/Users/user": {
      IsLinked: true, Unsent: 0, Login: {}, Options: { SyncMovies: true, SyncShows: false, ExcludedLibraries: ["kids"] },
      Libraries: [{ Id: "anime", Name: "Anime" }, { Id: "kids", Name: "Kids" }], ...status,
    },
    "/Users/user/Import": { New: [], NotFound: [] },
    "/Users/user/WatchedSync": [],
  };
  const sent = [];
  globalThis.fetch = async ({ href }, { method = "GET", body } = {}) => {
    if (method === "GET") return Response.json(Object.entries(answers).find(([path]) => href.endsWith(path))[1]);
    sent.push([method, href.split("/Users/user")[1], body && JSON.parse(body)]);
    return new Response(null, { status: fails ? 500 : 204 });
  };
  const root = document.body.appendChild(document.createElement("main"));
  await showAccount(root);
  const form = root.shadowRoot;
  const nameOf = (box) => (form.getElementById(box.getAttribute("aria-labelledby")) ?? box.closest("label")).textContent.trim();
  const switches = [...form.querySelectorAll('[role="switch"]')];
  return { form, sent, switches: Object.fromEntries(switches.map((box) => [nameOf(box), box])) };
}

// Like Jellyfin's answers, these leave out what is null.
test.each([
  ["logged out", "Watch here, and Logflix remembers", { IsLinked: false }, [logIn]],
  ["connection ended", "Logflix ended the connection", { IsLinked: false, IsRevoked: true }, [logIn]],
  ["code shown", "Allow this code on Logflix", { IsLinked: false, Login: code }, ["Cancel"]],
  ["sync off", synced, {}, idle],
  ["sending fails", "2 changes are waiting", { IsFailing: true, Unsent: 2 }, idle],
  ["sync needs a login", needsPermission, { WatchedSync: { IsDue: true, NeedsLogin: true, New: 0 } }, [logIn, ...idle], [watched]],
  ["sync checking", syncing, { WatchedSync: { IsDue: true, New: 0 } }, idle, [watched]],
  ["sync list", synced, { WatchedSync: { New: 2 } }, ["Find titles", "Mark 2 titles as played", "Cancel", "Log out"], [watched]],
  ["sync on", synced, { WatchedSync: { IsConfirmed: true, New: 0, ...checked } }, ["Find titles", "Sync now", "Log out"], [watched]],
  ["sync running", syncing, { WatchedSync: { IsConfirmed: true, IsDue: true, New: 0 } }, idle, [watched]],
  ["watchlist needs a login", needsPermission, { Watchlist: { NeedsLogin: true } }, [logIn, ...idle], [watchlist]],
  ["watchlist checking", syncing, { Watchlist: { IsDue: true } }, idle, [watchlist]],
  ["watchlist on", synced, { Watchlist: checked }, ["Find titles", "Sync now", "Log out"], [watchlist]],
  ["watchlist updating", syncing, { Watchlist: { ...checked, IsDue: true } }, idle, [watchlist]],
  ["watchlist fails", "Not everything is synced", { IsFailing: true, Watchlist: { ...checked, IsDue: true } }, idle, [watchlist]],
  ["both on", synced, { WatchedSync: { IsConfirmed: true, New: 0, ...checked }, Watchlist: checked }, ["Find titles", "Sync now", "Log out"], [watched, watchlist]],
  ["both need a login", needsPermission, { WatchedSync: { NeedsLogin: true, New: 0 }, Watchlist: { NeedsLogin: true } }, [logIn, ...idle], [watched, watchlist]],
  ["owned on", synced, { Owned: {} }, idle, [owned]],
  ["owned sending", syncing, { Owned: { IsDue: true } }, idle, [owned]],
  ["import checking", syncing, { Import: { ...progress, IsPreview: true } }, ["Cancel", "Log out"]],
  ["import list", synced, { Import: { ...progress, IsPreview: true, Remaining: 0 } }, ["Import 3 titles", "Cancel", "Log out"]],
  ["nothing new", synced, { Import: { ...progress, IsPreview: true, Remaining: 0, New: 0 } }, idle],
  ["importing", "Importing what you watched", { Import: progress }, ["Stop", "Log out"]],
  ["import stuck", "The import is waiting", { Import: { ...progress, Problem: "unreachable" } }, ["Try again", "Stop", "Log out"]],
  ["imported", synced, { Import: { ...progress, Remaining: 0 } }, idle],
])("shows the right status, buttons and switches: %s", async (_, headline, status, buttons, on = []) => {
  const { form, switches } = await open(status);

  const visible = [...form.querySelectorAll("button")].filter((button) => !button.closest("[hidden]") && button.textContent.trim());
  expect(visible.map((button) => button.textContent)).toEqual(buttons);
  expect([watched, watchlist, owned].filter((name) => switches[name].checked)).toEqual(on);
  expect(form.querySelector("h1").textContent).toBe(headline);
  expect(form.querySelector('[data-part="message"]').textContent).toBe("");
});

test("shows what is synced, and saves a change at once", async () => {
  const { form, sent, switches } = await open({});
  expect(Object.entries(switches).filter(([, box]) => box.checked).map(([name]) => name)).toEqual(["Movies", "Anime"]);

  switches.Kids.click();
  switches.Shows.click();
  await Bun.sleep(20);

  expect(sent).toEqual([
    ["PUT", "/Options", { SyncMovies: true, SyncShows: true, ExcludedLibraries: [] }],
    ["PUT", "/Options", { SyncMovies: true, SyncShows: true, ExcludedLibraries: [] }],
  ]);
  expect(form.querySelector('[data-part="synced"]').textContent).toBe("2 of 2 are synced");
});

test.each([
  [watchlist, "on", {}, "POST", "/Watchlist"],
  [watchlist, "off", { Watchlist: checked }, "DELETE", "/Watchlist"],
  [owned, "on", {}, "POST", "/Owned"],
  [owned, "off", { Owned: {} }, "DELETE", "/Owned"],
])("turns %s %s", async (name, _, status, method, path) => {
  const { sent, switches } = await open(status);

  switches[name].click();
  await Bun.sleep(20);

  expect(sent).toEqual([[method, path, undefined]]);
});

test("runs everything that is on with one button", async () => {
  const { form, sent } = await open({ WatchedSync: { IsConfirmed: true, New: 0, ...checked }, Watchlist: checked });

  form.querySelector('[data-part="syncNow"]').click();
  await Bun.sleep(20);

  expect(sent.map(([, path]) => path)).toEqual(["/WatchedSync", "/Watchlist"]);
});

test.each(["Movies", "Anime", watched])("sets a switch back if saving fails: %s", async (name) => {
  const { form, switches } = await open({}, { fails: true });
  const before = switches[name].checked;

  switches[name].click();
  await Bun.sleep(20);

  expect(switches[name].checked).toBe(before);
  expect(form.querySelector('[data-part="message"]').textContent).toBe("Something went wrong. Reload the page to try again.");
});
