// The form where users connect their account. The menu entry opens it in a dialog, and the page at /logflix shows it too.
const server = new URL("..", import.meta.url);

const texts = {
  en: {
    close: "Close",
    signedOut: "Sign in to Jellyfin in this browser, then come back to this page.",
    openJellyfin: "Open Jellyfin",
    openLogflix: "Open Logflix",
    loggedOut: "Connect your Logflix account to sync what you watch.",
    logIn: "Log in",
    openAddress: "To log in, open this address and allow the code:",
    waiting: "This updates once you allow the code.",
    cancel: "Cancel",
    linked: "You are logged in to Logflix.",
    logOut: "Log out",
    logOutConfirm: "Log out? What was not sent yet will be lost.",
    lastSent: (name, date) => `Last sent: ${name}, ${date}.`,
    revoked: "Logflix ended the connection, so what you watch is no longer synced. Log in again to go on.",
    failing: "Could not sync everything with Logflix. This is tried again automatically, and nothing that waits is lost.",
    stuck: (reason, count) => `${reason} Still to go: ${count}. This is tried again every minute, and nothing is lost.`,
    unreachableNow: "Logflix can't be reached right now.",
    refused: "Logflix can't take these titles right now.",
    answered: (status) => `Logflix has a problem right now (error ${status}).`,
    tryAgain: "Try again",
    unsent: "Waiting to be sent:",
    startImport: "Import what you already watched",
    stopImport: "Stop",
    confirmImport: (count) => `Import ${count} ${count === "1" ? "title" : "titles"}`,
    nothingToImport: "Jellyfin has nothing marked as played in the libraries you sync.",
    checking: (sent, total) => `Checking what is new: ${sent} of ${total}. Nothing is added yet. You can close this and come back.`,
    new: (unchanged) => `This would be added to Logflix. Already there, and left as they are: ${unchanged}. A few titles may turn out not to be importable, if TMDB doesn't list them.`,
    episodes: (show, count) => `${show}, ${count} ${count === "1" ? "episode" : "episodes"}`,
    nothingNew: (unchanged) => `Nothing new to import. Already in Logflix: ${unchanged}.`,
    noDay: "no diary entry",
    importing: (sent, total) => `Importing: ${sent} of ${total}. You can close this, it goes on by itself.`,
    stopped: (added, unchanged) => `Import stopped. Added: ${added}. Already in Logflix: ${unchanged}.`,
    imported: (added, unchanged) => `Import finished. Added: ${added}. Already in Logflix: ${unchanged}.`,
    notFound: "Cannot be imported, not found on TMDB",
    watchedOff: "What you watch on Logflix can also be marked as played here. You see a list before anything changes.",
    watchedOn: (date) => `What you watch on Logflix is marked as played here. Last checked: ${date}.`,
    watchedChecking: "Checking what you watched on Logflix. You can close this and come back.",
    watchedNew: "These would be marked as played here. After you confirm, this goes on by itself.",
    watchedNeedsLogin: "To mark what you watch on Logflix as played here, the plugin needs a permission it did not ask for when you logged in. Log in again to allow it.",
    turnOn: "Mark what I watched on Logflix",
    confirmWatched: (count) => `Mark ${count} ${count === "1" ? "title" : "titles"} as played`,
    syncNow: "Sync now",
    turnOff: "Turn off",
    undated: "no date",
    watchlistOff: "Your Logflix watchlist can show here as a playlist that only you see. It has the titles in your libraries, and the next episode of each show.",
    watchlistOn: (date) => `Your watchlist is the playlist “Logflix watchlist”. Last checked: ${date}. Turning this off removes the playlist.`,
    watchlistChecking: "Updating the playlist of your watchlist. You can close this and come back.",
    watchlistNeedsLogin: "To show your Logflix watchlist here, the plugin needs a permission it did not ask for when you logged in. Log in again to allow it.",
    showWatchlist: "Show my Logflix watchlist",
    sync: "What to sync",
    movies: "Movies",
    shows: "Shows",
    excluded: "Libraries to leave out",
    save: "Save",
    saved: "Saved.",
    denied: "The code was denied.",
    expired: "The code expired. Log in again to get a new one.",
    unreachable: "Could not reach Logflix. Try again later.",
    failed: "Something went wrong. Reload the page to try again.",
  },
  pt: {
    close: "Fechar",
    signedOut: "Entre no Jellyfin neste navegador e depois volte a esta página.",
    openJellyfin: "Abrir o Jellyfin",
    openLogflix: "Abrir o Logflix",
    loggedOut: "Conecte sua conta do Logflix para sincronizar o que você assiste.",
    logIn: "Entrar",
    openAddress: "Para entrar, abra este endereço e autorize o código:",
    waiting: "Isto é atualizado assim que você autorizar o código.",
    cancel: "Cancelar",
    linked: "Você está conectado ao Logflix.",
    logOut: "Sair",
    logOutConfirm: "Sair? O que ainda não foi enviado será perdido.",
    lastSent: (name, date) => `Último envio: ${name}, ${date}.`,
    revoked: "O Logflix encerrou a conexão, então o que você assiste não é mais sincronizado. Entre de novo para continuar.",
    failing: "Não foi possível sincronizar tudo com o Logflix. Uma nova tentativa é feita automaticamente, e nada do que está aguardando se perde.",
    stuck: (reason, count) => `${reason} Ainda faltam: ${count}. Uma nova tentativa é feita a cada minuto, e nada se perde.`,
    unreachableNow: "Não é possível acessar o Logflix no momento.",
    refused: "O Logflix não consegue receber estes títulos no momento.",
    answered: (status) => `O Logflix está com um problema no momento (erro ${status}).`,
    tryAgain: "Tentar de novo",
    unsent: "Aguardando envio:",
    startImport: "Importar o que você já assistiu",
    stopImport: "Parar",
    confirmImport: (count) => `Importar ${count} ${count === "1" ? "título" : "títulos"}`,
    nothingToImport: "O Jellyfin não tem nada marcado como assistido nas bibliotecas que você sincroniza.",
    checking: (sent, total) => `Verificando o que há de novo: ${sent} de ${total}. Nada foi adicionado ainda. Você pode fechar isto e voltar depois.`,
    new: (unchanged) => `Isto seria adicionado ao Logflix. Já estão lá e ficam como estão: ${unchanged}. Alguns títulos podem não ser importados, se o TMDB não os tiver.`,
    episodes: (show, count) => `${show}, ${count} ${count === "1" ? "episódio" : "episódios"}`,
    nothingNew: (unchanged) => `Nada de novo para importar. Já estão no Logflix: ${unchanged}.`,
    noDay: "sem data no diário",
    importing: (sent, total) => `Importando: ${sent} de ${total}. Você pode fechar isto, a importação continua sozinha.`,
    stopped: (added, unchanged) => `Importação interrompida. Adicionados: ${added}. Já estavam no Logflix: ${unchanged}.`,
    imported: (added, unchanged) => `Importação concluída. Adicionados: ${added}. Já estavam no Logflix: ${unchanged}.`,
    notFound: "Não podem ser importados, não encontrados no TMDB",
    watchedOff: "O que você assiste no Logflix também pode ser marcado como assistido aqui. Você vê uma lista antes de qualquer mudança.",
    watchedOn: (date) => `O que você assiste no Logflix é marcado como assistido aqui. Última verificação: ${date}.`,
    watchedChecking: "Verificando o que você assistiu no Logflix. Você pode fechar isto e voltar depois.",
    watchedNew: "Estes seriam marcados como assistidos aqui. Depois que você confirmar, isto continua sozinho.",
    watchedNeedsLogin: "Para marcar aqui o que você assiste no Logflix, o plugin precisa de uma permissão que não pediu quando você entrou. Entre de novo para autorizar.",
    turnOn: "Marcar o que assisti no Logflix",
    confirmWatched: (count) => `Marcar ${count} ${count === "1" ? "título como assistido" : "títulos como assistidos"}`,
    syncNow: "Sincronizar agora",
    turnOff: "Desativar",
    undated: "sem data",
    watchlistOff: "Sua watchlist do Logflix pode aparecer aqui como uma playlist que só você vê. Ela tem os títulos das suas bibliotecas e o próximo episódio de cada série.",
    watchlistOn: (date) => `Sua watchlist é a playlist “Logflix watchlist”. Última verificação: ${date}. Desativar isto remove a playlist.`,
    watchlistChecking: "Atualizando a playlist da sua watchlist. Você pode fechar isto e voltar depois.",
    watchlistNeedsLogin: "Para mostrar aqui sua watchlist do Logflix, o plugin precisa de uma permissão que não pediu quando você entrou. Entre de novo para autorizar.",
    showWatchlist: "Mostrar minha watchlist do Logflix",
    sync: "O que sincronizar",
    movies: "Filmes",
    shows: "Séries",
    excluded: "Bibliotecas a ignorar",
    save: "Salvar",
    saved: "Salvo.",
    denied: "O código foi recusado.",
    expired: "O código expirou. Entre de novo para receber outro.",
    unreachable: "Não foi possível acessar o Logflix. Tente de novo mais tarde.",
    failed: "Algo deu errado. Recarregue a página para tentar de novo.",
  },
};
const text = document.documentElement.lang.startsWith("pt") ? texts.pt : texts.en;
const number = (value) => value.toLocaleString(text === texts.pt ? "pt-BR" : "en");

