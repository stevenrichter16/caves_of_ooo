// Each piece is drawn once at physical size. Adjacent owners share a
// silhouette but keep independent footprints, sorting and visibility.
import {Sheet} from './ink.mjs';
import {wood,cloth,dye,edge,plank,post} from './theatre.mjs';
const {round,sin,PI}=Math;
const clay=[0x321727,0x4b2131,0x753235,0x9b4335,0xc25e37,0xe6873d,0xffb350,0xffde8e];
const moss=[0x192226,0x242534,0x39403a,0x67603d,0x9b8145,0xc2aa66,0xf0cb82,0xfade9e];

// The recess is the shadow behind a fitting. The back, posts and cover
// belong to the same footprint and cannot obstruct the path in front.
function recess(p,h,side) {
    for(let x=0;x<p.w;x++) {
        const u=(x+.5)/p.w, rim=sin(u*PI);
        const height=round(h-1.9*rim+.66*sin(x*.67));
        p.box(x,0,1,height,edge);
        p.box(x,0,1,round(1.31+(1-rim)*4),0x421c34);
        if(x%5===2 || (x-1)%5===2)
            p.box(x,0,1,round((1-rim)*6+1),x%5===2?0x763541:0xab5040);
        const foot=side?u:1-u;
        if(foot<.25)p.box(x,0,1,height,0x261421,178);
    }
}

// Horizontal weft and a worn border. These lie flat, with the tassels
// pointing out into real, traversable floor.
export function runner(i) {
    const p=new Sheet(32,24), colors=[dye,moss,dye,wood][i];
    const h=[12,16,14,12][i], w=[28,21,19,24][i],left=[2,10,1,4][i];
    for(let x=0;x<w;x++) {
        const u=x+left, side=Math.min(x,w-1-x);
        let offset=i===2?Math.floor(x/10):0;
        p.box(u,offset,1,h+2,edge,149);
        p.box(u,offset,1,h,colors[side<2?1:3]);
        p.box(u,offset,1,h-2,colors[side===2?5:side===0?1:x%6===0?3:4]);
        if(side===3 || side===6)p.box(u,offset,1,h-1,cloth[4]);
        p.dot(u,offset+3,colors[2]);
        p.dot(u,offset+h-4,side>1&&x%2?cloth[4]:colors[2]);
        p.dot(u,offset+h-2,colors[2]);
        if(x%2)p.box(u,offset+h,1,1+(x%3?1:0),cloth[3]);
    }
    return p;
}

export function drape(style) {
    const p=new Sheet(32,24);
    if(style!==2)recess(p,14,style===1);
    post(p,0,0,23,4);post(p,28,1,22,4);
    // Two separate lengths, a central dip and a persistent crease where
    // the loose free edge overturns. Nothing pierces the wall above.
    for(let x=3;x<29;x++){
        const t=(x-3)/25, y=2+round(3.32*sin(t*PI));
        p.dot(x,y-1,edge);p.dot(x,y,wood[6]);
        if(x===4 || x===16 || x===17 || x===27)continue;
        const left=x<16;
        const scale=left===(style===1)?dye:cloth;
        const height=(left?style===1?13:10:style===2?12:14)+round(sin(x*.78));
        const light=round(3.4+sin(x*1.23)+.75*sin(x*.4));
        p.box(x,y+1,1,height,scale[light]);
        p.dot(x,y+1,scale[6]);p.dot(x,y+2,scale[5]);
        p.dot(x,y+height+1,edge);
        p.dot(x,y+height-1,scale[light+1]);
        if([6,14,19,25].includes(x))p.box(x,y-2,1,4,wood[2]);
    }
    if(style===0)basket(p,2,15,11,9);
    if(style===2)bowl(p,19,17,11);
    return p;
}

export function rug(i) {
    const p=new Sheet(16,24);
    p.box(0,10,16,12,edge);
    for(let x=1;x<15;x++) {
        p.box(x,11,1,10,dye[(i+x)%5===2?5:3]);
        if(x===2||x===13||x===7)p.box(x,11,1,10,cloth[4]);
        if((i+x)%2===0)p.dot(x,22,cloth[3]);
    }
    p.box(2,19,12,1,cloth[2]);
    return p;
}

