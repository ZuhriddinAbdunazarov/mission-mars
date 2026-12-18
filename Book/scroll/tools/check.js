/* Opens the book in a real browser, turns every page and takes pictures.
   node Book/scroll/tools/check.js <out folder> [width height] [--turn 12.3,12.5] [--url https://...] [--still] [--all] */
const fs = require('node:fs'), os = require('node:os'), path = require('node:path');
const { spawn } = require('node:child_process'), { pathToFileURL } = require('node:url');
const args = process.argv.slice(2), opt = k => args.includes(k) ? args[args.indexOf(k) + 1] : null, outDir = args[0], W = +args[1] || 1536, H = +args[2] || 695, wait = ms => new Promise(r => setTimeout(r, ms));
const page = (opt('--url') || pathToFileURL(path.join(__dirname, '../dist/index.html')).href) + '?motion=' + (args.includes('--still') ? 'off' : 'on');
(async () => {
  fs.mkdirSync(outDir, { recursive: true });
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'scrollbook-')), proc = spawn(process.env.CHROME_PATH || 'C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new', '--no-first-run', '--remote-debugging-port=0', '--hide-scrollbars', '--user-data-dir=' + profile, `--window-size=${W},${H}`, 'about:blank'], { stdio: 'ignore' });
  let sock; const errors = [];
  try {
    const file = path.join(profile, 'DevToolsActivePort'); for (let i = 0; i < 100 && !fs.existsSync(file); i++) await wait(100); await wait(300);
    const tabs = await (await fetch(`http://127.0.0.1:${fs.readFileSync(file, 'utf8').split('\n')[0].trim()}/json/list`)).json();
    sock = new WebSocket(tabs.find(t => t.type === 'page').webSocketDebuggerUrl); await new Promise(r => sock.addEventListener('open', r)); let id = 0; const w = new Map();
    sock.addEventListener('message', e => { const m = JSON.parse(e.data); if (m.id) { w.get(m.id)(m); w.delete(m.id); } if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description); if (m.method === 'Log.entryAdded' && m.params.entry.level === 'error') errors.push(m.params.entry.text + ' ' + m.params.entry.url); });
    const send = (method, params = {}) => new Promise(r => { const n = ++id; w.set(n, r); sock.send(JSON.stringify({ id: n, method, params })); });
    const run = async expression => { const r = (await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true })).result; if (r.exceptionDetails) throw Error(r.exceptionDetails.exception?.description); return r.result.value; };
    const shot = async name => fs.writeFileSync(path.join(outDir, name + '.jpg'), Buffer.from((await send('Page.captureScreenshot', { format: 'jpeg', quality: 88 })).result.data, 'base64'));
    for (const d of ['Page', 'Runtime', 'Log']) await send(d + '.enable');
    await send('Emulation.setDeviceMetricsOverride', { width: W, height: H, deviceScaleFactor: +opt('--dpr') || 1, mobile: W < 821 }); await send('Page.navigate', { url: page }); await wait(3000);
    const t0 = Date.now(); for (let i = 0; i < 60 && !(await run('!!window.mmBook')); i++) await wait(500); console.log('ready after', ((Date.now() - t0) / 1000 + 3).toFixed(1), 's');
    const { steps } = await run('mmBook.state'); if (opt('--css')) await run(`document.head.insertAdjacentHTML('beforeend','<style>${opt('--css')}</style>')`);
    const cut = () => run(`[...document.querySelectorAll('.book>.page.show')].flatMap(p=>{const b=p.getBoundingClientRect(),bad=[];p.querySelectorAll('.mid,.say,.over,.back,.plate').forEach(m=>{if(m.scrollHeight>m.clientHeight+2||m.scrollWidth>m.clientWidth+2)bad.push(p.dataset.n+' too full '+m.scrollHeight+'>'+m.clientHeight);for(const c of m.children){const r=c.getBoundingClientRect(),mr=m.getBoundingClientRect();if(r.height&&(r.top<mr.top-3||r.bottom>mr.bottom+3)){bad.push(p.dataset.n+' sticks out: '+c.textContent.slice(0,30));break}}});p.querySelectorAll('img').forEach(i=>{if(!i.complete||!i.naturalWidth)bad.push(p.dataset.n+' no picture '+i.src)});return bad})`);
    const turn = opt('--turn');
    if (turn) for (const t of turn.split(',')) { await run(`(()=>{const y=${+t}*mmBook.STEP();window.hold&&clearInterval(window.hold);scrollTo({top:y,behavior:'instant'});window.hold=setInterval(()=>{scrollTo({top:y+(Date.now()%2),behavior:'instant'})},60)})()`); await wait(1300); await shot('turn_' + String(t).padStart(5, '0')); await run('clearInterval(window.hold)'); }
    else for (let i = 0; i < steps; i++) { await run(`scrollTo({top:${i}*mmBook.STEP(),behavior:'instant'})`); await wait(i ? 900 : 1500); const b = await cut(); if (b.length) console.log('PROBLEM', b.join(' | ')); await shot(String(i).padStart(3, '0')); }
    if (args.includes('--play')) {
      console.log(await run(`(async()=>{const W=ms=>new Promise(f=>setTimeout(f,ms)),r={};const c=[...document.querySelectorAll('.book>.page .hunt input')];r.clues=c.length;for(const i of c)for(let d=0;d<10&&!i.closest('.hunt').classList.contains('ok');d++){i.value=d;i.dispatchEvent(new Event('input',{bubbles:true}))}r.door=document.querySelector('.book>.page .nova').textContent;r.boxes=[...document.querySelectorAll('.book>.page .code b')].map(b=>b.textContent).join('');document.querySelectorAll('.book>.page [data-y]').forEach(b=>b.click());r.exam=document.querySelector('.book>.page .score').textContent;
        scrollTo({top:0,behavior:'instant'});await W(1200);for(let i=0;i<5;i++){document.querySelector('.next').click();await W(1500)}r.after5=mmBook.state.pos;document.querySelector('.prev').click();await W(1500);r.back1=mmBook.state.pos;scrollTo({top:mmBook.STEP()*6.6,behavior:'instant'});await W(2200);r.settles=mmBook.state.pos;return r})()`));
      console.log('speed', await run(`(async()=>{const end=mmBook.STEP()*Math.min(24,mmBook.state.steps-1);let n=0,worst=0,slow=0,t0=performance.now(),l=t0;await new Promise(d=>{const f=t=>{n++;const g=t-l;worst=Math.max(worst,g);if(g>34)slow++;l=t;const k=(t-t0)/20000;scrollTo({top:end*k,behavior:'instant'});k<1?requestAnimationFrame(f):d()};requestAnimationFrame(f)});return Math.round(n/20)+' fps, slowest '+Math.round(worst)+' ms, over 34 ms: '+slow+' of '+n})()`));
    }
    console.log(W + 'x' + H, 'stops', steps, '| sideways scroll:', await run('document.documentElement.scrollWidth>innerWidth'), '| errors:', errors.length ? errors : 'none');
  } finally { sock?.close(); proc.kill(); await wait(500); try { fs.rmSync(profile, { recursive: true, force: true }); } catch {} }
})();
