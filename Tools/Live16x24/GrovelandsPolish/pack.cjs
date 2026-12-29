// Run with Node and ImageMagick 7 from the project root. No Unity imports needed.
const {execFileSync:exec} = require('node:child_process');
const assert=require('node:assert/strict');
const source='ArtSource/Live16x24/GrovelandsPolish/';
const target='Assets/Resources/Sprites/Live16x24/grovelands-polish.png';
const W=32,H=48,cols=32;
const raw=(args,input)=>exec('magick',args,{input,maxBuffer:32*1024*1024});
const clamp=(x,lo=0,hi=255)=>Math.min(hi,Math.max(lo,x));
const rgb=n=>[n>>16,(n>>8)&255,n&255];
function mix(a,b,w){return [0,1,2].map(k=>Math.round(a[k]*(1-w)+b[k]*w))}
function field(w=W,h=H){return {w,h,data:Buffer.alloc(4*w*h)}}
function read(a,x,y){
 if(x<0||x>=a.w||y<0||y>=a.h)return [0,0,0,0];
 assert(Number.isInteger(x)&&Number.isInteger(y));
 const p=4*(y*a.w+x);return [a.data[p],a.data[p+1],a.data[p+2],a.data[p+3]];
}
function put(a,x,y,c){
 if(x<0||x>=a.w||y<0||y>=a.h)return;
 const i=4*(y*a.w+x);
 a.data[i]=c[0];a.data[i+1]=c[1];a.data[i+2]=c[2];a.data[i+3]=c[3]??255;
}
function blit(a,s,l=0,t=0,opacity=1){
 for(let y=0;y<s.h;y++)for(let x=0;x<s.w;x++){
   let c=read(s,x,y);if(!c[3])continue;
   put(a,x+l,y+t,opacity===1?c:mix(read(a,x+l,y+t),c,opacity));
 }
 return a;
}
function extract(a,l,t,w=W,h=H){let b=field(w,h);for(let y=0;y<h;y++)for(let x=0;x<w;x++)put(b,x,y,read(a,l+x,t+y));return b}
function load(file,w,h){
 const data=raw([source+file+'.png','-depth','8','rgba:-']);
 assert.equal(data.length,w*h*4,file);return {w,h,data};
}
function slice(file,w,h,rows){
 const a=load(file,w,h),out=[];
 for(let v=0;v<rows;v++)for(let u=0;u<4;u++){
    let l=w,t=h,r=0,b=0;
    let y0=Math.round(v*h/rows),y1=Math.round((v+1)*h/rows);
    let x0=Math.round(u*w/4),x1=Math.round((u+1)*w/4);
    if(file==='orchard'){
      if(v===1)y1=695;
      if(v===2){y0=695;x0=[0,347,640,1075][u];x1=[347,640,1075,1448][u]}
    }
    for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){
      if(a.data[(y*w+x)*4+3]<155)continue;
      l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);
    }
    assert.ok(l<r&&t<b);out.push(extract(a,l,t,r-l+1,b-t+1));
 }
 return out;
}
const crowns=slice('crowns',1774,887,2),herbs=slice('choir',1254,1254,4),bank=slice('banks',1254,1254,4);
const orchard=slice('orchard',1448,1086,3);
const cache=new Map();
function scale(a,w,h){
 if(!cache.has(a))cache.set(a,new Map());
 const group=cache.get(a), key=w*1000+h;
 if(group.has(key))return group.get(key);
 const data=raw(['-size',a.w+'x'+a.h,'-depth','8','rgba:-','-filter','Box','-resize',w+'x'+h+'!','-depth','8','rgba:-'],a.data);
 const s={w,h,data};
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const c=read(s,x,y);
   if(c[3]<115)put(s,x,y,[0,0,0,0]);
   else {
    const shade=c[3]<205?.54:1;
    put(s,x,y,c.slice(0,3).map(v=>clamp(Math.round(((v-85)*1.09+85)*shade/5)*5,5)));
   }
 }
 group.set(key,s);return s;
}
// Bend the tips and leave the contact patch anchored to the feet.
function plant(image,w,h,flip=false,wind=0,base=46,a=field()){
 const s=scale(image,w,h);
 if(base>=43)for(let y=-2;y<=2;y++)for(let x=-14;x<=14;x++){
    const r=x*x/185+y*y/7;
    if(r<1&&!read(a,16+x,base-2+y)[3])put(a,16+x,base-2+y,[9,15,24,r<.6?122:70]);
 }
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const c=read(s,flip?w-x-1:x,y);
   if(c[3])put(a,Math.floor((a.w-w)/2)+x+Math.round(wind*(1-y/h)**2),base-h+y,c);
 }
 return a;
}
const frames=[], groups=[];
function add(name,array){
 console.log(name,frames.length,array.length);
 groups.push([name,frames.length,array.length]);
 frames.push(...array);
}
function sequence(n,fn){return Array.from({length:n},(_,i)=>fn(i))}
function tree(i,wind,small){
 if(small)return plant(crowns[i],[30,30,29,20,30,30,29,30][i],[42,38,44,46,38,42,43,44][i],i===4,wind);
 const root=field(96,96);
 // Wide foliage ends on the upper tile. Restrict the lower trunk to
 // its own cell even where the entire row beside it is occupied.
 const split=[.55,.49,.66,.50,.55,.78,.57,.56][i];
 const trunk=[.50,.49,.50,.52,.34,.49,.50,.50][i];
 const s=crowns[i],sy=Math.round(split*s.h);
 const width=[88,92,82,47,87,88,88,84][i];
 const top=scale(s,width,Math.round(46/split));
 const low=scale(s,Math.round(43/(1-split)),Math.round(44/(1-split)));
 const foot=[.51,.5,.5,.47,.36,.49,.48,.51][i];
 for(let y=0;y<46;y++)for(let x=0;x<width;x++){
    let c=read(top,x,y);if(!c[3])continue;
    let dx=Math.round(48-width/2+x+wind*2*(1-y/46));
    // Pull the asymmetrical branch over its own supporting trunk.
    if(i===4)dx+=Math.round(11*(y/46)**3);
    put(root,dx,y+2,c);
 }
 for(let y=0;y<44;y++)for(let x=0;x<32;x++){
    let cy=sy+(s.h-sy)*y/44;
    let center=trunk+(foot-trunk)*(y/44);
    center+=(.5-(i===4?11/width:0)-trunk)*Math.max(0,1-y/15);
    const reach=[.63,.55,.53,.89,.72,.52,.62,.74][i];
    let u=(x-15.5)*(1/width+(reach/32-1/width)*Math.min(1,y/14));
    put(root,32+x,y+48,read(low,Math.floor((center+u)*low.w),Math.floor(cy*low.h/s.h)));
 }
 for(let y=88;y<95;y++)for(let x=33;x<64;x++){
   if((x-48)**2+(y-91)**2*23<220&&!read(root,x,y)[3])put(root,x,y,[10,13,16,104]);
 }
 return root;
}
const treePose=[0,-1,1].map(wind=>sequence(8,i=>tree(i,wind,false)));
function canopy(i,pose,trim=0){
 const a=treePose[pose][i],s=field(),reach=i===3?23:46;
 for(let x=0;x<W;x++)for(let y=0;y<H;y++){
   const side=x<16?1:2;
   let u=32+x;
   if(trim&side)u=Math.floor(48+(x-15.5)*reach/16);
   put(s,x,y,read(a,u,y));
 }
 return s;
}
add('Woodland',sequence(8,i=>tree(i,0,true)).concat(treePose[0].flatMap(a=>sequence(6,k=>extract(a,k%3*W,k<3?0:H)))));
add('FieldEnd',[1,2].flatMap(pose=>sequence(8,i=>tree(i,pose===1?-1:1,true))
 .concat(treePose[pose].flatMap(a=>sequence(3,k=>extract(a,k*W,0))))));