// Three graded drums to the west of the maker. The hoop being lashed
// to the east still shows all the way through to the moss.
export function hoops() {
    const p=new Sheet(48,24);

    recess(p,16,false);
    // Linen held apart from the frame at the pegs. The lashings on the
    // big hoop give the three hides a different read from the stage drum.
    for(const [x,y,r,h] of [[11,11,11,10.8],[30,13,5,5.5],[40,12,6.9,8.7]]) {
        p.disc(x,22,r,1,edge,123);
        const large=r>9;
        for(const t of [-1,1]) {
            let k=x+round(r*.75)*t;
            p.line(k-t*2,y+3,k,22,edge);
            p.line(k-t*2+1,y+3,k+1,22,edge);
            p.line(k-t*2,y+3,k,21,wood[4]);
            p.dot(k,19,wood[6]);
        }
        p.disc(x,y,r+.6,h+.65,edge);
        p.disc(x,y,r-.26,h-.32,wood[large?5:4]);
        p.disc(x,y,r-1.25,h-1.34,wood[0]);
        const q=large?4:2.5;
        p.disc(x,y,r-q+.65,h-q+.87,cloth[3]);
        p.disc(x,y,r-q+.22,h-q+.19,cloth[5]);
        p.disc(x-1,y-1,r-q-1.03,h-q-1.14,cloth[6]);
        const n=large?12:8;
        for(let i=0;i<n;i++) {
            const a=2*PI*(i+.5)/n, u=Math.cos(a), v=sin(a);
            const k=x+round((r-.6)*u), z=y+round((h-.65)*v);
            p.line(k,z,x+round((r-q)*u),y+round((h-q)*v),cloth[v<0?5:4]);
            p.dot(k,z,wood[v<0?7:5]);
        }
        if (large) {
            p.box(x-5,y-3,2,1,cloth[7]);
            p.dot(x-3,y-4,cloth[7]);
            p.box(x+1,y+4,3,1,cloth[5]);
            p.dot(x+4,y+3,cloth[5]);
        }
    }
    return p;
}
export function frame() {
    const p=new Sheet(32,24);
    for(let u of [3,22])post(p,u,9,14);
    plank(p,0,12,31,6);
    for(let y of [8,3]) {
        p.disc(15,y,13,4,edge);
        p.disc(15,y,12,3.15,wood[5]);
        p.disc(15,y,10,2.11,wood[1]);
        if(y===3)p.disc(15,y,9,1.55,-1);
        for(let u of [4,8,13,18,23,26]) {
            let j=y+round(3*Math.sin(PI*(u-3)/24));
            p.box(u,j,1,6,cloth[4]);
            p.dot(u,j,cloth[6]);
        }
    }
    plank(p,1,9,9,9,3,cloth);
    p.box(2,10,6,2,cloth[6]);
    p.box(3,12,1,5,cloth[4]);
    return p;
}

