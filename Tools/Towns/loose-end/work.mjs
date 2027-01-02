import {Sheet,edge, timber as w, linen, lake, rust, leaf, beam, knot, hoop, arc, salt, ellipseShadow, abs, sin, cos, max, min, round, floor, sqrt, clamp} from '../ink.mjs';

function weave(s,x,y,width,h,p,tie) {
    for(let j=0;j<h;j++)for(let i=0;i<width;i++){
        const seam=i%7===0||j%6===0;
        const rim=i<1||i===width-1||j===0||j===h-1;
        const q=seam?2:((i+2*j)%4===1?4:3);
        s.dot(x+i,y+j,rim?tie:p[q-(j>h-4?1:0)]);
    }
}
function hank(s,x,y,p) {
    s.disc(x,y,4,4,edge);
    s.disc(x,y,3,3,p[2]);
    s.disc(x-1,y-1,2,2,p[4]);s.dot(x-2,y-2,p[5]);
    for(let u=0;u<=3;u++){
        s.line(x-3+u,y+1,x+u,y-2,u%2?p[3]:p[5]);
        s.dot(x+u,y,p[3]);
    }
}
function bobbin(s,x,y,p) {
    s.box(x-1,y-19,3,20,edge);s.box(x,y-18,1,17,w[4]);
    s.box(x-5,y-15,11,12,edge);
    for(let j=1;j<11;j++){
        let u=x-4+(j===1||j===10?1:0);
        s.box(u,y-15+j,2*x-2*u+1,1,p[j%2?3:2]);
        s.box(u+1,y-15+j,j%4===2?4:2,1,p[j%2?4:5]);
        s.dot(x+3,y-15+j,p[1]);
    }
    s.box(x-4,y-2,9,1,w[4]);s.box(x-3,y-1,8,2,w[1]);
}
function drinking(s,x,y,kind) {
    const dye=kind===lake;
    s.box(x-4,y-11,9,11,edge);
    s.disc(x,y-7,7,6,edge);
    s.disc(x,y-7,6,5,dye?w[2]:rust[2]);
    s.box(x-3,y-1,7,1,w[1]);
    s.disc(x-2,y-7,3,5,dye?w[3]:rust[3]);
    s.box(x-6,y-6,12,2,dye?w[1]:rust[4]);
    s.box(x-5,y-6,5,1,linen[4]);
    s.line(x-4,y-10,x-4,y-7,w[4]);
    s.box(x+2,y-9,3,5,w[1]);
    s.disc(x,y-12,7,4,edge);
    s.disc(x,y-12,6,3,dye?w[4]:rust[4]);
    s.disc(x,y-12,5,2,kind?kind[2]:0x241729);
    if(kind){
        s.box(x-4,y-12,8,1,kind[3]);
        s.box(x-3,y-12,3,1,kind[4]);s.dot(x+2,y-11,kind[5]);
    }
    s.box(x-3,y-15,4,1,linen[5]);
    s.dot(x-5,y-14,linen[5]);s.box(x-2,y-9,4,1,w[4]);
}
export function crock(full) {
    const s=new Sheet(16,24);
    ellipseShadow(s,7,21,8,3);
    const water=[0,0,0x153c53,0x217d92,0x59dad1,0xc1ffdf];
    drinking(s,7,22,full?water:null);
    // The same clay bowl and slats when dry.
    s.box(13,2,2,7,w[1]);s.box(13,2,1,6,linen[4]);s.line(11,3,14,6,w[3]);
    if(full)s.box(7,9,2,1,water[5]);
    return s;
}
function cart(s){
    ellipseShadow(s,37,43,27,4);
    beam(s,2,43,27,33,w,3);beam(s,2,38,24,30,w,3);
    s.box(16,17,44,21,edge);
    s.box(18,18,41,18,w[2]);
    beam(s,13,19,57,17,w,3);
    s.box(12,18,7,12,edge);
    s.box(13,18,5,10,lake[3]);
    s.box(14,19,1,10,lake[4]);s.box(13,25,5,1,linen[4]);
    for(let i=0;i<17;i++){
        const x=22+i*2, v=24-round(11*sin(i*.2))+salt(i,12)%4;
        hank(s,x,v,i%7?linen:rust);
    }
    for(let i=0;i<10;i++)hank(s,23+3*i,23-salt(i,4)%6,i===1?lake:linen);
    for(let i=0;i<3;i++)beam(s,15,26+4*i,57,26+4*i,w,4);
    for(let u of [18,44,56]){
        beam(s,u,24,u,37,[0x221319,0x322636,0x513543,0x6c5150,0x98735c,0xd9b778],3);
        s.dot(u,28,w[5]);s.dot(u,34,w[5]);
    }
    // One visible wheel and the iron backkeeper.
    s.disc(33,36,11,11,edge);s.disc(33,36,10,10,w[3]);
    s.disc(33,36,9,9,w[1]);s.disc(33,36,8,8,0x281725);
    for(let a=0;a<8;a++){
        const angle=a*Math.PI/4;
        let dx=round(8*cos(angle)),dy=round(8*sin(angle));
        s.line(33,36,33+dx,36+dy,w[3]);
        s.dot(33+dx,36+dy,w[4]);
    }
    s.disc(33,36,4,4,w[1]);s.disc(33,36,3,3,w[3]);s.disc(33,36,1,1,edge);
    s.box(31,33,3,1,w[5]);s.dot(35,35,w[4]);s.box(29,27,3,1,linen[5]);
    arc(s,[46,17],[52,18],[51,37],linen[4]);
    arc(s,[51,37],[55,47],[61,42],linen[5]);
    arc(s,[61,42],[66,37],[54,41],linen[3]);
    s.box(40,14,4,1,linen[6]);
}
function desk(s,id) {
    const length=s.w;
    ellipseShadow(s,length/2,21,length/2,3);
    for(let u of [4,length-6]){
        beam(s,u,11,u,21,w,3);
        s.box(u-1,17,3,1,w[2]);s.box(u-1,20,4,3,w[1]);
    }
    s.box(1,8,length-2,8,edge);
    for(let j=0;j<3;j++){
        s.box(2,9+2*j,length-4,2,j===2?w[2]:w[3]);
        s.box(3,9+2*j,length-6,1,j?w[3]:w[5]);
    }
    s.box(2,13,length-5,1,w[4]);
    if(id==='copy'){
        weave(s,6,5,17,9,linen,linen[5]);
        for(let k=0;k<3;k++)s.box(9+k*2,8+k%2,7-k,1,rust[2]);
        s.box(24,8,5,4,lake[0]);s.box(25,8,3,1,lake[4]);
        s.line(26,9,30,0,linen[5]);s.line(27,6,28,2,linen[3]);
    }else if(id==='loom'){
        for(let u of [3,length-4])beam(s,u,2,u,16,w,3);
        s.box(4,4,length-8,10,edge);
        for(let x=5;x<length-5;x++)s.box(x,5,1,8,x%3===0?linen[5]:x%3===2?rust[3]:w[2]);
        beam(s,2,3,length-2,3,w,3);
        s.box(4,10,length-7,1,w[4]);
        s.box(length-9,9,4,3,w[1]);s.box(length-8,9,3,1,linen[5]);
    }else if(id==='comb'){
        s.box(5,4,12,4,w[1]);s.box(6,4,10,2,linen[5]);
        for(let i=0;i<6;i++)s.box(5+2*i,6,1,5,linen[4]);
        s.line(18,6,27,10,lake[0]);s.line(18,5,27,9,lake[6]);
        s.line(27,6,18,11,lake[1]);s.line(27,5,18,10,lake[5]);
        for(let v of [6,10]){s.disc(27,v,2,2,rust[3]);s.dot(27,v,w[5]);}
    }else{
        s.box(3,7,15,5,lake[1]);s.box(3,7,13,2,lake[4]);
        s.box(14,8,6,6,lake[3]);s.box(17,12,4,5,lake[2]);
        s.line(7,8,9,4,linen[5]);s.dot(10,4,edge);
        hank(s,24,7,linen);
    }
}
export function work(s,key,x,y) {
    const family=floor(y/5);
    if(s.w>16 && (key==='o'||key==='g')){
        for(let i=0;i<s.w;i+=16){
            const p=new Sheet(16,24);
            work(p,key,x+i/16,y);
            s.stamp(p,i,0);
        }
        return;
    }
    if(key==='c')cart(s);
    if(key==='d')desk(s,'copy');
    if(key==='l')desk(s,'loom');
    if(key==='k')desk(s,y===5?'mend':'comb');
    if(key==='p'){
        const left=x<10;
        // The front leg meets the end of the painted hoop in the row above.
        const u=left?8:12;
        beam(s,u,0,u+(left?-2:1),21,w,4);
        if(!left){
            s.box(0,0,13,2,w[0]);
            beam(s,0,1,12,0,w,3);
            beam(s,12,0,7,8,w,3);
        }
        knot(s,u,3);knot(s,u,15,1);
        s.box(u-(left?4:1),20,6,3,w[1]);
        s.box(u-(left?3:0),20,4,1,w[3]);
    }
    if(key==='g'){
        const ink=x%2===1?lake:rust;
        drinking(s,7,22,ink);
        s.line(4,1,8,10,w[1]);s.line(5,1,9,10,w[4]);
        s.box(2,9,6,10,ink[1]);s.box(3,9,4,8,ink[3]);
        s.box(4,9,2,6,ink[4]);s.box(3,10,3,1,linen[4]);
        s.box(6,16,2,3,ink[2]);
    }
    if(key==='o')bobbin(s,7,x%2===0?22:19,x%2===0?linen:rust);
    if(key==='b'){
        const n=s.w;
        weave(s,0,11,n,11,w,edge);
        const p=family===3?lake:family===2?leaf:linen;
        for(let i=6;i<n-2;i++){
            const j=i%7===0;
            s.box(i,8,1,11,edge);s.box(i,9,1,9,j?w[1]:p[2]);s.box(i,10,1,4,j?linen[4]:p[4]);
            s.dot(i,10,j?linen[5]:p[5]);
        }
        hoop(s,6,13,6,6,linen);
        if(n>16) {
            s.box(n-6,11,4,4,linen[2]);
            s.box(n-6,11,3,2,linen[4]);s.dot(n-5,11,linen[5]);
        }
    }
    if(key==='q'){
        for(let u of [5,10]){
            const v=u===5?15:20;
            s.disc(u,v,5,4,edge);s.disc(u,v,4,3,rust[2]);s.disc(u,v-2,4,2,w[4]);
            s.box(u-3,v-2,7,1,leaf[2]);s.dot(u-1,v-2,leaf[5]);s.dot(u+1,v-2,leaf[4]);
            s.box(u-3,v,4,1,rust[5]);
        }
    }
    if(key==='j'){
        s.box(1,10,14,11,edge);
        hank(s,5,10,linen);hank(s,10,8,lake);hank(s,10,12,rust);
        weave(s,1,13,14,9,w,edge);
        s.box(2,13,12,1,w[5]);s.box(3,15,10,1,w[4]);
    }
}
export function mat(x,y) {
    const s=new Sheet(16,24);
    weave(s,0,10,16,13,y===10?lake:linen,w[1]);
    s.box(1,12,14,1,linen[4]);s.box(1,20,14,1,linen[4]);
    for(let i=1;i<15;i+=2)s.dot(i,22,linen[5]);
    return s;
}
