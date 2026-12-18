/* Builds the game website: node Book/site/build.js  ->  Book/site/dist/
   Words: content.js. Facts, activities and photos are shared with the book (../build and ../web). No packages needed. */
const fs = require('node:fs'), path = require('node:path');
const here = __dirname, book = path.resolve(here, '..'), web = path.join(book, 'web'), dist = path.join(here, 'dist');
const G = require('./content'), C = require('../web/content'), facts = require('../build/missions'), sources = require('../build/sources'), { toys } = require('../web/src/toys');
const esc = v => String(v).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const arrow = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 12h17M13 5l7 7-7 7" fill="none" stroke="currentColor" stroke-width="1.8"/></svg>';
const out = ' target="_blank" rel="noopener"', btn = (href, words, cls = '', more = '') => `<a class="btn ${cls}" href="${href}"${more}><span>${words}</span>${arrow}</a>`;
const rows = list => `<dl>${list.map(([a, b]) => `<div><dt>${esc(a)}</dt><dd>${esc(b)}</dd></div>`).join('')}</dl>`;

/* A picture that fills the screen. Phones get their own tall crop, so it stays sharp. */
const photo = (name, eager) => `<picture class="bg"><source media="(max-aspect-ratio:1/1)" srcset="assets/shots/${name}-tall.webp"><img src="assets/shots/${name}.webp" alt="${esc(C.shots[name][1])}" ${eager ? 'fetchpriority="high"' : 'loading="lazy" decoding="async"'}></picture>${C.shots[name][2] ? `<p class="cap">${esc(C.shots[name][2])}</p>` : ''}`;
const play = img => `assets/game/${img}.webp`;

/* ---------- one mission: big picture, what you do, real data, try it ---------- */
function mission(g, i) {
  const m = facts.find(x => x.key === g.key), side = C.shots[g.key][0], [num, , , from, src] = m.data, [unit, text] = C.facts[g.key], ph = C.photos[g.key], [task, how] = C.tasks[g.key];
  const keys = []; for (let k = 0; k < g.keys.length; k += 2) keys.push(`<span><kbd>${esc(g.keys[k])}</kbd>${esc(g.keys[k + 1])}</span>`);
  return `<article class="chapter" id="${g.key}" data-go="missions" aria-labelledby="${g.key}-t">
<section class="shot ${side}">${photo(g.key)}<div class="words"><p class="kicker">Mission ${i + 1}</p><h2 id="${g.key}-t">${esc(g.title)}</h2><p>${esc(g.line)}</p></div></section>
<section class="do" aria-label="What you do"><div class="in"><div class="steps"><h3>What you do</h3><ol>${g.steps.map(s => `<li>${esc(s)}</li>`).join('')}</ol><p class="keys">${keys.join('')}</p><p class="win">You can win: ${esc(g.win.replace(/^Up to/, 'up to'))}</p></div><figure class="look"><img src="${play(g.pic)}" loading="lazy" decoding="async" alt="${esc(g.show)}"><figcaption>Picture from the game</figcaption></figure></div></section>
<section class="data" aria-label="Real NASA data"><div class="in"><div class="count"><p class="kicker">Real NASA data</p><p class="num${num.length > 5 ? ' long' : ''}${g.key === 'storm' ? ' asis' : ''}"><b>${esc(num)}</b><span>${esc(unit)}</span></p><p>${esc(text)}</p><dl><div><dt>Measured by</dt><dd>${esc(from)}</dd></div><div><dt>In the game</dt><dd>${esc(C.inGame[g.key])}</dd></div></dl>${btn(sources[src][2], 'See it at NASA', 'small', out)}</div><figure class="view"><img src="assets/${ph[0]}" loading="lazy" decoding="async" alt="${esc(ph[1])}"><figcaption>${esc(ph[1])}.<br>${esc(ph[2])}</figcaption></figure></div></section>
<section class="task" data-task="${g.key}" aria-label="Try it here: ${esc(task)}"><div class="in"><header><p class="kicker">Try it here</p><h3>${esc(task)}</h3><p${g.key === 'storm' ? ' id="clue-help"' : ''}>${esc(how)}</p><p class="done" role="status"></p></header><div class="frame">${toys[g.key]()}</div></div></section>
</article>`;
}

