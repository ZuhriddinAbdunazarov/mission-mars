/* Takes pictures of the whole page and tests it in a real browser.
   node Book/web/tools/check.js <out folder> [width height] [--play] [--only id,id] [--calm] [--no3d] [--slow] */
const fs = require('node:fs'), os = require('node:os'), path = require('node:path');
const { spawn } = require('node:child_process'), { pathToFileURL } = require('node:url');
const args = process.argv.slice(2), outDir = args[0], W = +args[1] || 1536, H = +args[2] || 695;
const only = args.includes('--only') ? args[args.indexOf('--only') + 1].split(',') : null;
const page = args.includes('--url') ? args[args.indexOf('--url') + 1] : pathToFileURL(path.join(__dirname, '../dist/index.html')).href, wait = ms => new Promise(r => setTimeout(r, ms));
const exe = [process.env.CHROME_PATH, 'C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe'].find(p => p && fs.existsSync(p));
(async () => {
  fs.mkdirSync(outDir, { recursive: true });
  const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'marsbook-')), proc = spawn(exe, ['--headless=new', ...(args.includes('--no3d') ? ['--disable-3d-apis'] : []), '--no-first-run', '--remote-debugging-port=0', '--hide-scrollbars', '--user-data-dir=' + profile, `--window-size=${W},${H}`, 'about:blank'], { stdio: 'ignore' });
  let sock; const errors = [], outside = [];
  try {
    const file = path.join(profile, 'DevToolsActivePort'); for (let i = 0; i < 100 && !fs.existsSync(file); i++) await wait(100); await wait(200);
    const tabs = await (await fetch(`http://127.0.0.1:${fs.readFileSync(file, 'utf8').split('\n')[0].trim()}/json/list`)).json();
    sock = new WebSocket(tabs.find(t => t.type === 'page').webSocketDebuggerUrl); await new Promise(r => sock.addEventListener('open', r));
    let id = 0; const waiting = new Map();
    sock.addEventListener('message', e => { const m = JSON.parse(e.data); if (m.id) { waiting.get(m.id)(m); waiting.delete(m.id); } if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text); if (m.method === 'Log.entryAdded' && m.params.entry.level === 'error') errors.push(m.params.entry.text + ' ' + (m.params.entry.url || '')); if (m.method === 'Network.requestWillBeSent' && /^http/.test(m.params.request.url)) outside.push(m.params.request.url); });
    const send = (method, params = {}) => new Promise(r => { const n = ++id; waiting.set(n, r); sock.send(JSON.stringify({ id: n, method, params })); });
    const run = async expression => { const r = (await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true })).result; if (r.exceptionDetails) throw Error(r.exceptionDetails.exception?.description); return r.result.value; };
    const shot = async name => { const r = await send('Page.captureScreenshot', { format: 'jpeg', quality: 84 }); fs.writeFileSync(path.join(outDir, name + '.jpg'), Buffer.from(r.result.data, 'base64')); };
    for (const d of ['Page', 'Runtime', 'Log', 'Network']) await send(d + '.enable');
    await send('Emulation.setDeviceMetricsOverride', { width: W, height: H, deviceScaleFactor: 1, mobile: W < 821 });
    await send('Emulation.setEmulatedMedia', { features: [{ name: 'prefers-reduced-motion', value: args.includes('--calm') ? 'reduce' : 'no-preference' }] });
    const slow = args.includes('--slow'); // a slow phone connection: 1.6 Mbit/s (needs --url)
    if (slow) await send('Network.emulateNetworkConditions', { offline: false, latency: 150, downloadThroughput: 200000, uploadThroughput: 90000 });
    await send('Page.navigate', { url: page }); await wait(2500);
    if (slow) { await shot('00_after_2.5_seconds'); await wait(20000); console.log('Mars is there after, sharp after (ms):', await run('[mmOrbit.first, mmOrbit.sharp].map(Math.round)')); }
    // every section: its top, or several stops when it is pinned
    const list = await run(`[...document.querySelectorAll('main section,footer')].map(s=>{const r=s.getBoundingClientRect(),y=r.top+scrollY,pin=s.querySelector('.pin');const n=s.classList.contains('tale')?6:s.classList.contains('flight')?4:s.classList.contains('orbit')?5:1;return {name:(s.closest('article')?.id||'')+'_'+(s.className.split(' ')[0]||s.tagName),y:pin?[...Array(n)].map((_,i)=>y+(r.height-innerHeight)*(s.classList.contains('orbit')?i/4:(i+.5)/n)):r.height>innerHeight*1.5?[y,y+r.height-innerHeight]:[Math.max(0,y+(r.height-innerHeight)/2)]}})`);
    let n = 0;
    for (const s of list) for (const y of s.y) {
      n++; if (only && !only.some(o => s.name.includes(o))) continue;
      await run(`scrollTo(0,${y})`); await wait(args.includes('--calm') ? 350 : 1250); await shot(`${String(n).padStart(2, '0')}_${s.name}`);
      const bad = await run(`[...document.querySelectorAll('h1,h2,h3,p,dd,dt,a.btn,button,label')].filter(e=>{const r=e.getBoundingClientRect();return r.width&&r.bottom>0&&r.top<innerHeight&&e.checkVisibility({opacityProperty:true,visibilityProperty:true})&&(r.left<-1||r.right>innerWidth+1||(e.closest('.pin')&&(r.top<0||r.bottom>innerHeight)))&&!e.closest('.top,.skip')}).map(e=>e.className+' '+e.textContent.trim().slice(0,30))`);
      if (bad.length) console.log('CUT', s.name, bad.join(' | '));
    }
    console.log('page wider than the screen:', await run('document.documentElement.scrollWidth>innerWidth'), '| broken pictures:', await run(`[...document.images].filter(i=>i.complete&&!i.naturalWidth).map(i=>i.src)`));
    if (args.includes('--play')) {
      const out = await run(`(async()=>{const r={},W=ms=>new Promise(f=>setTimeout(f,ms)),card=k=>document.querySelector('[data-task='+k+']'),fire=(e,v)=>{e.value=v;e.dispatchEvent(new Event('input',{bubbles:true}))};
        const c=[...card('storm').querySelectorAll('input')];for(const i of c)for(let d=0;d<10&&!i.parentElement.classList.contains('ok');d++)fire(i,d);
        const rub=card('power').querySelector('.rub');for(let i=0;i<6;i++)rub.dispatchEvent(new KeyboardEvent('keydown',{key:' ',bubbles:true}));
        const h=card('air').querySelector('.hold');h.dispatchEvent(new KeyboardEvent('keydown',{key:' ',bubbles:true}));await W(5200);h.dispatchEvent(new KeyboardEvent('keyup',{key:' '}));
        fire(card('ice').querySelector('input'),100);card('food').querySelectorAll('input').forEach(i=>fire(i,100));fire(card('canyon').querySelector('input'),70);
        card('crater').querySelectorAll('button').forEach(b=>b.click());fire(card('rocket').querySelector('input'),26);card('rocket').querySelector('.go').click();await W(1400);
        document.querySelectorAll('.task').forEach(t=>r[t.dataset.task]=t.querySelector('.done').textContent);return r})()`);
      console.log(out);
      for (const k of Object.keys(out)) { await run(`(()=>{const r=document.querySelector('[data-task=${k}]').getBoundingClientRect();scrollTo(0,scrollY+r.top+(r.height-innerHeight)/2)})()`); await wait(1200); await shot('play_' + k); }
      const pager = await run(`(async()=>{const W=ms=>new Promise(f=>setTimeout(f,ms)),t=document.querySelector('.tale'),now=()=>[...t.querySelectorAll('li')].findIndex(l=>l.classList.contains('on'));scrollTo(0,scrollY+t.getBoundingClientRect().top+10);await W(600);const o=[now()];for(let i=0;i<4;i++){t.querySelector('.fwd').click();await W(1300);o.push(now())}t.querySelector('.prev').click();await W(1300);o.push(now());return o.join(' ')})()`);
      console.log('story buttons (want 0 1 2 3 4 3):', pager);
      console.log('speed', await run(`(async()=>{const H=document.body.scrollHeight;let n=0,worst=0,slow=0,t0=performance.now(),l=t0;await new Promise(d=>{const f=t=>{n++;const g=t-l;worst=Math.max(worst,g);if(g>34)slow++;l=t;const k=(t-t0)/25000;scrollTo(0,H*k);k<1?requestAnimationFrame(f):d()};requestAnimationFrame(f)});return Math.round(n/25)+' fps, slowest frame '+Math.round(worst)+' ms, frames over 34 ms: '+slow+' of '+n})()`));
    }
    console.log('errors', errors.length ? errors : 'none', '| outside requests', outside.length ? outside : 'none', '| pictures', n);
  } finally { sock?.close(); proc.kill(); await wait(500); try { fs.rmSync(profile, { recursive: true, force: true }); } catch {} }
})();
