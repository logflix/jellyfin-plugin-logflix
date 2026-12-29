// Where users connect their account. The menu entry opens it in a dialog, and the page at /logflix shows it too.
const server = new URL("..", import.meta.url);

const texts = {
  en: {
    close: "Close",
    signedOut: "Sign in to Jellyfin in this browser, then come back to this page.",
    openJellyfin: "Open Jellyfin",
    openLogflix: "Open Logflix",
    loggedOut: "Watch here, and Logflix remembers",
    loggedOutDetail: "What you finish in Jellyfin is marked as watched and added to your diary.",
    logIn: "Log in to Logflix",
    allowCode: "Allow this code on Logflix",
    allowCodeDetail: "Check that Logflix shows the same code.",
    otherDevice: "On another device, open this address and type the code:",
    waiting: "This screen goes on by itself.",
    cancel: "Cancel",
    synced: "Everything is synced",
    nothingSent: "What you finish here goes to Logflix.",
    syncing: "Syncing now",
    importingNow: "Importing what you watched",
    importWaits: "The import is waiting",
    waits: (count) => `${count} ${count === "1" ? "change is" : "changes are"} waiting`,
    notSynced: "Not everything is synced",
    needsLogin: "Logflix needs your permission",
    needsLoginDetail: "Log in again to allow what you turned on.",
    logOut: "Log out",
    logOutConfirm: "Log out? What was not sent yet will be lost.",
    lastSent: (name, date) => `Last sent: ${name}, ${date}.`,
    revoked: "Logflix ended the connection",
    revokedDetail: "What you watch is no longer synced. Log in again to go on.",
    failing: "Could not sync everything with Logflix. This is tried again automatically, and nothing that waits is lost.",
    stuck: (reason, count) => `${reason} Still to go: ${count}. This is tried again every minute, and nothing is lost.`,
    unreachableNow: "Logflix can't be reached right now.",
    refused: "Logflix can't take these titles right now.",
    answered: (status) => `Logflix has a problem right now (error ${status}).`,
    tryAgain: "Try again",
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
    loggedOut: "Assista aqui, e o Logflix lembra",
    loggedOutDetail: "O que você termina no Jellyfin é marcado como assistido e vai para o seu diário.",
    logIn: "Entrar no Logflix",
    allowCode: "Autorize este código no Logflix",
    allowCodeDetail: "Confira se o Logflix mostra o mesmo código.",
    otherDevice: "Em outro aparelho, abra este endereço e digite o código:",
    waiting: "Esta tela continua sozinha.",
    cancel: "Cancelar",
    synced: "Tudo sincronizado",
    nothingSent: "O que você termina aqui vai para o Logflix.",
    syncing: "Sincronizando",
    importingNow: "Importando o que você assistiu",
    importWaits: "A importação está aguardando",
    waits: (count) => `${count} ${count === "1" ? "mudança aguarda" : "mudanças aguardam"} envio`,
    notSynced: "Nem tudo está sincronizado",
    needsLogin: "O Logflix precisa da sua permissão",
    needsLoginDetail: "Entre de novo para autorizar o que você ativou.",
    logOut: "Sair",
    logOutConfirm: "Sair? O que ainda não foi enviado será perdido.",
    lastSent: (name, date) => `Último envio: ${name}, ${date}.`,
    revoked: "O Logflix encerrou a conexão",
    revokedDetail: "O que você assiste não é mais sincronizado. Entre de novo para continuar.",
    failing: "Não foi possível sincronizar tudo com o Logflix. Uma nova tentativa é feita automaticamente, e nada do que está aguardando se perde.",
    stuck: (reason, count) => `${reason} Ainda faltam: ${count}. Uma nova tentativa é feita a cada minuto, e nada se perde.`,
    unreachableNow: "Não é possível acessar o Logflix no momento.",
    refused: "O Logflix não consegue receber estes títulos no momento.",
    answered: (status) => `O Logflix está com um problema no momento (erro ${status}).`,
    tryAgain: "Tentar de novo",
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
const language = text === texts.pt ? "pt" : "en";
// The browser's own variant of the language that shows, which knows how the user writes dates.
const locale = navigator.languages.find((name) => name.startsWith(language)) ?? (language === "pt" ? "pt-BR" : "en");
const number = (value) => value.toLocaleString(locale);

// All of it lives in a shadow root, with colors of its own: themes restyle Jellyfin's buttons and texts in ways that made these unreadable.
const style = `
  :host { all: initial; }
  * { box-sizing: border-box; }
  [hidden], button:empty { display: none !important; }
  .surface {
    --surface: light-dark(#fff, #252529); --ink: light-dark(#1f1d26, #f6f5f4); --dim: light-dark(#5e5c64, #b5b3b9);
    --line: light-dark(#00000618, #ffffff1c); --well: light-dark(#f3f1ef, #1a1a1d); --field: light-dark(#8b8990, #85838b);
    --bucket: #f95428; --cream: light-dark(#e4dfd8, #f2f2f2); --butter: #f7b239; --onButter: #2b1a00;
    overflow: hidden; padding: 0; border: 0; border-radius: 1rem; background: var(--surface); color: var(--ink);
    font: 400 0.9375rem/1.45 "Noto Sans", system-ui, sans-serif;
  }
  dialog { width: min(32rem, 100vw - 2rem); max-height: calc(100dvh - 2rem); color-scheme: dark; }
  dialog.light { color-scheme: light; }
  dialog:focus { outline: 0; }
  dialog::backdrop { background: rgb(0 0 0 / 0.6); }
  .page { max-width: 32rem; margin: 0 auto; color-scheme: light dark; }
  /* Only what is below the title scrolls, so that the button to close it stays in reach. */
  .frame { display: flex; flex-direction: column; max-height: inherit; }
  /* The rim of the popcorn bucket in the icon. It moves while something syncs, and is gray when it can't. */
  .rim {
    flex: none; height: 1.5rem; background: repeating-linear-gradient(90deg, var(--bucket) 0 1.5rem, var(--cream) 0 3rem);
    mask: linear-gradient(#000 0 0) top / 100% 0.75rem no-repeat, radial-gradient(circle at 50% 0, #000 0.73rem, #0000 0.76rem) 0 0.75rem / 1.5rem 0.75rem repeat-x;
  }
  [data-state="busy"] .rim { animation: move 1.6s linear infinite; }
  [data-state="trouble"] .rim { --bucket: #77767b; --cream: #c0bfbc; }
  @keyframes move { to { background-position-x: 3rem; } }
  @media (prefers-reduced-motion: reduce) { [data-state="busy"] .rim { animation: none; } }
  header { display: flex; align-items: center; gap: 0.6rem; min-height: 3.75rem; padding: 0.75rem 1rem 0.25rem 1.75rem; font-weight: 600; }
  header img { width: 1.5rem; height: 1.5rem; }
  header button { width: 2.75rem; margin-left: auto; padding: 0; border-radius: 50%; background: none; }
  header svg { width: 1.1rem; }
  .body { min-height: 10rem; padding: 0 1.75rem 1.5rem; overflow-y: auto; }
  .big { display: block; width: 5rem; height: 5rem; margin: 0.5rem 0 0.75rem; }
  .frame:has(.big:not([hidden])) header img { display: none; }
  h1 { margin: 0.25rem 0 0.4rem; font: 500 2rem/1.12 "Logflix Newsreader", Georgia, serif; letter-spacing: -0.01em; text-wrap: balance; }
  p { margin: 0 0 1rem; text-wrap: pretty; }
  p:empty, .list:empty { display: none; }
  .dim { color: var(--dim); }
  .message { padding: 0.75rem 1rem; border-radius: 0.75rem; background: var(--well); }
  a { color: inherit; text-underline-offset: 0.2em; }
  button, .button {
    display: inline-flex; align-items: center; justify-content: center; min-height: 2.75rem; margin: 0; padding: 0.4rem 1.1rem;
    border: 0; border-radius: 0.6rem; background: light-dark(#0000060f, #ffffff1a); color: inherit;
    font: inherit; font-weight: 600; text-decoration: none; cursor: pointer;
  }
  .main { background: var(--butter); color: var(--onButter); }
  :focus-visible { outline: 3px solid var(--butter); outline-offset: 2px; }
  .actions { display: flex; flex-wrap: wrap; gap: 0.6rem; margin-bottom: 1rem; }
  .actions .wide { flex: 1; }
  .code { display: flex; gap: 0.35rem; margin: 0 0 1.25rem; font: 500 1.75rem/1 "Logflix Newsreader", Georgia, serif; }
  .code span { flex: 1; display: grid; place-items: center; height: 3.5rem; padding-top: 0.25rem; border-radius: 0.4rem; background: var(--well); }
  .list { max-height: 15rem; margin: 0 0 1rem; overflow-y: auto; font-size: 0.875rem; }
  .list summary { padding: 0.5rem 0; border-top: 1px solid var(--line); font-weight: 550; cursor: pointer; }
  .list ul { margin: 0; padding: 0 0 0.5rem 0.9rem; list-style: none; }
  .list li { display: flex; justify-content: space-between; gap: 1rem; padding: 0.15rem 0; color: var(--dim); }
  .list li span:last-child { flex-shrink: 0; }
  fieldset { margin: 1.5rem 0; padding: 0; border: 0; }
  legend { padding: 0; font-weight: 650; }
  label { display: flex; align-items: center; gap: 0.6rem; min-height: 2.75rem; }
  input { width: 1.25rem; height: 1.25rem; margin: 0; accent-color: var(--bucket); }
  @media (max-width: 44rem) {
    dialog.surface { width: 100vw; max-width: 100vw; max-height: calc(100dvh - 2.5rem); margin: auto 0 0; border-radius: 1.25rem 1.25rem 0 0; }
    header { padding: 0.75rem 0.6rem 0.25rem 1.25rem; }
    .body { padding-inline: 1.25rem; }
    h1 { font-size: 1.75rem; }
  }
`;

const icon = new URL("logflix/icon.svg", server);

const form = `
  <style>${style}</style>
  <div class="frame">
    <div class="rim"></div>
    <header>
      <img src="${icon}" alt="" />
      <span>Logflix</span>
      <button type="button" data-part="close" hidden>
        <svg viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m2 2 12 12M14 2 2 14" /></svg>
      </button>
    </header>
    <div class="body">
      <p class="message" data-part="message" role="status"></p>
      <p data-show="signedOut" hidden><span data-text="signedOut"></span> <a href="${server}web/" data-text="openJellyfin"></a></p>
      <div data-part="account" hidden>
        <img class="big" data-show="loggedOut" src="${icon}" alt="" hidden />
        <div role="status">
          <h1 data-part="headline"></h1>
          <p class="dim" data-part="detail"></p>
        </div>
        <section data-show="loggedOut" hidden>
          <div class="actions"><button type="button" class="main wide" data-part="logIn" data-text="logIn"></button></div>
        </section>
        <section data-show="waiting" hidden>
          <div class="code" data-part="code" role="img"></div>
          <div class="actions">
            <a class="button main wide" data-part="addressWithCode" target="_blank" rel="noopener noreferrer" data-text="openLogflix"></a>
            <button type="button" data-log-out data-text="cancel"></button>
          </div>
          <p class="dim"><span data-text="otherDevice"></span> <a data-part="address" target="_blank" rel="noopener noreferrer"></a>. <span data-text="waiting"></span></p>
        </section>
        <section data-show="linked" hidden>
          <p data-part="import" role="status"></p>
          <div class="list" data-part="titles"></div>
          <div class="actions">
            <button type="button" class="main" data-part="confirmImport"></button>
            <button type="button" data-part="startImport" data-text="startImport"></button>
            <button type="button" data-part="stopImport"></button>
          </div>
          <p data-part="watched" role="status"></p>
          <div class="list" data-part="watchedTitles"></div>
          <div class="actions">
            <button type="button" class="main" data-part="confirmWatched"></button>
            <button type="button" class="main" data-part="logInAgain"></button>
            <button type="button" data-part="syncWatched"></button>
            <button type="button" data-part="stopWatched"></button>
          </div>
          <p data-part="watchlist" role="status"></p>
          <div class="actions">
            <button type="button" class="main" data-part="logInForWatchlist"></button>
            <button type="button" data-part="syncWatchlist"></button>
            <button type="button" data-part="stopWatchlist"></button>
          </div>
          <div class="actions"><button type="button" data-log-out data-text="logOut"></button></div>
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
            <div class="actions"><button class="main" data-text="save"></button></div>
          </form>
          <a data-part="logflix" target="_blank" rel="noopener" data-text="openLogflix"></a>
        </section>
      </div>
    </div>
  </div>
`;

/** The session that Jellyfin's web app keeps in this browser for this server. */
async function findSession() {
  const { Servers = [] } = JSON.parse(localStorage.getItem("jellyfin_credentials")) ?? {};
  const info = await (await fetch(new URL("System/Info/Public", server))).json();
  return Servers.find(({ Id, AccessToken }) => Id === info.Id && AccessToken);
}

/** Adds the heading's font to the document, since the ones of a shadow root are ignored. */
function addFont() {
  if (document.getElementById("logflixFont")) return;
  const font = document.createElement("style");
  font.id = "logflixFont";
  font.textContent = `@font-face { font-family: "Logflix Newsreader"; font-weight: 200 800; src: url("${new URL("logflix/newsreader.woff2", server)}") format("woff2"); }`;
  document.head.append(font);
}

/** Shows the form in an element of a shadow root that is in the document already. */
function showForm(root) {
  addFont();
  root.classList.add("surface");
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
    const { IsLinked, Import, WatchedSync, Watchlist, Login } = status;
    part("message").textContent = text[Login.Problem] ?? "";
    showCode(Login);
    const { state, headline, detail } = summarize(status);
    root.dataset.state = state;
    // Only what changed, so that a screen reader does not repeat the rest.
    for (const [name, value] of Object.entries({ headline, detail }))
      if (part(name).textContent !== value) part(name).textContent = value;
    await showImport(Import);
    await showWatchedSync(WatchedSync);
    showWatchlist(Watchlist);
    show(Login.Code ? "waiting" : IsLinked ? "linked" : "loggedOut");
    return status;
  }

  function showCode({ Code = "", Address = "", AddressWithCode = "" }) {
    if (part("code").ariaLabel === Code) return;
    part("code").ariaLabel = Code;
    part("code").replaceChildren(...Array.from(Code, (letter) => Object.assign(document.createElement("span"), { textContent: letter })));
    part("address").textContent = Address.replace(/^https?:\/\//, "");
    part("address").href = Address;
    part("addressWithCode").href = AddressWithCode;
  }

  /** What matters most right now, and whether something goes on or does not work. */
  function summarize({ IsLinked, IsRevoked, IsFailing, Unsent, LastSent, Import, WatchedSync, Watchlist, Login }) {
    const say = (state, headline, detail) => ({ state, headline, detail });
    const lastSent = LastSent ? text.lastSent(LastSent.Name, formatTime(LastSent.At)) : text.nothingSent;
    if (Login.Code) return say("busy", text.allowCode, text.allowCodeDetail);
    if (IsRevoked) return say("trouble", text.revoked, text.revokedDetail);
    if (!IsLinked) return say("", text.loggedOut, text.loggedOutDetail);
    if (Import?.Remaining && Import.Problem) return say("trouble", text.importWaits, text.stuck(describeProblem(Import.Problem), number(Import.Remaining)));
    if (IsFailing) return say("trouble", Unsent ? text.waits(number(Unsent)) : text.notSynced, text.failing);
    if (WatchedSync?.NeedsLogin || Watchlist?.NeedsLogin) return say("trouble", text.needsLogin, text.needsLoginDetail);
    if (Import?.Remaining && !Import.IsPreview) return say("busy", text.importingNow, lastSent);
    if (Unsent || Import?.Remaining || WatchedSync?.IsDue || Watchlist?.IsDue) return say("busy", text.syncing, lastSent);
    return say("", text.synced, lastSent);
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

  function formatTime(at) {
    const date = new Date(at);
    const days = Math.round((new Date(at).setHours(0, 0, 0, 0) - new Date().setHours(0, 0, 0, 0)) / 86_400_000);
    if (days !== 0 && days !== -1) return date.toLocaleString(locale, { dateStyle: "medium", timeStyle: "short" });
    const day = new Intl.RelativeTimeFormat(locale, { numeric: "auto" }).format(days, "day");
    return `${day}, ${date.toLocaleTimeString(locale, { timeStyle: "short" })}`;
  }

  // Without a time zone the day is read as local, so it stays the same day everywhere.
  const formatDay = (day) => new Date(`${day}T00:00`).toLocaleDateString(locale, { dateStyle: "medium" });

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
  let unsent = 0;

  /** Looks again until the code is allowed and everything is sent, or until the form is gone. */
  async function poll() {
    clearTimeout(timer);
    const status = await showStatus();
    unsent = status?.Unsent ?? 0;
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
      if (!isLogin && (unsent || part("stopImport").textContent) && !confirm(text.logOutConfirm)) return;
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

/** Shows the form in an element of a page. */
export function showAccount(element) {
  const page = document.createElement("div");
  page.className = "page";
  element.attachShadow({ mode: "open" }).append(page);
  return showForm(page);
}

/** Opens the form over Jellyfin's web app. The browser keeps the focus inside, and closes it with Escape. */
export function openDialog() {
  const host = document.createElement("div");
  const dialog = document.createElement("dialog");
  dialog.ariaLabel = "Logflix";
  dialog.classList.toggle("light", ["light", "appletv"].includes(document.documentElement.dataset.theme));
  dialog.tabIndex = -1;
  host.attachShadow({ mode: "open" }).append(dialog);
  // Its content covers the dialog, so only a click outside lands on the dialog itself.
  dialog.addEventListener("click", ({ target }) => target === dialog && dialog.close());

  // One more step in the history, so that going back closes the dialog and stays on the same screen.
  const goBack = () => dialog.close();
  history.pushState({ ...history.state, logflix: true }, "");
  addEventListener("popstate", goBack);
  dialog.addEventListener("close", () => {
    removeEventListener("popstate", goBack);
    if (history.state?.logflix) history.back();
    host.remove();
  });

  document.body.append(host);
  showForm(dialog);
  const close = dialog.querySelector('[data-part="close"]');
  close.hidden = false;
  close.ariaLabel = text.close;
  close.addEventListener("click", () => dialog.close());
  dialog.showModal();
  // Not its first button, which would show as marked.
  dialog.focus();
}