add('WindEnd',[0,1,2].flatMap(p=>[1,2,3].flatMap(t=>sequence(8,i=>canopy(i,p,t)))));

// The four terrain samples are art inputs. Every pair of shared edges
// uses the same seed and endpoints, regardless of the interior variant.
const ground=load('floor',1254,1254);
const samples=sequence(4,i=>scale(extract(ground,627*(i%2)+16,i<2?16:643,595,595),174,174));
function noise(x,y,s){let n=Math.imul(x+19,73856093)^Math.imul(y+67,19349663)^Math.imul(s+17,83492791);n=Math.imul(n^(n>>>16),0x7feb352d);return ((n^(n>>>15))>>>0)/4294967296}
function material(i,x,y,v){
 const c=read(samples[i],(x+Math.floor(noise(v,7,i)*170))%174,(y+Math.floor(noise(v,8,i)*170))%174);
 const base=[0x254d37,0x526831,0x84603c,0x085358][i];
 return mix(rgb(base),c,[.55,.56,.55,.51][i]);
}
function carpet(code,v){
 const nw=code%3,ne=Math.floor(code/3)%3,sw=Math.floor(code/9)%3,se=Math.floor(code/27),a=field();
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
   let u=x/(W-1),t=y/(H-1);
   const edge=Math.min(x,W-1-x,y,H-1-y);
   const seed=v+code*13;
   const fade=Math.min(edge/4,1);
   const grain=noise(x>>1,y>>1,seed)-.5;
   const n=((1-t)*(nw*(1-u)+ne*u)+t*(sw*(1-u)+se*u));
   let q=clamp(n+(grain*.30+.11*Math.sin(x*.52+y*.36))*fade*(n%1?1:0),0,2);
   const i=Math.min(1,Math.floor(q)),frac=clamp((q-i-.20)/.60,0,1);
   const color=mix(material(i,x,y,seed),material(i+1,x,y,seed),frac);
   const boundary=mix(rgb([0x1c392e,0x444f26,0x704532][i]),rgb([0x444f26,0x704532][i]),frac);
   const ink=mix(boundary,color,.75+.21*fade);
   // No fixed sample on any row or column. Feather only along a join.
   put(a,x,y,ink);
 }
 if(code%40===0){
   if(v===3&&code===0)blit(a,scale(bank[12],13,10),4,14,.52);
   if(v===8&&code!==40)blit(a,scale(bank[13],15,10),11,30,.45);
   if(v===7&&code===40)blit(a,scale(bank[14],13,8),v===2?4:14,v===2?32:6,.48);
 }
 return a;
}
function fen(mask,v){
 const a=field();
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
   let dist=100;
   for(const [k,n,r] of [[1,y,x],[2,31-x,y],[4,47-y,x],[8,x,y]])if(mask&k)
     dist=Math.min(dist,n+Math.floor(noise(r>>2,0,k)*3));
   let c=material(3,x,y,v);
   if(dist<12){
     const edge=[0x32482b,0x546933,0x7b843e,0x373c26,0x152f2c,0x317562,0x235c55,0x16514c];
     c=mix(c,rgb(edge[Math.min(dist,7)]),clamp(1-(dist-6)/6,0,1));
     if(dist===5&&noise(x>>1,y>>1,v)>.65)c=rgb(0x74a883);
   }
   put(a,x,y,c);
 }
 if(v===1&&(mask&1)&&mask!==15)blit(a,scale(bank[15],15,11),6,6,.8);
 return a;
}
add('Duff',sequence(81,i=>carpet(i,4)).concat(sequence(36,i=>carpet(40*Math.floor(i/12),i%12))));
function fern(i,wind){
 let v=i%8;
 return i<8?plant(herbs[4+(v%2)],26+v%4,18+(v*5)%11,v>3,wind):
   plant(herbs[6+(v>>2)],v<4?23:18,21+(v%4)*2,v%2,wind);
}
add('Fern',[0,-1,1].flatMap(wind=>sequence(16,i=>fern(i,wind))));
function cut(a,damage,s){
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
   const c=read(a,x,y);
   if(!c[3])continue;
   const d=x-14+Math.floor(Math.sin(y*.4+s)*3);
   if(Math.abs(d)<damage&&y<14+damage*5)put(a,x,y,[0,0,0,0]);
   else if(Math.abs(d)<=damage+1&&y<17+damage*5)put(a,x,y,[178,108,75]);
   else if(damage>1)put(a,x,y,mix(c,[37,19,39],.1*damage));
 }
 return a;
}
// Extend only disclosed ends. Match the binding branch along both sides.
function joined(source,mask,v,damage,wall){
 let a=field();
 const middle=wall?24:29,thickness=wall?10:9;
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
   const dx=Math.abs(x-16),dy=Math.abs(y-middle),vert=((y<middle?1:4)&mask)!==0;
   const hor=((x<16?8:2)&mask)!==0;
   const d=Math.min(vert?Math.abs(x-16-Math.round(Math.sin(y*Math.PI/12)*2)):99,hor?Math.abs(y-middle-Math.round(Math.sin(x*Math.PI/8)*1.8)):99);
   if(d>thickness)continue;
   let color=wall?[0x3a5841,0x36482b,0x553123,0x93532a,0xb07736,0x533122]:
     [0x5a3750,0x854c63,0xa6667c,0xc8807e,0x7b3b56,0x552943];
   put(a,x,y,rgb(d===thickness?0x211524:color[(d+3+Math.floor(noise(x>>1,y>>1,mask)*2))%6]));
 }
 const up=mask&1,down=mask&4;
 if(wall){
   if(up||down)plant(bank[1],24,42,!(v%2),0,up?37:56,a);
   plant(source,32,up?44:39,v%2,0,46,a);
 }else{
   if(up||down){
     plant(orchard[8+v%2],25+2*(v%3),up&&down?52:43,v>1,0,down?50:43,a);
     if(mask&10)plant(orchard[10+v%2],32,23,v%2,0,39,a);
   }else plant(orchard[10+v%2],32,25+(v%3)*3,v>1,0,43,a);
 }
 if(damage)cut(a,damage,v);
 return a;
}
add('Briar',sequence(102,i=>joined(bank[i<96?i%2:(i%3===1?0:1)],i<96?i%16:i<99?5:10,i, i<96?Math.floor(i/16):0,true)));
add('Fan',sequence(8,i=>plant(herbs[10],27+(i%5),26+(i*3)%11,i>3)));

