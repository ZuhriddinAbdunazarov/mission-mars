# Building the handbook

From the project root, run:

```sh
node Book/build/build.js --check
```

Use Node 22 or newer and a local Chrome or Edge installation. Set `CHROME_PATH` if the browser is installed somewhere unusual. The build uses the browser’s print engine and has no npm dependencies. It writes the self-contained HTML and A4 PDF into `Book/`. The check measures page and footer overflow, tests internal links and compares the printed page count to the HTML.

## Editing the book

- Edit the eight missions, experiments, answer choices and NASA figures in `missions.js`. Each quiz record stores the correct choice first. The layout distributes correct choices evenly across A–D.
- `field.js` lays out the pages and embeds assets. `field.css` controls both screen and print. The diagrams, brain games and source URLs have their own small modules.
- Replace the illustrated cover in `Book/img/field/cover.jpg`. Within the same folder, each mission uses its key for the opening picture and the suffixes `-2` to `-5` for the four smaller panels. For example, `ice.jpg` and `ice-2.jpg` through `ice-5.jpg` make up the ice comic.
- The painted scenes are backgrounds. NOVA is placed separately with the original game portrait in `Book/img/new/nova.png`. The reusable silhouette and per-scene positions live in `nova.js`. Keep replacement backgrounds free of drones to avoid showing NOVA twice.
- Game screenshots come from `Book/img/game/` and `Book/img/`. The power, life-support, ice and greenhouse pages use existing base or interior views to locate the task. Their numbered captions describe what is visible.
- All illustrations used by this edition are supplied. The build reports a missing picture and puts its filename in a marked frame if one is removed.

## Design references

HerCode Space used an illustrated story to make heliophysics accessible to children. In this book the player meets a problem in a five-panel scene before seeing its evidence and game task. [A Solar Tale](https://a-solar-tale.netlify.app/)

PureFlow let people design habitats and test them against space weather. The base worksheet asks children to draw a shelter route and a night-power connection to test their design. [NASA’s 2025 Space Apps winner profiles](https://www.nasa.gov/learning-resources/stem-engagement-at-nasa/nasa-announces-2025-international-space-apps-challenge-global-winners/)
