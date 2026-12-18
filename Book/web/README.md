# Mission Mars: the book website

Open `dist/index.html` in a browser. It needs no server and no internet.

## Change it

| What | Where |
|---|---|
| Words, links, captions | `content.js` (the story lines come from `../build/missions.js`) |
| Page layout | `build.js` |
| Look | `src/style.css` |
| Scrolling and activities | `src/app.js`, `src/toys.js` |
| Which picture goes where | `tools/photos.json` |

After a change, build it again:

```
node Book/web/build.js
```

## Pictures

The big pictures are 4K pictures taken inside our game. To cut them again for computers and phones:

```
node Book/web/tools/photos.js Build/BookShotsOut
```

The pictures inside the activities and the planets on the flight map come from NASA photos and our own realistic pictures. To make them again:

```
node Book/web/tools/toy_photos.js
```

## Test it

```
node Book/web/tools/check.js <folder for screenshots> 1536 695 --play
```

Other sizes: `1920 1080`, `768 1024`, `390 844`. Add `--calm` to test with animations switched off.

## Rule

Never write the shelter door code on this website. Children find it with the four clues.

The older paper-cut version is in `Book/web_old_paper`.
