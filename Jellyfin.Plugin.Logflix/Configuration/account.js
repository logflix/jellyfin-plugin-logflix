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
    importTitle: "Import what you already watched",
    importDetail: "You see a list before anything is added.",
    startImport: "Find titles",
    stopImport: "Stop",
    confirmImport: (count) => `Import ${count} ${count === "1" ? "title" : "titles"}`,
    nothingToImport: "Jellyfin has nothing marked as played in the libraries you sync.",
    checking: (sent, total) => `Checking what is new: ${sent} of ${total}`,
    checkingDetail: "Nothing is added yet. You can close this and come back.",
    new: (count) => `${count} ${count === "1" ? "title is" : "titles are"} new to Logflix`,
    newDetail: (unchanged) => `Already there, and left as they are: ${unchanged}. A few titles may turn out not to be importable, if TMDB doesn't list them.`,
    episodes: (show, count) => `${show}, ${count} ${count === "1" ? "episode" : "episodes"}`,
    nothingNew: (unchanged) => `Nothing new to import. Already in Logflix: ${unchanged}.`,
    noDay: "no diary entry",
    importing: (sent, total) => `Importing: ${sent} of ${total}`,
    importingDetail: "You can close this. It goes on by itself.",
    stopped: (added, unchanged) => `Import stopped. Added: ${added}. Already in Logflix: ${unchanged}.`,
    imported: (added, unchanged) => `Import finished. Added: ${added}. Already in Logflix: ${unchanged}.`,
    notFound: "Cannot be imported, not found on TMDB",
    watchedOff: "What you watched on Logflix can be marked as played here. You see a list before anything changes.",
    watched: "Mark as played",
    watchedOn: "What you watched on Logflix is marked here too.",
    watchedWaits: "Confirm the list below. After that, this goes on by itself.",
    watchedNew: (count) => `${count} ${count === "1" ? "title" : "titles"} to mark as played`,
    needsPermission: "Waits for your permission.",
    watchedChecking: "Checking what you watched on Logflix. You can close this and come back.",
    confirmWatched: (count) => `Mark ${count} ${count === "1" ? "title" : "titles"} as played`,
    syncNow: "Sync now",
    checkNow: "Check Logflix now",
    lastChecked: (date) => `Last checked: ${date}.`,
    isChecking: "Checking…",
    toLogflix: "Jellyfin to Logflix",
    toJellyfin: "Logflix to Jellyfin",
    libraries: "Libraries",
    owned: "Mark as owned",
    ownedOff: "The movies and shows in your libraries can be marked as owned on Logflix, in digital form.",
    ownedOn: "The movies and shows in your libraries are marked as owned on Logflix. What you unmark there stays that way.",
    someLibraries: (synced, all) => `${synced} of ${all} are synced`,
    undated: "no date",
    watchlistOff: "A playlist that only you see, with what is in your libraries and the next episode of each show.",
    watchlist: "Watchlist as a playlist",
    watchlistOn: "Only you see “Logflix watchlist”. Turning this off removes the playlist.",
    watchlistChecking: "Updating the playlist of your watchlist. You can close this and come back.",
    movies: "Movies",
    shows: "Shows",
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
    importTitle: "Importar o que você já assistiu",
    importDetail: "Você vê uma lista antes de qualquer mudança.",
    startImport: "Buscar títulos",
    stopImport: "Parar",
    confirmImport: (count) => `Importar ${count} ${count === "1" ? "título" : "títulos"}`,
    nothingToImport: "O Jellyfin não tem nada marcado como assistido nas bibliotecas que você sincroniza.",
    checking: (sent, total) => `Verificando o que há de novo: ${sent} de ${total}`,
    checkingDetail: "Nada foi adicionado ainda. Você pode fechar isto e voltar depois.",
    new: (count) => `${count} ${count === "1" ? "título é novo" : "títulos são novos"} no Logflix`,
    newDetail: (unchanged) => `Já estão lá e ficam como estão: ${unchanged}. Alguns títulos podem não ser importados, se o TMDB não os tiver.`,
    episodes: (show, count) => `${show}, ${count} ${count === "1" ? "episódio" : "episódios"}`,
    nothingNew: (unchanged) => `Nada de novo para importar. Já estão no Logflix: ${unchanged}.`,
    noDay: "sem data no diário",
    importing: (sent, total) => `Importando: ${sent} de ${total}`,
    importingDetail: "Você pode fechar isto. A importação continua sozinha.",
    stopped: (added, unchanged) => `Importação interrompida. Adicionados: ${added}. Já estavam no Logflix: ${unchanged}.`,
    imported: (added, unchanged) => `Importação concluída. Adicionados: ${added}. Já estavam no Logflix: ${unchanged}.`,
    notFound: "Não podem ser importados, não encontrados no TMDB",
    watchedOff: "O que você assistiu no Logflix pode ser marcado como assistido aqui. Você vê uma lista antes de qualquer mudança.",
    watched: "Marcar como assistido",
    watchedOn: "O que você assistiu no Logflix é marcado aqui também.",
    watchedWaits: "Confirme a lista abaixo. Depois disso, isto continua sozinho.",
    watchedNew: (count) => `${count} ${count === "1" ? "título" : "títulos"} para marcar como ${count === "1" ? "assistido" : "assistidos"}`,
    needsPermission: "Aguardando sua permissão.",
    watchedChecking: "Verificando o que você assistiu no Logflix. Você pode fechar isto e voltar depois.",
    confirmWatched: (count) => `Marcar ${count} ${count === "1" ? "título como assistido" : "títulos como assistidos"}`,
    syncNow: "Sincronizar",
    checkNow: "Verificar o Logflix agora",
    lastChecked: (date) => `Última verificação: ${date}.`,
    isChecking: "Verificando…",
    toLogflix: "Do Jellyfin para o Logflix",
    toJellyfin: "Do Logflix para o Jellyfin",
    libraries: "Bibliotecas",
    owned: "Marcar os títulos que tenho",
    ownedOff: "Os filmes e séries das suas bibliotecas podem ser marcados no Logflix como títulos que você tem, em formato digital.",
    ownedOn: "Os filmes e séries das suas bibliotecas são marcados no Logflix como títulos que você tem. O que você desmarcar lá continua desmarcado.",
    someLibraries: (synced, all) => `${synced} de ${all} são sincronizadas`,
    undated: "sem data",
    watchlistOff: "Uma playlist que só você vê, com o que está nas suas bibliotecas e o próximo episódio de cada série.",
    watchlist: "Watchlist como playlist",
    watchlistOn: "Só você vê a “Logflix watchlist”. Desativar isto remove a playlist.",
    watchlistChecking: "Atualizando a playlist da sua watchlist. Você pode fechar isto e voltar depois.",
    movies: "Filmes",
    shows: "Séries",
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
  .dim { color: var(--dim); text-wrap: pretty; }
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
  .list { max-height: 15rem; margin: 0 0 0.75rem; overflow-y: auto; font-size: 0.875rem; }
  .list summary { padding: 0.5rem 0; border-top: 1px solid var(--line); font-weight: 550; cursor: pointer; }
  .list ul { margin: 0; padding: 0 0 0.5rem 0.9rem; list-style: none; }
  .list li { display: flex; justify-content: space-between; gap: 1rem; padding: 0.15rem 0; color: var(--dim); }
  .list li span:last-child { flex-shrink: 0; }
  .ways { display: grid; grid-template-columns: 1fr 1fr; gap: 0 2.5rem; margin-top: 1.5rem; }
  h2 { margin: 0; padding-bottom: 0.6rem; border-bottom: 1px solid var(--line); font-size: 1.0625rem; font-weight: 650; line-height: 1.3; }
  h3 { margin: 0 0 0.25rem; font-size: 1rem; font-weight: 650; }
  h3:empty { display: none; }
  h3 + .list { margin-top: 0.75rem; }
  /* The list on its own, with nothing above it to divide from. */
  h3:empty ~ .list > :first-child > summary { padding-top: 0; border-top: 0; }
  .row { display: grid; grid-template-columns: 1fr auto; align-items: center; gap: 0.1rem 1rem; min-height: 3.5rem; padding: 0.8rem 0; border-top: 1px solid var(--line); }
  h2 + .row { border-top: 0; }
  .row b { font-weight: 550; }
  .row .dim { font-size: 0.875rem; }
  .row .control { grid-column: 2; grid-row: 1 / span 2; }
  .row b:not(:has(+ .dim)) { grid-row: 1 / span 2; }
  label.row, summary.row { cursor: pointer; }
  summary.row { list-style: none; }
  summary.row::-webkit-details-marker { display: none; }
  summary svg { display: block; width: 1rem; margin-right: 1rem; }
  details[open] > summary svg { rotate: 180deg; }
  .libraries label { display: flex; align-items: center; justify-content: space-between; gap: 1rem; min-height: 2.75rem; }
  .libraries { padding-bottom: 0.5rem; }
  input {
    position: relative; flex: none; width: 3rem; height: 1.75rem; margin: 0; border-radius: 1rem;
    background: var(--field); appearance: none; cursor: pointer; transition: background 0.2s;
  }
  input::after { content: ""; position: absolute; inset: 0.2rem auto 0.2rem 0.2rem; width: 1.35rem; border-radius: 50%; background: #fff; transition: translate 0.2s; }
  input:checked { background: var(--bucket); }
  input:checked::after { translate: 1.25rem; }
  .well { margin: 0.25rem 0 1rem; padding: 1rem; border-radius: 0.75rem; background: var(--well); }
  .well > p { margin-bottom: 0.75rem; }
  .well > :last-child { margin-bottom: 0; }
  progress { display: block; width: 100%; height: 0.5rem; margin: 0 0 0.75rem; border: 0; border-radius: 1rem; background: var(--line); appearance: none; overflow: hidden; }
  progress::-webkit-progress-bar { background: var(--line); }
  progress::-webkit-progress-value { background: var(--bucket); }
  progress::-moz-progress-bar { background: var(--bucket); }
  footer { display: flex; justify-content: space-between; align-items: center; margin-top: 1rem; padding-top: 0.5rem; border-top: 1px solid var(--line); }
  footer button { padding: 0; background: none; font-weight: 400; text-decoration: underline; text-underline-offset: 0.2em; }
  /* Wide only for the two directions. */
  dialog:has([data-show="linked"]:not([hidden])) { width: min(52rem, 100vw - 2rem); }
  .page:has([data-show="linked"]:not([hidden])) { max-width: 52rem; }
  @media (prefers-reduced-motion: reduce) { input, input::after { transition: none; } }
  @media (max-width: 44rem) {
    .ways { grid-template-columns: 1fr; gap: 1.75rem; }
    dialog.surface.surface { width: 100vw; max-width: 100vw; max-height: calc(100dvh - 2.5rem); margin: auto 0 0; border-radius: 1.25rem 1.25rem 0 0; }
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
          <div class="actions" data-part="permission" hidden><button type="button" class="main" data-part="logInAgain" data-text="logIn"></button></div>
          <div class="ways">
            <section>
              <h2 data-text="toLogflix"></h2>
              <label class="row"><b data-text="movies"></b><input class="control" type="checkbox" role="switch" data-part="movies" /></label>
              <label class="row"><b data-text="shows"></b><input class="control" type="checkbox" role="switch" data-part="shows" /></label>
              <details>
                <summary class="row">
                  <b data-text="libraries"></b><span class="dim" data-part="synced"></span>
                  <svg class="control" viewBox="0 0 16 16" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m3 6 5 5 5-5" /></svg>
                </summary>
                <div class="libraries" data-part="libraries"></div>
              </details>
              <label class="row">
                <b id="ownedName" data-text="owned"></b><span class="dim" id="ownedDetail" data-part="owned" role="status"></span>
                <input class="control" type="checkbox" role="switch" data-part="ownedSwitch" aria-labelledby="ownedName" aria-describedby="ownedDetail" />
              </label>
              <div class="row" data-part="importRow">
                <b data-text="importTitle"></b><span class="dim" data-part="import" role="status"></span>
                <button type="button" class="control" data-part="startImport" data-text="startImport"></button>
              </div>
              <div class="well" data-part="importWell" hidden>
                <h3 id="importHeadline" data-part="importHeadline"></h3>
                <p class="dim" data-part="importDetail"></p>
                <progress data-part="progress" aria-labelledby="importHeadline"></progress>
                <div class="list" data-part="titles"></div>
                <div class="actions" data-part="importActions">
                  <button type="button" class="main" data-part="confirmImport"></button>
                  <button type="button" data-part="retryImport"></button>
                  <button type="button" data-part="stopImport"></button>
                </div>
              </div>
            </section>
            <section>
              <h2 data-text="toJellyfin"></h2>
              <label class="row">
                <b id="watchedName" data-text="watched"></b><span class="dim" id="watchedDetail" data-part="watched" role="status"></span>
                <input class="control" type="checkbox" role="switch" data-part="watchedSwitch" aria-labelledby="watchedName" aria-describedby="watchedDetail" />
              </label>
              <div class="well" data-part="watchedWell" hidden>
                <h3 data-part="watchedHeadline"></h3>
                <div class="list" data-part="watchedTitles"></div>
                <div class="actions">
                  <button type="button" class="main" data-part="confirmWatched"></button>
                  <button type="button" data-part="cancelWatched" data-text="cancel"></button>
                </div>
              </div>
              <label class="row">
                <b id="watchlistName" data-text="watchlist"></b><span class="dim" id="watchlistDetail" data-part="watchlist" role="status"></span>
                <input class="control" type="checkbox" role="switch" data-part="watchlistSwitch" aria-labelledby="watchlistName" aria-describedby="watchlistDetail" />
              </label>
              <div class="row" data-part="checkRow" hidden>
                <b data-text="checkNow"></b><span class="dim" data-part="lastChecked"></span>
                <button type="button" class="control" data-part="syncNow"></button>
              </div>
            </section>
          </div>
          <footer>
            <a data-part="logflix" target="_blank" rel="noopener" data-text="openLogflix"></a>
            <button type="button" data-log-out data-text="logOut"></button>
          </footer>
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
    const { IsLinked, Import, WatchedSync, Watchlist, Owned, Login } = status;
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
    part("ownedSwitch").checked = Boolean(Owned);
    part("owned").textContent = Owned ? text.ownedOn : text.ownedOff;
    showLastCheck(WatchedSync, Watchlist);
    part("permission").hidden = !WatchedSync?.NeedsLogin && !Watchlist?.NeedsLogin;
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
  function summarize({ IsLinked, IsRevoked, IsFailing, Unsent, LastSent, Import, WatchedSync, Watchlist, Owned, Login }) {
    const say = (state, headline, detail) => ({ state, headline, detail });
    const lastSent = LastSent ? text.lastSent(LastSent.Name, formatTime(LastSent.At)) : text.nothingSent;
    if (Login.Code) return say("busy", text.allowCode, text.allowCodeDetail);
    if (IsRevoked) return say("trouble", text.revoked, text.revokedDetail);
    if (!IsLinked) return say("", text.loggedOut, text.loggedOutDetail);
    if (Import?.Remaining && Import.Problem) return say("trouble", text.importWaits, text.stuck(describeProblem(Import.Problem), number(Import.Remaining)));
    if (IsFailing) return say("trouble", Unsent ? text.waits(number(Unsent)) : text.notSynced, text.failing);
    if (WatchedSync?.NeedsLogin || Watchlist?.NeedsLogin) return say("trouble", text.needsLogin, text.needsLoginDetail);
    if (Import?.Remaining && !Import.IsPreview) return say("busy", text.importingNow, lastSent);
    if (Unsent || Import?.Remaining || WatchedSync?.IsDue || Watchlist?.IsDue || Owned?.IsDue) return say("busy", text.syncing, lastSent);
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
    part("importRow").hidden = isRunning || isReady;
    part("import").textContent = describeResult(state);
    part("importWell").hidden = !isRunning && !isReady && !titles?.NotFound.length;
    part("importHeadline").textContent = isRunning ? text[state.IsPreview ? "checking" : "importing"](number(state.Total - state.Remaining), number(state.Total))
      : isReady ? text.new(number(state.New))
      : "";
    part("importDetail").textContent = isRunning ? text[state.IsPreview ? "checkingDetail" : "importingDetail"]
      : isReady ? text.newDetail(number(state.Unchanged))
      : "";
    part("progress").hidden = !isRunning;
    if (isRunning) Object.assign(part("progress"), { max: state.Total, value: state.Total - state.Remaining });
    part("importActions").hidden = !isRunning && !isReady;
    part("confirmImport").textContent = isReady ? text.confirmImport(number(state.New)) : "";
    part("retryImport").textContent = isRunning && state.Problem ? text.tryAgain : "";
    part("stopImport").textContent = isReady || (isRunning && state.IsPreview) ? text.cancel : isRunning ? text.stopImport : "";
    part("titles").replaceChildren(
      ...listByShow(isReady ? titles?.New ?? [] : [], text.noDay),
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
    const { IsConfirmed, IsDue, NeedsLogin, New } = state ?? {};
    const isReady = Boolean(New && !IsDue && !NeedsLogin);
    const titles = isReady ? await request("GET", "/WatchedSync") ?? [] : [];
    if (JSON.stringify(state) !== shownWatchedSync) return;
    part("watchedSwitch").checked = Boolean(state);
    part("watched").textContent = !state ? text.watchedOff
      : NeedsLogin ? text.needsPermission
      : isReady ? text.watchedWaits
      : IsDue && !IsConfirmed ? text.watchedChecking
      : text.watchedOn;
    part("watchedWell").hidden = !isReady;
    part("watchedHeadline").textContent = isReady ? text.watchedNew(number(New)) : "";
    part("confirmWatched").textContent = isReady ? text.confirmWatched(number(New)) : "";
    part("watchedTitles").replaceChildren(...listByShow(titles, text.undated));
  }

  function showWatchlist(state) {
    part("watchlistSwitch").checked = Boolean(state);
    part("watchlist").textContent = !state ? text.watchlistOff
      : state.NeedsLogin ? text.needsPermission
      : state.CheckedAt ? text.watchlistOn
      : text.watchlistChecking;
  }

  /** What "Sync now" would run: what is on, once the user has confirmed and allowed it. */
  let running = [];

  function showLastCheck(watchedSync, watchlist) {
    const isOn = (state) => state && !state.NeedsLogin;
    running = [
      ...(isOn(watchedSync) && watchedSync.IsConfirmed ? [["/WatchedSync", watchedSync]] : []),
      ...(isOn(watchlist) ? [["/Watchlist", watchlist]] : []),
    ];
    const isDue = running.some(([, state]) => state.IsDue);
    // The older one, so that it never claims more than what is true for both.
    const [checkedAt] = running.map(([, state]) => state.CheckedAt ?? "").sort();
    part("checkRow").hidden = !running.length;
    part("lastChecked").textContent = isDue ? text.isChecking : checkedAt ? text.lastChecked(formatTime(checkedAt)) : "";
    part("syncNow").textContent = isDue ? "" : text.syncNow;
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

  function describeResult(state) {
    if (!state) return text.importDetail;
    const { IsPreview, IsStopped, Total, Added, Unchanged } = state;
    if (!IsPreview) return text[IsStopped ? "stopped" : "imported"](number(Added), number(Unchanged));
    return Total ? text.nothingNew(number(Unchanged)) : text.nothingToImport;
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
    const isBusy = status?.Login.Code || status?.Import?.Remaining || (status?.IsLinked && (status.IsFailing || status.Unsent || status.WatchedSync?.IsDue || status.Watchlist?.IsDue || status.Owned?.IsDue));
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
          role: "switch",
          value: Id,
          checked: !Options.ExcludedLibraries.includes(Id),
        });
        const label = document.createElement("label");
        label.append(Name, box);
        return label;
      }),
    );
    countLibraries();
  }

  const libraries = (selector) => [...part("libraries").querySelectorAll(selector)];

  function countLibraries() {
    part("synced").textContent = text.someLibraries(number(libraries(":checked").length), number(libraries("input").length));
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

  for (const name of ["logIn", "logInAgain"])
    part(name).addEventListener("click", run(async () => {
      const login = await request("POST", "/Login");
      await poll();
      if (login?.Problem) part("message").textContent = text[login.Problem];
    }));
  for (const [name, method, path] of [
    ["confirmWatched", "POST", "/WatchedSync/Confirm"],
    ["cancelWatched", "DELETE", "/WatchedSync"],
    ["startImport", "POST", "/Import"],
    ["retryImport", "POST", "/Import"],
  ])
    part(name).addEventListener("click", run(async () => {
      await request(method, path);
      await poll();
    }));
  part("syncNow").addEventListener("click", run(async () => {
    for (const [path] of running) await request("POST", path);
    await poll();
  }));

  /** Saves a switch at once, and sets it back if that fails. */
  const onSwitch = (element, save) => element.addEventListener("change", ({ target }) => run(async () => {
    try {
      await save(target);
      part("message").textContent = "";
    } catch (error) {
      target.checked = !target.checked;
      throw error;
    } finally {
      countLibraries();
    }
  })());
  for (const [name, path] of [["watchedSwitch", "/WatchedSync"], ["watchlistSwitch", "/Watchlist"], ["ownedSwitch", "/Owned"]])
    onSwitch(part(name), async ({ checked }) => {
      await request(checked ? "POST" : "DELETE", path);
      await poll();
    });

  // One after another, so that the last one saved has all of them.
  let saving = Promise.resolve();
  const saveOptions = () => {
    const save = () => request("PUT", "/Options", {
      SyncMovies: part("movies").checked,
      SyncShows: part("shows").checked,
      ExcludedLibraries: libraries("input:not(:checked)").map((box) => box.value),
    });
    return (saving = saving.then(save, save));
  };
  for (const name of ["movies", "shows", "libraries"]) onSwitch(part(name), saveOptions);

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
export async function openDialog() {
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
  // Its width depends on the first answer, so it waits a moment for that.
  await Promise.race([showForm(dialog), new Promise((resolve) => setTimeout(resolve, 300))]);
  const close = dialog.querySelector('[data-part="close"]');
  close.hidden = false;
  close.ariaLabel = text.close;
  close.addEventListener("click", () => dialog.close());
  dialog.showModal();
  // Not its first button, which would show as marked.
  dialog.focus();
}