function pillar(i,pose){
 const a=plant(herbs[i],[27,24,29,26][i],45);
 if(pose===-2)return cut(a,3,i);
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
   const c=read(a,x,y);
   if(c[3]!==255||c[1]<c[0]*1.3||c[2]<c[0]*1.36)continue;
   const spot=42-((pose+2*i)%8)*5;
   const bright=pose<0?0:.25+.74*Math.max(0,1-Math.abs(y-spot)/10);
   put(a,x,y,mix([52,45,79],[106,255,227],bright));
 }
 return a;
}
function spring(p){
 const a=plant(herbs[12],32,28,false,0,39);
 for(let y=12;y<39;y++)for(let x=0;x<W;x++){
   const c=read(a,x,y);
   if(!c[3]||!(c[1]>c[0]*1.42&&c[2]>c[0]*1.44))continue;
   if(p<0)put(a,x,y,mix(c,[38,50,55],.73));
   else if(Math.abs((x+2*p)%13-6)<2&&y%4===0)put(a,x,y,mix(c,[162,248,214],.72));
 }
 return a;
}
function bed(ends,v){
 const a=field();
 for(let x=0;x<32;x++)if((x<16?1:2)&ends)
 for(let y=24;y<44;y++)put(a,x,y,rgb([0x39202a,0x846134,0x4e2c24,0x5c342a,0x673e26,0x49222a,0x80502c,0x291624][Math.min(7,Math.floor((y-24)*.4))]));
 plant(bank[v===8?6:v===1?5:4],32,v===8?30:21+v%4,v%2,0,45,a);
 if(v===2||v===4)blit(a,scale(bank[13],16,10),6,19,.67);
 if(v===6)blit(a,scale(bank[14],15,8),10,19,.7);
 return a;
}
function tendril(i){
 const a=plant(herbs[14],24,39,false,[0,1,2,1,0,-1,-2,-1][i%8]);
 if(i>=8)for(let x=4;x<29;x++)for(let y=41;y<47;y++){
    const c=read(a,x,y);
    if(c[3]===255)put(a,x,y,mix(c,[14,63,74],.65));
    else if(y===44&&x%7)put(a,x,y,[82,174,156]);
 }
 return a;
}
add('Pillar',sequence(32,i=>pillar(i>>3,i%8)));
add('ColdPillar',sequence(4,i=>pillar(i,-1)));
add('SplitPillar',sequence(4,i=>pillar(i,-2)));
add('Seep',sequence(6,spring));
add('QuietSeep',[spring(-1)]);
add('LivingSign',[plant(herbs[13],30,38)]);
add('RedFruit',sequence(4,i=>plant(herbs[8],23+i,23+i*2,i%2)));
add('Sundew',sequence(12,i=>plant(herbs[9],28,25+(i%3===1?2:0),i>=6,[-1,0,1][i%3])));
add('RaisedBed',sequence(32,i=>bed(i>>3,i%8)));
add('Pocket',sequence(4,i=>bed(i,8)));
// The finite spring sits inside a circular wet depression in the surrounding moss.
const rim=carpet(40,1),wet=fen(0,0);
for(let y=0;y<H;y++)for(let x=0;x<W;x++){
 const q=((x-16)/16)**2+((y-26)/14)**2+noise(x>>1,y>>1,11)*.26;
 if(q<1.25)put(rim,x,y,q>1?rgb(0x213628):read(wet,x,y));
}
add('WetRim',[rim]);
add('Plot',[0,1].map(i=>{
 let a=carpet(80,5);
 for(let y=0;y<H;y++)for(let x=0;x<W;x++)put(a,x,y,mix(read(a,x,y),[28,25,27],i*.3+.14+(y%12<2?.22:0)));
 return a;
}));
add('Wick',sequence(6,i=>plant(bank[8+(i>=3?2:0)+(i%3===2?1:0)],[11,18,28][i%3],[10,20,38,9,15,28][i])));
add('Inlet',sequence(64,i=>fen(i%16,i>>4)));
add('Voice',sequence(16,tendril));
add('FenVent',[plant(bank[7],31,34),plant(bank[7],30,31,true)]);
add('Outcrop',[plant(herbs[15],32,31)]);
add('Braid',sequence(64,i=>joined(herbs[10],i%16,i>>4,0,false)));
add('CutShelf',sequence(16,i=>joined(herbs[10],i,1,3,false)));
add('BloomCup',sequence(9,i=>{
 const a=plant(herbs[11],30,27+i%3*3,i%2);
 return i<3?a:cut(a,Math.floor(i/3)+1,i);
}));
add('KindlingTuft',sequence(8,i=>{
 const a=plant(bank[2],30,29+(i%4)*4,i%2);
 return i<4?a:cut(a,3,i);
}));
add('ChoirLog',[plant(bank[3],31,22)]);

