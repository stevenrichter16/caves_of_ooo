// Ragged contact with the soil. Light never describes a continuous curb.
// The seam thins to a few trailing fibres in the cart's wheel channels.
import {Sheet, salt, round, sin, cos, abs, min, max, floor, clamp, rgb, arc} from '../ink.mjs';

const husk=rgb('301d22 49242b 602f26 834029 99532d b96a37 cf934c e5aa56');
const glint=rgb('bd7742 f2ba6b d39a55 f5cd93 e39c55');
const fibre=rgb('844c35 b46841 d39750 e5ba75 f5d190 e4af6e');

export function lengthOfCloth(set,x,y,length){
    let extra=0;
    while(set.mark(x+length+extra,y)==='t')extra++;
    const w=(length+extra)*16,s=new Sheet(w,24);
    const row=y/5;
    const track=42*16+round(67*sin((y*24+14)*.0065+.12))-x*16;
    const end=length*16;
    for(let u=0;u<end+21;u++) {
        let dent=abs(abs(u-track)-11);
        let wear=clamp((dent-4)*.09,0,1);
        if(dent<4)continue; // let the real wheel channel cross at grade
        const n=salt(u>>1,y);
        let fade=1-clamp((u-end+20+(n%8-4))/36,0,1);
        const m=14+round(sin(u*.032+row)+.7*sin(.16*u));
        const width=round((5+(n%3-1)+1.15*sin(.058*u+row))*(.42+.58*wear)*fade);
        for(let j=-width-3;j<width+3;j++) {
            let v=m+j;
            let g=salt(u>>1,v>>1,row);
            let d=width-abs(j);
            if(d<0 && g%4!==1)continue;
            let strength=round((d<=0?97:d===1?164:235)*(.12+.88*wear)*fade);
            let shade=(g%3)+1;
            if(j<-1)shade++;
            if(d<0)shade=g%2+2;
            if((u%19)<4 && (j+1)%4===0)shade+=1;
            s.dot(u,v,husk[shade],strength);
        }
        if(dent<10){
            if(n%3!==1)s.box(u,m-(n%4)+1,2,2,0xc29155,126);
            continue;
        }
        if(fade<.24)continue;
        if(salt(u>>1,row,1)%19===0){
            s.box(u-1,m-width-3,2,3,0x405128,199);
            s.line(u-1,m-width-1,u-3,m-width-3,0x71782e,203);
            s.dot(u-4,m-width-4,0xb8ad46,185);
        }
        if(u%6===0 && salt(u,row,8)%5===1){
            const k=m-3+round(2*sin(.12*u+row));
            s.box(u,k,3,1,0xe0a255);s.dot(u+2,k+1,0x80432a);
        }
        if(n%7===1 && u%2===0){
            let v=m-2+(n>>>4)%4;
            s.box(u,v,3+n%5,2,husk[1],230);
            s.box(u+1,v,2+n%4,1,husk[5],210);
            s.dot(u,v+2,0x372524,205);
        }
        if(salt(u,y,9)%8===2){
            let v=m-width+2+(n>>>6)%5;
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
        const u=end-12;
        s.box(u,8,6,5,0x4b2530);s.box(u+1,9,4,4,0x7e4130);s.box(u-1,7,7,2,0xa9643e);
        s.box(u+1,7,4,1,0x47262c);s.box(u,12,11,4,0x4d2730);
        s.box(u+1,11,8,3,0x925035);s.box(u+2,10,3,1,0xd5884a);
        s.dot(u+8,11,0xbf7d4b);s.box(u+6,14,4,1,0x945330);
    } else{
        for(let i=0;i<5;i++)s.line(end-29+4*i,14,end-25+4*i,11,0xc67749);
    }
    // A loop, a broken comb, a skein and the last blue cord caught
    // over the foot of its matching rack. Never four identical forks.
    const count=[0,4,6,3,4][row];
    for(let i=0;i<count;i++) {
        let last=13+i%3;
        const size=extra*16-(i===0 ? 1 : 5+salt(i,row,4)%round(extra*11));
        const phase=salt(i,row,55)%37;
        for(let j=-9+i;j<size;j++){
            const t=clamp((j+7)/(extra*11),0,1);
            let curve=(i-(count-1)*.5)*min(4,14/count)+1.7*sin(j*.15+phase);
            if(row===1)curve+=4*sin(.054*j+1.5*i);
            if(row===2)curve+=.94*cos(.33*j+phase);
            if(row===3)curve+=2.5*cos(.08*j+i*1.1);
            if(row===4)curve=i===0?3*sin(.07*j)+1.4*cos(.19*j)-7*t:curve+4*sin(.07*j-i);
            const kink=sin(.45*j+phase)*.94+cos(.68*j-i)*.57;
            let v=clamp(round(13+curve*t+kink),2,21);
            if(row===4 && i===0 && j>size-9)v=round(6+(v-6)*(size-j-1)/8);
            let u=end+j,c=fibre[2+salt(row,j>>2,i)%4];
            if(row===4&&i===0&&j>16)c=j%11<5?0x68a5a9:0x55869a;
            s.line(u-1,last+1,u,v+1,0x462325,145);
            s.line(u-1,last,u,v,c,207);
            if(j%17===1)s.dot(u,v,fibre[4]);
            if(j>0 && j<25 && j%6!==4)s.dot(u,v+1,fibre[1],163);
            if((j+3*i)%17===0 && j>0 && j<size-2) {
                s.box(u,v-1,2,2,i===0&&row===4 ? 0x679797 : fibre[3]);
                s.dot(u,v-1,fibre[4]);
            }
            if(j%23===4 && i>0){
                s.line(u,v,u+5,v+(i%2?2:-2),fibre[2],170);
            }
            last=v;
        }
    }
    if(row===3){
        arc(s,[end+16,11],[end+26,-5],[end+34,8],fibre[3]);
        arc(s,[end+34,8],[end+42,19],[end+23,15],fibre[2]);
    }
    set.place(x,y,s);
    return false; // The same panel includes all four lace slices.
}