/* ---------- flight from Earth to Mars, drawn by the scroll ---------- */
const flight = `<section class="flight" id="flight" data-go="game" aria-labelledby="flight-t"><div class="pin"><div class="in"><div class="words"><h2 id="flight-t">Your road to Mars</h2><ol class="legs">${G.flight.map(([t, b], i) => `<li${i ? '' : ' class="on"'}><p class="said">${esc(t)}</p><p>${esc(b)}</p></li>`).join('')}</ol><p class="month"><b>0</b><span>months in space</span></p></div>
<figure><svg viewBox="0 0 620 620" role="img" aria-label="Earth and Mars circle the Sun. A rocket leaves Earth and meets Mars further along its path."><defs><radialGradient id="glow"><stop offset="0" stop-color="#ffb454" stop-opacity=".5"/><stop offset="1" stop-color="#ffb454" stop-opacity="0"/></radialGradient></defs>
<circle cx="310" cy="310" r="172" class="orbit"/><circle cx="310" cy="310" r="262" class="orbit"/><circle cx="310" cy="310" r="110" fill="url(#glow)"/><g transform="translate(310 310)"><image href="assets/toys/sun.webp" x="-46" y="-46" width="92" height="92"/></g><path class="ghost"/><path class="ink" pathLength="1"/>
<g class="earth"><image href="assets/toys/earth.webp" x="-26" y="-26" width="52" height="52"/><text y="48" text-anchor="middle">EARTH</text></g><g class="marsball"><image href="assets/toys/mars.webp" x="-20" y="-20" width="40" height="40"/><text y="42" text-anchor="middle">MARS</text></g><g class="ship"><circle r="13" fill="#fff" opacity=".22"/><circle r="4.500" fill="#fff"/></g></svg><figcaption>Sizes are not to scale. Earth and Mars: NASA. Sun: artist’s picture.</figcaption></figure></div></div></section>`;

/* ---------- a look inside the game: the scroll changes the picture ---------- */
const look = `<section class="tale" id="look" data-go="game" aria-label="A look inside the game"><div class="pin"><ol>${G.look.map(([f, who, words, alt], n) => `<li${n ? '' : ' class="on"'}><div class="paint"><img src="${play(f)}" width="1920" height="1080" loading="lazy" decoding="async" alt="${esc(alt)}"></div><div class="line"><p class="kicker">${esc(who)}</p><p class="said">${esc(words)}</p><p class="small-note">Picture from the game</p></div></li>`).join('')}</ol>
<div class="turner"><button type="button" class="prev" aria-label="Picture before">${arrow}</button><button type="button" class="fwd" aria-label="Next picture">${arrow}</button><p class="bars" aria-hidden="true">${G.look.map(() => '<i></i>').join('')}</p></div></div></section>`;