function bundle(p,x,y,w,t=cloth) {
    p.box(x,y+1,w,4,edge);
    p.box(x+1,y,w-2,6,edge);
    p.box(x+1,y+1,w-2,3,t[4]);
    p.box(x+2,y+1,w-4,2,t[5]);
    p.box(x+3,y+1,w-7,1,t[6]);
    p.box(x+w-4,y+2,3,2,t[3]);
    p.line(x+2,y+4,x+w-4,y+4,t[3]);
    p.dot(x+w-3,y+3,t[5]);
}
function tie(p,x,y,h) {
    p.box(x-1,y,3,h,wood[1]);
    p.box(x,y,1,h,wood[5]);
    for(let i=0;i<h;i+=3)p.dot(x,y+i,wood[6]);
}
function basket(p,x,y,w,h) {
    p.box(x,y,w,h-2,edge);p.box(x+1,y+1,w-2,h-1,edge);
    p.box(x+1,y+1,w-2,h-4,wood[4]);
    for(let i=1;i<w-1;i++){
        p.box(x+i,y+2,1,h-4,wood[i%3===0?2:i>w*.6?3:5]);
        p.dot(x+i,y,wood[1]);p.dot(x+i,y+1,wood[6]);
    }
    for(let v=4;v<h-1;v+=3) {
        p.box(x+1,y+v,w-2,1,wood[2]);p.box(x+2,y+v-1,w-6,1,wood[5]);
    }
}
function bowl(p,x,y,w,t=clay) {
    let u=x+Math.floor(w/2);
    p.box(x,y,w,3,edge);p.box(x+1,y+1,w-2,4,edge);
    p.box(x+2,y+5,w-4,1,edge);
    p.box(x+2,y+2,w-4,3,t[3]);
    p.box(x+1,y+2,w-2,1,t[5]);p.dot(x+2,y+3,t[5]);
    p.box(x+1,y+1,w-2,1,t[6]);p.box(x+2,y,w-4,1,t[3]);
    p.box(u-1,y+1,3,1,t[7]);
}
export function propBench() {
    const p=new Sheet(48,24);
    recess(p,12,true);
    post(p,2,13,10);post(p,40,13,10);
    plank(p,0,9,48,8,4);
    p.box(1,14,46,1,wood[3]);
    // Rolled backcloth, padded forms and the heads of the beaters.
    bundle(p,3,7,16,dye);bundle(p,5,3,15);
    tie(p,9,3,9);
    bowl(p,20,8,10,wood);
    for(let x=22;x<29;x+=3) {
        p.line(25,10,x,3,wood[1]);p.disc(x,3,1.25,1.5,cloth[4]);
        p.dot(x,2,cloth[6]);
    }
    basket(p,31,5,12,9);p.box(33,4,8,2,dye[3]);
    return p;
}

export function wash(screen) {
    const p=new Sheet(32,24);
    post(p,0,1,22,4); post(p,28,0,23,4);
    for(let x=3;x<=28;x++) {
        let t=(x-3)/25, bend=round((screen?2:4)*sin(t*PI));
        let y=3+bend;
        p.dot(x,y-1,edge);p.dot(x,y,wood[5]);
        if(!screen && [4,12,13,22,27].includes(x))continue;
        const scale=screen?cloth:x>=14&&x<22?dye:cloth;
        const h=(screen?14:x<12?12:x<22?8:10)+round(.48*sin(x));
        const shade=round(4.1+.85*sin(x*1.1)+.56*sin(x*.4));
        p.box(x,y+1,1,h,scale[shade]);
        p.box(x,y+1,1,2,scale[6]);
        p.dot(x,y+h+1,edge);p.dot(x,y+h-1,scale[3]);
        if((x+1)%5===0)p.box(x,y-1,1,3,wood[2]);
    }
    if(screen) {
        p.box(7,11,8,6,dye[2]);p.box(8,12,6,4,dye[4]);
        p.box(21,6,5,5,cloth[3]);p.box(22,7,3,3,cloth[6]);
        p.box(17,7,1,12,cloth[2]);
        for(let x of [7,10,13])p.dot(x,11,cloth[6]);
        p.line(5,9,5,16,cloth[3]);
    } else {
        // A low washtub on the occupied end of the line. The folded
        // cloth catches against the hoop beside Vett's loose linen.
        basket(p,20,15,12,9);
        p.box(22,15,8,2,wood[1]); p.box(23,16,6,1,0x579686);
        p.box(21,18,10,1,0x69483a); p.box(21,21,10,1,0x492733);
        p.box(22,18,4,1,0xaf8151); p.box(22,21,3,1,0xa0754b);
        p.box(25,14,4,5,edge); p.box(26,15,2,5,cloth[4]);
        p.box(26,15,2,2,cloth[6]); p.dot(27,17,cloth[5]);
    }
    return p;
}

