// Adds Logflix below Settings in the user menu. Without that menu, it does nothing.
(() => {
  const page = new URL("../logflix", document.baseURI).href;

  function addEntry() {
    const settings = document.querySelector('#app-user-menu a[href="#/mypreferencesmenu"]');
    if (!settings || document.getElementById("logflixUserMenuEntry")) return;

    // A copy looks like the other entries, whatever Jellyfin's styles are.
    const entry = settings.cloneNode(true);
    const label = entry.querySelector(".MuiListItemText-primary");
    if (!label) return;
    label.textContent = "Logflix";
    entry.id = "logflixUserMenuEntry";
    entry.href = page;
    entry.addEventListener("click", open);
    const icon = Object.assign(new Image(24, 24), { src: `${page}/icon.svg`, alt: "" });
    entry.querySelector("svg")?.replaceWith(icon);
    settings.after(entry);
  }

  /** Opens the dialog, or the page with the same form if that fails. */
  async function open(event) {
    event.preventDefault();
    // The menu would keep the focus.
    document.querySelector("#app-user-menu > .MuiBackdrop-root")?.click();
    try {
      // A new address each time, so that an update of the plugin shows without a reload.
      const { openDialog } = await import(`${page}/account.js?${Date.now()}`);
      await openDialog();
    } catch (error) {
      console.error("Logflix:", error);
      location.href = page;
    }
  }

  new MutationObserver(addEntry).observe(document.body, { childList: true, subtree: true });
  addEntry();
})();
