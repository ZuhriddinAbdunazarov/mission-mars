/* Builds the storybook website: node Book/web/build.js  ->  Book/web/dist/
   No packages needed. Titles, speech lines and numbers come from the printed book (Book/build). */
const fs = require('node:fs'), path = require('node:path');
const here = __dirname, book = path.resolve(here, '..'), dist = path.join(here, 'dist');
const missions = require('../build/missions'), sources = require('../build/sources');
const C = require('./content'), { toys, altText } = require('./src/toys');
const esc = v => String(v).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const voiceDir = path.join(here, 'audio');
const voices = fs.existsSync(voiceDir) ? fs.readdirSync(voiceDir).filter(f => f.endsWith('.mp3')) : [];
const voice = id => voices.includes(id + '.mp3') ? ` data-voice="${id}"` : '';
const arrow = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M3 12h17M13 5l7 7-7 7" fill="none" stroke="currentColor" stroke-width="1.8"/></svg>';
const btn = (href, words, cls = '', more = '') => `<a class="btn ${cls}" href="${href}"${more}><span>${words}</span>${arrow}</a>`;

/* A picture that fills the screen. Phones get their own tall crop, so it stays sharp. */
const photo = (name, eager) => `<picture class="bg"><source media="(max-aspect-ratio:1/1)" srcset="assets/shots/${name}-tall.webp"><img src="assets/shots/${name}.webp" alt="${esc(C.shots[name][1])}" ${eager ? 'fetchpriority="high"' : 'loading="lazy" decoding="async"'}></picture>${C.shots[name][2] ? `<p class="cap">${esc(C.shots[name][2])}</p>` : ''}`;

/* ---------- one chapter: big picture, the story, real data, your turn ---------- */
function chapter(m, i) {
  const [id, line] = C.mars[m.key], side = C.shots[m.key][0], [num, , , from, src] = m.data, [unit, text] = C.facts[m.key], ph = C.photos[m.key], [task, how] = C.tasks[m.key];
  const pages = [['', m.hero], ...m.beats.map(b => [b[1], b[2]])];
  const view = `<figure class="view"><img src="assets/${ph[0]}" loading="lazy" decoding="async" alt="${esc(ph[1])}"><figcaption>${esc(ph[1])}.<br>${esc(ph[2])}</figcaption></figure>`;
  return `<article class="chapter" id="${m.key}" data-go="${m.key}" aria-labelledby="${m.key}-t">
<section class="shot ${side}">${photo(m.key)}<div class="words"><p class="kicker">Chapter ${i + 1}</p><h2 id="${m.key}-t">${esc(m.title)}</h2><p${voice(id)}>${esc(line)}</p>${btn('#' + m.key + '-story', 'Read the story')}</div></section>
<section class="tale" id="${m.key}-story" aria-label="The story: ${esc(m.title)}"><div class="pin"><ol>${pages.map(([who, words], n) => `<li${n ? '' : ' class="on"'}><div class="paint"><img src="assets/${m.key}${n ? '-' + (n + 1) : ''}.webp" width="764" height="508" loading="lazy" decoding="async" alt="${esc(altText[m.key][n])}"></div><div class="line">${who ? `<p class="kicker">${who === 'YOU' ? 'You' : 'NOVA, your robot'}</p>` : `<p class="kicker">${esc(m.name)}</p>`}<p class="said">${esc(words)}</p></div></li>`).join('')}</ol>
<div class="turner"><button type="button" class="prev" aria-label="Page before">${arrow}</button><button type="button" class="fwd" aria-label="Next page">${arrow}</button><p class="bars" aria-hidden="true">${pages.map(() => '<i></i>').join('')}</p></div></div></section>
<section class="data" aria-label="Real NASA data"><div class="in"><div class="count"><p class="kicker">Real NASA data</p><p class="num${num.length > 5 ? ' long' : ''}${m.key === 'storm' ? ' asis' : ''}"><b>${esc(num)}</b><span>${esc(unit)}</span></p><p>${esc(text)}</p><dl><div><dt>Measured by</dt><dd>${esc(from)}</dd></div><div><dt>In the game</dt><dd>${esc(C.inGame[m.key])}</dd></div></dl>${btn(sources[src][2], 'See it at NASA', 'small', ' target="_blank" rel="noopener"')}</div>${view}</div></section>
<section class="task" data-task="${m.key}" aria-label="Your turn: ${esc(task)}"><div class="in"><header><p class="kicker">Your turn</p><h3>${esc(task)}</h3><p${m.key === 'storm' ? ' id="clue-help"' : ''}>${esc(how)}</p><p class="done" role="status"></p></header><div class="frame">${toys[m.key]()}</div></div></section>
</article>`;
}