add('Starapple',sequence(21,i=>plant(orchard[Math.floor(i/3)],30,44,false,[-1,0,1][i%3])));

// Large expanses of a single material share a continuous 8 x 6 patch.
// Cross-fade its last 24 pixels onto the first so it can wrap both ways.
function clearing(i){
 const w=8*W,h=6*H,pad=24,s=field(w,h);
 const tex=scale(extract(ground,(i%2)*627+16,i<2?16:643,595,595),w+pad,h+pad);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const u=Math.min(1,x/pad),v=Math.min(1,y/pad);
   const row=yy=>u===1?read(tex,x,yy):mix(read(tex,x+w,yy),read(tex,x,yy),u);
   let color=v===1?row(y):mix(row(y+h),row(y),v);
   const base=[0x254d37,0x526831,0x84603c][i];
   put(s,x,y,mix(rgb(base),color,.5));
 }
 if(i!==2){
   for(const [n,x,y,sz] of [[12,61,81,14],[13,214,230,14],[14,98,182,18],[12,131,267,11],[14,179,28,12],[13,22,133,10]])
     blit(s,scale(bank[n],sz,Math.round(sz*.81)),x,y,.50);
 }
 return sequence(48,k=>extract(s,(k%8)*W,Math.floor(k/8)*H));
}
add('Clearing',[0,1,2].flatMap(clearing));

function png(a,path){
 raw(['-size',a.w+'x'+a.h,'-depth','8','rgba:-','-strip','PNG32:'+path],a.data);
}
const atlas=field(cols*W,Math.ceil(frames.length/cols)*H);
assert(atlas.h<=2048);
frames.forEach((s,i)=>blit(atlas,s,(i%cols)*W,Math.floor(i/cols)*H));
png(atlas,target);
console.log('Total',frames.length,atlas.w,atlas.h);