// The colors are those of the theme that Jellyfin's web app shows. The page has none, so it falls back to its own.
const style = `
  .logflixAccount { line-height: 1.5; }
  .logflixAccount a { color: inherit; text-decoration: underline; }
  .logflixAccount button, .logflixDialog header button { font: inherit; color: inherit; cursor: pointer; }
  .logflixAccount button { margin: 0 0 0.5em; padding: 0.6em 1.2em; border: 1px solid; border-radius: 0.2em; background: none; }
  /* A button shows once it has a text, and that is all that shows or hides it. */
  .logflixAccount button:empty { display: none; }
  .logflixAccount button.primary {
    border-color: transparent; background: var(--jf-palette-primary-main, #00a4dc); color: var(--jf-palette-primary-contrastText, #000);
  }
  /* Some themes change the background but not the text that goes on it. */
  @supports (color: contrast-color(red)) {
    .logflixAccount button.primary { color: contrast-color(var(--jf-palette-primary-main, #00a4dc)); }
  }
  .logflixAccount [data-part$="itles"] { max-height: 40vh; margin: 1em 0; overflow-y: auto; }
  .logflixAccount summary { padding: 0.3em 0; cursor: pointer; }
  .logflixAccount ul { margin: 0; padding: 0 0.5em 0.5em 1.2em; list-style: none; }
  .logflixAccount li { display: flex; justify-content: space-between; gap: 1em; }
  .logflixAccount li span:last-child { flex-shrink: 0; }
  .logflixAccount [data-part="problem"]:not(:empty) { padding-left: 0.8em; border-left: 0.25em solid var(--jf-palette-error-main, #c62828); }
  .logflixAccount fieldset { margin: 1.5em 0; padding: 0; border: 0; }
  .logflixAccount legend { padding: 0; font-weight: bold; }
  .logflixAccount label { display: block; padding: 0.3em 0; }
  .logflixAccount input { width: 1.1em; height: 1.1em; margin: 0 0.5em 0 0; vertical-align: -0.15em; accent-color: var(--jf-palette-primary-main, #00a4dc); }
  .logflixAccount [data-part="code"] { margin: 0.5em 0; font-size: 2em; letter-spacing: 0.15em; }
  .logflixDialog {
    box-sizing: border-box; width: min(30em, 100vw - 2em); max-height: calc(100dvh - 2em); padding: 0; overflow: hidden; border: 0; border-radius: 0.3em;
    background: var(--jf-palette-background-paper, Canvas); color: var(--jf-palette-text-primary, CanvasText); color-scheme: dark;
  }
  :is([data-theme="light"], [data-theme="appletv"]) .logflixDialog { color-scheme: light; }
  .logflixDialog::backdrop { background: rgb(0 0 0 / 0.6); }
  /* Only what is below the title scrolls, so that the button to close it stays in reach. */
  .logflixDialog > div { display: flex; flex-direction: column; max-height: inherit; }
  .logflixDialog header { display: flex; justify-content: space-between; align-items: center; padding: 1.5em 1.5em 0.5em; }
  .logflixDialog header + div { overflow-y: auto; padding: 0 1.5em 1.5em; }
  .logflixDialog h2 { margin: 0; }
  .logflixDialog img { width: 1.2em; height: 1.2em; vertical-align: -0.2em; }
  .logflixDialog header button { width: 2.5em; height: 2.5em; margin: -0.5em; border: 0; border-radius: 50%; background: none; }
`;

