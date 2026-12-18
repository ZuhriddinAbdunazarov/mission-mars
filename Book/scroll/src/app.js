/* The scroll turns the pages. One sheet bends at a time: it is cut into strips, and every strip turns a little more than the last one. */
(() => {
  const root = document.documentElement, $ = (s, e = document) => e.querySelector(s), $$ = (s, e = document) => [...e.querySelectorAll(s)];
  const clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v)), mix = (a, b, t) => a + (b - a) * t, ease = t => t * t * (3 - 2 * t);
  const calm = !root.classList.contains('move'), book = $('.book'), pages = $$('.book>.page'), N = pages.length / 2; // N = number of sheets
  const track = $('.track'), tabs = $$('.tabs [data-go]'), prev = $('.prev'), next = $('.next'), edgeL = $('.edge.l'), edgeR = $('.edge.r'), boardL = $('.board.l'), boardR = $('.board.r'), shade = $('.shadow');
  const castL = Object.assign(document.createElement('div'), { className: 'cast l' }), castR = Object.assign(document.createElement('div'), { className: 'cast r' }); book.append(castL, castR);
  const STRIPS = 12, REST = .42; // REST = the part of every step where the page lies still
  let P = 600, H = 600, vw, vh, one = false, steps = [], STEP = 600, pos = 0, aim = 0, raf = 0, idle = 0, shown = -1;

  /* ---------- sizes ---------- */
  function size() {
    vw = root.clientWidth; vh = innerHeight; one = vw < 821 || vw < vh; // phones show one page at a time
    if (one) { P = Math.min(vw * .92, (vh - 130) / 1.45, 620); H = Math.min(P * 1.74, vh - 130); } else { P = Math.min((vw - 70) / 2.04, vh - 142, 764); H = P; }
    P = Math.floor(P / STRIPS) * STRIPS; H = Math.round(H);
    root.style.setProperty('--p', P + 'px'); root.style.setProperty('--h', H + 'px'); root.style.setProperty('--u', (one ? clamp(P / 22.5, 14, 22) : P / 36) + 'px');
    // a page with many words gets slightly smaller letters, so nothing is cut off
    book.classList.add('measure'); mids.forEach(m => { m.style.fontSize = ''; const full = parseFloat(getComputedStyle(m).fontSize); for (let k = 1; k > .72 && m.scrollHeight > m.clientHeight + 1; k -= .02) m.style.fontSize = full * k + 'px'; }); book.classList.remove('measure');
    // steps: where the reader stops. n = sheets turned, side = which page a phone looks at
    steps = calm ? [] : [[0, 1]]; for (let n = 0; n <= N; n++) { if (!one || n === 0 || n === N) steps.push([n, n === 0 ? 1 : n === N ? -1 : 0]); else steps.push([n, -1], [n, 1]); }
    STEP = Math.round(vh * (one ? .55 : .8)); track.style.height = STEP * (steps.length - 1) + vh + 'px';
    sheets.forEach(s => s.el.remove()); sheets.clear(); shown = -1;
  }
  const mids = $$('.book>.page .mid'), storm = $$('.storm i'), at = n => n ? steps.findIndex(s => s[0] === n) : 0, yOf = i => i * STEP;

  /* ---------- a sheet of paper ---------- */
  const sheets = new Map();
  const copy = (i, x) => { const c = pages[i].cloneNode(true); c.removeAttribute('data-n'); c.classList.remove('show', 'near'); $$('img', c).forEach(m => m.loading = 'eager'); $$('input', c).forEach((m, k) => m.value = $$('input', pages[i])[k].value); c.style.left = x + 'px'; return c; };
  function sheet(k) {
    if (sheets.has(k)) return sheets.get(k);
    const el = document.createElement('div'), hard = pages[2 * k].classList.contains('hard') || pages[2 * k + 1].classList.contains('hard') && k > 0, n = hard ? 1 : STRIPS, w = hard ? P : P / n, strips = []; el.className = 'sheet'; el.inert = true; el.setAttribute('aria-hidden', 'true');
    let into = el;
    for (let i = 0; i < n; i++) {
      const s = document.createElement('div'), f = document.createElement('div'), b = document.createElement('div'), fs = document.createElement('i'), bs = document.createElement('i'); s.className = 'strip'; f.className = 'face f'; b.className = 'face b';
      s.style.left = i ? w + 'px' : 0; s.style.width = w + 'px'; f.append(copy(2 * k, -i * w), fs); b.append(copy(2 * k + 1, hard ? 0 : -(n - 1 - i) * w + 1), bs);
      if (hard) { f.style.overflow = b.style.overflow = 'visible'; f.firstChild.style.left = '0'; b.firstChild.style.left = '-9px'; }
      s.append(f, b); into.append(s); into = s; strips.push({ s, fs, bs });
    }
    el.style.visibility = 'hidden'; book.append(el); const o = { el, strips, hard, n }; sheets.set(k, o); return o;
  }
  function bend(o, t) {
    const curl = o.hard ? 0 : 84 * Math.sin(Math.PI * t), base = -(180 * t + curl / 2), add = o.hard ? 0 : curl / (o.n - 1); let a = base;
    o.strips.forEach(({ s, fs, bs }, i) => {
      if (i) a += add; s.style.transform = i ? `rotateY(${add}deg)` : `translateZ(1.5px) rotateY(${base}deg)`;
      const r = a * Math.PI / 180, up = Math.abs(Math.sin(r)); // light falls from the upper left
      fs.style.opacity = clamp(up * .34 + (Math.cos(r) < .2 ? .1 : 0)); bs.style.opacity = clamp(up * .2);
    });
  }

  /* ---------- which pages are real and visible ---------- */
  function lay(n, turning) {
    const key = n + (turning ? .5 : 0); if (key === shown) return; shown = key;
    const L = 2 * n - 1, R = turning ? 2 * n + 2 : 2 * n;
    pages.forEach((p, i) => { p.classList.toggle('near', Math.abs(i - 2 * n) < 7); const v = i === L || i === R; p.classList.toggle('show', v); p.inert = !v || turning; });
    for (const [k, o] of sheets) { if (Math.abs(k - n) > 2) { o.el.remove(); sheets.delete(k); } else o.el.style.visibility = turning && k === n ? 'visible' : 'hidden'; }
    boardL.style.visibility = n > 0 ? 'visible' : 'hidden'; boardR.style.visibility = n < N - (turning ? 1 : 0) ? 'visible' : 'hidden';
    edgeL.style.visibility = n > 1 || n === 1 && turning ? 'visible' : 'hidden'; edgeR.style.visibility = n < N - 1 ? 'visible' : 'hidden';
    const c = pages[Math.min(pages.length - 1, 2 * n)].style.getPropertyValue('--c') || pages[Math.max(0, L)].style.getPropertyValue('--c') || '#d8643a'; $('.glow').style.setProperty('--c', c);
    root.classList.toggle('opened', n > 0 || turning); prev.disabled = !n && !turning; next.disabled = n >= N;
    let cur = tabs[0]; tabs.forEach(t => { if (t.closest('.tabs') && +t.dataset.go <= n) cur = t; }); tabs.forEach(t => t === cur ? t.setAttribute('aria-current', 'true') : t.removeAttribute('aria-current'));
    if (!turning) setTimeout(() => { if (shown === n && !calm) { if (n < N) sheet(n); if (n) setTimeout(() => shown === n && sheet(n - 1), 120); } }, 40); // get the next page ready before it is needed
  }

  /* ---------- one frame ---------- */
  function draw() {
    raf = 0; const far = aim - pos; if (calm) pos = Math.round(aim); else if (Math.abs(far) > 3) pos = aim - Math.sign(far) * 1.2; else pos += far * .13; if (Math.abs(aim - pos) < .0015) pos = aim; else go();
    const i = Math.min(steps.length - 1, Math.floor(pos + 1e-6)), f = i >= steps.length - 1 ? 0 : clamp((pos - i - REST / 2) / (1 - REST)), A = steps[i], B = steps[Math.min(steps.length - 1, i + 1)], t = ease(f), turn = A[0] !== B[0];
    let n = A[0], mid = turn && f > 0 && f < 1; if (turn && f >= 1) n = B[0];
    lay(n, mid && !calm);
    if (mid && !calm) { const o = sheet(n); o.el.style.visibility = 'visible'; bend(o, t); const s = Math.sin(Math.PI * t); castR.style.opacity = t < .5 ? s * .55 : s * .25; castL.style.opacity = t > .5 ? s * .55 : 0; castL.style.visibility = n > 0 ? '' : 'hidden'; castR.style.visibility = n < N - 1 ? '' : 'hidden'; } else castL.style.opacity = castR.style.opacity = 0;
    // the closed book lies in the middle, the open one too
    const side = s => s[0] === 0 ? -.5 : s[0] === N ? .5 : -s[1] * (one ? .5 : 0), x = mix(side(A), side(B), t) * P, closed = turn && (A[0] === 0 || B[0] === N) ? (A[0] === 0 ? 1 - t : t) : A[0] === 0 || A[0] === N ? 1 : 0;
    if (!calm) { const g = clamp(pos); storm.forEach((e, i) => { e.style.transform = `translate3d(${ease(g) * (i ? 62 : 38)}%,${-g * (i ? 14 : 6)}%,0) scale(${1 + g * (i ? .9 : .5)})`; e.style.opacity = clamp((1 - g) * 1.6); e.style.visibility = g >= 1 ? 'hidden' : 'visible'; }); root.classList.toggle('cleared', pos > .6); }
    const lift = turn ? Math.sin(Math.PI * t) : 0; book.style.transform = `translate3d(${x}px,0,0) rotateX(${calm ? 0 : lift * 9 + closed * 16}deg) rotateZ(${calm ? 0 : closed * -5}deg) scale(${1 - lift * .035 - closed * (one ? .06 : .02)})`;
    const open = pos / (steps.length - 1), thick = one ? 5 : 11; edgeR.style.transform = `translate3d(${mix(thick, 1, open)}px,0,-4px)`; edgeL.style.transform = `translate3d(${-mix(1, thick, open)}px,0,-4px)`;
    const l = n > 0 ? 0 : 50 * (1 - (A[0] === 0 ? t : 1)), r = n >= N ? 50 : B[0] === N ? 50 * t : 0; shade.style.left = `calc(${l}% - 6px)`; shade.style.right = `calc(${r}% - 6px)`;
  }
  const go = () => { if (!raf) raf = requestAnimationFrame(draw); };
  function scrolled() {
    aim = clamp(scrollY / STEP, 0, steps.length - 1); go(); clearTimeout(idle);
    idle = setTimeout(() => { const to = yOf(Math.round(aim)); if (Math.abs(to - scrollY) > 2) scrollTo({ top: to, behavior: calm ? 'auto' : 'smooth' }); const n = steps[Math.round(aim)][0], part = tabs.filter(t => t.closest('.tabs') && +t.dataset.go <= n).pop(); if (part) history.replaceState(null, '', location.search + part.getAttribute('href')); }, 160); // never stop in the middle of a page
  }
  const jump = i => { i = clamp(i, 0, steps.length - 1); scrollTo({ top: yOf(i), behavior: calm || Math.abs(i - aim) > 3 ? 'auto' : 'smooth' }); };
  const open = n => jump(at(n));

  /* ---------- buttons, keys, links ---------- */
  prev.onclick = () => jump(Math.ceil(aim - .01) - 1); next.onclick = () => jump(Math.floor(aim + .01) + 1);
  document.addEventListener('click', e => { const a = e.target.closest('[data-go]'); if (a) { e.preventDefault(); open(+a.dataset.go); } });
  addEventListener('keydown', e => { if (e.target.matches('input') || e.ctrlKey || e.metaKey || e.altKey) return; const k = { ArrowRight: 1, ArrowDown: 1, PageDown: 1, ' ': 1, ArrowLeft: -1, ArrowUp: -1, PageUp: -1 }[e.key]; if (e.key === ' ' && e.target.matches('a,button')) return; if (k) { e.preventDefault(); (k > 0 ? next : prev).click(); } if (e.key === 'Home') { e.preventDefault(); jump(0); } if (e.key === 'End') { e.preventDefault(); jump(steps.length - 1); } });
  if (!one) $('.stage').addEventListener('click', e => { if (e.target.closest('a,button,input,label,fieldset') || getSelection().toString()) return; const r = book.getBoundingClientRect(); if (e.clientX > r.left + r.width / 2) next.click(); else prev.click(); });

  /* ---------- things to do on the paper ---------- */
  const owner = $('.owner'); try { owner.value = localStorage.getItem('mm_owner') || ''; } catch (e) {} owner.addEventListener('input', () => { try { localStorage.setItem('mm_owner', owner.value); } catch (e) {} });
  const fresh = k => { const o = sheets.get(k); if (o) { o.el.remove(); sheets.delete(k); } }, renew = el => { const i = pages.indexOf(el.closest('.page')); fresh(i >> 1); setTimeout(() => { if (shown === Math.ceil(i / 2) && !calm) sheet(i >> 1); }, 50); }; // the turning copy must look like the page
  owner.addEventListener('change', () => renew(owner));
  /* the shelter code: one clue in 4 chapters; NOVA's page at the end shows the numbers the child found */
  const clues = $$('.hunt input'), nova = $('.nova'), boxes = $$('.code b'), where = $('.where');
  let saved = []; try { saved = JSON.parse(localStorage.getItem('mm_clues') || '[]'); } catch (e) {}
  const check = (i, quiet) => {
    i.value = i.value.replace(/\D/g, '').slice(-1); const j = +i.dataset.i, ok = i.value !== '' && (i.value * 7 + j * 3 + 4) % 10 === +i.dataset.k, box = i.closest('.hunt');
    box.classList.toggle('ok', ok); $('.got', box).textContent = ok ? 'Right! Remember this number.' : i.value ? 'Not yet. Try again.' : '';
    saved[j] = ok ? i.value : ''; boxes[j].textContent = ok ? i.value : '?'; boxes[j].classList.toggle('ok', ok); $(`[data-c="${j}"]`, where).classList.toggle('ok', ok);
    const found = saved.filter(Boolean).length;
    nova.textContent = found === 4 ? 'You found all 4 numbers! Type them on the shelter door in the game. See you soon, Junior Astronaut!' : found ? `You found ${found} of 4 numbers. Find the rest, then open the door.` : 'Find the 4 clues in this book. Each one gives you one number.';
    if (!quiet) { try { localStorage.setItem('mm_clues', JSON.stringify(saved)); } catch (e) {} renew(i); renew(nova); renew(where); }
  };
  clues.forEach(i => { const v = saved[+i.dataset.i]; if (v) { i.value = v; check(i, true); } i.addEventListener('input', () => check(i)); });
  const tried = new Set(), won = new Set();
  $$('fieldset button').forEach(b => b.addEventListener('click', () => {
    const f = b.closest('fieldset'), q = f.dataset.q; if ($('.yes', f)) return; if ('y' in b.dataset) { b.classList.add('yes'); if (!tried.has(q)) won.add(q); } else { b.classList.add('nope'); tried.add(q); }
    const all = $$('fieldset .yes').length; $('.score').textContent = all === 8 ? `You did it${owner.value.trim() ? ', ' + owner.value.trim() : ''}! ${won.size} of 8 right the first time.` : `${all} of 8 answered.`; renew(b); renew($('.score'));
  }));

  /* ---------- movement button ---------- */
  if (calm) { const a = $('.ask'); a.hidden = /motion=off/.test(location.search); a.onclick = () => { try { localStorage.setItem('mm_motion', 'on'); } catch (e) {} const u = new URL(location); u.searchParams.set('motion', 'on'); location.replace(u); }; }

  /* ---------- dust in the sunlight ---------- */
  if (!calm) {
    const cv = $('.dust'), ctx = cv.getContext('2d'), bits = Array.from({ length: 60 }, () => [Math.random(), Math.random(), .4 + Math.random() * 1.5, Math.random() * 6.3, .25 + Math.random() * .6]); let last = 0;
    const air = t => { requestAnimationFrame(air); if (t - last < 32 || document.hidden) return; last = t; if (cv.width !== innerWidth || cv.height !== innerHeight) { cv.width = innerWidth; cv.height = innerHeight; } ctx.clearRect(0, 0, cv.width, cv.height); ctx.fillStyle = '#ffd9b0'; for (const b of bits) { const x = ((b[0] + t * .000012 * b[2]) % 1) * cv.width, y = ((b[1] + Math.sin(t / 4200 + b[3]) * .03 - pos * .02 * b[2]) % 1 + 1) % 1 * cv.height; ctx.globalAlpha = b[4] * (.5 + .5 * Math.sin(t / 1800 + b[3])) * .7; ctx.beginPath(); ctx.arc(x, y, b[2], 0, 7); ctx.fill(); } }; requestAnimationFrame(air);
  }

  /* ---------- start ---------- */
  history.scrollRestoration = 'manual'; size();
  const first = tabs.find(t => t.closest('.tabs') && t.getAttribute('href') === location.hash); if (first) scrollTo(0, yOf(at(+first.dataset.go)));
  aim = pos = clamp(scrollY / STEP, 0, steps.length - 1); draw(); addEventListener('scroll', scrolled, { passive: true });
  let was = vw + 'x' + one; addEventListener('resize', () => { const here = steps[Math.round(pos)] || [0]; const h = innerHeight; if (one && root.clientWidth === vw && Math.abs(h - vh) < 130) return; size(); scrollTo(0, yOf(Math.max(0, at(here[0])))); aim = pos = scrollY / STEP; draw(); });
  /* pictures: the next pages load before the reader gets there, three at a time; a lost picture is asked for again */
  const wait = $$('.book>.page img').filter(m => !m.complete || !m.naturalWidth).map(m => ({ m, at: +m.closest('.page').dataset.n, tries: 0 }));
  const load = () => {
    if (!wait.length) return; const here = Math.max(0, shown) * 2, far = p => p.at < here - 2 ? 200 + here - p.at : p.at - here; let best = 0; wait.forEach((p, i) => { if (far(p) < far(wait[best])) best = i; });
    const p = wait.splice(best, 1)[0], img = new Image(), src = p.m.getAttribute('src'); img.onload = () => { p.m.loading = 'eager'; if (!p.m.complete || !p.m.naturalWidth) p.m.src = src; load(); }; img.onerror = () => { if (p.tries++ < 4) setTimeout(() => { wait.push(p); load(); }, 1500); else load(); }; img.src = src;
  };
  for (let i = 0; i < 3; i++) load();
  window.mmBook = { get state() { return { pos, aim, steps: steps.length, shown, N }; }, STEP: () => STEP };
})();
