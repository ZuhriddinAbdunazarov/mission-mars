// Saves in the browser's localStorage: written at once and kept when the tab is closed
// (Unity's own PlayerPrefs on the web go through IndexedDB, which can be lost if the page closes before it syncs).
mergeInto(LibraryManager.library, {
  MM_StoreSet: function (k, v) {
    try { localStorage.setItem(UTF8ToString(k), UTF8ToString(v)); return 1; } catch (e) { return 0; }
  },
  MM_StoreGet: function (k) {
    try {
      var s = localStorage.getItem(UTF8ToString(k));
      if (s === null) return 0;
      var n = lengthBytesUTF8(s) + 1, b = _malloc(n);
      stringToUTF8(s, b, n); return b;
    } catch (e) { return 0; }
  },
  MM_StoreDel: function (k) {
    try { localStorage.removeItem(UTF8ToString(k)); } catch (e) { }
  }
});
