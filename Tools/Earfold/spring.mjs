// Three rooted pieces sit against the shelf. The fourth, low piece is
// the actual well cell. Only this square can carry moving liquid.
import {Sheet} from './ink.mjs';
const ink=0x150f1c;
const bark=[0x271820,0x3b2326,0x5b3226,0x854727,0xb57536,0xd69e4a,0xf5c772];
const moss=[0x172424,0x243823,0x385227,0x5d7526,0x879e2b,0xb3c539,0xebe856];
const cobble=[0x2b2330,0x47404a,0x665b56,0x957c5b,0xc69f62];

export function spring(mode=0){
    const p=new Sheet(32,48);
    function path(pal,list) {
        for(const [offset,tone,start=0,finish=list.length-1] of [
            [0,-1],[1,0],[2,2],[3,3],[4,4],[6,1],[7,2]
        ]) {
            for(let j=start;j<finish;j++){
                const [x,y,w]=list[j], [u,v,r]=list[j+1];
                const n=Math.max(Math.abs(u-x),Math.abs(v-y));
                for(let i=0;i<=n;i++){
                    const t=i/n, width=Math.round(w+t*(r-w));
                    const a=Math.round(x+(u-x)*t),b=Math.round(y+(v-y)*t);
                    if (width<=offset)continue;
                    p.box(a-width+offset,b,width*2+1-offset*2,1,tone<0?ink:pal[tone]);
                }
            }
        }
    }
    function cushion(x,y,w,h){
        p.disc(x,y+1,w,h,ink);
        p.disc(x,y,w,h,moss[1]);
        p.disc(x,y-1,w-1,Math.max(1,h-1),moss[3]);
        p.disc(x-1,y-1,w-2,Math.max(1,h-2),moss[4]);
        p.box(x-1,y-h,Math.max(1,w-2),1,moss[5]);
        p.dot(x-2,y-h+1,moss[6]);
        p.dot(x+1,y,moss[2]);
    }
    function stone(x,y,w,h){
        p.disc(x,y,w,h,ink);
        p.disc(x,y-1,w-1,h-1,cobble[1]);
        p.box(x-w+2,y-h,w,2,cobble[2]);
        p.box(x-w+2,y-h,w-1,1,cobble[3]);
        p.dot(x-w+2,y-h,cobble[4]);
    }
    p.disc(9,40,8,4,ink,109);
    p.disc(24,42,8,4,ink,157);
    p.disc(14,21,12,13,ink);
    p.disc(21,16,10,11,bark[0]);
    // One tapering arm comes out of the roots of the fungal bank.
    path(bark,[[27,3,3],[24,9,7],[16,14,9],[8,20,7],[5,25,5],[5,32,4],[3,38,2],[1,40,1]]);
    path(bark,[[11,19,5],[17,22,5],[24,26,6],[24,28,6],[19,31,3],[15,34,2],[12,35,1]]);
    p.disc(24,26,4,3,ink);
    p.disc(24,27,3,2,0x0b1720);
    p.line(21,25,23,24,bark[4]);p.box(23,24,4,1,bark[3]);
    path(bark,[[12,15,3],[11,19,5],[8,24,6],[9,29,5],[12,33,4],[9,38,3],[6,41,1]]);
    p.line(11,18,6,24,bark[4]);p.line(6,25,8,30,bark[3]);
    p.line(9,32,11,34,bark[4]);p.line(6,29,6,33,bark[2]);
    p.line(6,33,3,36,bark[4]);p.line(18,14,26,8,bark[4]);
    p.line(18,15,26,9,bark[3]);p.line(16,19,19,22,bark[5]);
    p.line(19,21,24,21,bark[4]);p.line(19,23,22,23,bark[3]);
    p.line(7,31,7,38,bark[1]);p.line(8,35,8,38,bark[2]);
    for (const c of [[27,6,4,3],[21,9,5,4],[12,10,5,3],[7,14,6,3],
        [4,19,4,3],[15,15,4,4],[20,17,3,2],[28,17,4,3],[11,29,4,2]]){
        cushion(...c);
    }
    for (const [x,y,h] of [[4,18,8],[6,17,5],[15,14,6],[28,17,6],[29,17,4],[13,29,6]]){
        p.box(x,y,1,h,moss[2]);p.box(x-1,y,1,h-1,moss[3]);
        p.dot(x-1,y+h-1,moss[4]);
    }
    // A small trough of water-worn stone, open toward the way in.
    p.disc(23,39,8,6,ink);p.disc(23,38,7,5,0x332129);
    p.disc(23,39,7,4,0x503732);p.disc(23,39,6,3,0x211923);
    for(const s of [[16,35,3,2],[29,34,3,2],[14,41,4,3],[4,41,3,2],
        [19,43,3,2],[25,44,4,2],[30,42,3,2]])stone(...s);
    if(mode!==1) {
        // The effect in RegionalAtmosphere.Rill runs down the break
        // in the bright edge, then opens a single ring inside the lip.
        p.disc(23,38,7,4,0x091e2e);p.disc(23,39,6,3,0x0a4154);
        p.box(19,40,9,1,0x15728b);
        p.box(21,26,6,11,0x103649);
        p.box(22,26,4,11,0x158294);
        p.box(22,27,2,10,0x7ddadc);
        p.box(22,28,1,6,0xd6fff2);
        p.box(23,31,1,4,0x41b5c6);
        p.box(25,30,1,7,0x5db6c5);
        p.box(25,27,1,2,0x91f3e1);
        p.box(20,37,8,2,0x3eb4bf);
        p.box(21,38,6,1,0x99e8d8);
        p.box(22,37,4,1,0xe8ffef);
        p.dot(21,36,0x8cdaec); p.dot(27,36,0xbaf0eb);
        p.box(18,39,3,1,0x7ec8c3);
        p.box(26,39,3,1,0x54a3ae);
        p.box(23,41,4,1,0x61b3bf);
        p.dot(23,29,0xeaffed);p.dot(24,36,0xb7fbed);
    } else {
        stone(21,40,3,2);stone(26,41,2,2);
        p.box(20,38,3,1,0xcf9963); p.dot(21,38,0xecc485);
        p.box(25,39,2,1,0xae7b4e);
    }
    if(mode===2)for(let y=0;y<p.h;y++)for(let x=0;x<p.w;x++){
        const c=p.get(x,y);if(c<0)continue;
        const value=3*(c>>16)+6*((c>>8)&255)+(c&255);
        p.dot(x,y,value<474?0x171523:value<=905?0x776454:0xf1db92);
    }
    return p;
}