const form = `
  <style>${style}</style>
  <p data-part="message" role="status"></p>
  <p data-show="signedOut" hidden><span data-text="signedOut"></span> <a href="${server}web/" data-text="openJellyfin"></a></p>
  <div data-part="account" hidden>
    <p data-part="problem"></p>
    <p data-part="unsent"></p>
    <section data-show="loggedOut" hidden>
      <p data-part="connect" data-text="loggedOut"></p>
      <button type="button" class="primary" data-part="logIn" data-text="logIn"></button>
    </section>
    <section data-show="waiting" hidden>
      <p><span data-text="openAddress"></span> <a data-part="address" target="_blank" rel="noopener noreferrer"></a></p>
      <p data-part="code"></p>
      <p data-text="waiting"></p>
      <button type="button" data-log-out data-text="cancel"></button>
    </section>
    <section data-show="linked" hidden>
      <p><span data-text="linked"></span> <span data-part="lastSent"></span></p>
      <p data-part="import" role="status"></p>
      <div data-part="titles"></div>
      <button type="button" class="primary" data-part="confirmImport"></button>
      <button type="button" data-part="startImport" data-text="startImport"></button>
      <button type="button" data-part="stopImport"></button>
      <p data-part="watched" role="status"></p>
      <div data-part="watchedTitles"></div>
      <button type="button" class="primary" data-part="confirmWatched"></button>
      <button type="button" class="primary" data-part="logInAgain"></button>
      <button type="button" data-part="syncWatched"></button>
      <button type="button" data-part="stopWatched"></button>
      <p data-part="watchlist" role="status"></p>
      <button type="button" class="primary" data-part="logInForWatchlist"></button>
      <button type="button" data-part="syncWatchlist"></button>
      <button type="button" data-part="stopWatchlist"></button>
      <p><button type="button" data-log-out data-text="logOut"></button></p>
    </section>
    <form>
      <fieldset>
        <legend data-text="sync"></legend>
        <label><input type="checkbox" data-part="movies" /><span data-text="movies"></span></label>
        <label><input type="checkbox" data-part="shows" /><span data-text="shows"></span></label>
      </fieldset>
      <fieldset>
        <legend data-text="excluded"></legend>
        <div data-part="libraries"></div>
      </fieldset>
      <button class="primary" data-text="save"></button>
    </form>
    <p><a data-part="logflix" target="_blank" rel="noopener" data-text="openLogflix"></a></p>
  </div>
`;

