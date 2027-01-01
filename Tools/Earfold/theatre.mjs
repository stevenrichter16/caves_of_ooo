// Wood and linen are freestanding parts. Coordinates are native pixels
// counted from the top of each part. North-west light on the dressed wood.
import {Sheet} from './ink.mjs';

export const edge=0x190f19;
export const wood=[0x2e1620,0x44202a,0x643034,0x844036,0xa25738,0xc27a44,0xe49e53,0xffca72];
export const cloth=[0x3a2031,0x603336,0x90503e,0xb57453,0xd79a69,0xeeb980,0xffd9a1,0xffeac0];
export const dye=[0x291527,0x451b32,0x672338,0x8d343e,0xb74648,0xdb6454,0xf58761,0xffb46d];

export function plank(p,x,y,w,h,v=3,pal=wood) {
    p.box(x,y,w,h,edge);
    p.box(x+1,y+1,w-2,h-2,pal[v]);
    p.box(x+1,y+1,w-2,1,pal[v+1]);
    p.box(x+1,y+h-2,w-2,1,pal[v-1]);
    p.dot(x+1,y+1,pal[v+2]);
    if(w>6)p.box(x+3,y+2,Math.min(7,w-5),1,pal[v+1]);
    if(h>=6)p.line(x+w-2,y+1,x+w-2,y+h-2,pal[v-1]);
}
export function post(p,x,y,h,w=5) {
    p.box(x,y,w,h,edge);
    p.box(x+1,y+1,w-2,h-2,wood[2]);
    p.box(x+1,y+1,1,h-2,wood[4]);
    p.box(x+1,y+1,w-2,2,wood[5]);
    p.dot(x+1,y+1,wood[7]);
    p.dot(x+1,y+3,edge);
    p.box(x+1,y+h-4,w-2,3,wood[1]);
    p.dot(x+1,y+h-4,wood[3]);
}

export function stage() {
    const p=new Sheet(128,48);
    p.box(1,11,126,28,edge);
    p.box(3,36,122,2,wood[1]);
    p.box(5,39,118,4,edge,92);
    for(let u of [4,29,55,72,98,118]) {
        post(p,u,28,14,6);
        p.box(u+1,36,4,4,wood[1]); p.box(u+1,38,1,2,wood[3]);
    }
    const joins=[[25,67,104],[12,49,88],[44,91],[21,52,101],[36,79],[20,61,103]];
    for(let i=0;i<6;i++) {
        let x=2,y=i*5+3;
        const raised=i<2?1:0;
        for(let stop of [...joins[i],125]) {
            const w=stop-x+2;
            const v=i===0?2:i===1?3:i===5?5:4;
            plank(p,x,y,w,6,v);
            let grain=(x*37+i*71)%23;
            p.box(x+2+grain%5,y+2,Math.floor(w/3),1,wood[v]);
            p.box(x+w-6,y+3,4,1,wood[v-1]);
            if(w>20) {
                p.box(x+6+grain%6,y+3,w-19,1,wood[v-1]);
                p.box(x+5+grain%6,y+2,4,1,wood[v+1]);
            }
            p.dot(x+2,y+3,wood[1]);
            p.dot(x+w-3,y+2,wood[2]);
            p.dot(x+2,y+4,wood[v+1-raised]);
            x=stop+1;
        }
    }
    for(let x of [1,120]) {
        plank(p,x,1,7,28,3);
        p.box(x+2,2,1,24,wood[5]);
        p.box(x+1,1,4,1,wood[6]);
        p.box(x+3,5,2,2,wood[1]);
        p.box(x+3,25,2,2,wood[1]);
    }
    // Low fascia, with a single visible step in front.
    p.box(1,33,126,4,wood[1]);
    for(let u=3;u<125;u+=5){
        p.box(u,33,2,3,wood[2+(u%3===0?1:0)]);
        p.box(u+2,33,1,3,wood[0]);
    }
    p.box(1,32,126,1,wood[2]);
    p.box(1,30,126,1,wood[6]);
    p.box(2,29,123,1,wood[5]);
    p.box(39,29,33,1,wood[6]);
    p.box(46,30,19,1,wood[7]);
    p.box(32,42,64,4,edge,108);
    plank(p,32,36,64,9,3);
    p.box(33,37,62,3,wood[5]);
    p.box(34,37,59,1,wood[6]);
    p.box(36,39,12,1,wood[4]);
    p.box(71,38,19,1,wood[4]);
    p.box(34,41,59,1,wood[2]);
    p.box(35,42,4,1,wood[4]);
    p.box(86,42,6,1,wood[4]);
    p.disc(60,39,10,1.9,cloth[5]);
    p.disc(59,39,7,1.47,cloth[6]);
    p.box(56,39,7,1,cloth[7]);
    // Leather tongue, two cross stitches, two punched holes.
    p.box(57,30,7,7,edge);
    p.box(58,30,5,7,wood[4]);
    p.box(58,30,1,6,wood[5]);
    p.box(58,32,5,1,cloth[5]);
    p.box(59,34,3,1,cloth[4]);
    p.dot(59,35,edge); p.dot(61,35,edge);
    p.box(59,37,3,1,wood[2]);
    for(let [x,h] of [[4,3],[10,5],[14,2],[25,3],[95,4],[108,4],[114,2],[119,5],[123,3]]) {
        const y=41+(x%3);
        p.line(x,y,x-1,y-h,0x224953);
        p.line(x+1,y-1,x+2,y-2,0x387d69);
        p.disc(x-1,y-h,1.6,1,0x366fa3);
        p.box(x-2,y-h-1,2,2,0x50cbd1);
        p.dot(x-2,y-h-1,0xc6fcdd);
    }
    return p;
}

