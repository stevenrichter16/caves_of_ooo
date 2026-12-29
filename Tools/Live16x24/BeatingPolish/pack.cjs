// Run with Node and ImageMagick 7 from the project root. No Unity imports needed.
const {execFileSync:exec} = require('node:child_process');
const assert=require('node:assert/strict');
const source='ArtSource/Live16x24/BeatingPolish/';
const target='Assets/Resources/Sprites/Live16x24/beating-polish.png';
const W=32,H=48,cols=64;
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

    for(let y=y0;y<y1;y++)for(let x=x0;x<x1;x++){
      if(a.data[(y*w+x)*4+3]<155)continue;
      l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);
    }
    assert.ok(l<r&&t<b);out.push(extract(a,l,t,r-l+1,b-t+1));
 }
 return out;
}
const land=slice('outcrops',1254,1254,4), camp=slice('guest',1254,1254,4);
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
    const shade=c[3]<205 ? .54 : 1;
    put(s,x,y,c.slice(0,3).map(v=>clamp(Math.round(((v-85)*1.09+85)*shade/5)*5,5)));
   }
 }
 group.set(key,s);return s;
}
// Bend the tips and leave the contact patch anchored to the feet.
function prop(image,w,h,flip=false,wind=0,base=46,a=field()){
 const s=scale(image,w,h);
 if(base>=43)for(let y=-2;y<=2;y++)for(let x=-14;x<=14;x++){
    const r=x*x/(w*w*.22)+y*y/7;
    if(r<1&&!read(a,16+x,base-2+y)[3])put(a,16+x,base-2+y,[61,22,45,r<.6?122:65]);
 }
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const c=read(s,flip?w-x-1:x,y);
   if(c[3])put(a,Math.floor((a.w-w)/2)+x+Math.round(wind*(1-y/h)**2),base-h+y,c);
 }
 return a;
}
const frames=[];
function add(name,array){
 console.log(name,frames.length,array.length);
 frames.push(...array);
}
function sequence(n,fn){return Array.from({length:n},(_,i)=>fn(i))}