/* ---------- whole page ---------- */
const srcList = Object.values(sources).map(([t, o, u]) => `<li><a href="${u}"${out}>${esc(t)}</a><span>${esc(o)}</span></li>`).join('');
const menu = [['game', 'The game'], ['missions', 'Missions'], ['nasa', 'NASA data'], ['controls', 'Controls'], ['book', 'The book']].map(([id, t]) => `<a href="#${id}" data-for="${id}">${t}</a>`).join('');
const html = `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Mission Mars: a free space game for children</title>
<meta name="description" content="Land on Mars, fix your base, build a rocket and fly home. A free 3D browser game with real NASA data, for children aged 7 to 12.">
<meta name="theme-color" content="#000000"><link rel="icon" href="assets/toys/mars.webp">
<meta property="og:title" content="Mission Mars: a free space game for children"><meta property="og:description" content="Land on Mars, fix your base, build a rocket and fly home. With real NASA data."><meta property="og:image" content="assets/shots/hero.webp">
<link rel="stylesheet" href="style.css"><link rel="preload" as="script" href="globe-small.js" fetchpriority="high"><link rel="preload" as="script" href="globe.js" fetchpriority="high"><script>(function(){var q=/[?&]motion=(on|off)/.exec(location.search),s=q&&q[1];try{if(s)localStorage.setItem('mm_motion',s);else s=localStorage.getItem('mm_motion')}catch(e){}var on=s?s==='on':!matchMedia('(prefers-reduced-motion: reduce)').matches;document.documentElement.classList.add('js',on?'move':'still')})()</script>
</head>
<body>
<a class="skip" href="#missions">Skip to the missions</a>
<header class="top"><a class="logo" href="#top">Mission Mars</a><nav class="menu" aria-label="Parts of this page">${menu}</nav><div class="acts"><a class="play" href="${G.links.play}">Play the game</a><button type="button" class="burger" aria-label="Menu" aria-expanded="false"><i></i><i></i></button></div></header>
<main>
<section class="orbit" id="top" data-go="top" aria-label="One day on Mars"><div class="pin"><picture class="back"><source media="(max-aspect-ratio:1/1)" srcset="assets/shots/hero-tall.webp"><img src="assets/shots/hero.webp" alt="" loading="lazy"></picture><canvas role="img" aria-label="The planet Mars turns. The light moves from day to night and to morning."></canvas>
<div class="beat first on"><h1>Mission Mars</h1><p>Land. Fix your base. Fly home.</p><div class="pair-btn">${btn(G.links.play, 'Play free', 'full')}${btn('#missions', 'See the missions')}</div></div>
${G.day.map(([k, t, w, p], i) => `<div class="beat${i === 3 ? ' last' : ''}"><p class="kicker">${esc(k)}</p><h2>${esc(t)}</h2><p>${esc(w)}</p>${p ? `<figure class="proof"><img src="assets/${p[0]}" alt="${esc(p[1])}"><figcaption>${esc(p[1])}</figcaption></figure>` : ''}${i === 3 ? btn(G.links.play, 'Play free', 'full') : ''}</div>`).join('\n')}
<p class="clock"><span>Time on Mars</span><b>12:00</b></p><p class="cap">Real photos of Mars: NASA Viking. Light: computer</p><svg class="down" viewBox="0 0 24 24" aria-hidden="true"><path d="M4 8l8 8 8-8" fill="none" stroke="currentColor" stroke-width="1.6"/></svg></div></section>

<section class="why" id="game" data-go="game"><div class="in"><figure class="view"><img src="assets/cockpit.webp" alt="The view from inside a lander: red hills behind the windows" loading="lazy" decoding="async"><figcaption>Artist’s picture</figcaption></figure><div class="words"><h2>Could you live on Mars?</h2><p>No air to breathe. No food. Very cold nights. In this 3D game you are the astronaut, and the base needs you.</p>${rows(G.about)}</div></div></section>

<section class="figures" aria-label="The game in numbers">${G.figures.map(([n, t]) => `<p><b data-up="${n}">${n}</b><span>${esc(t)}</span></p>`).join('')}</section>
${look}
<section class="names" aria-labelledby="names-t"><div class="in"><h2 id="names-t">How a mission works</h2><p>Every mission teaches one real thing about life on Mars.</p><ul>${G.how.map(([k, n, what]) => `<li><p class="kicker">${esc(k)}</p><p class="name">${esc(n)}</p><p>${esc(what)}</p></li>`).join('')}</ul></div></section>
${flight}
<section class="index" id="missions" data-go="missions" aria-labelledby="index-t"><h2 id="index-t">Your eight missions</h2><ol>${G.missions.map((g, i) => `<li><a href="#${g.key}"><b>${i + 1}</b><strong>${esc(g.title)}</strong><span>${esc(g.line)}</span></a></li>`).join('')}</ol></section>
${G.missions.map(mission).join('\n')}
<section class="nasa" id="nasa" data-go="nasa" aria-labelledby="nasa-t"><h2 id="nasa-t">Real data from NASA</h2><p>The numbers in the game are real. While you play, it asks NASA for new ones. If NASA does not answer, it uses the last numbers we saved.</p><ul>${G.nasa.map(([n, what, use, src]) => `<li><h3><a href="${sources[src][2]}"${out}>${esc(n)}</a></h3><p>${esc(what)}</p><p><span class="kicker">In the game</span>${esc(use)}</p></li>`).join('')}</ul></section>
<section class="controls" id="controls" data-go="controls" aria-labelledby="keys-t"><h2 id="keys-t">Controls</h2><p>You need a computer with a keyboard and a mouse. If you get lost, press H. NOVA helps you.</p><dl>${G.controls.map(([k, t]) => `<div><dt><kbd>${esc(k)}</kbd></dt><dd>${esc(t)}</dd></div>`).join('')}</dl></section>
<section class="shot book" id="book" data-go="book"><picture class="bg"><source media="(max-aspect-ratio:1/1)" srcset="${play('book-tall')}"><img src="${play('book')}" loading="lazy" decoding="async" alt="The Mission Mars book lies on the red ground of Mars"></picture><div class="words"><h2>The book</h2><p>Mars tells its own story. Scroll, and the pages turn. Inside you find the clues to the shelter door, experiments for home and an astronaut exam.</p><div class="pair-btn">${btn(G.links.book, 'Open the book', 'full')}${btn(G.links.pdf, 'Print it (PDF)')}</div></div></section>
<section class="shot left dot" id="dot" data-go="home"><picture class="bg"><img src="assets/earth-from-mars.webp" width="1920" height="1200" loading="lazy" alt="The dark evening sky of Mars, with Earth as one tiny dot"></picture><svg class="here" viewBox="0 0 1920 1200" preserveAspectRatio="xMidYMid slice" aria-hidden="true"><defs><clipPath id="lens"><circle cx="900" cy="423" r="104"/></clipPath></defs><circle cx="643" cy="425" r="17"/><path d="M660 425H796"/><image href="assets/earth-zoom.webp" x="796" y="319" width="208" height="208" clip-path="url(#lens)"/><circle cx="900" cy="423" r="104"/><g class="wide"><text x="1030" y="418">YOU ARE HERE</text><text class="sm" x="1030" y="452">Earth, with the Moon just below. Zoomed in and made brighter.</text></g><g class="tall" text-anchor="middle"><text x="888" y="580">YOU ARE HERE</text><text class="sm" x="888" y="616">Earth, with the Moon just below.</text><text class="sm" x="888" y="646">Zoomed in and made brighter.</text></g></svg><div class="words"><h2>That dot is home</h2><p>This is a real photo. NASA’s Curiosity rover looked up one evening in 2014 and saw Earth.</p><p class="credit">NASA/JPL-Caltech/MSSS/TAMU · PIA17936</p></div></section>
<section class="shot left" id="home" data-go="home">${photo('home')}<div class="words"><h2>Ready, astronaut?</h2><p>The first people on Mars may be children today. Maybe it’s you.</p><div class="pair-btn">${btn(G.links.play, 'Play free', 'full')}${btn(G.links.code, 'See the code', '', out)}</div></div></section>
</main>
<footer id="sources"><details><summary>Where the facts come from</summary><ul>${srcList}</ul></details><p>Made by Team Noven for the NASA Space Apps Challenge 2026. Our challenge: Build a Junior Astronaut Mission Trainer. The game is built with Unity. This is not an official NASA website.</p><p>Photos of Mars, Earth, the rovers and the Artemis rocket: NASA. The turning Mars is made from NASA Viking photos; its light is made by the computer, and the stars stand where they are in a real star map. The pictures of the solar panels, the greenhouse and the Happy Face, and all pictures marked “from the game”, come from our game. The astronaut, Sun, ice and rocket pictures and the paintings were made with AI image tools.</p><p><a href="${G.links.home}">missionmars.space</a> <button type="button" class="motion"></button></p></footer>
<button type="button" class="ask" hidden>Turn on movement</button>
<script src="globe-small.js"></script><script src="globe.js"></script><script src="app.js"></script>
</body></html>`;

