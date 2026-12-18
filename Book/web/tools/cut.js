/* Makes the website pictures from the book art. Run once: node Book/web/tools/cut.js
   Needs sharp, which is already installed in Site/tools. */
const path=require('path'),fs=require('fs');
const root=path.resolve(__dirname,'../../..');
const sharp=require(path.join(root,'Site/tools/node_modules/sharp'));
const img=path.join(root,'Book/img'),out=path.join(root,'Book/web/assets');
const cover=path.join(img,'field/cover.jpg');
// Outlines were traced on enlarged crops: [offset x, offset y, zoom, points]
const A=(p)=>p.map(([x,y])=>[660+x/4,560+y/4]), B=(p)=>p.map(([x,y])=>[660+x/4,900+y/4]), C=(p)=>p.map(([x,y])=>[x/2,1176+y/2]);
const astronaut=[
 ...A([[415,745],[412,700],[440,662],[425,640],[395,600],[350,540],[325,470],[320,400],[330,330],[355,265],[395,205],[440,160],[500,120],[560,97],[630,85],[700,87],[770,102],[840,141],[890,190],[925,245],[945,305],[955,370],[968,385],[968,430],[950,480],[935,520],[920,575],[962,610],[965,640],[955,685],[1000,695],[1020,735],[1060,758],[1085,785],[1090,830],[1118,895],[1140,980],[1170,1060],[1175,1085],[1205,1135],[1210,1190],[1206,1250],[1210,1290],[1199,1350],[1199,1450],[1193,1500],[1168,1545],[1156,1560]]),
 ...B([[1160,200],[1161,250],[1150,310],[1130,370],[1095,402],[1050,411],[1025,405],[1028,480],[1033,590],[1040,690],[1050,735],[1063,780],[1058,830],[1083,900],[1103,980],[1110,1040],[1126,1085],[1113,1125],[1086,1145],[1087,1290],[1103,1400],[1110,1488],[1050,1494],[900,1490],[850,1444],[800,1412],[775,1394],[800,1375],[835,1360],[850,1310],[845,1240],[842,1165],[800,1145],[787,1110],[800,1050],[777,990],[767,880],[732,820],[720,720],[702,640],[687,530],[672,465],[640,510],[610,565],[580,610],[569,690],[571,780],[583,880],[573,930],[543,955],[530,1060],[541,1120],[547,1200],[544,1285],[520,1305],[400,1306],[300,1296],[90,1300],[95,1255],[110,1215],[150,1180],[215,1165],[255,1110],[275,1070],[266,1040],[269,970],[242,955],[217,910],[236,850],[226,790],[217,735],[206,680],[204,600],[236,530],[263,460],[291,380],[326,300],[346,250],[386,190],[406,130],[417,95],[440,20]]),
 ...A([[452,1350],[450,1328],[435,1350],[406,1408]]),
 ...B([[385,90],[353,130],[316,165],[318,220],[299,260],[297,300],[284,321],[251,319],[246,295],[239,288],[241,320],[270,355],[271,375],[250,387],[215,401],[190,397],[141,350],[129,300],[129,220],[151,190],[166,145],[186,120],[180,80],[186,20]]),
 ...A([[180,1400],[191,1330],[216,1310],[226,1260],[236,1250],[256,1170],[281,1100],[306,1060],[321,1000],[341,930],[361,860],[386,830],[401,780]])];
