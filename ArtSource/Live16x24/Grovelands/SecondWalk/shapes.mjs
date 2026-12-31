import wells from "./well.mjs"
// Node shapes.mjs | magick ppm:- -scale 200% Counters.png
// Working silhouettes before color. 0 is paper, 1/2/3 are core, body, edge.
// The top half of each row shows all six in silhouette, then the three studies below.
const w=648,h=process.argv[2]==="wells"?108:544, plate = new Uint8Array(w*h).fill(0)
const line=(x,y,u,v,r,b,f)=>{
  const n=Math.ceil(Math.hypot(x-u,y-v)*1.35)+1
  for(let i=0;i<=n;i++){
    let t=i/n, X=x+(u-x)*t,Y=y+(v-y)*t,R=Math.max(.6,r+(b-r)*t)
    for(let a=Math.round(X-R);a<=X+R+.5;a++)for(let c=Math.round(Y-R);c<=Y+R+.5;c++)
      if((a-X)**2+(c-Y)**2<=R*R+.1)f(a,c)
  }
}
function draw(row, selected, motif){
  for (let j=0;j<9;j++) {
    const flat=j<6, x0=flat?108*j:216*(j-6)+54, y0=108*row+(flat?0:54)
    const ink=k=>(x,y)=>{if(x>=0&&y>=0&&x<108&&y<54) plate[(y+y0)*w+x+x0]=flat?(k?1:0):k}
    const brush=(k,...p)=>{for(let i=3;i<p.length;i+=3)line(...p.slice(i-3,i-1),...p.slice(i,i+2),p[i-1],p[i+2],ink(k))}
    const shape=(k,...p)=>{for(let i=0;i<p.length;i+=2)brush(k,...p[i],...p[i+1])}
    const box=(k,x,y,b,d)=>{for(let i=0;i<b;i++)for(let l=0;l<d;l++)ink(k)(x+i,y+l)}
    motif(flat?j:selected[j-6],brush,box,shape)
  }
}
if (process.argv[2]==="wells") wells(draw)
else {
// Roof. Slits, a spiral fiddlehead, paired sickles, fruit veil, pierced
// elephant ears, ragged hand. The opening competes with the silhouette.
draw(0,[1,2,5],(j,b,box,s)=>{
  if(j===0)for(let i=0;i<6;i++)b(1,29+i*12,0,5-i*.6,13+i*12,52,1)
  if(j===1){
    b(1,0,51,12,43,31,6,70,12,5,85,12,4,92,22,4,85,33,3,74,32,2,74,24,3)
    for(let i=0;i<6;i++){b(1,12+i*8,40-i*5,3,15+i*7,17-i*3,0);b(1,15+i*8,47-i*5,4,31+i*7,54-i*4,0)}
    b(2,0,43,3,39,28,2,71,9,1,82,10,.5);b(3,74,23,1,74,25,.5)
  }
  if(j===2){
    b(1,0,54,9,35,31,3,72,22,2,96,23,0)
    for(let i=0;i<8;i++){
      let x=9+i*9,y=25+(8-i)**2*.35
      for(const t of [-1,1]){
        let l=22-i*1.6
        b(1,x,y,2,x+6,y+t*l*.52,5-i*.34,x+l*.74,y+t*l,0)
        b(2,x+3,y,1,x+9,y+t*l*.58,1,x+l*.74,y+t*l,.5)
      }
    }
    b(3,3,43,1,37,30,.4,72,21,.4)
    b(1,0,2,7,55,3,0)
    b(1,5,3,6,32,16,0)
  }
  if(j===3){b(1,3,0,7,95,4,3);for(let i=0;i<10;i++)b(1,7+i*10,2,1,13+i*10,17+(i%3)*11,.5,15+i*10,20+(i%3)*11,3)}
  if(j===4){for(let i=0;i<3;i++){b(1,8+i*27,0,8,24+i*27,19+i*3,14,41+i*27,33+i*6,0);b(0,23+i*27,20,2,14+i*27,36,1)}}
  if(j===5){for(let i=0;i<6;i++){
    let y=2+i*8,x=i<4?50+i*14:115-i*11
    b(1,0,30,14,27,y+4,6,x-13,y,4,x,y+2,0)
    b(2,22,25,2,x-17,y,1,x-4,y,0)
    b(3,x-19,y-3,.5,x-14,y-3,.5)
    b(0,x-16,y-4,1,x-18,y+1,0)
  }}
})
// True 16 by 48 shared sockets, x 46..61. Split pipe, open bell, question,
// clinging gills, taper & barb, hem of a cloak. Preserve a root at the joint.
draw(1,[1,2,4],(j,b,box)=>{
  b(1,47,46,0,53,39,4,60,46,0);b(1,52,44,2,57,45,1)
  let path=[
    [53,42,4,54,17,3,48,4,1],
    [53,42,4,51,30,2,56,13,3,53,9,5,48,7,2],
    [53,42,4,51,30,3,57,18,3,57,10,4,54,6,4,49,8,2,49,12,1],
    [53,42,5,50,34,3,55,21,5,56,6,1],
    [53,42,4,56,34,3,51,22,4,50,15,3,57,5,1],
    [53,42,5,52,29,2,54,9,6,54,4,1]][j]
  b(1,...path)
  if(j===0)b(1,54,22,3,58,4,2)
  if(j===1)b(1,54,15,3,60,3,1)
  if(j===3)for(let i=0;i<5;i++)b(1,54,30-i*5,2,47,26-i*5,1)
  if(j===4)b(1,52,24,2,60,14,1)
  if(j===5)b(1,53,10,6,60,20,1)
  const move=(q,r)=>path.map((v,i)=>i%3===2?v*r:i%3===0?v+q:v)
  b(2,...move(-.8,.6));b(3,...move(-1.5,.22))
  b(2,52,38,1,47,45,0);b(3,51,42,.5,49,45,0)
  b(2,54,26,1,59,24,0); b(3,54,25,0,58,24,0)
  if(j===1)b(3,48,7,1,54,8,1,60,3,0)
  if(j===2)b(3,49,11,1,50,7,1,54,5,1)
  if(j===4)b(3,52,23,1,60,14,0)
})
// A distant crown in a real pool. Inverted split, leaning single, many
// thin trunks, fallen log, circular clearing, drowned lace.
draw(2,[0,1,5],(j,b,box)=>{
  if(j===0||j===1){
    b(1,63,54,8,56,39,5,46,30,4,39,12,2,15,3,.5)
    b(1,46,30,4,21,23,2,8,9,.5)
    b(1,36,27,2,15,26,1,1,18,.5)
    b(1,39,15,2,43,2,0)
    if(!j){b(1,55,39,4,76,21,3,81,3,.5);b(1,70,26,2,93,22,1,102,10,.5);b(1,77,15,1,64,5,.5)}
    else b(1,63,54,4,76,45,2,95,41,1)
    b(2,62,54,2,51,36,1,43,29,0)
    for(let i=0;i<6;i++)box(i%3===1?3:2,8+(i*17)%58,7*i+9,7+i*2,1)
  }
  if(j===2)for(let i=0;i<6;i++){let x=10+i*17;b(1,x,53,3,x-5,2,0);b(1,x-2,22,1,x-14,11,0)}
  if(j===3){b(1,0,33,8,62,26,3,103,15,0);b(1,37,29,3,59,47,1,80,50,0);b(1,65,25,3,81,8,.5)}
  if(j===4)for(let i=0;i<14;i++)b(1,54+44*Math.cos(i),27+24*Math.sin(i),6,54+35*Math.cos(i),27+14*Math.sin(i),0)
  if(j===5)for(let i=0;i<5;i++){let x=16+i*20;b(1,x,54,5,x-7,37,2,x+5,24,1,x-8,1,0);b(1,x-6,35,2,x-16,26,1,x-11,13,0);b(2,x-6,36,.5,x,29,0);box(3,x-8,16+i*7,12,1)}
})
// Native wall. Saucer, funnel, escarpment, scallops, buds, apron.
draw(3,[2,3,4],(j,b,box)=>{
  function cap(x,y,w,t){
    for(let i=-w;i<=w;i++){
      let h=Math.round(y+5*(i/w)**2)
      b(1,x+i,h,1,x+i*.35,t,1)
      b(2,x+i,h,1,x+i,h+3,1)
      if((i+w)%4===0)b(2,x+i,h+5,.7,x+i*.35,t,.3)
      box(3,x+i,h+4,1,1)
    }
  }
  if(j===0){cap(50,19,38,36);b(1,51,30,3,49,41,3)}
  if(j===1){b(1,37,15,4,51,37,8,69,16,4);b(1,53,32,4,50,42,2)}
  if(j===2){cap(23,23,15,39);cap(78,20,18,39);cap(46,15,26,40);cap(19,29,8,41)}
  if(j===3)for(let i=0;i<4;i++){cap(17+i*23,18+i%2*4,14,36);cap(20+i*19,28,10,40)}
  if(j===4){cap(45,19,14,39);cap(30,29,9,40);cap(62,27,7,39);cap(74,31,4,40)}
  if(j===5){cap(57,17,25,25);for(let i=0;i<7;i++)b(1,39+i*6,23,2,42+i*6,34+i%3*3,.5)}
})
// Bed. Ricks, woven ridges, collapsed coat, chitin plates, thin cords, rosette.
draw(4,[1,2,3],(j,b,box)=>{
  if(j===0)for(let i=0;i<6;i++)b(1,14+i*15,34,6,18+i*15,17,0)
  if(j===1||j===2||j===3){
    b(1,7,35,0,16,31,5,61,31,5,91,33,j===2?0:4,99,31,0)
    for(let i=0;i<(j===2?6:10);i++){
      let x=12+8*i,y=27+i%3
      b(2,x-2,32,2,x+3,y,4,x+9,y+3,1)
      b(3,x-1,y,1,x+3,y-2,1,x+6,y,0)
      if(j===1)b(1,x,27,1,x-3,22,0)
      if(j===3)b(1,x,y+2,1,x+6,y+4,1,x+4,y+7,0)
    }
    if(j===2)for(let i=0;i<4;i++){b(1,50,26,3,65,27+i*2,1,93,20+i*4,0);b(3,50,26,1,65,27+i*2,.5,87,23+i*3,0)}
  }
  if(j===4)for(let i=0;i<5;i++)b(1,17,26+i*3,1,66,34-i*3,.5,96,27+i,.5)
  if(j===5)for(let i=0;i<8;i++)b(1,18+i*9,32,5,20+i*9,25+i%3*2,2)
})
}
for (let y=107;y<h-1;y+=108)for(let i=0;i<w;i++)plate[y*w+i]=4
const colors=[0xb2b2b2,0x171717,0x565656,0xf9f9f9,0x838383]
const buf=Buffer.alloc(w*h*3)
for(let i=0;i<plate.length;i++)buf.writeUIntBE(colors[plate[i]],3*i,3)
process.stdout.write('P6\n'+w+' '+h+'\n255\n')
process.stdout.write(buf)
