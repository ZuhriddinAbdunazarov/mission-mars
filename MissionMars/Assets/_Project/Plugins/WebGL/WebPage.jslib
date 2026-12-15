// (Dec 15) the game tells its web page how far it has got after the download (building the world, the sounds...).
// The page keeps its loading screen up until the game says 1 = ready, so the player never sees a black "loading" screen.
mergeInto(LibraryManager.library, {
  MM_LoadStep: function (p) {
    try { if (typeof window.mmLoadStep === "function") window.mmLoadStep(p); } catch (e) { }
  }
});
