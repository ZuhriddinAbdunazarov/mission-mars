/* Builds the scroll book: node Book/scroll/build.js  ->  Book/scroll/dist/
   A real-looking book on Mars ground. The scroll turns its pages.
   The words, facts and sources come from the printed book (Book/build) and from Book/web/content.js. */
const fs = require('node:fs'), path = require('node:path');
const here = __dirname, book = path.resolve(here, '..'), dist = path.join(here, 'dist'), web = path.join(book, 'web');
const missions = require('../build/missions'), sources = require('../build/sources'), C = require('../web/content'), { altText } = require('../web/src/toys');
const links = { play: C.links.play, site: 'https://mission-mars-book.vercel.app/', pdf: 'Mission_Mars_Handbook.pdf' };
const esc = v => String(v).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const pic = (src, alt, cls = '') => `<img class="${cls}" src="assets/${src}" alt="${esc(alt)}" loading="lazy" decoding="async" draggable="false">`;
const out = 'target="_blank" rel="noopener"';

/* ---------- pages ---------- */
const pages = [], starts = {}; // starts: the first sheet that shows a chapter
const page = (html, cls = '', extra = '') => pages.push({ html, cls, extra });
const num = () => pages.length - 1;
/* the shelter code: 4 clues in 4 chapters, one number each. The answer is never written in the page, only a check value. */
const hunt = { storm: 0, air: 1, crater: 2, rocket: 3 }, cluePage = [];
const clue = j => `<div class="hunt" data-c="${j}"><p class="k">Shelter clue ${j + 1} of 4</p><label><span>${esc(C.clues[j])}</span><input data-k="${([1, 1, 2, 2][j] * 7 + j * 3 + 4) % 10}" data-i="${j}" inputmode="numeric" maxlength="1" autocomplete="off" aria-label="Clue ${j + 1}: one number"></label><p class="got" role="status"></p></div>`;

page(`${pic('cover.webp', 'An astronaut looks over Mars, with a small base and a rocket far away', 'art')}<div class="title"><h1>Mission<br><b>Mars</b></h1><p>A story told by Mars</p></div><p class="by">Junior Astronaut Handbook</p>`, 'hard cover');
page(`<div class="plate"><p>This book belongs to</p><input type="text" class="owner" maxlength="22" autocomplete="off" spellcheck="false" aria-label="Write your name" placeholder="your name"><p class="rank">Junior Astronaut</p></div>`, 'hard end');

page(`<div class="mid"><p class="k">Before we begin</p><h2 class="huge">Hello, you.</h2><p class="lead">Look up at the night sky. Do you see that small red dot?</p><p class="lead">That’s me. I am Mars, and this is my story.</p></div>`, 'plain');
page(`${pic('mars.webp', 'The whole round face of Mars', 'globe')}<p class="credit">Photo: NASA/JPL/USGS, PIA00407</p>`, 'night');
page(`<div class="mid"><h3>Why am I red?</h3><p class="lead">My dust is full of rust, like an old iron nail left out in the rain.</p><dl>${C.table.map(([a, b]) => `<div><dt>${esc(a)}</dt><dd>${esc(b)}</dd></div>`).join('')}</dl></div>`, 'plain');
page(`<div class="mid"><h3>One planet, many names</h3><ul class="names">${C.names.map(([n, where, what]) => `<li><b>${esc(n)}</b><span>${esc(where)}. ${esc(what)}</span></li>`).join('')}</ul><p>About six hundred years ago, in Samarkand, Ulugh Beg measured the stars and planets with no telescope at all.</p></div>`, 'plain');
page(`<div class="photo">${pic('data/rocket.webp', 'The Artemis I rocket leaves Earth')}</div><div class="say"><p class="line">The road to me takes about 7 months. It opens only every 26 months.</p><p class="credit">Artemis I, a real Moon rocket. Photo: NASA/Joel Kowsky</p></div>`, 'story');
const contents = num() + 1; page('', 'plain'); // filled in below, when the page numbers are known
page(`<div class="mid"><p class="k">Now it’s your turn</p><h2 class="huge">One day, people will live on me.</h2><p class="lead">Let’s see if you are ready.</p></div>`, 'dusk');