/* ---------- files: only the pictures this page really uses ---------- */
const read = f => fs.readFileSync(path.join(here, 'src', f), 'utf8'), all = html + read('style.css') + read('app.js');
const used = [...new Set([...all.matchAll(/assets\/([\w./-]+\.(?:webp|png|jpg))/g)].map(x => x[1]))], gone = [];
for (const f of used) { const from = [here, web].map(d => path.join(d, 'assets', f)).find(p => fs.existsSync(p)); if (!from) { gone.push(f); continue; } fs.mkdirSync(path.dirname(path.join(dist, 'assets', f)), { recursive: true }); fs.copyFileSync(from, path.join(dist, 'assets', f)); }
fs.mkdirSync(path.join(dist, 'fonts'), { recursive: true });
fs.copyFileSync(path.join(book, 'fonts', 'Nunito.ttf'), path.join(dist, 'fonts', 'Nunito.ttf'));
for (const f of ['Rajdhani-Bold.ttf', 'Rajdhani-Medium.ttf']) fs.copyFileSync(path.resolve(book, '../MissionMars/Assets/_Project/Fonts', f), path.join(dist, 'fonts', f));
// the planet travels inside one script, so the page also works when you open it straight from the folder
const pack = f => 'data:image/webp;base64,' + fs.readFileSync(path.join(here, 'assets/globe', f)).toString('base64');
fs.writeFileSync(path.join(dist, 'globe-data.js'), `mmGlobe.photo="${pack('photo.webp')}";mmGlobe.map="${pack('map.webp')}";\n`);
fs.writeFileSync(path.join(dist, 'globe-small.js'), fs.readFileSync(path.join(here, 'assets/globe/stars.js'), 'utf8') + `mmGlobe.photoS="${pack('photo-small.webp')}";mmGlobe.mapS="${pack('map-small.webp')}";\n`);
for (const f of ['style.css', 'app.js', 'globe.js']) fs.copyFileSync(path.join(here, 'src', f), path.join(dist, f));
fs.copyFileSync(path.join(book, 'Mission_Mars_Handbook.pdf'), path.join(dist, G.links.pdf));
fs.writeFileSync(path.join(dist, 'index.html'), html);
if (gone.length) { console.error('Missing pictures:', gone.join(', ')); process.exitCode = 1; }
console.log(`Built ${path.join(dist, 'index.html')}: ${(html.length / 1024).toFixed(0)} KB, ${used.length} pictures.`);