function noise(x,y,z=0){
 let a=(Math.imul(x+63,73856093)^Math.imul(y+39,19349663)^Math.imul(z+89,83492791));
 a=Math.imul(a^(a>>>16),0x7feb352d);
 return ((a^(a>>>15))>>>0)/4294967296;
}
function tone(c,d){return [0,1,2].map(k=>clamp(Math.round(c[k]+d)))}
function paint(f,w=W,h=H){
 const a=field(w,h);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    let c=f(x,y);
    if(c)put(a,x,y,c);
 }
 return a;
}
function materials(name){
 const a=load(name,1254,1254);
 return sequence(4,i=>extract(a,627*(i%2)+4,627*(i>>1)+4,619,619));
}
const [grains,clay,chalk,water]=materials('flats');
const [kilim,round,bricks,weave]=materials('weavers');
const sandTone=rgb(0xc28452);
const repeat=(n,size)=>((n%size)+size)%size;
function sample(a,x,y){return read(a,repeat(x,a.w),repeat(y,a.h))}
// Wrap across both axes. SandAt advances three tile rows whenever
// another 24-cell run begins, so the right edge meets that offset.
function wrap(src,w,h,shift=0){
 const pad=24,a=scale(src,w+pad,h+pad);
 function col(x,y){
   const t=repeat(y,h);
   return t>=pad?read(a,x,t):mix(read(a,x,t+h),read(a,x,t),t/pad);
 }
 return paint((x,y)=>x>=pad?col(x,y):mix(col(x+w,y-shift),col(x,y),x/pad),w,h);
}
const wind=wrap(grains,24*W,11*H,3*H),clods=wrap(clay,6*W,3*H);
const pan=wrap(chalk,6*W,3*H),brine=wrap(water,8*W,4*H),mason=scale(bricks,88,52);
function sand(x,y){
 const c=mix(sandTone,sample(wind,x,y),.42);
 const grain=noise(x>>1,y>>1);
 return tone(c,(grain-.5)*6+(grain>.985?15:0));
}
function split(a,n){return sequence(n*a.h/H,i=>extract(a,i%n*W,Math.floor(i/n)*H))}
add('Sand',split(paint(sand,24*W,11*H),24));
// Bits follow the visible neighbors in N E S W order.
function edge(m,x,y){
 const u=Math.min(m&8?90:x,m&2?90:31-x);
 const v=Math.min(m&1?90:y,m&4?90:47-y);
 return Math.min(u,v)-Math.max(0,6-u-v);
}
function tileSet(name,variants,fn){
 add(name,sequence(16*variants,k=>fn(k%16,k>>4)));
}
// Choose a neutral edge value on masked pieces which can sit beside
// any slice of the long sand run, especially at corners and intersections.
function dust(x,y,v=0){
 return tone(rgb(0xcf8757),(noise(x>>1,y>>1,v)-.5)*10);
}
function mineral(mask,v,kind){
 return paint((x,y)=>{
    let u=x+(v%6)*W,t=y+Math.floor(v/6)*H;
    const wear=noise(x>>1,y>>1,v),back=dust(x,y,v);
    const d=edge(mask,x,y)+3*(wear-.5);
    let c;
    if(kind==='clay')c=mix(rgb(0xab623f),sample(clods,u,t),.51);
    if(kind==='chalk')c=mix(rgb(0xe5bd87),sample(pan,u,t),.48);
    if(kind==='plate'){
       c=mix(rgb(0xf1d49c),sample(pan,x+(v%2)*W,y+(v>>1)*H),.73);
       if(d>=3&&wear>.955)c=wear>.981?rgb(0xfffce5):rgb(0xa6bac9);
    }
    return mix(back,c,clamp((d+2)/9,0,1));
 });
}
tileSet('Plate',4,(m,v)=>mineral(m,v,'plate'));
function lake(m,v,film){
 return paint((x,y)=>{
    let d=edge(m,x,y)+Math.floor(noise(x>>2,y>>2,v)*3)-1;
    if(m===0)d=Math.floor((1-Math.hypot((x-15.5)/15,(y-24)/19))*13+noise(x>>2,y>>2,v)*2);
    if(d<0)return null;
    const c=sample(brine,x+(v%8)*W,y+Math.floor(v/8)*H);
    // Shoreline pieces share these four sections. Keep the brightest
    // turquoise ripples inside the uninterrupted eight-by-four run.
    if(d<2)return d===0?rgb(0x824438):rgb(0xf9dab1);
    if(film){
       const mud=sample(clods,x+v*W,y+3);
       return mix(mud,c,d<5?.63:noise(x>>3,y>>2,v)>.5?.42:.26);
    }
    if(d<6)return mix(rgb(0x72cab0),c,(d-2)/5);
    return mix(rgb(0x036779),c,m===15?.82:.45);
 });
}
// The three special rim states use the original art and ordinary
// enclosed brine selects the separate ripple group.
tileSet('Pool',4,(m,v)=>m===15?field():lake(m,v,false));
tileSet('Film',4,(m,v)=>lake(m,v,true));
function stone(mask,v,cool=false,foot=false){
 return paint((x,y)=>{
   const d=edge(mask,x,y);
   if(d<1)return null;
   let bottom=!(mask&4),north=!(mask&1),left=!(mask&8),right=!(mask&2);
   const cap=foot?37:bottom?24:49;
   if(foot&&y<26&&!(mask&1))return null;
   const sx=x+(v%4)*22;
   let c=sample(mason,sx,y<cap?y:y-cap+6);
   if(y<cap)c=mix(rgb(0xffbf79),c,.52);
   if(bottom&&y>=cap)c=mix(rgb(0x592733),c,.7);
   if(north&&y===3||left&&x===3)c=rgb(0xffce89);
   if(right&&x>27)c=mix(c,rgb(0x542133),.6);
   if(y===cap-1||bottom&&y===44)c=rgb(0x562437);
   if(y===cap-3)c=rgb(0xf6a259);
   if(d===1)c=rgb(0x412334);
   if(cool){const p=(c[0]+c[1]+c[2])/3;c=mix(c,[p+9,p+4,p+16],.83)}
   return c;
 });
}
tileSet('Wall',4,(m,v)=>stone(m,v));
add('Boulder',sequence(8,i=>prop(land[i%4],32-i%3,31+(i%3)*4,i>3)));
add('Grass',sequence(12,i=>prop(land[8+(i%4)],23+i%5*2,17+(i*7)%14,i%3===0)));
add('Briar',sequence(6,i=>prop(land[12],28+i%4,30+2*(i%3),i>2)));
add('Seam',sequence(4,i=>prop(land[4+i%2],32,28+(i%3)*4,i>=2)));
add('Landmarks',[prop(land[6],23,45),prop(camp[0],32,30),prop(camp[2],26,33),field(),prop(camp[11],32,35)]);
add('Ripples',sequence(32,v=>lake(15,v,false)));
tileSet('Stone',4,(m,v)=>stone(m,v,true));
function oil(m,v,type){
 return paint((x,y)=>{
    const d=edge(m,x,y)-(y<12||y>34?6:2)+Math.floor(noise(x>>2,y>>2,v)*3);
    if(d<0||type===2&&d>3&&noise(x,y,v)<.89)return null;
    const c=sample(brine,x+v*W,y+76),wave=(y+Math.floor(Math.sin((x+v*7)*.35)*2))%14;
    let shade=d<1?0x653544:d<3?0x301e30:wave===5?0x357378:wave===6?0xa76366:wave===7?0x502854:type===0?0x1a1526:0x362235;
    return [...mix(rgb(shade),c,.14),type===2?160:255];
 });
}
for(let i=0;i<3;i++)tileSet(['Seep','Slick','Trace'][i],4,(m,v)=>oil(m,v,i));
function ground(m,v,kind){
 return paint((x,y)=>{
   const u=x+v*W,t=y+v*13;
   const n=noise(x>>1,y>>1,v),d=edge(m,x,y)+Math.floor(n*4)-2;
   const back=dust(x,y,v);
   let c=mix(back,rgb(0x974535),.36);
   if(kind==='gravel'){
     c=mix(back,sample(clods,u,t),.20);
     const dash=noise(x>>2,y>>1,v);
     if(dash>.89)c=tone(c,y%2?-37:28);
   }
   if(kind==='lane'){
     c=mix(back,rgb(0xffc66c),.48);
     if(n>.97)c=tone(c,n>.982?23:-32);
     if(d>3&&d<7)c=tone(c,d===5?-12:7);
   }
   if(kind==='road'||kind==='court'){
     let width=kind==='road'?16:32;
     const p=(x+Math.floor(y/12)*width/2)%width,q=y%12;
     let block=sample(mason,x+v*16,y);
     c=mix(block,rgb(kind==='road'?0xeaad77:0xebbb97),.65);
     const wear=noise(Math.floor((x+Math.floor(y/12)*width/2)/width),Math.floor(y/12),v);
     c=tone(c,(wear-.5)*25+(p===0||q===0?-46:q===1||p===1?24:q===11?-19:0));
     if(wear>.79&&p<3&&q<3)c=tone(c,-26);
     if(kind==='road'&&wear>.94)c=mix(back,c,.39);
   }
   if(kind==='mat'){
     c=mix(sample(rug,66+x+v*W,91+y),rgb(0x944431),.56);
     const seam=edge(m,x,y);
     if(seam<7)c=rgb(seam<2?0x501f34:seam===3||seam===5?0xd59944:0x762730);
     else if(x%8===0 || y%8===0)c=tone(c,8);
   }
   if(kind==='track'&&n>.94)c=tone(c,n>.98?-40:28);
   return mix(back,c,clamp((d+2)/(kind==='mat'?3:8),0,1));
 });
}
tileSet('Track',4,(m,v)=>ground(m,v,'track'));
tileSet('Clay',18,(m,v)=>mineral(m,v,'clay'));
tileSet('Gravel',4,(m,v)=>ground(m,v,'gravel'));
tileSet('ChalkBed',18,(m,v)=>mineral(m,v,'chalk'));
tileSet('Road',4,(m,v)=>ground(m,v,'road'));
tileSet('Court',4,(m,v)=>ground(m,v,'court'));
tileSet('Crest',12,(m,v)=>paint((x,y)=>{
 const t=x+v*W,wave=t*Math.PI/(6*W),base=dust(x,y);
 const ridge=Math.round(19+Math.sin(wave)*7+Math.cos(wave*3)*2);
 const h=y-ridge,n=noise(t>>1,y>>1),d=edge(m,x,y)+n*3;
 const fall=h<0?Math.max(0,(ridge+h)/ridge):1-h/(48-ridge);
 const c=h===0?rgb(0xffedaa):h<0?mix(base,rgb(0xffc057),fall):
   mix(base,rgb(0x802d2d),fall*fall*.86);
 return mix(base,tone(c,(n-.5)*9),clamp(d/6,0,1));
}));
function props(name,s,w,h){
 add(name,sequence(4,i=>prop(s,w-i%2,h-(i%2)*3,i>1)));
}
props('Cairn',camp[5],26,33);
props('FireRing',camp[6],30,23);
props('Peg',camp[7],15,29);
props('Sorting',camp[8],30,24);
props('Shards',camp[9],28,24);
tileSet('Footing',1,m=>stone(m,0,false,true));
props('Waypost',camp[4],28,42);
props('Column',land[7],23,28);
add('Screen',sequence(16,i=>{
 const a=prop(camp[10],32,25+(i>>2),false,0,45);
 for(let x=0;x<32;x++){
   if((x<7&&(i&1))||(x>=25&&(i&2))){
     for(let y=15;y<46;y++)put(a,x,y,read(a,8+x%12,y));
   }
 }
 return a;
}));
const cloth=scale(weave,76,46),rug=scale(kilim,11*W-16,9*H-16);
function fabric(m,v,red){
 return paint((x,y)=>{
   const ex=Math.min(m&8?50:x,m&2?50:31-x);
   const ey=Math.min(m&1?50:y,m&4?50:47-y);
   if(ex<1||ey<1)return null;
   const fy=m&4?y%29:Math.max(0,y-1);
   let c=sample(cloth,(x+v*19)%38,fy);
   if(red&&c[2]>c[0]){
     const k=c[2];c=[Math.min(218,40+k),Math.round(k*.39),Math.round(k*.35)+21];
   }
   if(!(m&1)&&y<6)c=rgb([0,0x422134,0xdb8749,0xffc873,0x9e5037,0x402338][y]);
   if(ex<=4)c=rgb(ex===1||ex===4?0x432436:y%20<4?0xffcd78:ex===2?0xd3893e:0x9d503c);
   if(ey===1)c=rgb(0x422134);
   return c;
 });
}
tileSet('Indigo',4,(m,v)=>fabric(m,v,false));
tileSet('Russet',4,(m,v)=>fabric(m,v,true));
tileSet('Lane',4,(m,v)=>ground(m,v,'lane'));
tileSet('Mat',4,(m,v)=>ground(m,v,'mat'));
add('Guest signs',[prop(camp[3],32,45),field(),field(),prop(camp[13],32,36),prop(camp[12],31,30)]);
function basin(stage){
 const a=prop(camp[stage===1||stage===2?1:0],32,32);
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
   const c=read(a,x,y);if(!c[3])continue;
   if(stage===2&&Math.hypot((x-15)/9,(y-25)/4)<1)
     put(a,x,y,mix(rgb(0x00bfcd),c,.37));
   if(stage>=3&&y>=35&&y<=37)put(a,x,y,rgb(y===37?0x572933:stage===4?0x7deccf:0xffc458));
   if(stage===4&&x>=20&&x<=25&&y>30&&y<42)
     put(a,x,y,rgb(Math.abs(x-22)+Math.abs(y-35)<3?0xffdc80:0x424381));
 }
 return a;
}
add('Basin',sequence(5,basin));
add('Original surface effects',sequence(24,()=>field()));
add('Shelf',[prop(camp[14],32,40)]);
const plaza=scale(round,11*W,7*H);
add('Apron',split(paint((x,y)=>{
 const r=Math.hypot((x-176)/176,(y-168)/168);
 const u=x%W,t=y%H,n=noise(u>>1,t>>1);
 const along=Math.min(x,351-x),across=Math.min(y,335-y);
 const apron=mix(dust(u,t),rgb(0xffc66c),.48*clamp((Math.min(along,across)+n*4)/9,0,1));
 return mix(tone(apron,n>.97?19:0),read(plaza,x,y),clamp((1.03-r)*19,0,1));
},352,336),11));
const carpet=paint((x,y)=>dust(x,y),352,432);
blit(carpet,rug,8,8);
add('Carpet',split(carpet,11));
add('Original scales',[field(),field()]);
assert.equal(frames.length,2396);
add('Rain shoots',sequence(40,i=>{
 const stage=i>>3;
 const a=prop([land[13],land[15],land[14],camp[15],land[12]][stage],
    29,stage===4?28:38,!!(i&4),stage===4?0:[0,1,0,-1][i%4]);
 if(stage===4)for(let x=0;x<W;x++){
   const cut=29+(x>>2)%3;
   for(let y=0;y<cut;y++)put(a,x,y,[0,0,0,0]);
   if(read(a,x,cut)[3])put(a,x,cut,rgb(0xffd59a));
 }
 return a;
}));

// These slots are reserved in BeatingRelief.PolishedFrame. Detect
// clipping, reordering or an unexpected empty source before export.
assert.equal(frames.length,2436);
const reserved=new Set([343,359,375,391,553,2184,2185,...sequence(24,i=>2193+i),2394,2395]);
frames.forEach(({data,w,h},i)=>{
 assert.equal(w,W);
 assert.equal(h,H);
 const visible=data.some((channel,index)=>index%4===3&&channel>0);
 assert.equal(visible,!reserved.has(i),'slot '+i);
});
function png(a,path){
 raw(['-size',a.w+'x'+a.h,'-depth','8','rgba:-','-strip','PNG32:'+path],a.data);
}
const atlas=field(cols*W,Math.ceil(frames.length/cols)*H);
assert(atlas.h<=2048);
frames.forEach((s,i)=>blit(atlas,s,(i%cols)*W,Math.floor(i/cols)*H));
png(atlas,target);
console.log('Total',frames.length,atlas.w,atlas.h);

