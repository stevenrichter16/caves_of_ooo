// Shape language at the actual 16 × 24 cell. Each row contains six black
// silhouettes and three value sketches. Pipe stdout to magick ppm:-.
const W=16,H=24,cols=9, cell=21, pitch=29, width=cols*cell+4, height=3*pitch+3
const paper=0xf7e7bc, paint=[paper,0x201b2a,0x806460,0xf0ac57]
const output=Buffer.alloc(width*height*3)
function point(x,y,v) { output.writeUIntBE(paint[v],(x+width*y)*3,3) }
for(let j=0;j<height;j++)for(let i=0;i<width;i++)point(i,j,0)
function body(family,n) {
  const grid=new Uint8Array(W*H)
  function dot(x,y,v) {x=Math.round(x);y=Math.round(y);if(x>=0&&x<W&&y>=0&&y<H)grid[x+y*W]=v}
  function disk(x,y,w,h,v) {
    for(let j=Math.ceil(y-h);j<=y+h;j++)for(let i=Math.ceil(x-w);i<=x+w;i++)
      if(((i-x)/w)**2+((j-y)/h)**2<=1.01)dot(i,j,v)
  }
  function brush(v,r,...args) {
    for(let j=2;j<args.length;j+=2) {
      let x=args[j-2],y=args[j-1],a=args[j],b=args[j+1],d=Math.max(1,Math.hypot(a-x,b-y)*2)
      for(let k=0;k<=Math.ceil(d);k++){let t=Math.min(k/d,1);disk(x+t*(a-x),y+t*(b-y),r,r,v)}
    }
  }
  function limb(r,...points){brush(1,r,...points); if(r>1.4)brush(2,r-.9,...points)}
  function plate(x,y,w,h){ disk(x,y,w,h,1);disk(x-.3,y-.4,w-.8,h-.8,2)}
  function rim(...p){brush(3,.68,...p)}
  if(family===0) {
    // Closed log, knuckle walker, lopsided bole, forked shoulders, burden,
    // broad-armed crouch. The sweep must start at different heights.
    if(n===0){limb(2,6,14,5,21);limb(2,10,14,11,20);plate(8,9,5,9);limb(1.5,4,6,2,16);limb(1.5,11,6,14,15);rim(5,3,9,1)}
    if(n===1){limb(1.6,6,14,5,20);limb(1.6,9,14,10,21);plate(7,10,6,6);limb(2,4,9,2,12,2,19);limb(2,12,7,14,11,14,18);plate(5,7,4,4);rim(2,7,5,4,10,6)}
    if(n===2){limb(2,7,12,6,19,4,21);limb(1.6,11,13,12,21);plate(9,10,5,7);limb(3.2,5,7,2,11,3,16);plate(4,6,4,5);limb(1.6,11,7,15,14);rim(1,6,4,2,7,3)}
    if(n===3){limb(1.8,6,11,4,20);limb(2,10,13,11,20);plate(8,12,5,6);limb(2.2,8,10,3,7,2,12,1,16);limb(2,10,10,13,6,14,13);limb(1,4,6,1,2,4,3,6,6);limb(1,10,7,13,2);plate(8,8,3,3);rim(0,5,3,7,5,6);rim(11,5,14,5)}
    if(n===4){limb(2,7,15,4,20);limb(2,10,14,12,21);plate(7,9,7.5,8);plate(10,11,4,4);limb(2,5,10,3,15,7,16);rim(1,7,4,3,10,3)}
    if(n===5){limb(1.9,6,15,5,19,3,21);limb(1.7,9,16,10,20,12,20);plate(7,11,5,6.5);limb(2.2,6,8,2,8,1,14);limb(2.2,10,7,13,6,14,15);plate(11,5,4,3);limb(1.1,9,5,10,2,12,3);plate(4,7,4,3);plate(7,8,3.5,4);rim(0,9,2,6,5,6);rim(9,4,12,3,14,5)}
    if([2,3,5].includes(n)){disk(7.5,9,3,1.5,1);dot(6,9,3);dot(9,9,3)}
  } else if(family===1) {
    // Caved-in chest, long limp arm, bowed whip, blind basket,
    // backward loop and corkscrew. Leave open air inside the lash.
    let c=[7,9,9,7,8,7][n]
    limb(1.3,c,13,5,17,3,21);limb(1.5,c,13,10,17,10,21)
    if(n===0){plate(7,9,5,5);plate(10,6,3,3);limb(1.2,4,10,1,19);limb(.9,10,10,12,14,15,9)}
    if(n===1){limb(1.9,9,5,10,13);plate(9,4,3,4);limb(1.4,8,7,4,11,4,19,1,22);limb(1.4,11,7,15,13)}
    if(n===2){limb(2.1,9,9,7,14);plate(10,8,3.5,3.5);limb(1.4,9,11,12,13,13,17);limb(1.1,7,11,2,9,2,3,6,1,10,3);rim(2,7,2,3,5,1);rim(9,6,12,7)}
    if(n===3){plate(7,8,6,6);limb(1,4,11,2,17);limb(1.2,11,11,14,18);limb(.7,4,4,1,3,1,6);limb(.7,10,4,13,1,15,3)}
    if(n===4){limb(2,7,7,6,13,9,16);plate(10,7,3,4);limb(1.1,7,8,2,7,1,12,4,15);limb(1,10,10,14,7,14,3,8,1);limb(1.3,9,11,12,17);rim(8,5,11,4);rim(1,10,3,7)}
    if(n===5){limb(2,8,7,6,10,9,13);plate(8,5,3,4);limb(1,6,8,1,9,1,5,5,1);limb(1,10,8,14,12,14,18,12,21);rim(2,5,6,1);rim(6,5,9,3)}
    dot(n===5?9:11,n===5?5:8,3)
  } else {
    // Palm, vessel, two listeners, side ear, split flower, scroll with cup.
    limb(1.8,4,21,8,19,8,13);limb(1.4,8,19,12,21)
    if(n===0){plate(8,11,4,5);for(let j=0;j<4;j++)limb(.91,6+j,10,2+4*j,3+(j%2)*2)}
    if(n===1){plate(8,9,6,7);disk(8,5,5,3,0);limb(1,3,7,1,3);limb(1,12,7,15,5)}
    if(n===2){limb(1.5,7,15,4,8);limb(1.4,9,14,12,11);plate(4,6,3.5,5);plate(12,9,3,4);rim(2,4,4,2,6,5);rim(10,7,13,6)}
    if(n===3){limb(1.8,8,16,5,11,5,6);plate(7,7,5,6);disk(11,6,3.1,3.3,0);limb(1,6,17,13,15,14,11);rim(12,3,7,2,5,4,6,8,9,10);dot(11,6,3)}
    if(n===4){plate(7,10,4,5);limb(1.8,7,8,2,6,4,1);limb(1.6,8,8,13,5,12,2);limb(.8,7,10,8,3);rim(2,6,3,3);rim(10,8,13,5)}
    if(n===5){limb(2,8,16,6,13,4,9,6,6);plate(8,6,5,5);disk(9,6,3,3,1);disk(9,6,1.5,1.4,3);limb(1,9,18,12,16,13,11);plate(13,11,2.5,2);rim(4,6,6,3,10,2);rim(11,10,14,10)}
  }
  return grid
}
if(process.argv[2]==="--study"){
  for(const [j,n] of [[0,5],[1,2],[2,3]]){
    const frame=body(j,n); for(let y=0;y<H;y++)console.log([...frame.slice(y*16,y*16+16)].map(v=>".#+*"[v]).join(""))
  }
  process.exit(0)
}
const keep=[[2,3,5],[2,4,5],[2,3,5]]
for(let j=0;j<3;j++)for(let i=0;i<9;i++){
 let a=body(j,i<6?i:keep[j][i-6])
 for(let y=0;y<H;y++)for(let x=0;x<W;x++) {
   let k=a[x+W*y]
   point(x+i*cell+2+(i>=6?4:0),y+j*pitch+3,i>=6?k:Math.min(k,1))
 }
}
process.stdout.write('P6\n'+width+' '+height+'\n255\n')
process.stdout.write(output)