missions.forEach((m, i) => {
  const deep = { storm: '#a63d17', power: '#8f5c0e', air: '#14605f', ice: '#1f3f7c', food: '#83305f', canyon: '#8c3b1f', crater: '#57407f', rocket: '#7d2233' }, c = `--c:${m.color};--d:${deep[m.key]}`, s = `style="${c}" data-ch="${m.key}"`, [, line] = C.mars[m.key], beat = m.beats, who = b => b[1] === 'YOU' ? 'You' : 'NOVA, your robot', [n, , , from, src] = m.data, [unit, text] = C.facts[m.key], ph = C.photos[m.key], e = m.exp;
  const painting = k => pic(`${m.key}${k ? '-' + (k + 1) : ''}.webp`, altText[m.key][k]);
  starts[m.key] = pages.length;
  page(`<div class="mid"><p class="k">Chapter ${i + 1}</p><h2 class="huge">${esc(m.title)}</h2><p class="mars">${esc(line)}</p>${m.key in hunt && m.key !== 'storm' ? clue(hunt[m.key]) : ''}</div>`, 'open', s);
  if (m.key in hunt && m.key !== 'storm') cluePage[hunt[m.key]] = num();
  page(`<div class="photo">${painting(0)}</div><div class="say"><p class="line">${esc(m.hero)}</p></div>`, 'story', s);
  for (let k = 0; k < 4; k++) page(`<div class="photo">${painting(k + 1)}</div><div class="say"><p class="k">${who(beat[k])}</p><p class="line">${esc(beat[k][2])}</p></div>`, 'story', s);
  page(`<div class="photo">${pic(ph[0], ph[1])}</div><div class="say data"><p class="k">Real NASA data</p><p class="num"><b>${esc(n)}</b><span>${esc(unit)}</span></p><p>${esc(text)}</p><p class="credit">${esc(ph[1])}. ${esc(ph[2])}. <a href="${sources[src][2]}" ${out}>See it at NASA</a></p></div>`, 'story real', s);
  if (m.key === 'storm') { page(`<div class="mid"><p class="k">NOVA, your robot</p><h3>The shelter door is locked</h3><p>Its lock needs 4 numbers. I hid 4 clues in this book. Each clue gives you one number.</p>${clue(0)}<p>Keep your numbers. At the end of the book, I will show you all four.</p></div>`, 'plain', s); cluePage[0] = num(); }
  else page(`<div class="mid"><p class="k">Try it at home</p><h3>${esc(e[0])}</h3><p class="need"><b>You need:</b> ${esc(e[1])}</p><ol class="steps"><li>${esc(e[2])}</li><li>${esc(e[3])}</li><li>${esc(e[4])}</li></ol><p class="why">${esc(e[5])}</p><p class="safe">${esc(e[6])}</p></div>`, 'plain', s);
});

/* the exam: one question from every chapter */
const exam = missions.map((m, i) => { const q = m.quiz[0], right = q[1], a = q.slice(1, 5), k = i % 4; [a[0], a[k]] = [a[k], a[0]]; return { q: q[0], a, right }; });
const ask = (x, i) => `<fieldset data-q="${i}"><legend>${i + 1}. ${esc(x.q)}</legend>${x.a.map(v => `<button type="button"${v === x.right ? ' data-y' : ''}>${esc(v)}</button>`).join('')}</fieldset>`;
starts.exam = pages.length;
page(`<div class="mid"><p class="k">Astronaut exam</p>${exam.slice(0, 4).map((x, i) => ask(x, i)).join('')}</div>`, 'plain exam');
page(`<div class="mid">${exam.slice(4).map((x, i) => ask(x, i + 4)).join('')}<p class="score" role="status">Tap an answer. You can try again.</p></div>`, 'plain exam');
starts.home = pages.length;
page(`${pic('earth-from-mars.webp', 'The dark evening sky of Mars, with Earth as one tiny dot', 'fill')}<i class="spot" aria-hidden="true"></i><div class="lens">${pic('earth-zoom.webp', 'Earth as a small bright dot, with the Moon just below it')}<b>You are here</b></div><div class="over"><h3>That dot is home</h3><p>A real photo. NASA’s Curiosity rover looked up one evening in 2014 and saw Earth. In the circle it is bigger and brighter.</p><p class="credit">NASA/JPL-Caltech/MSSS/TAMU, PIA17936</p></div>`, 'night');
page(`<div class="mid"><h2 class="huge">Maybe it’s you.</h2><p class="lead">The first people to walk on me may be children today.</p><p class="lead">I am Mars. And I am waiting for you.</p><p class="go"><a class="btn" href="${links.play}">Play the mission</a><a href="${links.pdf}">Print the book (PDF)</a></p></div>`, 'plain');
starts.code = pages.length;
page(`<div class="mid"><p class="k">NOVA, your robot</p><h3>The shelter code</h3><p class="code" aria-label="Your 4 numbers">${'<b>?</b>'.repeat(4)}</p><p class="line nova" role="status">Find the 4 clues in this book. Each one gives you one number.</p></div>`, 'plain');
page(`<div class="mid"><h3>Where are the clues?</h3><ol class="toc where">${cluePage.map((p, j) => { const m = missions.find(x => hunt[x.key] === j); return `<li data-c="${j}"><a href="#${m.key}" data-go="${Math.ceil(p / 2)}"><span>Clue ${j + 1}: ${esc(m.title)}</span><i></i><b>${p}</b></a></li>`; }).join('')}</ol><p>Then play the mission. Walk to the storm shelter and type your 4 numbers on its door.</p><p class="go"><a class="btn" href="${links.play}">Play the mission</a></p></div>`, 'plain');
if (pages.length % 2 === 0) page('', 'plain');
page(`<div class="mid"><h3>Where the facts come from</h3><ul class="src">${Object.values(sources).map(([t, o, u]) => `<li><a href="${u}" ${out}>${esc(t)}</a> ${esc(o)}</li>`).join('')}</ul><p class="credit">Made by Team Noven for the NASA Space Apps Challenge 2026. This is not an official NASA website. The paintings were made with AI image tools.</p></div>`, 'plain');
if (pages.length % 2 === 1) pages.splice(pages.length - 1, 0, { html: '', cls: 'plain', extra: '' });
page('', 'hard end');
page(`<div class="back"><h2>Your turn, astronaut.</h2><a class="btn" href="${links.play}">Play Mission Mars</a><p>Free. No account. Best on a computer.</p></div>`, 'hard cover rear');
pages[contents].html = `<div class="mid"><h3>Contents</h3><ol class="toc">${missions.map(m => `<li><a href="#${m.key}" data-go="${Math.ceil(starts[m.key] / 2)}"><span>${esc(m.title)}</span><i></i><b>${starts[m.key]}</b></a></li>`).join('')}</ol><p class="credit">Tap a chapter to jump there.</p></div>`;