/* ---------- flight from Earth to Mars, drawn by the scroll ---------- */
const flight = `<section class="flight" id="flight" data-go="flight" aria-labelledby="flight-t"><div class="pin"><div class="in"><div class="words"><h2 id="flight-t">The road to Mars</h2><ol class="legs">${C.flight.map(([t, b], i) => `<li${i ? '' : ' class="on"'}><p class="said">${esc(t)}</p><p>${esc(b)}</p></li>`).join('')}</ol><p class="month"><b>0</b><span>months in space</span></p></div>
<figure><svg viewBox="0 0 620 620" role="img" aria-label="Earth and Mars circle the Sun. A rocket leaves Earth and meets Mars further along its path."><defs><radialGradient id="glow"><stop offset="0" stop-color="#ffb454" stop-opacity=".5"/><stop offset="1" stop-color="#ffb454" stop-opacity="0"/></radialGradient></defs>
<circle cx="310" cy="310" r="172" class="orbit"/><circle cx="310" cy="310" r="262" class="orbit"/><circle cx="310" cy="310" r="110" fill="url(#glow)"/><g transform="translate(310 310)"><image href="assets/toys/sun.webp" x="-46" y="-46" width="92" height="92"/></g><path class="ghost"/><path class="ink" pathLength="1"/>
<g class="earth"><image href="assets/toys/earth.webp" x="-26" y="-26" width="52" height="52"/><text y="48" text-anchor="middle">EARTH</text></g><g class="marsball"><image href="assets/toys/mars.webp" x="-20" y="-20" width="40" height="40"/><text y="42" text-anchor="middle">MARS</text></g><g class="ship"><circle r="13" fill="#fff" opacity=".22"/><circle r="4.500" fill="#fff"/></g></svg><figcaption>Sizes are not to scale. Earth and Mars: NASA. Sun: artist’s picture.</figcaption></figure></div></div></section>`;

/* ---------- whole page ---------- */
const srcList = Object.values(sources).map(([t, o, u]) => `<li><a href="${u}" target="_blank" rel="noopener">${esc(t)}</a><span>${esc(o)}</span></li>`).join('');
const menu = missions.map(m => `<a href="#${m.key}" data-for="${m.key}">${esc(C.menu[m.key])}</a>`).join('');
const html = `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Mission Mars: the storybook</title>
<meta name="description" content="Mars tells its own story. Eight chapters about living on Mars, with real NASA data, for children aged 7 to 12.">
<meta name="theme-color" content="#000000"><link rel="icon" href="assets/toys/mars.webp">
<meta property="og:title" content="Mission Mars: the storybook"><meta property="og:description" content="Mars tells its own story. Real NASA data, eight missions, one way home."><meta property="og:image" content="assets/shots/hero.webp">
<link rel="stylesheet" href="style.css"><script>(function(){var q=/[?&]motion=(on|off)/.exec(location.search),s=q&&q[1];try{if(s)localStorage.setItem('mm_motion',s);else s=localStorage.getItem('mm_motion')}catch(e){}var on=s?s==='on':!matchMedia('(prefers-reduced-motion: reduce)').matches;document.documentElement.classList.add('js',on?'move':'still')})()</script>
</head>
<body>
<a class="skip" href="#storm">Skip to chapter 1</a>
<header class="top"><a class="logo" href="#top">Mission Mars</a><nav class="menu" aria-label="Chapters">${menu}</nav><div class="acts">${voices.length ? '<button type="button" class="sound" aria-pressed="false">Sound off</button>' : ''}<a class="pdf" href="${C.links.pdf}">Book (PDF)</a><a class="play" href="${C.links.play}">Play the game</a><button type="button" class="burger" aria-label="Chapters" aria-expanded="false"><i></i><i></i></button></div></header>
<main>
<section class="shot centre hero" id="top" data-go="top">${photo('hero', true)}<div class="words"><h1>Mission Mars</h1><p${voice('s01')}>A story told by Mars</p></div><a class="down" href="#hello" aria-label="Scroll down"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M4 8l8 8 8-8" fill="none" stroke="currentColor" stroke-width="1.6"/></svg></a></section>

<section class="why" id="hello"><div class="in"><img class="globe" src="assets/mars.webp" width="1700" height="1700" alt="The whole round face of Mars" loading="lazy"><div class="words"><h2>Hello. I am Mars.</h2><p${voice('s06')}>Do you see that small red dot in the night sky? That’s me. Why am I red? My dust is full of rust, like an old iron nail left out in the rain.</p><dl>${C.table.map(([a, b]) => `<div><dt>${esc(a)}</dt><dd>${esc(b)}</dd></div>`).join('')}</dl></div></div></section>

<section class="figures" aria-label="Mars in numbers"><p><b data-up="7">7</b><span>Months to fly here</span></p><p><b data-up="2">2</b><span>Moons</span></p><p><b data-up="26">26</b><span>Months between good launch days</span></p></section>

<section class="names" aria-labelledby="names-t"><div class="in"><h2 id="names-t">One planet, many names</h2><p${voice('s03')}>People have watched me for thousands of years.</p><ul>${C.names.map(([n, where, what]) => `<li><p class="kicker">${esc(where)}</p><p class="name">${esc(n)}</p><p>${esc(what)}</p></li>`).join('')}</ul><p class="ulugh"${voice('s07')}>About six hundred years ago, in Samarkand, Ulugh Beg measured the stars and planets with no telescope at all.</p></div></section>
${flight}
${missions.map(chapter).join('\n')}
<section class="shot left dot" id="dot" data-go="home"><picture class="bg"><img src="assets/earth-from-mars.webp" width="1920" height="1200" loading="lazy" alt="The dark evening sky of Mars, with Earth as one tiny dot"></picture><svg class="here" viewBox="0 0 1920 1200" preserveAspectRatio="xMidYMid slice" aria-hidden="true"><defs><clipPath id="lens"><circle cx="900" cy="423" r="104"/></clipPath></defs><circle cx="643" cy="425" r="17"/><path d="M660 425H796"/><image href="assets/earth-zoom.webp" x="796" y="319" width="208" height="208" clip-path="url(#lens)"/><circle cx="900" cy="423" r="104"/><g class="wide"><text x="1030" y="418">YOU ARE HERE</text><text class="sm" x="1030" y="452">Earth, with the Moon just below. Zoomed in and made brighter.</text></g><g class="tall" text-anchor="middle"><text x="888" y="580">YOU ARE HERE</text><text class="sm" x="888" y="616">Earth, with the Moon just below.</text><text class="sm" x="888" y="646">Zoomed in and made brighter.</text></g></svg><div class="words"><h2>That dot is home</h2><p>This is a real photo. NASA’s Curiosity rover looked up one evening in 2014 and saw Earth.</p><p class="credit">NASA/JPL-Caltech/MSSS/TAMU · PIA17936</p></div></section>
<section class="shot left" id="home" data-go="home">${photo('home')}<div class="words"><h2${voice('s30')}>Maybe it’s you</h2><p${voice('s31')}>The first people to walk on me may be children today. I am Mars. And I am waiting for you.</p><div class="pair-btn">${btn(C.links.play, 'Play the mission', 'full')}${btn(C.links.pdf, 'Get the book')}</div></div></section>
</main>
<footer id="sources"><details><summary>Where the facts come from</summary><ul>${srcList}</ul></details><p>Made by Team Noven for the NASA Space Apps Challenge 2026. This is not an official NASA website. Photos of Mars, Earth, the rovers and the Artemis rocket: NASA. The big pictures of the solar panels, the greenhouse and the Happy Face come from our game. The astronaut, Sun, ice and rocket pictures and the paintings were made with AI image tools.</p><p><a href="${C.links.home}">missionmars.space</a> <button type="button" class="motion"></button></p></footer>
<button type="button" class="ask" hidden>Turn on movement</button>
<script src="app.js"></script>
</body></html>`;

