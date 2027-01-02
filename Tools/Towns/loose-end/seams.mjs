// Ragged contact with the soil. Light never describes a continuous curb.
// The seam thins to a few trailing fibres in the cart's wheel channels.
import {Sheet, salt, round, sin, cos, abs, min, max, floor, clamp, rgb, arc} from '../ink.mjs';

const husk=rgb('301d22 49242b 602f26 834029 99532d b96a37 cf934c e5aa56');
const glint=rgb('bd7742 f2ba6b d39a55 f5cd93 e39c55');
const fibre=rgb('844c35 b46841 d39750 e5ba75 f5d190 e4af6e');

export function lengthOfCloth(set,x,y,length){
    const w=(length+4)*16, s=new Sheet(w,24);
    const row=y/5;
    const track=42*16+round(67*sin((y*24+14)*.0065+.12))-x*16;
    const end=w-64;
    for(let u=0;u<end+21;u++) {
        let dent=abs(abs(u-track)-11);
        let wear=clamp((dent-1)*.2,0,1);
        const n=salt(u>>1,y);
        let fade=1-clamp((u-end+20+(n%8-4))/36,0,1);
        const m=14+round(sin(u*.032+row)+.7*sin(.16*u));
        const width=round((5.3+(n%3-1)*.65+sin(.058*u))*(.7+.3*wear)*fade);
        for(let j=-width-3;j<width+3;j++) {
            let v=m+j;
            let g=salt(u>>1,v>>1,row);
            let d=width-abs(j);
            if(d<0 && g%4!==1)continue;
            let strength=round((d<=0?97:d===1?164:235)*(.45+.55*wear)*fade);
            let shade=(g%3)+1;
            if(j<-1)shade++;
            if(d<0)shade=g%2+2;
            if((u%19)<4 && (j+1)%4===0)shade+=1;
            s.dot(u,v,husk[shade],strength);
        }
        if(dent<=3){
            if(n%3!==1)s.box(u,m-(n%4)+1,2,2,0xc29155,126);
            continue;
        }
        if(fade<.24)continue;
        if(n%7===1 && u%2===0){
            let v=m-2+(n>>>4)%4;
            s.box(u,v,3+n%5,2,husk[1],230);
            s.box(u+1,v,2+n%4,1,husk[5],210);
            s.dot(u,v+2,0x372524,205);
        }
        if(salt(u,y,9)%8===2){
            let v=m-width+1+(n>>>6)%4;
            s.box(u-2,v,6,2,husk[3]);
            s.box(u,v,2+n%4,1,husk[5]);
            s.box(u-1,v-1,n%3+1,1,glint[(n>>8&255)%5],230);
            if((n&3)===0)s.dot(u-3,v-2,glint[4]);
        }
        if(n%37===2){
            const v=m+5;
            s.line(u,v,u+2,v-3,0x616332);s.line(u,v,u-1,v-2,0x79803b);
            s.dot(u+2,v-3,0x9d954e);
        }
    }
    // A cuff, flake of binding chitin, a worn shoe toe and a broken
    // herringbone are partially buried. None is a separate loose item.
    if(row===1){
        s.box(end-20,12,12,4,0x603533);
        for(let k=0;k<4;k++){
            s.line(end-21+3*k,14,end-19+3*k,11,0x89543a);
            s.dot(end-20+3*k,12,0xa8774d);
        }
    } else if(row===2) {
        for(let k=0;k<3;k++){
            let u=end-27+k*5,v=12+3*(k%2);
            s.line(u,v,u+3,v-2,0x6e4241);
            s.line(u+1,v,u+4,v-2,0xba875b);s.dot(u+3,v-1,0xd69e66);
        }
    } else if(row===3){
        const u=end-28;
        s.box(u,8,6,5,0x4b2530);s.box(u+1,9,4,4,0x7e4130);s.box(u-1,7,7,2,0xa9643e);
        s.box(u+1,7,4,1,0x47262c);s.box(u,12,11,4,0x4d2730);
        s.box(u+1,11,8,3,0x925035);s.box(u+2,10,3,1,0xd5884a);
        s.dot(u+8,11,0xbf7d4b);s.box(u+6,14,4,1,0x945330);
    } else{
        for(let i=0;i<5;i++)s.line(end-29+4*i,14,end-25+4*i,11,0xc67749);
    }
    for(let i=0;i<5;i++) {
        let last=12+i%3;
        const size=39+salt(i,row,4)%25;
        for(let j=-8+i;j<size;j++){
            let v=round(13+(i-2)*min(1,(j+5)/33)*3.5
                +(1.9+.32*i)*sin(j*(.16+.013*i)+i+row*1.3));
            let u=end+j,c=fibre[1+(salt(row,j>>2,i)%5)];
            s.line(u-1,last+1,u,v+1,0x462325,168);
            s.line(u-1,last,u,v,c,228);
            if(j%11===1)s.dot(u,v,fibre[4]);
            last=v;
        }
    }
    set.place(x,y,s);
    return false; // The same panel includes all four lace slices.
}