// A long, light bolster with one end gathered. The blanket hangs
// below the near rail, breaking up the box made by two shelves.
export function bed(style) {
    const p=new Sheet(32,24);
    const sage=[0x202024,0x292531,0x263c3c,0x386256,0x5b9281,0x82b18b,0xd7d999];
    const plum=[0x23162d,0x301e32,0x602843,0x843552,0xb05960,0xe58b79,0xfcd494];
    const quilt=[dye,sage,wood,plum][style], face=style%2===0;
    recess(p,14,!face);
    // Short fluted jambs join the living arch above the pillow. The
    // dark space is no taller than a folded blanket.
    for(let x=0;x<32;x++){
        const side=Math.min(x,31-x);
        const height=side<5?12-side*2:3;
        p.box(x,0,1,height,side<4?[0x55233b,0x874140,0x431b32,0x2c162b][side]:0x130d19);
        if(side===1)p.box(x,2,1,4,0xa55240);
    }
    for(let y=0;y<6;y++)for(let x=3;x<29;x++) {
        const rib=x%5;
        const cast=[0x44202f,0x582b32,0x351a27,0x211221,0x1d1020];
        p.dot(face?x:31-x,y,cast[rib]);
    }
    // Small turned legs with open floor between them, a tall head at
    // the pillow only. Keep the near rail mostly hidden under linen.
    const here=x=>face?x:31-x;
    const run=(x,y,n,k)=>p.box(here(x)-(face?0:n-1),y,n,1,k);
    p.box(2,17,28,5,edge,108);
    post(p,here(5)-(face?3:0),14,9,4);post(p,here(27)-(face?2:1),14,8,4);
    plank(p,2,13,28,7,3);
    post(p,here(1)-(face?0:3),3,17,4);
    p.dot(here(3),4,cloth[5]);p.dot(here(3),5,cloth[4]);
    // Plain straw mattress, with the underside of the folded sheet visible.
    for(let x=4;x<=29;x++){
        const end=x>=27 || x<6?1:0;
        const t=7+end,b=17-end;
        p.box(here(x),t,1,b-t+1,edge);
        p.box(here(x),t+1,1,b-t-1,cloth[3]);
        p.box(here(x),t+1,1,5,cloth[5]);
        p.dot(here(x),t+4,cloth[6]);
        p.dot(here(x),b-1,cloth[2]);
    }
    // Plump loose pillow. A clipped corner and dark crease separate it
    // from both the pale sheet and the unrolled linen on the shelf.
    for(let x=4;x<=14;x++){
        let j=x-4,t=[6,5,4,4,4,4,4,4,5,5,6][j],b=12-(j===0||j===10?2:0);
        p.box(here(x),t,1,b-t+1,cloth[1]);
        p.box(here(x),t+1,1,b-t-1,cloth[4]);
        if(j>0&&j<10)p.box(here(x),t+1,1,b-t-3,cloth[6]);
    }
    run(7,5,4,cloth[7]);run(7,6,3,cloth[7]);run(6,11,6,cloth[3]);
    run(5,7,2,cloth[5]);run(5,8,1,cloth[5]);run(10,10,3,cloth[5]);
    p.dot(here(5),6,cloth[4]);p.dot(here(12),9,cloth[5]);
    // A duvet falls over the long edge. Weight and fold locations
    // change with the bed, in addition to the dyes in the cloth.
    const start=[12,14,13,12][style];
    for(let x=start;x<=28;x++){
        const j=x-start,n=28-start;
        const lift=round(2*sin(j*PI/n)), roll=j<3?2-j:0;
        const t=7-lift+roll, b=[20,17,19,21][style]-1+lift-round(1.2*sin(j*.72+style));
        let v=j<1||j===n?1:j===3||j===10?3:4;
        p.box(here(x),t,1,b-t+1,edge);
        p.box(here(x),t+1,1,b-t-1,quilt[Math.max(1,v-1)]);
        p.box(here(x),t+1,1,7,quilt[v]);
        p.dot(here(x),t+1,quilt[Math.min(v+1,6)]);
        p.dot(here(x),13,quilt[v+1]);
        if(j>1&&j<n) {
            p.dot(here(x),b-2,j%3===1?quilt[4]:cloth[4]);
            p.dot(here(x),b-1,quilt[2]);
            if(j%3===1)p.dot(here(x),b+1,quilt[3]);
        }
    }
    // A diagonal turn-back at the pillow is soft against the straight legs.
    for(let j=0;j<7;j++) {
        const u=start+6-j, v=6+j;
        run(u-1,v+1,3,quilt[2]);run(u-1,v,3,cloth[4]);
        run(u,v,2,j<4?cloth[6]:cloth[5]);
    }
    if(style===2)bundle(p,18,10,11,dye);
    // Privacy cloth gathered at the foot. The rod, its two feet
    // and the last fold live on the bedstead, never the living wall.
    if(style===1 || style===3) {
        post(p,0,0,22,4);
        post(p,27,0,16,4);
        p.box(2,0,28,3,edge);p.box(3,1,25,1,wood[4]);
        p.box(6,1,7,1,wood[5]);
        p.dot(here(5),1,wood[1]);p.dot(here(24),1,wood[1]);
        const hem=style===1?18:13;
        const fabric=style===1?cloth:dye;
        for(let y=1;y<=hem;y++) {
            const pinch=Math.max(0,1-Math.abs(y-7)/8);
            const left=22+round(pinch*4);
            for(let x=left;x<=30;x++) {
                if(y===hem && x%3===2)continue;
                const edgeLit=x===left+1;
                const dark=x===left || x===30 || y===hem;
                const shade=y===7||y===8?wood:fabric;
                const k=y===7?6:y===8?1:edgeLit?5:x===29?2:3;
                p.dot(here(x),y,dark?edge:shade[k]);
            }
        }
        p.dot(here(26),8,wood[5]);
    }
    if(style===3)basket(p,0,15,7,8);
    return p;
}

