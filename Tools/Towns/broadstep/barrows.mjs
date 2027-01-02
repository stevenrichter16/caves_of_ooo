// Distinct working loads. Boiler covers, wheels and sails all follow
// the same foot line. One owner's slice is exactly sixteen pixels wide.
import {arc,knot,ellipseShadow,beam,edge,timber as oak,linen,lake,leaf,rust,
    round,abs,min,max,salt,cos,sin,PI} from '../ink.mjs';
import {arch,curve,cloth,outline,silk} from './cut.mjs';

export function wheel(s,x,y,r=7){
    s.disc(x+1,y,r+.25,r,edge);
    s.disc(x-1,y,r,r,edge);
    s.disc(x-1,y,r-1,r-1,oak[3]);
    s.disc(x-1,y,r-2,r-2,oak[0]);
    for(let k=0;k<8;k++){
        const d=PI*k/4;
        const u=round((r-2)*cos(d)),v=round((r-2)*sin(d));
        s.line(x-1,y,x+u-1,y+v,(k+1)%2?oak[3]:oak[2]);
        if(v<=0)s.dot(x-1+u+(k===4?-1:k===0?1:0),y+v+(v<=-2?-1:0),oak[5]);
    }
    s.disc(x-1,y,2,2,edge);s.box(x-2,y-1,3,3,oak[4]);
    s.box(x-2,y-1,2,1,linen[5]);s.dot(x-1,y,oak[1]);
    s.line(x-4,y-r+2,x-2,y-r+1,oak[5]);
}
export function cask(s,x,y,w,h,p=oak){
    const r=round(w/2);
    s.box(x-r,y-h,w,h,edge);s.box(x-r+1,y-h+2,w-2,h-3,p[2]);
    for(let j=2;j<w-2;j+=3)s.box(x-r+j,y-h+2,2,h-4,p[j*2<w?3:1]);
    for(let j=2;j<h-3;j+=4){
        s.box(x-r+1,y-j,w-2,1,p[1]);s.box(x-r+2,y-j-1,3,1,p[4]);
    }
    s.disc(x,y-h+2,r,3,edge);
    s.disc(x,y-h+2,r-1,2,p[4]);s.disc(x,y-h+2,r-2,1,p[1]);
    s.box(x-r+2,y-h+3,3,1,p[5]);
}
export function parcel(s,x,y,w,h,p=linen,tape=oak){
    s.box(x,y-h,w,h,edge);s.box(x+1,y-h+1,w-2,h-2,p[2]);
    s.box(x+1,y-h+1,w-3,2,p[4]);s.box(x+2,y-h+3,w-6,h-5,p[3]);
    s.line(x+2,y-h+1,x+4,y-h+1,p[5]);
    let a=x+round(w*.6);
    s.box(a-1,y-h,3,h,edge);s.box(a,y-h+1,1,h-2,tape[3]);
    s.box(a,y-h+1,1,2,tape[5]);s.dot(x+w-2,y-2,p[1]);
}
export function lamp(s,x,y){
    s.box(x-1,y-5,3,5,edge);
    s.box(x-3,y-3,7,8,edge);s.box(x-2,y-4,5,10,edge);
    s.line(x-2,y-2,x,y-4,oak[4]);s.line(x,y-4,x+2,y-2,oak[2]);
    s.box(x-2,y,5,4,oak[2]);s.box(x-1,y,3,4,0xec912a);
    s.box(x-1,y,2,3,0xffda6f);s.box(x,y,1,2,0xfff2b6);
    s.box(x-2,y+4,5,1,oak[3]);s.dot(x-1,y+4,oak[5]);
}
function stand(s,x,y,width){
    beam(s,x-10,y-4,x+width+8,y-2,oak,3);
    s.box(x,y-4,width,10,edge);
    s.box(x+1,y-3,width-2,7,oak[2]);s.box(x+1,y-3,width-2,2,oak[4]);
    s.box(x+1,y,width-2,1,oak[0]);
    for(let u=2;u<width-4;u+=4+salt(u,y)%8){
        let n=salt(u,x)%3;
        s.box(x+u,y+1+n,3,1,oak[n===2?1:3]);
    }
    for(let u of [2,width-8]){
        s.box(x+u,y-4,4,9,edge);s.box(x+u+1,y-3,2,7,oak[3]);
        s.dot(x+u+1,y-2,linen[5]);s.dot(x+u+1,y+2,oak[5]);
    }
    wheel(s,x+11,y+5);wheel(s,x+width-13,y+5);
}
function wafers(s,x,y,n,p){
    for(let i=0;i<n;i++){
        const a=x+6*i;
        let k=salt(i,n)%3;
        s.disc(a,y-k,4,4,edge);
        s.disc(a,y-k,3,3,p[3]);s.disc(a-1,y-1-k,2,2,p[4]);
        s.dot(a-2,y-2-k,p[5]);
        if(i%2){
            s.box(a-1,y-k-5,1,3,oak[1]);s.box(a,y-k-5,3,1,leaf[4]);
        }
    }
}
function plank(s,x,y,w){
    s.box(x,y,w,5,edge);s.box(x+1,y+1,w-2,1,oak[4]);s.box(x+1,y+2,w-2,2,oak[2]);
}
function scroll(s,x,y,p=linen){
    s.box(x,y-14,6,14,edge);s.box(x+1,y-13,4,12,p[2]);s.box(x+1,y-13,2,11,p[4]);
    s.box(x,y-6,6,2,rust[1]);s.box(x+1,y-6,3,1,rust[4]);
    s.box(x+1,y-13,3,1,p[5]);s.dot(x+2,y-12,p[1]);
}
function onDisplay(s,k,middle){
    let x=middle-30;
    if(k===0){
        wheel(s,x+7,47,8);
        beam(s,x+14,48,x+48,48,oak,4);
        wheel(s,x+44,47,9);
        parcel(s,x+22,55,13,8,lake);
        for(let i=0;i<4;i++)s.box(x+10+i*3,49,2,5,i===1?linen[5]:oak[3]);
        plank(s,x-3,53,65);
        s.line(x+26,43,x+36,38,oak[4]);s.line(x+34,37,x+36,40,lake[5]);
    } else if(k===1){
        for(let [u,h,p] of [[3,14,silk],[15,17,lake],[29,10,linen],[42,13,rust]])
            parcel(s,x+u,56,15,h,p);
        parcel(s,x+31,46,11,7,leaf);
        s.box(x+14,56,14,9,edge);
        s.box(x+15,56,12,8,silk[3]);
        for(let j of [56,61,63])s.box(x+15,j,12,1,j===63?silk[5]:linen[4]);
        for(let i=0;i<5;i++)s.dot(x+17+2*i,59,linen[5]);
    } else if(k===2){
        wafers(s,x+7,49,3,rust);wafers(s,x+28,50,2,leaf);
        for(let j=0;j<3;j++){
            s.box(x+37,52-j*4,11,4,linen[0]);
            s.box(x+38,52-j*4,9,2,linen[3]);s.box(x+39,52-j*4,5,1,linen[5]);
        }
        cask(s,x+55,56,10,13);
        for(let i=0;i<3;i++)s.box(x+50+i*4,42-i%2*3,2,5,i%2?rust[4]:leaf[4]);
        plank(s,x,53,48);
    } else {
        for(let i=0;i<4;i++)scroll(s,x+6*i,54-i%2*2,i===2?rust:linen);
        s.box(x+28,44,19,12,edge);s.box(x+29,45,17,9,linen[3]);s.box(x+30,45,14,7,linen[5]);
        for(let i=0;i<3;i++)s.box(x+31,46+2*i,8+i%2*4,1,oak[2]);
        s.line(x+41,52,x+48,40,oak[1]);s.line(x+45,44,x+50,38,lake[5]);
        parcel(s,x+48,55,12,10,lake);plank(s,x-2,54,64);
    }
}
function rigging(s,x1,y1,x2,y2){
    const mid=[round((x1+x2)*.5),max(y1,y2)+25];
    arc(s,[x1,y1+1],mid,[x2,y2+1],edge,2);
    for(let i=0;i<2;i++)arc(s,[x1,y1+i],[mid[0],mid[1]+i],[x2,y2+i],i?oak[2]:linen[4]);
}
export function barrow(s,key,x,y){
    let k=({7:0,4:1,18:2,16:3})[y];
    let stage=[2,0,2,1][k], away=k===2;
    const {q:[a,b,c,d,e,f],pts}=arch(s,stage,away);
    const w=s.w, m=round(w*.5)+(k===2?-5:k===3?6:0);
    let left=a[0]<c[0]?a:c, right=left===a?c:a;
    let u=max(8,min(left[0],16)),v=min(w-10,right[0]);
    // The cloth casts a soft wedge on the pitch. Clip to the
    // footprint. Removing a cart side also removes its shade.
    for(let i=u;i<=v;i++){
        let t=(i-u)/(v-u),f=abs(t-(away?.36:.64));
        let j=round(42+f*24);
        s.box(i,j,1,66-j,0x101222,61);
        s.box(i,j+3,1,63-j,0x10121e,86);
    }
    ellipseShadow(s,m,65,round(.48*w),7,191);
    s.box(u-6,59,v-u+12,5,0x1d1620,118);
    // The line carrying the tools stays visible through the low cut.
    beam(s,u,35,v,35,oak,3);
    if(k===0){
        for(let i=0;i<4;i++){
            let n=m-4+i*8;
            s.box(n,36,2,7+i%2*2,edge);s.box(n,36,1,6+i%2*2,oak[3]);
            s.box(n-2,40+i%2*3,5,3,edge);s.box(n-1,40+i%2*3,3,1,lake[4]);
        }
    }
    if(k===3 || k===1)rigging(s,u,28,m-8,24);
    else rigging(s,m+6,25,v-1,26);
    for(let [px,py] of [[u,left[1]],[v,right[1]]]){
        beam(s,px,py-2,px,65,oak,5);
        s.box(px-2,py-3,5,2,edge);s.box(px-1,py-2,3,1,oak[5]);
        for(let z of [36,61])knot(s,px,z);
        s.box(px-3,65,7,2,edge);
    }
    // A second, lower tack opens on one stall only.
    if(k===3){
        beam(s,u,9,u,30,oak,4);
        knot(s,u,10);
        let fly=[[u+1,10],[v,27],[m+11,37]];
        cloth(s,fly,silk[2]);outline(s,fly,silk[0]);
        s.line(...fly[0],...fly[1],silk[5]);knot(s,v,27);
        s.line(m+11,36,m+11,44,oak[2]);
        s.dot(m+12,37,linen[4]);
    }
    if(k===1){
        s.box(m-23,36,46,13,edge);
        for(let d=0;d<6;d++)s.box(m-22+d*7,37,6,9,d%2?oak[1]:oak[2]);
    }
    stand(s,m-31,58,64);
    onDisplay(s,k,m);
    cask(s,k===2?m+42:m-44,65,14,k===1?15:13);
    s.box(e[0],e[1],2,7,oak[1]);knot(s,e[0]+1,e[1]+1,1);
    // Two differently tensioned panels. The ridges converge on the pin.
    cloth(s,pts,(px,py)=>{

        const pct=(px-a[0])/(c[0]-a[0]);
        const sag=1-pct;
        const top=sag*sag*a[1]+2*pct*sag*b[1]+pct*pct*c[1];
        const dy=py-top;
        const h=max(1,e[1]-py);
        // Folds open from the point of tension. A flat, calm face catches
        // the light while only one return falls into deep shade.
        const u=(px-e[0])*(away?-1:1)/h;
        const creaseX=(.48*(c[0]-a[0])+a[0]-e[0])*(away?-1:1)/(e[1]-.55*(a[1]+c[1]));
        const sleeve=u-creaseX;
        let rank=dy<3?6:dy<7?5:4;
        if(sleeve<0) rank-=1;
        if(sleeve<-.6) rank-=1;
        if(sleeve>1.55) rank-=1;
        if(sleeve>2.7) rank-=1;
        if(sleeve<.14 && sleeve>-.04) rank-=1;
        if(sleeve>.14 && sleeve<.21 && dy>4) rank+=1;
        if(dy<3)rank=max(5,rank);
        if(abs(dy-2)<.45 && pct<.6)rank+=1;
        if(k===1 && (dy>12||sleeve<-1))rank--;
        return silk[max(1,min(7,rank))];
    });
    outline(s,pts,edge);
    arc(s,a,b,c,silk[2]);
    arc(s,[a[0]+1,a[1]+1],[b[0],b[1]+1],[c[0]-1,c[1]+1],silk[7]);
    const wind=curve(a,b,c,36);
    for(let i=4;i<15;i++)s.line(wind[i][0],wind[i][1]+1,wind[i+1][0],wind[i+1][1]+1,silk[8]);
    // Tie the point of each corner back to the mast.
    for(let [tip,bollard] of [[left,u],[right,v]]){
        s.line(tip[0],tip[1]-1,bollard,tip[1]-2,oak[1]);
        s.line(tip[0],tip[1],bollard,tip[1]-1,linen[4]);
    }
    for(let [px,py] of [[u,left[1]+1],[v,right[1]+1]]){
        knot(s,px,py);s.dot(px-1,py-2,linen[6]);
    }
    // A lit cage hangs from the free end of the cross bar.
    let lx= k===2||k===0?w-24:24;
    s.box(lx,34,1,10,oak[0]);s.box(lx+1,35,1,8,oak[3]);lamp(s,lx,45);
}