/** The session that Jellyfin's web app keeps in this browser for this server. */
async function findSession() {
  const { Servers = [] } = JSON.parse(localStorage.getItem("jellyfin_credentials")) ?? {};
  const info = await (await fetch(new URL("System/Info/Public", server))).json();
  return Servers.find(({ Id, AccessToken }) => Id === info.Id && AccessToken);
}

/** Shows the form in an element that is in the document already. */
export function showAccount(root) {
  root.classList.add("logflixAccount");
  root.innerHTML = form;
  for (const element of root.querySelectorAll("[data-text]")) element.textContent = text[element.dataset.text];
  const part = (name) => root.querySelector(`[data-part="${name}"]`);

  async function request(method, path = "", body) {
    const session = await findSession();
    const response = session
      ? await fetch(new URL(`logflix/Users/${session.UserId}${path}`, server), {
          method,
          headers: { Authorization: `MediaBrowser Token="${session.AccessToken}"`, "Content-Type": "application/json" },
          body: body && JSON.stringify(body),
        })
      : { status: 401 };
    if (response.status === 401) {
      show("signedOut");
      return null;
    }
    if (!response.ok) throw new Error(`Jellyfin answered ${response.status}`);
    return response.status === 204 ? null : response.json();
  }

  function show(name) {
    part("account").hidden = name === "signedOut";
    for (const section of root.querySelectorAll("[data-show]")) section.hidden = section.dataset.show !== name;
  }

  async function showStatus() {
    const status = await request("GET");
    if (!status) return null;
    const { IsLinked, IsRevoked, IsFailing, Unsent, LastSent, Import, WatchedSync, Watchlist, Login } = status;
    part("message").textContent = text[Login.Problem] ?? "";
    part("code").textContent = Login.Code ?? "";
    part("address").textContent = Login.Address ?? "";
    part("address").href = Login.AddressWithCode ?? "";
    part("problem").textContent = IsRevoked ? text.revoked
      : Import?.Remaining && Import.Problem ? text.stuck(describeProblem(Import.Problem), number(Import.Remaining))
      : IsFailing ? text.failing
      : "";
    part("connect").hidden = IsRevoked;
    part("lastSent").textContent = LastSent
      ? text.lastSent(LastSent.Name, formatTime(LastSent.At))
      : "";
    part("unsent").textContent = Unsent ? `${text.unsent} ${Unsent}` : "";
    await showImport(Import);
    await showWatchedSync(WatchedSync);
    showWatchlist(Watchlist);
    show(Login.Code ? "waiting" : IsLinked ? "linked" : "loggedOut");
    return status;
  }

  let shownImport = null;

  async function showImport(state) {
    // Lists that the user opened stay open while something else changes.
    const shown = JSON.stringify(state);
    if (shown === shownImport) return;
    shownImport = shown;
    const isRunning = Boolean(state?.Remaining);
    const isReady = Boolean(state?.IsPreview && !isRunning && state.New);
    // First, so that nobody confirms a list they do not see yet.
    const titles = !isRunning && (isReady || state?.NotFound) ? await request("GET", "/Import") : null;
    if (shown !== shownImport) return;
    part("startImport").textContent = isReady ? "" : !isRunning ? text.startImport : state.Problem ? text.tryAgain : "";
    part("confirmImport").textContent = isReady ? text.confirmImport(number(state.New)) : "";
    part("stopImport").textContent = !isRunning && !isReady ? "" : state.IsPreview ? text.cancel : text.stopImport;
    part("import").textContent = state ? describe(state) : "";
    part("titles").replaceChildren(
      ...listByShow(titles?.New ?? [], text.noDay),
      ...(titles?.NotFound.length
        ? [listTitles(`${text.notFound}: ${number(titles.NotFound.length)}`, titles.NotFound.map(({ Show, Name }) => [Show ? `${Show} ${Name}` : Name]))]
        : []),
    );
  }

  // Not undefined, which is the state while it is off: Jellyfin leaves out what is null.
  let shownWatchedSync = null;

  async function showWatchedSync(state) {
    if (JSON.stringify(state) === shownWatchedSync) return;
    shownWatchedSync = JSON.stringify(state);
    const { IsConfirmed, IsDue, NeedsLogin, CheckedAt, New } = state ?? {};
    const isReady = Boolean(New && !IsDue && !NeedsLogin);
    part("watched").textContent = !state ? text.watchedOff
      : NeedsLogin ? text.watchedNeedsLogin
      : IsDue ? text.watchedChecking
      : isReady ? text.watchedNew
      : text.watchedOn(formatTime(CheckedAt));
    part("confirmWatched").textContent = isReady ? text.confirmWatched(number(New)) : "";
    part("logInAgain").textContent = NeedsLogin ? text.logIn : "";
    part("syncWatched").textContent = !state ? text.turnOn : IsConfirmed && !IsDue && !NeedsLogin ? text.syncNow : "";
    part("stopWatched").textContent = !state ? "" : IsConfirmed ? text.turnOff : text.cancel;
    part("watchedTitles").replaceChildren(...(isReady ? listByShow(await request("GET", "/WatchedSync") ?? [], text.undated) : []));
  }

  function showWatchlist(state) {
    const { IsDue, NeedsLogin, CheckedAt } = state ?? {};
    part("watchlist").textContent = !state ? text.watchlistOff
      : NeedsLogin ? text.watchlistNeedsLogin
      : IsDue ? text.watchlistChecking
      : text.watchlistOn(formatTime(CheckedAt));
    part("logInForWatchlist").textContent = NeedsLogin ? text.logIn : "";
    part("syncWatchlist").textContent = !state ? text.showWatchlist : IsDue || NeedsLogin ? "" : text.syncNow;
    part("stopWatchlist").textContent = !state ? "" : CheckedAt ? text.turnOff : text.cancel;
  }

  const formatTime = (at) => new Date(at).toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });

  // Without a time zone the day is read as local, so it stays the same day everywhere.
  const formatDay = (day) => new Date(`${day}T00:00`).toLocaleDateString(undefined, { dateStyle: "medium" });

  function listByShow(titles, noDay) {
    const shows = new Map();
    for (const title of titles) shows.set(title.Show, shows.get(title.Show) ?? []).get(title.Show).push(title);
    return Array.from(shows, ([show, items]) => {
      const count = number(items.length);
      return listTitles(show ? text.episodes(show, count) : `${text.movies}: ${count}`, items.map(({ Name, Day }) => [Name, Day ? formatDay(Day) : noDay]));
    });
  }

  const describeProblem = (problem) =>
    problem === "unreachable" ? text.unreachableNow : problem === "refused" ? text.refused : text.answered(problem);

  function describe({ IsPreview, IsStopped, Total, Remaining, New, Added, Unchanged }) {
    if (Remaining) return text[IsPreview ? "checking" : "importing"](number(Total - Remaining), number(Total));
    if (!IsPreview) return text[IsStopped ? "stopped" : "imported"](number(Added), number(Unchanged));
    if (!Total) return text.nothingToImport;
    return text[New ? "new" : "nothingNew"](number(Unchanged));
  }

  /** A list that is filled once it is opened, since a library can have thousands of titles. */
  function listTitles(name, rows) {
    const details = document.createElement("details");
    details.innerHTML = "<summary></summary><ul></ul>";
    details.querySelector("summary").textContent = name;
    details.addEventListener("toggle", () => details.querySelector("ul").append(...rows.map((cells) => {
      const row = document.createElement("li");
      row.append(...cells.map((cell) => Object.assign(document.createElement("span"), { textContent: cell })));
      return row;
    })), { once: true });
    return details;
  }

  let timer;

  /** Looks again until the code is allowed and everything is sent, or until the form is gone. */
  async function poll() {
    clearTimeout(timer);
    const status = await showStatus();
    const isBusy = status?.Login.Code || status?.Import?.Remaining || (status?.IsLinked && (status.IsFailing || status.Unsent || status.WatchedSync?.IsDue || status.Watchlist?.IsDue));
    if (isBusy && root.isConnected) {
      clearTimeout(timer);
      timer = setTimeout(run(poll), status.Import?.Remaining ? 500 : 2000);
    }
    return status;
  }

  async function start() {
    const status = await poll();
    if (!status) return;
    const { ServerUrl, Options, Libraries } = status;
    part("logflix").href = ServerUrl;
    part("movies").checked = Options.SyncMovies;
    part("shows").checked = Options.SyncShows;
    part("libraries").replaceChildren(
      ...Libraries.map(({ Id, Name }) => {
        const box = Object.assign(document.createElement("input"), {
          type: "checkbox",
          value: Id,
          checked: Options.ExcludedLibraries.includes(Id),
        });
        const label = document.createElement("label");
        label.append(box, Name);
        return label;
      }),
    );
  }

  const run = (action) => async (event) => {
    event?.preventDefault();
    try {
      await action();
    } catch (error) {
      console.error("Logflix:", error);
      part("message").textContent = text.failed;
    }
  };

  for (const name of ["logIn", "logInAgain", "logInForWatchlist"])
    part(name).addEventListener("click", run(async () => {
      const login = await request("POST", "/Login");
      await poll();
      if (login?.Problem) part("message").textContent = text[login.Problem];
    }));
  for (const [name, method, path] of [
    ["syncWatched", "POST", "/WatchedSync"],
    ["confirmWatched", "POST", "/WatchedSync/Confirm"],
    ["stopWatched", "DELETE", "/WatchedSync"],
    ["syncWatchlist", "POST", "/Watchlist"],
    ["stopWatchlist", "DELETE", "/Watchlist"],
  ])
    part(name).addEventListener("click", run(async () => {
      await request(method, path);
      await poll();
    }));
  part("startImport").addEventListener("click", run(async () => {
    await request("POST", "/Import");
    await poll();
  }));
  part("confirmImport").addEventListener("click", run(async () => {
    await request("POST", "/Import/Confirm");
    await poll();
  }));
  part("stopImport").addEventListener("click", run(async () => {
    await request("DELETE", "/Import");
    await poll();
    // By then, what was on its way is counted too.
    timer = setTimeout(run(poll), 3000);
  }));
  for (const button of root.querySelectorAll("[data-log-out]"))
    button.addEventListener("click", run(async () => {
      const isLogin = button.closest('[data-show="waiting"]');
      if (!isLogin && (part("unsent").textContent || part("stopImport").textContent) && !confirm(text.logOutConfirm)) return;
      await request("DELETE", "/Login");
      await poll();
    }));
  root.querySelector("form").addEventListener("submit", run(async () => {
    await request("PUT", "/Options", {
      SyncMovies: part("movies").checked,
      SyncShows: part("shows").checked,
      ExcludedLibraries: [...part("libraries").querySelectorAll(":checked")].map((box) => box.value),
    });
    part("message").textContent = text.saved;
  }));

  return run(start)();
}