for (const d of ['fonts', 'assets']) fs.mkdirSync(path.join(dist, d), { recursive: true });
fs.cpSync(path.join(here, 'assets'), path.join(dist, 'assets'), { recursive: true });
fs.copyFileSync(path.join(book, 'fonts', 'Nunito.ttf'), path.join(dist, 'fonts', 'Nunito.ttf'));
fs.copyFileSync(path.resolve(book, '../MissionMars/Assets/_Project/Fonts/Rajdhani-Bold.ttf'), path.join(dist, 'fonts', 'Rajdhani-Bold.ttf'));
fs.copyFileSync(path.resolve(book, '../MissionMars/Assets/_Project/Fonts/Rajdhani-Medium.ttf'), path.join(dist, 'fonts', 'Rajdhani-Medium.ttf'));
for (const f of ['style.css', 'app.js']) fs.copyFileSync(path.join(here, 'src', f), path.join(dist, f));
if (voices.length) { fs.mkdirSync(path.join(dist, 'audio'), { recursive: true }); voices.forEach(v => fs.copyFileSync(path.join(voiceDir, v), path.join(dist, 'audio', v))); }
fs.copyFileSync(path.join(book, 'Mission_Mars_Handbook.pdf'), path.join(dist, 'Mission_Mars_Handbook.pdf'));
fs.writeFileSync(path.join(dist, 'index.html'), html);
const gone = [...html.matchAll(/(?:src|href|srcset)="(assets\/[^"]+)"/g)].map(x => x[1]).filter(x => !fs.existsSync(path.join(dist, x)));
if (gone.length) { console.error('Missing pictures:', [...new Set(gone)].join(', ')); process.exitCode = 1; }
console.log(`Built ${path.join(dist, 'index.html')} (${(html.length / 1024).toFixed(0)} KB), ${voices.length} voice files.`);
