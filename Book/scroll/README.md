# Mission Mars: the book you scroll

A real-looking book on the ground of Mars. The scroll clears the dust, opens the cover and turns the pages. Phones show one page at a time.

Open `dist/index.html` in a browser. It needs no server. The pages always move (dust, page turns); add `?motion=off` for a still book.

| What to change | Where |
|---|---|
| Story, experiments, questions, sources | `../build` (shared with the printed book) |
| Other words | `../web/content.js` and `build.js` |
| Look | `src/style.css` |
| Turning pages | `src/app.js` |
| Cover, ground and dust pictures | `tools/pictures.js` |

```
node Book/scroll/build.js
node Book/scroll/tools/check.js <folder for pictures> 1536 695 --play
```

Never write the shelter door code in the book. Children find it with the four clues.