/** Opens the form over Jellyfin's web app. The browser keeps the focus inside, and closes it with Escape. */
export function openDialog() {
  const dialog = document.createElement("dialog");
  dialog.className = "logflixDialog";
  dialog.setAttribute("aria-labelledby", "logflixDialogTitle");
  dialog.innerHTML = '<div><header><h2 id="logflixDialogTitle"><img alt="" /> Logflix</h2><button type="button">✕</button></header><div></div></div>';
  dialog.querySelector("img").src = new URL("logflix/icon.svg", server);
  const button = dialog.querySelector("button");
  button.setAttribute("aria-label", text.close);
  button.addEventListener("click", () => dialog.close());
  // Its content covers the dialog, so only a click outside lands on the dialog itself.
  dialog.addEventListener("click", ({ target }) => target === dialog && dialog.close());

  // One more step in the history, so that going back closes the dialog and stays on the same screen.
  const goBack = () => dialog.close();
  history.pushState({ ...history.state, logflix: true }, "");
  addEventListener("popstate", goBack);
  dialog.addEventListener("close", () => {
    removeEventListener("popstate", goBack);
    if (history.state?.logflix) history.back();
    dialog.remove();
  });

  document.body.append(dialog);
  dialog.showModal();
  showAccount(dialog.querySelector("header + div"));
}