export function shelves(style) {
    const p=new Sheet(16,24);
    recess(p,11,style===1);
    p.box(1,2,14,18,wood[0]);
    post(p,0,0,23,4);post(p,12,0,23,4);
    for(let y of [2,10,18]) {
        p.box(1,y,14,3,edge);p.box(1,y,14,1,wood[5]);
        p.box(1,y+1,14,1,wood[2]);
    }
    if(style===2) {
        // Paper in open cubbies. Rolled edges catch the lamp above.
        for(let [x,y] of [[3,5],[6,4],[9,5],[4,13],[8,14]]) {
            p.box(x,y,4,5,edge);p.box(x+1,y+1,2,4,cloth[4]);
            p.box(x+1,y,2,1,cloth[6]);p.dot(x+1,y+2,wood[3]);
        }
    } else if(style===4) {
        // A clay pot and three leaf clusters above the linen.
        bundle(p,3,13,10,cloth);
        bowl(p,4,5,9,clay);
        p.box(6,4,5,2,0x253528);
        for(let [x,y] of [[3,4],[4,2],[9,1],[11,3],[7,2]]) {
            p.line(x,y,8,6,0x456428);
            p.box(x-1,y,3,2,0x587f39);
            p.box(x-1,y,2,1,0xa2ad42);
        }
    } else {
        bundle(p,3,5,10,style%2===0?cloth:dye);
        if(style>1)bundle(p,3,13,10,cloth);
        else bowl(p,3,13,10);
    }
    return p;
}
export function loads() {
    const p=new Sheet(48,24);
    for(let x of [3,26]) {
        p.disc(x+10,21,10,2,edge,90);
        bundle(p,x,16,20);bundle(p,x,12,21);bundle(p,x+2,8,17);
        for(let u of [x+5,x+15]) {
            tie(p,u,9,13); p.line(u,9,x+10,5,wood[1]);
            p.line(u-1,9,x+9,5,wood[6]);
        }
    }
    for(let x=3;x<48;x++) {
        const y=4-round(2*sin(PI*x/47));
        p.box(x,y-1,1,4,edge);p.dot(x,y,wood[6]);p.dot(x,y+1,wood[3]);
    }
    for(let x of [13,36])tie(p,x,1,6);
    return p;
}

