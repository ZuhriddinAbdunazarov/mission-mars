# Rebuild the Mission Mars presentation

From the repository root, run `python Presentation/build/build.py` with Chrome, Node.js, FFmpeg with drawtext, and the Python packages `playwright pillow qrcode zxing-cpp python-pptx img2pdf pymupdf` installed.

Chrome defaults to the standard Windows location. Set `CHROME_PATH` for another installation. Use `--cache <external-directory>` to reuse storybook captures. A fresh build needs an internet connection to the live book. Check spreads 6, 7 and 40 for changes before sharing a new build. The four answer boxes should all show question marks.

The slide layouts are in `slides.html`. The captions, image descriptions and speaker notes come from [the presentation](../README.md). The PDF and PowerPoint use full-slide images and link areas on the last page. Edit slide text in the HTML and rebuild.

The repository’s existing `Build/` ignore rule also matches this directory on Windows. A normal Git add skips these three build files. The game screenshots under `Book/img/game/` were already untracked in the working copy. Keep the local originals available for rebuilding. All finished slides, the GIF and both downloads work independently of those source files.

## Slide sources and checks

The following sizes are from the reviewed build. All images are 1920 × 1080 JPEGs. Bare game filenames refer to `Book/img/game/`, site cards to `Site/img/` and storybook views to screenshots of [the live book](https://missionmars.space/book/).

| Slide | Main text words | Bytes | Pictures |
|---|---:|---:|---|
| 01 · Mission Mars | 14 | 251,278 | `leave_mars.jpg` |
| 02 · Can a kid get ready for Mars? | 18 | 286,426 | `Book/web/assets/data/storm.webp`, Curiosity, NASA/JPL-Caltech/MSSS |
| 03 · Read → Play → Prove | 15 | 282,055 | Book view 007, `rover.jpg`, `part_question.jpg` |
| 04 · Mars tells its own story | 18 | 326,470 | Book view 006, animated turns from 006 to 008 on GitHub |
| 05 · 8 missions | 25 | 304,141 | `shelter_outside.jpg`, `Book/img/game_guide.jpg`, site cards `data_moxie.jpg` and `data_ice.jpg`, `Book/img/game_plantation.jpg`, `canyon_aerial.jpg`, `happy_face_aerial.jpg`, `leave_mars.jpg` |
| 06 · Real NASA data | 21 | 244,075 | `nasa_data_screen.jpg`, site cards `data_donki.jpg`, `data_moxie.jpg`, `data_ice.jpg`, `data_rad.jpg` |
| 07 · Survive the storm | 16 | 288,048 | `play_storm_run.jpg`, `shelter_outside.jpg`, `shelter_airlock.jpg` |
| 08 · Drive, drill, discover | 16 | 241,746 | `rover.jpg`, `sample_drilling.jpg`, `canyon_rover.jpg`, `happy_face_aerial.jpg` |
| 09 · Made for 7-year-olds | 17 | 247,594 | `hud.jpg` |
| 10 · The book opens the door | 18 | 252,520 | Book view 040, `shelter_outside.jpg` |
| 11 · Build the rocket. Fly home. | 17 | 305,214 | `earth_home.jpg`, `part_on_trailer.jpg`, `rocket_built.jpg`, `launch.jpg` |
| 12 · Your turn, astronaut | 19 | 259,901 | `leave_mars.jpg`, locally generated play and storybook QR codes |

Word counts cover the main slide copy. Existing screenshot text, credits, running footers and navigation marks are excluded. Mission names are shortened on the grid so the facts fit.

| File or set | Bytes | Checks |
|---|---:|---|
| 12 JPEGs | 3,289,468 | All under 1 MB each and under 10 MB together |
| PDF | 3,297,043 | 12 widescreen pages, four links, both QR codes decoded |
| PowerPoint | 3,214,989 | Reopened with python-pptx, all 12 notes matched the README, four links |
| Storybook GIF | 6,697,667 | 960 × 540, five seconds, two page turns |

All 12 slide images matched their embedded copies in both downloads. Local references were checked with exact filename case. All four web destinations returned HTTP 200. The slides were visually reviewed for readability, illustration credits and hidden puzzle answers. The text and speaker notes passed the restricted-content checks.

Only the two READMEs and presentation outputs changed relative to the starting Git status. Existing game, website, book and older deck files were left alone.
