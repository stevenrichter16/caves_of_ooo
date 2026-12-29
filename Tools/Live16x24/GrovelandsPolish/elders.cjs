// Original 16-pixel-scale Grovelands trees. Run with Node and ImageMagick 7.
// Coordinates are measured up from the foot. Bark ridges run continuously
// between branches, so no vertical repeat is visible when the camera pans.
const {execFileSync} = require('node:child_process');
const {sin,cos,hypot,floor,round,abs,max,min,exp} = Math;
const W=96,H=768,N=4;
const out=Buffer.alloc(N*W*H*4);
const ramp=s=>s.split(' ').map(n=>parseInt(n,16));
const wood=ramp('121a21 201924 32202b 44262a 59302b 703c2c 88492d a45e35 bf7940 d89b51 f4c46e');
const leaf=ramp('102326 143432 204436 345931 506f31 739038 97af43 bacc5b d9e789');
const fungus=ramp('311c28 602c29 9b4629 cb6433 ed9341 f8c570 ffe5a4');
let state=0;
function random(){state=(Math.imul(1664525,state)+1013904223)>>>0;return state/4294967296}
function noise(x,y){
 let k=(Math.imul(89173,x)^Math.imul(13441,y))|0;
 k=Math.imul(k^(k>>>13),0x45d9f3b);
 return ((k^(k>>>16))&1023)/1024;
}
function elder(v) {
 state=(v+7)*17387;
 function put(x,y,c,a=255){
  x=round(x)+W/2;y=round(y);
  if(x<0||x>=W||y<0||y>=H)return;
  const i=((H-y-1)*N*W+v*W+x)*4;
  out[i]=c>>16;out[i+1]=c>>8;out[i+2]=c;out[i+3]=a;
 }
 function oval(x,y,w,h,c,a=255){
  for(let j=-floor(h);j<=h;j++){
   const r=round(w*Math.sqrt(1-j*j/(h*h)));
   for(let i=-r;i<=r;i++)put(x+i,y+j,c,a);
  }
 }
 // Follow a tapered path with highlights on its lit edge.
 function ribbon(points,pal,shade=0) {
  for(let p=0;p<points.length-1;p++){
   const [x,y,r]=points[p], [x1,y1,r1]=points[p+1];
   const dx=x1-x,dy=y1-y,len=hypot(dx,dy);
   const side=dy+dx*.32<0?-1:1;
   for(let s=0;s<=len*2;s++){
    let t=s/(len*2),w=r+(r1-r)*t;
    for(let i=-w;i<=w;i+=.5){
     const u=i/max(.1,w);
     let b=floor(4+3*cos(2.4*(u+.32))+shade+random()*1.6);
     if(abs(i)>w-.6&&w>1)b=0;
     put(x+dx*t+dy/len*i*side,y+dy*t-dx/len*i*side,pal[max(0,min(pal.length-1,b))]);
    }
   }
  }
 }
 const vine=(x,y,n)=>{
  for(let i=0;i<n;i++){
   const q=x+round(sin(i*.16)*.9+sin(i*.31)*.65);
   put(q,y-i,leaf[1]); if(i%4!=2)put(q-1,y-i,leaf[3]);
   if(random()<.2) {let s=random()<.5?-1:1;put(q+s,y-i,leaf[5]);put(q+2*s,y-i-1,leaf[4]);}
  }
  put(x,y-n,0x9abe85);
 };
 function tuft(x,y,r) {
  for(let n=0;n<r*1.4;n++){
   let u=round((random()-.5)*2*r),h=r*.38*(1-u*u/(r*r));
   let xx=x+u,yy=y+round(h+random()*3)-1;
   let a=1+floor(random()*3);
   oval(xx,yy-1,a+1,a,leaf[0]);
   oval(xx,yy,a,a,leaf[2]);
   oval(xx-1,yy+1,a-1,.9,leaf[3+floor(random()*3)]);
   if(random()<.7)put(xx-1,yy+2,leaf[6]);
   if(random()<.17)vine(xx,yy-1,3+floor(random()*13));
  }
 }
 function fern(x,y,s) {
  for(let i=0;i<6;i++){
   let k=i/6,span=3+10*k;
   for(let j=0;j<=span;j++){
    let t=j/span,xx=x+s*round(j),yy=y+round((11-8*k)*t+sin(t*2.9)*4-6*k*t*t);
    put(xx,yy-1,leaf[1]);put(xx,yy,leaf[4+floor(3*t)]);
    if(j%2&&t>.2){put(xx,yy-2,leaf[2]);put(xx+s,yy-2,leaf[3]);}
   }
  }
 }
 function shelf(x,y,s,r){
  for(let i=-r;i<=r;i++){
   let u=i/r,h=round((1-u*u)*r*.36), xx=x+i*s;
   for(let j=-h-1;j<=h;j++)put(xx,y+j,fungus[j==h?5:j==h-1?4:j>=0?3:j==-h-1?0:1]);
   if(i%3==0)put(xx,y+h-1,fungus[6]);
  }
 }
 const phase=v*1.6, lean=[-1,1,-1,1][v];
 const center=y=>lean*(3*sin(.033*y)+2.3*sin(.012*y+phase)+min(1,y/70)*4*sin(y*.014+phase))-.8*sin(phase);
 const radius=y=>[17,15,18,16][v]+6*exp(-y/20)-min(y/115,3)+sin(y*.073+phase)*.9+cos(.032*y);
 // Low shadow, trailing roots, antler-like lateral limbs and hanging gardens.
 for(let j=0;j<5;j++)oval(0,7+j,29-j*2,5,0x0c171b,63+j*21);
 for(let y=52+v*19,i=0;y<H;y+=62+floor(random()*52),i++) {
  let s=(i%2?-1:1)*lean, x=center(y),tip=s*(29+floor(random()*8));
  const q=x+s*20;
  ribbon([[x,y-13,8],[q,y+3,5],[q+s*4,y+9,4],[tip,y+14,3],[tip+s*4,y+26,1],[tip+s*2,y+33,.5]],wood,-2);
  ribbon([[q,y+3,3],[tip,y+7,1],[tip+s*6,y+12,.7]],wood,-1);
  vine(tip,y+11,13+floor(random()*27));
  if(i%3!=1) {
   tuft(tip,y+20,7);tuft(q+s*4,y+13,8);tuft(tip+s*3,y+27,5);
  } else {fern(tip,y+14,-s);shelf(tip,y+18,s,4);}
  tuft(q,y+6,6);vine(q+s*3,y+4,14+floor(random()*38));
 }
 // A fluted cylinder. Offset long ridges around knots, then chip them
 // with short dark grooves and bands of reflected light.
 const knots=[];
 for(let y=29+v*9;y<H;y+=42+floor(random()*41))
  knots.push([round(center(y)+radius(y)*(random()-.5)),y,3+floor(random()*3)]);
 for(let y=6;y<H;y++){
  const mid=center(y),rad=radius(y);
  let turn=2.4*sin(y*.046+phase)+1.3*cos(y*.086)+.7*sin(y*.144);
  for(let x=floor(mid-rad)-2;x<mid+rad+2;x++){
   let u=(x-mid)/rad,edge=rad*(1-abs(u))+.6*sin(y*.22+x*.3)+.4*noise(x,y);
   if(edge<0)continue;
   let bend=0;
   for(const [kx,ky,r] of knots)if(abs(ky-y)<r*5) {
    const dx=(x-kx)/r,dy=(y-ky)/(2.5*r);
    bend+=r*1.9*dx*exp(-.64*dx*dx-dy*dy);
   }
   let f=x-mid-turn-bend+1.3*sin(.13*x+.027*y)+.23*sin(.45*y+x);
   let grain=sin(f*1.27+.54*sin(.09*y))+sin(f*.68+y*.025)*.7;
   let cut=noise(floor(f*1.5),floor((y+7*sin(f*2))/9));
   let sun=max(0,cos((u+.36)*2.02)), dapple=max(0,sin(x*.16-y*.09+phase)+.45);
   let tone=2+3.5*sun+1.46*grain+1.6*(cut-.5)+sun*dapple;
   if(cut<.095)tone-=2.2;
   if(edge<1.1)tone=.5;
   else if(edge<2.1)tone=u<0?6:2;
   let c=wood[max(0,min(10,floor(tone)))];
   let lichen=sin(y*.15+x*.83)+cos(y*.21-x*.36)+noise(x,y)*.95;
   if(lichen>2&&edge>1&&grain>.04)c=leaf[2+floor(sun*2+noise(x,y)*2)];
   put(x,y,c);
  }
 }
 for(const [x,y,r] of knots){
  oval(x,y,r,1.85*r,wood[6]);oval(x,y+1,r-1,1.72*r,wood[2]);
  oval(x+1,y+1,r-2,1.28*r,wood[0]);
  oval(x,y-r,r-2,1,wood[4]);
  if(random()<.75)tuft(x-1,y-r*1.55,r-1);
 }
 for(let y=13+floor(random()*14),i=0;y<H;y+=33+floor(random()*50),i++){
  let s=lean*(i%2?-1:1),x=center(y)+s*(radius(y)-1);
  if(i%3===1){tuft(x,y,5);fern(x,y+1,s);vine(x+s*3,y,18);continue;}
  for(let j=0,n=2+floor(random()*3);j<n;j++)
   shelf(x+s*(j%2+1),y+j*5,s,2+floor(random()*3));
 }
 for(let i=0;i<4;i++){
  let s=i%2?1:-1,y=48+v*4+72*i;
  let x=center(y)+s*radius(y)*.75;
  ribbon([[x,y+19,1],[x+s*2,y+12,1.5],[x,y+4,1.6],[x-s*9,y-3,1.3],[x-s*12,y-10,.5]],leaf,-2);
  tuft(x+s*2,y+7,4); vine(x,y+5,8+floor(random()*20));
 }
 // Buttresses converge on the single solid cell. Long roots reach out
 // into the ground without widening the collision footprint.
 for(let k of [-1,1,-.63,.6,-.25,.19]){
  let s=k<0?-1:1, x=round(27*k),y=round(3+abs(k)*6);
  const start=round(20+abs(k)*16+random()*7);
  ribbon([[k*14+center(start),start,1],[k*12+center(20),20,3.2],[k*17,11,4.3],
          [x,y,2.9],[x+4*s,y-2,1.5],[x+s*(6+floor(random()*4)),max(1,y-3),.5]],wood,0);
  if(abs(k)>.6)tuft(x,y,4);
 }
 fern(-17,8,-1);fern(14,7,1);shelf(9,10,1,3);
 // Cooler, quieter ridges far up the trunk.
 for(let y=0;y<H;y++)for(let x=0;x<W;x++){
  const i=((H-1-y)*N*W+v*W+x)*4;
  if(out[i+3]===0)continue;
  const mist=min(.45,y*.0016);
  for(let k=0;k<3;k++)out[i+k]=round(out[i+k]*(1-mist)+[31,68,60][k]*mist);
 }
}
for(let v=0;v<N;v++)elder(v);
execFileSync('magick',['-size',N*W+'x'+H,'-depth','8','rgba:-','-strip','PNG32:Assets/Resources/Sprites/Live16x24/grovelands-elders.png'],{input:out});