export function desk() {
    const p=new Sheet(32,24);
    // Trestle rails cross below the top. The ink sits nearest the writer.
    for(let x of [1,18]) {
        for(let y=0;y<8;y++) {
            let left=x+8-y;
            p.box(x+y,15+y,5,1,edge);
            p.box(x+y+1,15+y,3,1,wood[y<4?2:3]);
            p.dot(x+y+1,15+y,wood[4]);
            p.box(left,15+y,5,1,edge);
            p.box(left+1,15+y,3,1,wood[y<3?3:4]);
            p.dot(left+1,15+y,wood[5]);
        }
        p.box(x+4,18,3,3,wood[1]);p.dot(x+5,19,wood[6]);
    }
    plank(p,0,6,32,11,4);
    p.box(1,13,30,1,wood[5]);
    p.box(4,15,25,1,wood[2]);
    // A weighted scrap over the near edge. Only the cloth has a stripe.
    for (let x=14;x<=22;x++) {
        let h=x<17?18:x<20?20:19;
        const linen=x===15 || x===20;
        p.box(x,11,1,h-10,edge);
        p.box(x,12,1,h-12,linen?cloth[3]:dye[x<16?2:3]);
        p.dot(x,14,linen?cloth[5]:dye[4]);p.dot(x,h-1,cloth[3]);
    }
    // Two wrapped stacks and two overlapping blank leaves. A short
    // corner turns back to catch the light. No marks on the pages.
    bundle(p,1,6,10,cloth);bundle(p,1,2,10,cloth);
    p.box(2,4,6,1,cloth[6]);p.box(4,6,6,1,cloth[3]);
    // The upper corner of one leaf turns over the next.
    p.box(12,3,11,10,cloth[2]);p.box(12,4,10,9,cloth[5]);
    for(let y=7;y<16;y++) {
        let left=7-Math.floor((y-7)/4);
        p.box(left-1,y,13,2,cloth[2]);
        p.box(left,y,11,1,cloth[y<14?6:4]);
        p.dot(left+1,y,cloth[7]);
    }
    p.box(7,15,7,1,cloth[5]);p.dot(14,15,cloth[4]);
    p.box(7,7,11,1,cloth[7]);p.box(17,8,2,4,cloth[3]);
    // Cool glazed ink and the warm stem of the pen.
    p.box(22,6,9,6,edge);p.box(23,4,7,9,edge);
    p.box(23,7,7,4,0x56264d);p.box(24,10,4,2,0x371631);
    p.box(24,7,3,3,0x8d4264);p.box(24,8,1,2,0xef9890);
    p.box(23,5,7,1,0xab6177);p.box(24,4,5,1,0x70304d);p.box(25,5,3,1,0x190f22);
    p.line(26,5,23,0,wood[2]);p.line(25,4,22,0,wood[6]);
    return p;
}

