const {svg,rect,line,text}=require('./diagrams');
// A single entrance, a single exit, and one connected tree of passages.
function maze(){
 const cols=9,rows=6, size=39, open=new Set(),seen=new Set([0]), stack=[0], parents=new Map();
 let seed=1741;
 while(stack.length){
   const a=stack.at(-1), x=a%cols, y=Math.floor(a/cols);
   const neighbors=[[x+1,y],[x,y+1],[x-1,y],[x,y-1]].filter(([i,j])=>i>=0&&i<cols&&j>=0&&j<rows).map(([i,j])=>j*cols+i).filter(i=>!seen.has(i));
   if(!neighbors.length){stack.pop();continue;}
   seed=(seed*16807)%2147483647;
   const b=neighbors[seed%neighbors.length];
   open.add([Math.min(a,b),Math.max(a,b)].join('-'));seen.add(b);parents.set(b,a);stack.push(b);
 }
 let walls='', route=[];
 const edge=(a,b)=>open.has([a,b].join('-'));
 for(let i=0;i<cols*rows;i++){
  let x=15+(i%cols)*size,y=15+Math.floor(i/cols)*size;
  if(i<cols)walls+=`M${x} ${y}h${size}`;
  if(i%cols===0&&i>0)walls+=`M${x} ${y}v${size}`;
  if(i%cols===cols-1?i!==cols*rows-1:!edge(i,i+1))walls+=`M${x+size} ${y}v${size}`;
  if(i>=cols*(rows-1)||!edge(i,i+cols))walls+=`M${x} ${y+size}h${size}`;
 }
 for(let i=cols*rows-1;i!==undefined;i=parents.get(i))route.unshift([15+(i%cols+.5)*size,15+(Math.floor(i/cols)+.5)*size]);
 const base=rect(0,0,381,264,'#f7e4bd',6)+line(walls,'#7d4938',3);
 const answer=line('M0 34.5 L'+route.map(p=>p.join(' ')).join(' L')+' L381 229.5','#126c78',4);
 return [svg(381,264,base,'Rover maze. Enter at the upper left and leave at the lower right.'),svg(381,264,base+answer,'Solution route from entrance to exit.')];
}
const words=['SHELTER','ORBIT','MOXIE','ROVER','SOL','ICE'];
function wordSearch(){
 const grid=['SHELTERDNA','KBVCAOIYRP','OMXJPRCXED','RBOALBEWTG','BFXSKICBNV','IUIGQTTASZ','TCEMRHPOLO','WROVERQUSL','AFDGBWYMJC','SOLDNXKPHA'].map(s=>s.split(''));
 // Two down the left/middle and three across, plus one vertical at the top.
 words.forEach((word,i)=>{const [r,c,dr,dc]=[[0,0,0,1],[2,0,1,0],[2,2,1,0],[7,1,0,1],[9,0,0,1],[1,6,1,0]][i];[...word].forEach((l,n)=>grid[r+dr*n][c+dc*n]=l);});
 return grid.flat().map(l=>`<span>${l}</span>`).join('');
}
module.exports={maze,wordSearch,words};