const rocks=[...C([[0,545],[60,520],[75,500],[130,455],[180,455],[240,462],[280,490],[340,470],[360,430],[400,394],[480,410],[500,430],[520,362],[590,294],[640,280],[720,297],[760,347],[800,330],[840,347],[880,337],[940,222],[1040,110],[1080,102],[1140,127],[1190,182],[1210,215],[1265,112],[1300,102],[1400,100],[1600,122],[1680,137],[1760,192],[1880,192],[1872,130],[1900,102],[1940,87],[1980,92],[2010,67],[2048,57]]),[1024,1536],[0,1536]];
const poly=p=>'M'+p.map(a=>a.map(n=>n.toFixed(1)).join(' ')).join('L')+'Z';
const mask=p=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1536"><path d="${poly(p)}" fill="#fff"/></svg>`);
async function cut(p){return sharp(cover).ensureAlpha().composite([{input:await sharp(mask(p)).blur(.6).png().toBuffer(),blend:'dest-in'}]).png().toBuffer();}
(async()=>{
 fs.mkdirSync(out,{recursive:true});
 const top=575,h=1536-top;
 const strip=async b=>sharp(b).extract({left:0,top,width:1024,height:h}).png().toBuffer();
 const ground=await strip(await cut(rocks)),man=await strip(await cut(astronaut)),flip=await sharp(ground).flop().png().toBuffer();
 const canvas={create:{width:3072,height:h,channels:4,background:{r:0,g:0,b:0,alpha:0}}};
 await sharp(canvas).composite([{input:flip,left:0,top:0},{input:ground,left:1024,top:0},{input:flip,left:2048,top:0},{input:man,left:1024,top:0}]).webp({quality:88,alphaQuality:95}).toFile(out+'/ridge-you.webp');
 await sharp(await sharp(canvas).composite([{input:flip,left:0,top:0},{input:ground,left:1024,top:0},{input:flip,left:2048,top:0}]).png().toBuffer()).extract({left:0,top:620,width:3072,height:h-620}).webp({quality:82,alphaQuality:95}).toFile(out+'/ridge.webp');
 // Mars: find the disc in the NASA photo, then clear the black sky round it.
 const mars=path.join(img,'PIA00407.jpg'),{data,info}=await sharp(mars).greyscale().raw().toBuffer({resolveWithObject:true});
 let x0=1e9,x1=0,y0=1e9,y1=0;for(let y=0;y<info.height;y+=2)for(let x=0;x<info.width;x+=2)if(data[y*info.width+x]>40){x0=Math.min(x0,x);x1=Math.max(x1,x);y0=Math.min(y0,y);y1=Math.max(y1,y);}
 console.log('mars disc',x0,x1,y0,y1);
 const cx=(x0+x1)/2,cy=(y0+y1)/2,r=Math.min(x1-x0,y1-y0)/2-7,s=Math.floor(r*2);
 const disc=await sharp(Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${s}" height="${s}"><circle cx="${s/2}" cy="${s/2}" r="${s/2-1}" fill="#fff"/></svg>`)).png().toBuffer();
 await sharp(await sharp(mars).extract({left:Math.round(cx-r),top:Math.round(cy-r),width:s,height:s}).ensureAlpha().composite([{input:disc,blend:'dest-in'}]).png().toBuffer()).resize(1700).webp({quality:88}).toFile(out+'/mars.webp');
 // Earth in the Curiosity photo: the brightest small dot in the sky.
 const e=path.join(img,'PIA17936.jpg'),raw=await sharp(e).greyscale().raw().toBuffer({resolveWithObject:true});let best=[0];
 for(let y=20;y<raw.info.height*.7;y++)for(let x=20;x<raw.info.width-20;x++){const i=y*raw.info.width+x,v=raw.data[i]-raw.data[i+6]/2-raw.data[i-6]/2;if(v>best[0])best=[v,x/raw.info.width,y/raw.info.height];}
 console.log('earth dot',best);
 await sharp(e).webp({quality:90}).toFile(out+'/earth-from-mars.webp');
 for(const k of ['storm','power','air','ice','food','canyon','crater','rocket'])for(let n=1;n<6;n++){const f=k+(n>1?'-'+n:'');await sharp(path.join(img,'field',f+'.jpg')).webp({quality:90}).toFile(`${out}/${f}.webp`);}
 for(const [f,n] of [['PIA22329','nasa-dust'],['PIA24203','nasa-moxie'],['PIA24542','nasa-rover']])await sharp(path.join(img,f+'.jpg')).resize(1200).webp({quality:84}).toFile(`${out}/${n}.webp`);
 fs.copyFileSync(path.join(img,'new/nova.png'),out+'/nova.png');
 const N=180,g=Buffer.alloc(N*N*4);let q=7;for(let i=0;i<N*N;i++){q=q*16807%2147483647;const v=q%256;g[i*4]=g[i*4+1]=g[i*4+2]=v>127?255:0;g[i*4+3]=Math.abs(v-127)/8;}
 await sharp(g,{raw:{width:N,height:N,channels:4}}).png().toFile(out+'/grain.png');
})();