// A narrowed neck, a warm shoulder and a dark, flat root distinguish
// the onions from the hanging points of light in the fold.
function onion(p,x,y,t,green=false) {
    p.box(x-2,y-1,5,4,edge);p.box(x-1,y-2,3,6,edge);
    p.box(x-1,y,3,3,t[3]);p.box(x-1,y,3,2,t[5]);
    p.box(x,y-1,1,3,t[6]);
    p.dot(x-1,y,t[7]);p.dot(x+1,y+1,t[4]);
    p.dot(x,y+3,wood[4]);
    p.dot(x,y-2,green?0xa6b640:0x946339);
}
function tureen(p,x,y,w,t) {
    const rear=0x3a1b25;
    p.box(x+1,y,w-2,8,edge);p.box(x,y+1,w,5,edge);
    p.box(x+2,y+6,w-4,3,edge);
    p.box(x+2,y+1,w-4,6,t[3]);
    p.box(x+1,y+1,w-2,4,t[4]);p.box(x+3,y,w-6,2,t[4]);
    p.box(x+2,y+2,w-4,2,rear);p.box(x+3,y+1,w-6,2,0x231221);
    p.box(x+2,y+2,w-4,1,0x63322b);
    p.box(x+2,y+4,w-4,1,t[6]);p.box(x+3,y+4,3,1,t[7]);
    p.dot(x+1,y+3,t[6]);p.dot(x+w-2,y+3,t[5]);
    p.box(x+2,y+5,3,2,t[5]);p.box(x+w-4,y+5,2,2,t[2]);
    p.box(x+3,y+7,w-6,1,t[2]);
}
export function awning() {
    const p=new Sheet(64,24);
    post(p,1,3,21);
    post(p,58,3,21);
    for(let y=0;y<14;y++) {
        const shoulder=y<2?8:Math.max(0,7-Math.floor(y/1.4));
        const span=64-2*shoulder;
        for(let x=shoulder;x<64-shoulder;x++) {
            const u=(x-shoulder)*9/span;
            const pigment=Math.floor(u)%2?cloth:dye;
            let value=4;
            if(y<=1 || x===shoulder||x===63-shoulder)value=y===1?6:0;
            else if(u%1<.23||y===10)value=5;
            else if(y>10)value=2;
            else if(u%1>.86)value=3;
            p.dot(x,y,value===0?edge:pigment[value]);
        }
    }
    // Torn hem turned over a beam. The main band of stripes falls
    // forward from the rear rail and bows a pixel lower in the middle.
    for(let x=1;x<63;x++){
        let y=11+round(1.22*sin(x*PI/63));
        p.box(x,y,1,15-y,edge);
        if (x<3||x>60)continue;
        const k=Math.floor((x-1)*9/62);
        const u=(x-1)*9/62-k,pigment=k%2?cloth:dye;
        p.box(x,y,1,3,pigment[u<.18?3:4]);
        if(u>.16&&u<.86) {
            p.dot(x,y+3,pigment[3]);p.dot(x,y+4,edge);
            if(u<.5)p.dot(x,y+1,pigment[5]);
        }
        if(u<.15)p.dot(x,y,edge);
    }
    // The amber crossbar light has a clear gap. Bulbs are tied
    // together by their drying stems at the ends of the awning.
    for(let x of [10,45,53]){
        p.line(x,16,x-1,20,0x8f8336);
        p.line(x,16,x+1,19,0xd39644);
        p.dot(x-1,17,0x443b25);
        onion(p,x-1,19,clay);
        if(x!==53)onion(p,x+2,20,x===45?cloth:dye);
        p.box(x-1,16,4,1,wood[3]);p.dot(x+1,16,cloth[5]);
    }
    return p;
}

export function counter(left) {
    const p=new Sheet(32,24);
    post(p,left?17:26,-4,26);
    for(let x of [1,25])post(p,x,10,13,5);
    plank(p,0,8,32,10,4);p.box(2,12,28,1,wood[5]);
    const ceramic=[0x1c1320,0x2b1e2e,0x46263a,0x504150,0x5a7777,0x7ba395,0xc9d1a1,0xffedbc];
    if(left) {
        for(let i of [4,8,11]){
            p.line(i,10,i-2,3,0x728331);
            p.line(i-1,9,i+1,4,0xafb440);
        }
        onion(p,4,7,clay,true);onion(p,10,8,cloth,true);
        onion(p,7,10,dye,true);
        basket(p,0,12,14,11);
        bowl(p,14,8,11,cloth);bowl(p,14,6,11,cloth);
        bowl(p,14,4,11,cloth);tureen(p,22,6,10,clay);
        p.box(17,15,7,6,dye[3]);p.box(18,15,1,6,cloth[5]);p.box(22,15,1,6,cloth[5]);
    } else {
        bowl(p,10,6,10);bowl(p,10,4,10);
        tureen(p,0,6,12,ceramic);
        bowl(p,11,11,11,cloth);
        tureen(p,21,4,10,clay);
        basket(p,20,15,11,8);
    }
    return p;
}
