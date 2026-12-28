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
    unsent: "Waiting to be sent:",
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
    unsent: "Aguardando envio:",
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

// The colors are those of the theme that Jellyfin's web app shows. The page has none, so it falls back to its own.
const style = `
  .logflixAccount { line-height: 1.5; }
  .logflixAccount a { color: inherit; text-decoration: underline; }
  .logflixAccount button, .logflixDialog header button { font: inherit; color: inherit; cursor: pointer; }
  .logflixAccount button { padding: 0.6em 1.2em; border: 1px solid; border-radius: 0.2em; background: none; }
  .logflixAccount button.primary {
    border-color: transparent; background: var(--jf-palette-primary-main, #00a4dc); color: var(--jf-palette-primary-contrastText, #000);
  }
  /* Some themes change the background but not the text that goes on it. */
  @supports (color: contrast-color(red)) {
    .logflixAccount button.primary { color: contrast-color(var(--jf-palette-primary-main, #00a4dc)); }
  }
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
    <section data-show="loggedOut" hidden>
      <p data-text="loggedOut"></p>
      <button type="button" class="primary" data-part="logIn" data-text="logIn"></button>
    </section>
    <section data-show="waiting" hidden>
      <p><span data-text="openAddress"></span> <a data-part="address" target="_blank" rel="noopener noreferrer"></a></p>
      <p data-part="code"></p>
      <p data-text="waiting"></p>
      <button type="button" data-log-out data-text="cancel"></button>
    </section>
    <section data-show="linked" hidden>
      <p data-text="linked"></p>
      <p data-part="unsent"></p>
      <button type="button" data-log-out data-text="logOut"></button>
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
    const { IsLinked, Unsent, Login } = status;
    part("message").textContent = text[Login.Problem] ?? "";
    part("code").textContent = Login.Code ?? "";
    part("address").textContent = Login.Address ?? "";
    part("address").href = Login.AddressWithCode ?? "";
    part("unsent").textContent = Unsent ? `${text.unsent} ${Unsent}` : "";
    show(Login.Code ? "waiting" : IsLinked ? "linked" : "loggedOut");
    return status;
  }

  /** Looks again until the code is allowed, or until the form is gone. */
  async function poll() {
    const status = await showStatus();
    if (status?.Login.Code && root.isConnected) setTimeout(run(poll), 2000);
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

  part("logIn").addEventListener("click", run(async () => {
    const login = await request("POST", "/Login");
    await poll();
    if (login?.Problem) part("message").textContent = text[login.Problem];
  }));
  for (const button of root.querySelectorAll("[data-log-out]"))
    button.addEventListener("click", run(async () => {
      if (part("unsent").textContent && !confirm(text.logOutConfirm)) return;
      await request("DELETE", "/Login");
      await showStatus();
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