const n = pages.length; if (n % 2) throw Error('odd number of pages: ' + n);
const body = pages.map((p, i) => `<section class="page ${i % 2 ? 'left' : 'right'} ${p.cls}" data-n="${i}" ${p.extra}>${p.html}${p.cls.startsWith('hard') || !p.html ? '' : `<span class="no">${i}</span>`}</section>`).join('\n');
const tabs = [['', 'Cover', 0, '#f3e6cf'], ...missions.map(m => [m.key, C.menu[m.key], Math.ceil(starts[m.key] / 2), m.color]), ['exam', 'Exam', Math.ceil(starts.exam / 2), '#f3e6cf'], ['home', 'Home', Math.ceil(starts.home / 2), '#8fb9e8']];

const html = `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Mission Mars: a story told by Mars</title>
<meta name="description" content="A picture book you open by scrolling. Mars tells its own story in eight chapters, with real NASA data, for children aged 7 to 12.">
<meta name="theme-color" content="#2a100a"><link rel="icon" href="assets/mars-small.webp">
<meta property="og:title" content="Mission Mars: a story told by Mars"><meta property="og:description" content="Scroll to turn the pages."><meta property="og:image" content="assets/cover.webp">
<link rel="stylesheet" href="style.css"><link rel="preload" as="image" href="assets/ground.webp">
<script>(function(){var q=/[?&]motion=(on|off)/.exec(location.search),s=q&&q[1];try{if(s)localStorage.setItem('mm_motion',s);else s=localStorage.getItem('mm_motion')}catch(e){}var on=s?s==='on':true;document.documentElement.classList.add('js',on?'move':'still')})()</script>
</head>
<body>
<div class="ground" aria-hidden="true"><i class="glow"></i><canvas class="dust"></canvas></div>
<header class="top"><a href="${links.site}">Mission Mars</a><nav><a href="${links.pdf}">Print (PDF)</a><a class="play" href="${links.play}">Play the game</a></nav></header>
<main class="stage"><div class="book">
<div class="shadow" aria-hidden="true"></div><div class="board l" aria-hidden="true"></div><div class="board r" aria-hidden="true"></div><div class="edge l" aria-hidden="true"></div><div class="edge r" aria-hidden="true"></div>
${body}
</div></main>
<div class="storm" aria-hidden="true"><i></i><i></i></div>
<p class="hint"><span>Scroll to clear the dust</span><span>Now open the book</span><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 4v15M6 13l6 6 6-6" fill="none" stroke="currentColor" stroke-width="1.6"/></svg></p>
<nav class="tabs" aria-label="Parts of the book"><button type="button" class="arrow prev" aria-label="Page back"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M15 5l-7 7 7 7" fill="none" stroke="currentColor" stroke-width="2"/></svg></button><ol>${tabs.map(([k, t, at, c]) => `<li><a href="#${k || 'cover'}" data-go="${at}" style="--c:${c}"><i></i><span>${esc(t)}</span></a></li>`).join('')}</ol><button type="button" class="arrow next" aria-label="Next page"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 5l7 7-7 7" fill="none" stroke="currentColor" stroke-width="2"/></svg></button></nav>
<button type="button" class="ask" hidden>Turn on moving pages</button>
<div class="track" aria-hidden="true"></div>
<script src="app.js"></script>
</body></html>`;

/* ---------- files ---------- */
fs.mkdirSync(path.join(dist, 'assets/data'), { recursive: true });
fs.cpSync(path.join(here, 'assets'), path.join(dist, 'assets'), { recursive: true });
const used = [...new Set([...html.matchAll(/assets\/([\w./-]+\.(?:webp|png))/g)].map(x => x[1]))];
for (const f of [...used, 'grain.png']) if (!fs.existsSync(path.join(here, 'assets', f))) fs.copyFileSync(path.join(web, 'assets', f), path.join(dist, 'assets', f));
for (const f of ['style.css', 'app.js']) fs.copyFileSync(path.join(here, 'src', f), path.join(dist, f));
fs.copyFileSync(path.join(book, 'Mission_Mars_Handbook.pdf'), path.join(dist, links.pdf));
fs.writeFileSync(path.join(dist, 'index.html'), html);
console.log(`Built ${n} pages, ${used.length} pictures, ${(html.length / 1024).toFixed(0)} KB`, starts);
