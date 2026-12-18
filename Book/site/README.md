# Mission Mars: the game website

Online: https://mission-mars-book.vercel.app

Open `dist/index.html` in a browser. It needs no server. Add `?motion=on` if your computer has animations switched off.

| What to change | Where |
|---|---|
| Words, links, missions, controls | `content.js` |
| Numbers, sources, small activities, NASA photos | `../build` and `../web` (shared with the book) |
| Page layout | `build.js` |
| Look | `src/style.css` |
| Scrolling and activities | `src/app.js` |
| The turning Mars at the top | `src/globe.js` (five stops in the list `wide`, for phones `tall`) |
| Photos and stars for that Mars | `tools/globe.js` (makes `assets/globe`; the small copies show first, the sharp ones follow) |
| Pictures from the game | `tools/pictures.js` (it only reads finished pictures) |

```
node Book/site/build.js
node Book/site/tools/check.js <folder for pictures> 1536 695 --play
```

More options: `--calm` (no animations), `--no3d` (a computer without 3D), `--slow` (slow internet, with `--url`), `--only orbit`, `--url <address>`.

The turning Mars is our own code. It uses no library and no template. If 3D is missing, a flat NASA photo is shown.

Never write the shelter door code on this website. Children find it with the four clues.