export function linen() {
    const p=new Sheet(80,24);
    // The cloth sags BETWEEN the two forked poles. The overhang never
    // touches the lip above it. Slightly uneven lengths on the two sides.
    for(let x=5;x<=74;x++) {
        let t=(x-5)/69, curve=Math.sin(Math.PI*t);
        let top=3+Math.round(5*curve),h=12+Math.round(2*curve+.7*Math.sin(t*11));
        const fold=Math.sin((t*7+.05)*Math.PI);
        const pinch=Math.min(1,Math.abs(2*t-1)**2);
        p.box(x,top-1,1,h+3,edge);
        for(let u=0;u<=h;u++) {
            const v=4.7+fold*.54+curve*.31-u/h*1.11+
                pinch*1.43*Math.cos((u-2*curve)*1.18);
            p.dot(x,top+u,cloth[Math.max(2,Math.min(6,Math.round(v)))]);
        }
        p.dot(x,top-1,cloth[1]); p.dot(x,top,cloth[6]);
        p.dot(x,top+h,cloth[5]); p.dot(x,top+h-1,cloth[2]);
    }
    for(let x of [1,74]) {
        post(p,x,0,24);
        p.box(x,4,5,4,edge); p.box(x,5,5,1,cloth[4]); p.box(x+1,5,2,1,cloth[6]);
        p.box(x,7,5,1,wood[4]); p.dot(x+3,6,cloth[3]);
    }
    return p;
}

export function ivory() {
    const p=new Sheet(16,24);
    p.disc(8,21,7.5,1.8,edge,126);
    for(let x of [3,11]) {
        const s=x<8?-2:2;
        for(let i=-1;i<=2;i++)p.line(x+i,15,x+s+i,22,edge);
        for(let i=0;i<2;i++)p.line(x+i,16,x+s+i,21,wood[i?2:5]);
    }
    p.disc(7,10,7.7,9.8,edge);
    p.disc(8,10,7.7,9.8,edge);
    p.disc(8,10,6.9,8.9,wood[4]);
    p.disc(7,9,7.4,8.7,wood[2]);
    p.disc(7,9,6.9,8.1,edge);
    p.disc(7,9,6.2,7.3,cloth[4]);
    p.disc(7,9,5.73,7,cloth[6]);
    p.disc(6,8,4.64,5.89,cloth[7]);
    p.box(4,4,5,1,0xfff2cd);p.dot(3,5,0xfff2cd);
    p.line(9,14,11,12,cloth[5]);
    for(let [x,y] of [[2,3],[6,1],[10,2],[13,5],[14,10],[13,14],[10,17],[5,17],[1,14],[0,8]]) {
        p.dot(x,y+1,wood[2]);p.dot(x,y,wood[6]);p.dot(x+1,y,wood[7]);
    }
    return p;
}

export function mat(target) {
    const p=new Sheet(16,24);
    const straw=target?cloth:wood;
    p.disc(8,19,7.7,3.8,edge,100);
    p.disc(7,17,7.65,4.52,edge);
    p.disc(8,17,7.65,4.52,edge);
    p.disc(8,18,6.5,3.3,straw[2]);
    p.disc(7,16,6.94,3.8,straw[4]);
    p.disc(8,16,6.91,3.52,straw[6]);
    p.disc(7,16,5.96,2.9,straw[3]);
    p.disc(8,16,4.8,2.24,straw[5]);
    p.box(5,16,6,1,straw[3]);p.box(8,15,3,1,straw[6]);
    for(let x of [3,5,9,11,13]) {
        p.dot(x,18,straw[6]);p.dot(x-1,19,straw[4]);p.dot(x,14,straw[6]);
    }
    return p;
}

export function bench() {
    const p=new Sheet(48,24);
    for(let x of [3,38])post(p,x,12,10,6);
    plank(p,1,9,46,9,3);
    plank(p,1,8,46,5,4);
    p.box(3,13,42,1,wood[5]);
    p.box(5,14,12,1,wood[6]);p.box(35,8,7,1,wood[6]);
    for(let x of [3,42]){p.dot(x,10,edge); p.dot(x,14,wood[2]);}
    return p;
}

export function chair() {
    const p=new Sheet(16,24);
    post(p,11,5,17);post(p,1,13,9);
    plank(p,0,10,15,7,4);
    plank(p,10,3,6,12,4);
    p.box(2,11,8,4,dye[3]);p.box(3,11,1,4,cloth[4]);
    return p;
}
