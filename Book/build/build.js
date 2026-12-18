/* Node 22+ and Chrome or Edge. No npm packages needed. */
const fs=require('node:fs');
const os=require('node:os');
const path=require('node:path');
const {spawn}=require('node:child_process');
const {pathToFileURL}=require('node:url');
const {buildBook}=require('./field');
const bookDir=path.resolve(__dirname,'..');
const stem='Mission_Mars_Handbook';
const pause=ms=>new Promise(resolve=>setTimeout(resolve,ms));
function findChrome(){
 const list=[process.env.CHROME_PATH,...[process.env.ProgramFiles,process.env['ProgramFiles(x86)'],process.env.LOCALAPPDATA].filter(Boolean).flatMap(base=>['Google/Chrome/Application/chrome.exe','Microsoft/Edge/Application/msedge.exe'].map(p=>path.join(base,p))),'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome','/usr/bin/google-chrome','/usr/bin/chromium'];
 const found=list.find(exe=>exe&&fs.existsSync(exe));
 if(!found)throw Error('Set CHROME_PATH to a Chrome or Edge executable.');
 return found;
}
async function connect(profile,proc){
 const portFile=path.join(profile,'DevToolsActivePort');
 for(let i=0;i<150;i++){
  if(proc.exitCode!==null)throw Error('Browser exited during startup.');
  if(fs.existsSync(portFile)){
   const port=fs.readFileSync(portFile,'utf8').split(/\r?\n/)[0];
   if(port){const tabs=await (await fetch('http://127.0.0.1:'+port+'/json/list')).json();const page=tabs.find(t=>t.type==='page');if(page)return new WebSocket(page.webSocketDebuggerUrl);}
  }
  await pause(100);
 }
 throw Error('Browser did not open the local print session.');
}
async function run(){
 const profile=fs.mkdtempSync(path.join(os.tmpdir(),'mars-chrome-'));
 const staging=fs.mkdtempSync(path.join(bookDir,'.handbook-'));
 let proc,socket;
 try{
  const book=buildBook(),html=path.join(staging,stem+'.html'),pdf=path.join(staging,stem+'.pdf');
  fs.writeFileSync(html,book.html);
  proc=spawn(findChrome(),['--headless=new','--disable-gpu','--no-first-run','--disable-extensions','--disable-background-networking','--remote-debugging-port=0','--user-data-dir='+profile,'about:blank'],{stdio:'ignore',windowsHide:true});
  socket=await connect(profile,proc);
  await new Promise((resolve,reject)=>{socket.addEventListener('open',resolve,{once:true});socket.addEventListener('error',reject,{once:true})});
  let seq=0;
  const pending=new Map();
  socket.addEventListener('message',e=>{const m=JSON.parse(e.data),p=pending.get(m.id);if(p){pending.delete(m.id);clearTimeout(p.timer);m.error?p.reject(Error(m.error.message)):p.resolve(m.result);}});
  const call=(method,params={})=>new Promise((resolve,reject)=>{const id=++seq;const timer=setTimeout(()=>{pending.delete(id);reject(Error('Browser timed out: '+method));},60000);pending.set(id,{resolve,reject,timer});socket.send(JSON.stringify({id,method,params}));});
  await call('Page.enable');
  const ready=new Promise(resolve=>{const listener=e=>{if(JSON.parse(e.data).method==='Page.loadEventFired'){socket.removeEventListener('message',listener);resolve();}};socket.addEventListener('message',listener)});
  await call('Page.navigate',{url:pathToFileURL(html).href});await ready;
  await call('Emulation.setEmulatedMedia',{media:'print'});
  const evaluate=async expression=>{const result=await call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(result.exceptionDetails)throw Error(result.exceptionDetails.exception?.description||'Layout check failed');return result.result.value;};
  await evaluate('Promise.all([document.fonts.ready,...Array.from(document.images,i=>i.decode())]).then(()=>true)');
  if(process.argv.includes('--check')){
   const issues=await evaluate(`(()=>{
    const issues=[];
    const pages=Array.from(document.querySelectorAll('.page'));
    for(const [i,p] of pages.entries()){
     const box=p.getBoundingClientRect(),foot=p.querySelector('footer')?.getBoundingClientRect(),bottom=foot?foot.top-2:box.bottom;
     if(p.scrollHeight>p.clientHeight+1)issues.push([i+1,'page scroll overflow']);
     for(const el of p.querySelectorAll('*')){
      if(el.closest('footer,svg,.tab')||el.tagName==='SVG')continue;
      const r=el.getBoundingClientRect();
      if(r.bottom>bottom+1||r.left<box.left-1||r.right>box.right+1||r.top<box.top-1){issues.push([i+1,el.tagName,el.className,el.textContent.slice(0,45),Math.round(r.bottom-bottom)]);break;}
     }
    }
    for(const a of document.querySelectorAll('a[href^="#"]'))if(!document.getElementById(a.hash.slice(1)))issues.push(['broken link',a.hash]);
    if(document.querySelector('script')||document.body.innerText.includes('1122'))issues.push(['unexpected script or printed code']);
    return issues;
   })()`);
   if(issues.length)throw Error('Layout issues: '+JSON.stringify(issues));
  }
  const result=await call('Page.printToPDF',{preferCSSPageSize:true,printBackground:true,displayHeaderFooter:false,generateTaggedPDF:true,generateDocumentOutline:true});
  const bytes=Buffer.from(result.data,'base64'),actual=(bytes.toString('latin1').match(/\/Type\s*\/Page\b/g)||[]).length;
  if(actual!==book.count)throw Error('Expected '+book.count+' pages, PDF has '+actual);
  fs.writeFileSync(pdf,bytes);
  fs.renameSync(html,path.join(bookDir,stem+'.html'));fs.renameSync(pdf,path.join(bookDir,stem+'.pdf'));
  console.log(actual+' pages. PDF '+(bytes.length/1048576).toFixed(1)+' MiB. Missing artwork: '+(book.missing.join(', ')||'none')+'.');
 }finally{
  if(socket)socket.close();
  if(proc && proc.exitCode===null){const done=new Promise(resolve=>proc.once('exit',resolve));proc.kill();await Promise.race([done,pause(1500)]);}
  for(const dir of [profile,staging]){try{fs.rmSync(dir,{recursive:true,force:true,maxRetries:6,retryDelay:120});}catch(e){console.warn('Temporary directory still in use: '+dir)}}
 }
}
run().catch(e=>{console.error(e.message);process.exitCode=1});
