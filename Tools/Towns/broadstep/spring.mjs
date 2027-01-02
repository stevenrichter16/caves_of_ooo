import {arc,knot,ellipseShadow,beam,edge,timber as oak,linen,lake,leaf,rust,hoop,
    round,abs,min,max,salt,cos,sin,PI,Sheet,rgb} from '../ink.mjs';
import {silk} from './cut.mjs';
import {cask,wheel,parcel} from './barrows.mjs';

const moss=rgb('181823 232523 333c23 4c5c27 73882e 9ca332 ccba49 e4da79');
const peat=rgb('1b141f 37212a 55322c 774933 955e3c bb8848 e2a95b');
const stone=rgb('131620 35272c 4a3e3c 70624f 8a8564 b6b388 ebd09b');
const gill=rgb('211626 452638 71415c ab6e78 d89796 f3ceb0 ffe5bd');

function tuft(s,x,y,k=0){
    const n=salt(x,y,k);
    for(let i=0;i<5;i++){
        let h=(n>>(i*3))%4, u=2*i-5,v=abs(i-2);
        s.line(x,y,x+u,y-6+v-h,moss[1],234);
        s.line(x,y-1,x+u,y-7+v-h,moss[3+(i+k)%2]);
        s.box(x+u,y-7+v-h,2,2,moss[i>2?4:5]);
        if(i===1||k&&i===3)s.dot(x+u,y-7+v-h,moss[6]);
    }
}
function fold(s,x,y,r,k){
    s.disc(x,y,r,r-1,moss[0]);s.disc(x,y-1,r-1,r-2,moss[2]);
    s.disc(x-1,y-2,r-2,r-3,moss[3]);
    for(let i=0;i<r*2;i++){
        let u=salt(i,x,7)%(r*2-3)-r+2;
        let v=round((abs(u)**2/r*.65))-r+2+salt(u,i,k)%5;
        s.box(x+u,y+v,2,2,moss[v<2-r/2?4:3]);
        s.box(x+u,y+v-1,2,1,moss[abs(u+i+k)%3===1?6:5]);
    }
}
export function berth(s,k,x,y){
    const m=round(s.w/2);
    // Low turf lip. The sleeping roll and bolster fill the hollow.
    ellipseShadow(s,m,67,m,5,168);
    for(let i=1;i<s.w-1;i++){
        let d=(i-m)/(m-1);
        let v=round(36+15*d*d*d*d)+salt(i>>2,y)%2;
        s.box(i,v,1,69-v,edge);
        s.box(i,v+2,1,19,peat[abs(d)>.9?2:1]);
        let u=round(47+14*d*d*d*d);
        s.box(i,u,1,65-u,0x160f1a);
        if(abs(d)<.94){
            s.dot(i,u-2,peat[4]);s.box(i,u-1,1,2,peat[2]);
        }
        if(abs(d)>.73){
            s.box(i,u,1,68-u,peat[abs(d)>.88?1:2]);
            s.box(i,u+4+salt(i>>2,y)%3,1,1,peat[4]);
        }
        s.box(i,v,1,u-v-3,moss[2]);
        let h=4+salt(i>>1,y)%4;
        s.box(i,v-1,1,h,moss[3]);s.box(i,v,1,2,moss[4]);
        if(i%2===1)s.dot(i,v,moss[i%5?5:7]);
    }
    for(let i=0;i<3;i++){
        fold(s,14+18*i,39+(i===1?-2:0),7,salt(i,y)%2);
    }
    for(let i of [5,s.w-7]){
        tuft(s,i,47,y%2);
        beam(s,i,51,i,67,peat);
        knot(s,i,55);
        s.box(i-2,68,5,1,edge);
    }
    for(let i of [19,29,44])if(i%3!==y%3) {
        let n=6+salt(i,y)%8;
        s.box(i,43,2,n,edge);s.box(i,42,1,n,moss[4]);
        s.box(i-1,39,3,7,moss[3]);s.dot(i-1,41,moss[5]);
    }
    const p=y===7?lake:rust;
    s.box(12,57,40,12,edge);s.box(13,58,38,10,p[2]);
    s.box(14,58,34,4,p[3]);s.box(14,59,34,1,p[4]);
    for(let u of [17,29,35,43])s.box(u,58,2,10,p[1]);
    parcel(s,y===7?33:14,64,15,9,linen,p);
    s.box(9,67,46,2,peat[2]);s.box(10,67,44,1,peat[4]);
    cask(s,y===7?7:56,70,12,13);
}
export function rug(x,y){
    const s=new Sheet(16,24), i=x-(y===8?15:10), p=y===8?lake:rust;
    for(let u=0;u<16;u++){
        let a=i*16+u;
        if(a<5||a>58)continue;
        const long=salt(a>>1,y)%3;
        s.box(u,0,1,18+long,edge);
        s.box(u,0,1,16,p[1]);s.box(u,0,1,12,p[2]);
        s.dot(u,14,linen[4]);
        if(a<8||a>55){ s.box(u,1,1,13,p[3]);s.box(u,2,1,11,linen[3]);}
        if(a%2)s.box(u,16,1,1+long,linen[4]);
        for(let v=0;v<11;v++){
            let r=abs(v-6)+abs((a-8)%16-8);
            if(a>7&&a<56&& (r===4||r===0))s.dot(u,v,linen[r?4:5]);
        }
    }
    return s;
}
function crown(s,x,y,r,p) {
    s.box(x,y,1,5,p[4]);s.dot(x,y+5,p[1]);
    s.disc(x,y,r,round(r*.6),edge);
    s.disc(x,y-1,r-1,max(1,round(r*.6)-1),p[3]);s.box(x-1,y-2,2,1,p[5]);
}
function column(s,x,y){
    const mirrored=(x+y)%2;
    const curl=n=>mirrored?15-n:n;
    ellipseShadow(s,8,43,8,4,167);
    let form=salt(y,x)%3;
    let h=2+5*form+salt(x,y)%4;
    const stem=(b)=>8+round((1+form*.27)*sin(b*.23+x))+(b<12?1:0);
    for(let i=0;i<3;i++){
        let a=curl(2+5*i),u=curl(stem(35));
        arc(s,[u-1,31],[u-2,40],[a-1,43+(i%2)],gill[0],3);
        arc(s,[u,31],[u-1,40],[a,43+(i%2)],gill[3]);
        s.dot(a,43+(i%2),gill[5]);
    }
    for(let i=38;i>h+7;i--){
        let n=curl(stem(i)), thick=i<20 || i>32?4:2+form;
        s.box(n-thick,i,2*thick+1,1,gill[0]);s.box(n-thick+1,i,2*thick-1,1,gill[2]);
        s.box(n-thick+1,i,thick,1,gill[4]);
        s.dot(n-thick+1,i,gill[3+round(sin(i*.44))+1]);s.dot(n-1,i,gill[5]);
        if((i+y)%9===2)s.dot(n,i,gill[4]);
    }
    const sx=curl(stem(h+8)), b=curl(2);
    // A snapped spiral at a different height on each side.
    for(let [off,width,colour]of [[-3,7,gill[0]],[-2,5,gill[3]],[-2,3,gill[4]],[-1,1,gill[5]]]){
        arc(s,[sx+off,h+10],[curl(13)+off,h-3],[curl(5)+off,h+2],colour,width);
        arc(s,[curl(5)+off,h+2],[b+off,h+3],[b+off,h+8],colour,width);
    }
    s.box(b-2,h+7,5,2,gill[1]);s.box(b-1,h+8,3,1,gill[4]);
    if(form>0){
        // The exposed membrane folds over a snapped lip. No thorn tips.
        let t=h+4;
        s.disc(8,t,7,4,gill[0]);s.disc(8,t-1,7,4,gill[2]);
        s.disc(8,t-2,6,3,gill[4]);s.disc(8,t-2,5,2,gill[1]);
        s.box(5,t-3,6,1,gill[0]);s.box(5,t,6,1,gill[5]);
        for(let n=0;n<4;n++)s.box(3+3*n,t+2,1,1+n%3,gill[3]);
    }
    if(form!==2){
        crown(s,curl(3),31,4,moss);
        crown(s,curl(11),33,3,moss);
    }
    for(let j=0;j<3;j++){
        let u=curl(2+5*j);
        if(j!==1)crown(s,u,39-j*2-(x+y)%2,2,gill);
        s.box(u,44,2,1,gill[j+2]);
    }
    if(y%3!==0)crown(s,curl(12),24+(x+y)%5,3,gill);
    tuft(s,9,45,form);
}
function boulder(s,x,y,r){
    s.disc(x,y,r,r-1,edge);
    s.disc(x,y-1,r-1,r-2,stone[2]);s.disc(x-1,y-2,r-2,r-3,stone[3]);
    s.box(x-2,y-r+1,4,1,stone[5]);s.dot(x-3,y-r+2,stone[4]);
    if(r>5)s.box(x-4,y-2,4,1,stone[4]);
}
export function font(wet){
    let s=new Sheet(16,24);
    ellipseShadow(s,8,19,8,4);
    for(let i=0;i<3;i++)boulder(s,i*6+2,11,4);
    s.disc(8,16,9,6,stone[0]);s.disc(8,16,8,5,stone[3]);s.disc(8,16,8,4,stone[1]);
    s.disc(8,15,7,3,wet?silk[4]:stone[2]);s.box(3,18,9,1,wet?0x77c9b4:stone[1]);
    s.box(7,5,6,3,stone[0]);s.line(7,5,11,4,stone[5]);
    if(wet){
        arc(s,[10,6],[5,6],[7,15],0x0a3d48,4);
        arc(s,[10,6],[5,6],[7,15],0x388d8d,3);
        arc(s,[9,6],[5,6],[7,15],0x9adcb2,1);
        s.box(7,15,4,1,0xcaf8c9);s.dot(5,14,0xeafaed);s.dot(10,12,linen[6]);
        s.box(10,16,3,1,0x99dfb9);s.box(3,16,3,1,0x9dd3b3);
    }
    for(let x of [1,5,11,15])s.box(x-1,20+(x%5===1?0:-1),3,1,stone[4]);
    return s;
}
export function yard(s,k,x,y){
    const end=s.w-1;
    if(k!=='o')ellipseShadow(s,round(end/2),19,round(end/2)+1,4,178);
    switch(k){
    case 'o': column(s,x,y);break;
    case 'a':
        fold(s,8,15,7,x%2);tuft(s,5,16);tuft(s,10,20,1);break;
    case 'w':
        boulder(s,8,14,7);boulder(s,4,18,4);boulder(s,13,18,4);
        tuft(s,x===5?5:11,12);break;
    case 'u':
        parcel(s,1,21,14,14,y===17?linen:rust,lake);if(s.w>16)cask(s,23,21,14,15);break;
    case 'q':
        s.box(2,7,12,14,edge);s.box(3,7,10,11,silk[3]);
        s.box(4,7,3,12,silk[5]);s.box(2,13,12,2,linen[3]);hoop(s,8,6,6,4);break;
    case 'h':
        for(let i=0;i<2;i++){
            s.box(3,7+i*6,26,7,edge);s.box(5,8+i*6,21,4,i?leaf[3]:linen[4]);
            beam(s,1,8+6*i,30,8+6*i,oak,3);
            for(let u of [7,23])knot(s,u,9+i*6);
        }break;
    case 'j':
        beam(s,2,18,30,18,oak,5);beam(s,5,5,24,16,oak,4);wheel(s,19,11,9);break;
    case 'f':
        // Exactly three working teeth beneath the crosspiece.
        beam(s,1,4,end-9,13,oak,4);beam(s,end-18,6,end-22,17,oak,4);knot(s,end-18,11);
        for(let i=0;i<3;i++){
            let q=end-18-2*i,j=6+6*i;
            beam(s,q-1,j,q+13,j+2,oak,3);s.box(q+10,j,3,2,linen[4]);
        }break;
    case 'r':
        beam(s,2,20,end-3,20,oak);
        s.box(5,10,40,9,edge);s.box(6,11,38,7,silk[3]);s.box(6,12,38,2,silk[5]);
        for(let u of [11,18,25,38])knot(s,u,14);
        hoop(s,x===54?6:41,14,5,5,oak);break;
    case 'k':
        beam(s,1,14,end-2,14,oak,5);wheel(s,10,17,5);wheel(s,end-11,17,5);
        for(let i=0;i<3;i++){hoop(s,9+i*13,9,6,5,i===0?lake:oak);s.dot(8+i*13,6,linen[5]);}
        break;
    default: throw Error(k);
    }
}
