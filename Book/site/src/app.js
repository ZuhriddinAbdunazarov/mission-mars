/* Pictures move a little, the scroll turns the story pages, and the eight activities work. */
(() => {
  const root = document.documentElement, $ = (s, e = document) => e.querySelector(s), $$ = (s, e = document) => [...e.querySelectorAll(s)];
  const clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v)), mix = (a, b, t) => a + (b - a) * t, part = (v, a, b) => clamp((v - a) / (b - a)), ease = t => t * t * (3 - 2 * t);
  const calm = !root.classList.contains('move');
  let vh = innerHeight;

  /* ---------- pictures: a slow, small zoom while they pass ---------- */
  const pics = calm ? [] : $$('.shot:not(.dot) .bg img').map(el => { const shot = el.closest('.shot'); return { el, box: shot.closest('.chapter') || shot, hero: shot.classList.contains('hero'), words: $('.words', shot) }; });
  if (!calm) $$('.globe').forEach(el => pics.push({ el, box: el, globe: true }));

  /* ---------- the story: five pages in one pinned screen ---------- */
  const tales = $$('.tale').map(el => {
    const t = { el, pages: $$('li', el), bars: $$('.bars i', el), now: -1, prev: $('.prev', el), fwd: $('.fwd', el) };
    t.at = n => { const r = el.getBoundingClientRect(), span = r.height - vh; return scrollY + r.top + span * (n + .5) / t.pages.length; };
    t.prev.addEventListener('click', () => jump(t.at(t.now - 1)));
    t.fwd.addEventListener('click', () => t.now < t.pages.length - 1 ? jump(t.at(t.now + 1)) : jump(scrollY + el.getBoundingClientRect().bottom));
    return t;
  });
  const jump = y => scrollTo({ top: y, behavior: calm ? 'auto' : 'smooth' });

  /* ---------- the flight to Mars ---------- */
  const fly = (() => {
    const el = $('.flight'), q = s => $(s, el), legs = $$('.legs li', el), earth = q('.earth'), mars = q('.marsball'), ship = q('.ship'), ink = q('.ink'), ghost = q('.ghost'), month = q('.month b'), unit = q('.month span');
    // Angles follow the real speeds: in 7 months Earth moves about 207 degrees and Mars about 110.
    const rad = Math.PI / 180, at = (a, r) => [310 + Math.cos(a * rad) * r, 310 - Math.sin(a * rad) * r], leave = 205;
    const road = k => at(leave + k * 150, mix(172, 262, (1 - Math.cos(Math.PI * k)) / 2));
    const d = 'M' + Array.from({ length: 61 }, (_, i) => road(i / 60).map(n => n.toFixed(1)).join(' ')).join('L');
    ink.setAttribute('d', d); ghost.setAttribute('d', d); let now = -1;
    return { el, draw(p) {
      const wait = ease(part(p, .02, .24)), go = part(p, .28, .84), E = at(leave - (1 - wait) * 150 + go * 207, 172), M = at(leave + 40 - (1 - wait) * 80 + go * 110, 262), S = road(go);
      earth.setAttribute('transform', `translate(${E})`); mars.setAttribute('transform', `translate(${M})`); ship.setAttribute('transform', `translate(${S}) scale(${go > 0 && go < .995 ? 1 : 0})`);
      ink.style.strokeDashoffset = 1 - go; ghost.style.opacity = wait; const n = Math.round(go * 7); month.textContent = n; unit.textContent = n === 1 ? 'month in space' : 'months in space';
      const s = p < .26 ? 0 : p < .42 ? 1 : p < .8 ? 2 : 3; if (s !== now) { now = s; legs.forEach((l, i) => l.classList.toggle('on', i === s)); }
    } };
  })();

  /* ---------- the loop: only when the page scrolls ---------- */
  const top = $('.top'), marks = $$('[data-go]'), links = $$('.menu a'); let lastY = scrollY, queued = false, here = '', softY = scrollY, lag = 0;
  function draw() {
    queued = false; vh = innerHeight; const y = scrollY;
    // the pictures follow the scroll softly: lag = how far they are behind
    if (calm) lag = 0; else { const far = y - softY; if (Math.abs(far) > vh * 3 || Math.abs(far) < .6) softY = y; else { softY += far * .14; ask(); } lag = y - softY; }
    if (Math.abs(y - lastY) > 6) { top.classList.toggle('up', y > lastY && y > vh * .5 && !root.classList.contains('open-menu')); lastY = y; }
    for (const p of pics) {
      const r = p.box.getBoundingClientRect(), top = r.top + lag; if (r.bottom < -80 || r.top > vh + 80) continue;
      const k = clamp((vh - top) / (vh + r.height));
      if (p.hero) { const z = clamp(softY / vh); p.el.style.transform = `scale(${mix(1.02, 1.75, z * z)})`; p.words.style.translate = `0 ${-z * 34}vh`; p.words.style.opacity = 1 - part(z, .25, .75); continue; }
      if (!p.globe) { const come = ease(clamp((vh - top) / vh)), gone = clamp(-top / vh); p.el.style.transform = `translate3d(0,${mix(9, 0, come) - gone * 6}%,0) scale(${mix(1.42, 1.02, come) + gone * .16})`; if (p.box !== p.el.closest('.shot')) p.words.style.translate = `0 ${-gone * 24}vh`; continue; }
      p.el.style.transform = p.globe ? `translate3d(${mix(-5, 2, k)}%,0,0) rotate(${mix(-5, 5, k)}deg)` : `translate3d(0,${mix(-2.5, 2.5, k)}%,0) scale(${mix(1.12, 1.055, k)})`;
    }
    for (const t of tales) {
      const r = t.el.getBoundingClientRect(); if (r.bottom < -vh || r.top > vh * 2) continue;
      const n = Math.min(t.pages.length - 1, Math.floor(clamp(-r.top / (r.height - vh)) * t.pages.length));
      // the next painting slides over the last one while you scroll
      if (!calm) { const f = clamp(-(r.top + lag) / (r.height - vh)) * t.pages.length; t.pages.forEach((p, i) => { const come = i ? ease(clamp((f - i + .34) / .42)) : 1, box = p.firstElementChild; p.classList.toggle('near', come > 0 && f - i < 1.3 || i === n); box.style.clipPath = come >= 1 ? 'none' : `inset(0 0 0 ${(1 - come) * 100}%)`; box.firstElementChild.style.transform = `scale(${mix(1.14, 1, clamp((f - i + .34) / .5))})`; }); }
      if (n !== t.now) { t.now = n; t.pages.forEach((p, i) => p.classList.toggle('on', i === n)); t.bars.forEach((b, i) => b.classList.toggle('on', i <= n)); t.prev.disabled = !n; $$('img', t.el).forEach(i => i.loading = 'eager'); }
    }
    const f = fly.el.getBoundingClientRect(); if (f.bottom > -vh && f.top < vh * 2) fly.draw(clamp(-(f.top + lag) / (f.height - vh)));
    let cur = ''; for (const m of marks) if (m.getBoundingClientRect().top < vh * .5) cur = m.dataset.go;
    if (cur !== here) { here = cur; links.forEach(a => a.dataset.for === cur ? a.setAttribute('aria-current', 'true') : a.removeAttribute('aria-current')); }
    speak();
  }
  const ask = () => { if (!queued) { queued = true; requestAnimationFrame(draw); } };
  addEventListener('scroll', ask, { passive: true }); addEventListener('resize', ask);

  /* ---------- words rise, numbers count ---------- */
  const seen = new IntersectionObserver(list => list.forEach(e => {
    if (!e.isIntersecting) return; seen.unobserve(e.target); e.target.classList.add('in-view');
    const to = +e.target.dataset.up; if (!to || calm) return;
    const t0 = performance.now(), tick = t => { const k = clamp((t - t0) / 1400); e.target.textContent = Math.round(to * (1 - (1 - k) ** 3)); if (k < 1) requestAnimationFrame(tick); }; requestAnimationFrame(tick);
  }), { threshold: .2 });
  $$('.shot .words,.why .words,.names .in,.figures p,.count,.view,.task header,.frame,.steps,.look,.index h2,.index li,.nasa h2,.nasa li,.controls h2,.controls dl').forEach(e => { e.classList.add('rise'); seen.observe(e); });
  $$('[data-up]').forEach(e => seen.observe(e));

  /* ---------- movement button ---------- */
  const motion = v => { try { localStorage.setItem('mm_motion', v); } catch (e) {} const u = new URL(location); u.searchParams.set('motion', v); u.hash = ''; location.replace(u); };
  $('.motion').textContent = calm ? 'Turn on movement' : 'Turn off movement'; $('.motion').onclick = () => motion(calm ? 'on' : 'off');
  if (calm && !/motion=off/.test(location.search)) { const a = $('.ask'); a.hidden = false; a.onclick = () => motion('on'); }

  /* ---------- menu and keys ---------- */
  const burger = $('.burger'), menu = open => { root.classList.toggle('open-menu', open); burger.setAttribute('aria-expanded', open); };
  burger.addEventListener('click', () => menu(!root.classList.contains('open-menu')));
  document.addEventListener('click', e => {
    const a = e.target.closest('a[href^="#"]'); if (!a) return; const id = a.getAttribute('href').slice(1), el = document.getElementById(id); if (!el) return;
    e.preventDefault(); menu(false); const y = scrollY + el.getBoundingClientRect().top; Math.abs(y - scrollY) > vh * 3 ? scrollTo(0, y) : jump(y); history.replaceState(null, '', id === 'top' ? location.pathname : '#' + id);
  });
  addEventListener('keydown', e => {
    if (e.key === 'Escape') menu(false); if (e.target.matches('input')) return;
    const d = { ArrowRight: 1, ArrowLeft: -1 }[e.key], t = d && tales.find(t => { const r = t.el.getBoundingClientRect(); return r.top < 2 && r.bottom > vh - 2; });
    if (t) { e.preventDefault(); (d > 0 ? t.fwd : t.prev).click(); }
  });

  /* ---------- voices, only when mp3 files were added ---------- */
  const soundBtn = $('.sound'), lines = $$('[data-voice]'); let on = false, spoken = null, player = null;
  soundBtn?.addEventListener('click', () => { on = !on; soundBtn.textContent = on ? 'Sound on' : 'Sound off'; soundBtn.setAttribute('aria-pressed', on); if (on) { spoken = null; speak(); } else player?.pause(); });
  function speak() {
    if (!on) return; const now = lines.find(l => { const r = l.getBoundingClientRect(); return r.top >= 0 && r.bottom <= vh; });
    if (now && now !== spoken) { spoken = now; player?.pause(); player = new Audio(`audio/${now.dataset.voice}.mp3`); player.play().catch(() => {}); }
  }

  /* ---------- your turn ---------- */
  const finish = (card, words) => { if (card.dataset.ok) return; card.dataset.ok = 1; $('.done', card).textContent = words; $(`.menu a[data-for="${card.dataset.task}"]`)?.classList.add('did'); };
  // move a camera over a picture: (fx, fy) = the point to look at, s = how close
  const look = (el, fx, fy, s) => { const at = f => clamp(.5 - f * s, 1 - s, 0) * 100; el.style.transform = `translate(${at(fx)}%,${at(fy)}%) scale(${s})`; };
  const toy = {
    storm(card) {
      const keys = $$('.pad b', card);
      $$('input', card).forEach((i, n) => i.addEventListener('input', () => {
        i.value = i.value.replace(/\D/g, '').slice(-1);
        const ok = i.value !== '' && (i.value * 7 + i.dataset.i * 3 + 4) % 10 === +i.dataset.k;
        i.parentElement.classList.toggle('ok', ok); keys[n].textContent = i.value; keys[n].classList.toggle('on', ok); // the painted buttons show your numbers
        if (ok) $('li:not(.ok) input', card)?.focus({ preventScroll: true });
        if ($$('.ok', card).length === 4) { setTimeout(() => $('.toy', card).classList.add('open'), 900); finish(card, 'The door opens. You are safe! Use the same 4 numbers in the game.'); }
      }));
    },
    power(card) {
      const box = $('.rub', card), cv = $('canvas', card), ctx = cv.getContext('2d'), read = $('.read', card), under = $('.under', card), CW = cv.width, CH = cv.height;
      let prev = null, row = 0, rubbed = false; const cells = new Set(), need = 24 * 14;
      // the dust is a photo of red rock
      const dust = new Image(); ctx.globalAlpha = .9; ctx.fillStyle = '#a8502f'; ctx.fillRect(0, 0, CW, CH);
      dust.onload = () => { if (!rubbed) { ctx.clearRect(0, 0, CW, CH); ctx.drawImage(dust, 0, 0, CW, CH); } }; dust.src = 'assets/toys/dust.webp';
      const light = v => { read.textContent = Math.round(v * 100) + '%'; under.style.filter = `brightness(${.6 + v * .45})`; }; light(0);
      const rub = (x, y) => {
        if (card.dataset.ok) return;
        if (!rubbed) { rubbed = true; ctx.globalAlpha = 1; ctx.globalCompositeOperation = 'destination-out'; ctx.lineWidth = 96; ctx.lineCap = 'round'; ctx.shadowColor = '#000'; ctx.shadowBlur = 44; }
        const [px, py] = prev || [x, y]; ctx.beginPath(); ctx.moveTo(px, py); ctx.lineTo(x + .1, y); ctx.stroke(); prev = [x, y];
        const n = Math.ceil(Math.hypot(x - px, y - py) / 40) + 1, cw = CW / 24, ch = CH / 14, R = 70;
        for (let k = 0; k <= n; k++) { const a = mix(px, x, k / n), b = mix(py, y, k / n); for (let i = Math.max(0, Math.floor((a - R) / cw)); i <= Math.min(23, (a + R) / cw); i++) for (let j = Math.max(0, Math.floor((b - R) / ch)); j <= Math.min(13, (b + R) / ch); j++) cells.add(i * 20 + j); }
        const v = Math.min(1, cells.size / need); light(v);
        if (v > .9) { light(1); box.classList.add('clean'); setTimeout(() => box.classList.add('open'), 1500); finish(card, 'Clean! More light, more power. The lamps are on.'); }
      };
      const pt = e => { const b = cv.getBoundingClientRect(); return [(e.clientX - b.left) / b.width * CW, (e.clientY - b.top) / b.height * CH]; };
      box.addEventListener('pointerdown', e => { prev = null; box.setPointerCapture(e.pointerId); rub(...pt(e)); });
      box.addEventListener('pointermove', e => { if (e.pointerType === 'mouse' || e.buttons) rub(...pt(e)); });
      box.addEventListener('pointerleave', () => prev = null);
      box.addEventListener('keydown', e => { if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); const y = CH * (row++ % 6 + .5) / 6; prev = [0, y]; rub(CW, y); prev = null; } });
    },
    air(card) {
      const b = $('.hold', card), t = $('.toy', card), pic = $('.under', card), read = $('.read', card), bar = $('.fill', card); let on = false, v = 0, last = 0, timer = 0;
      const show = () => { read.textContent = (v * 12).toFixed(1); bar.style.transform = `scaleX(${v})`; pic.style.filter = `brightness(${.5 + v * .55}) saturate(${.35 + v * .75})`; look(pic, mix(.5, .52, v), mix(.5, .56, v), calm ? 1 : mix(1, 1.28, v)); }; show();
      const run = now => { if (!on) return; v = Math.min(1, v + Math.min(120, now - last) / 4200); last = now; show(); if (v >= 1) { set(false); b.textContent = 'Oxygen is ready'; finish(card, '12 grams! That is the most MOXIE made in one hour.'); } };
      const set = w => { if (w === on || (w && v >= 1)) return; on = w; t.classList.toggle('running', w); clearInterval(timer); if (w) { last = performance.now(); timer = setInterval(() => run(performance.now()), 30); } };
      b.addEventListener('pointerdown', () => set(true)); ['pointerup', 'pointerleave', 'pointercancel', 'blur', 'keyup'].forEach(e => b.addEventListener(e, () => set(false)));
      b.addEventListener('keydown', e => { if (e.key === ' ' || e.key === 'Enter') { e.preventDefault(); set(true); } }); b.addEventListener('contextmenu', e => e.preventDefault());
    },
    ice(card) {
      const r = $('input', card), pic = $('.under', card), read = $('.read', card);
      const go = () => { const v = r.value / 100, k = ease(v); look(pic, mix(.3, .5, k), mix(.3, .7, k), 2.15); pic.style.filter = `brightness(${v < .6 ? mix(1, .5, v / .6) : mix(.5, 1.15, (v - .6) / .4)})`; read.textContent = v < .3 ? 'Red soil' : v < .78 ? 'Deeper …' : 'Ice!'; if (v > .97) finish(card, 'You found ice! Melt it, clean it, drink it.'); };
      r.addEventListener('input', go); go();
    },
    food(card) {
      const [a, b] = $$('input', card), light = $('.light', card);
      // the painting is lit only by the colours you turn on
      const go = () => { const x = a.value / 100, y = b.value / 100, v = Math.min(x, y), c = n => Math.round(58 + n * 197); light.style.background = `rgb(${c(x)},${c(v)},${c(y)})`; if (v > .85) finish(card, 'Red and blue make pink. The plants love it!'); };
      a.addEventListener('input', go); b.addEventListener('input', go); go();
    },
    canyon(card) {
      const r = $('input', card), pic = $('.deep', card), pass = $('.pass', card), read = $('.read', card);
      const go = () => { const v = r.value / 70; look(pic, mix(.5, .567, v), mix(.5, .357, v), Math.pow(3.3, v)); read.textContent = (v * 7).toFixed(1); pass.classList.toggle('up', v * 7 >= 1.8); if (v > .985) finish(card, '7 km down. Almost four Grand Canyons deep!'); };
      r.addEventListener('input', go); go();
    },
    crater(card) {
      const box = $('.dark', card), read = $('.read', card), got = new Set();
      box.addEventListener('pointermove', e => { const b = box.getBoundingClientRect(); box.style.setProperty('--x', (e.clientX - b.left) / b.width * 100 + '%'); box.style.setProperty('--y', (e.clientY - b.top) / b.height * 100 + '%'); });
      const found = i => { got.add(i); box.classList.add('f' + i); read.textContent = `Found ${got.size} of 3`; if (got.size === 3) { setTimeout(() => box.classList.add('lit'), 700); finish(card, 'Hello, Happy Face! Its real name is Galle crater.'); } };
      // a lamp moved by a finger also finds things, not only a mouse
      const near = e => { const r = box.getBoundingClientRect(); $$('button', box).forEach((b, i) => { const q = b.getBoundingClientRect(); if (Math.hypot(e.clientX - q.left - q.width / 2, e.clientY - q.top - q.height / 2) < r.width * .07) found(i); }); };
      box.addEventListener('pointermove', near); box.addEventListener('pointerdown', near);
      $$('button', box).forEach((b, i) => {
        b.addEventListener('click', () => found(i));
        b.addEventListener('focus', () => { box.style.setProperty('--x', b.style.left); box.style.setProperty('--y', b.style.top); });
      });
    },
    rocket(card) {
      const r = $('input', card), read = $('.read', card), go = $('.go', card), pic = $('.under', card);
      const set = () => { const v = r.value / 26; read.textContent = r.value; pic.style.filter = `brightness(${.45 + v * .6})`; look(pic, mix(.5, .69, v), mix(.5, .52, v), calm ? 1 : mix(1, 1.3, v)); go.disabled = v < 1; go.textContent = v < 1 ? 'Wait for month 26' : 'Launch!'; };
      r.addEventListener('input', set); go.addEventListener('click', () => { $('.toy', card).classList.add('open'); r.disabled = true; go.style.visibility = 'hidden'; finish(card, 'Liftoff! You are going home.'); }); set();
    }
  };
  $$('.task').forEach(card => toy[card.dataset.task](card));

  /* pictures: the next ones load before the reader gets there; a lost picture is asked for again */
  const wait = $$('main img').filter(m => m.loading === 'lazy'), tries = new Map();
  const load = () => {
    let best = -1, near = 1e9; wait.forEach((m, i) => { const t = (m.closest('section') || m).getBoundingClientRect().top, d = t < -vh ? 1e6 - t : t; if (d < near) { near = d; best = i; } }); if (best < 0) return;
    const m = wait.splice(best, 1)[0]; if (m.complete && m.naturalWidth) return load();
    const img = new Image(), pic = m.closest('picture')?.querySelector('source'), src = pic && matchMedia(pic.media).matches ? pic.getAttribute('srcset') : m.getAttribute('src');
    img.onload = () => { m.loading = 'eager'; if (m.complete && !m.naturalWidth) m.src = m.getAttribute('src'); load(); };
    img.onerror = () => { const n = (tries.get(m) || 0) + 1; tries.set(m, n); if (n < 5) setTimeout(() => { wait.push(m); load(); }, 1500); else load(); }; img.src = src;
  };
  if (!navigator.connection?.saveData) addEventListener('load', () => { for (let i = 0; i < 3; i++) load(); });
  draw();
})();
