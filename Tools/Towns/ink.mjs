// Square-pixel craft tools. All coordinates are integer pixels from top left.
export {Sheet} from '../Earfold/ink.mjs';
export const rgb=s=>s.trim().split(/\s+/).map(v=>parseInt(v,16));
export const edge=0x180f19;
export const timber=rgb('271621 482834 70402f a85e35 db9150 fad382');
export const linen=rgb('462334 82473a a76a48 cf9565 e9b97d ffe0a3 fff0ce');
export const rust=rgb('351828 642738 8c3233 b44835 db7245 efab6e f8d58e');
export const lake=rgb('191629 28223a 263b54 3e6579 739199 c3bea2 f6dca9');
export const leaf=rgb('192022 263339 344844 517056 769158 bac072 e5d686');
export const {min,max,abs,cos,sin,round,floor,PI,sqrt}=Math;
export const clamp=(n,a,b)=>min(b,max(a,n));
export function salt(x,y,key=0){
    let v=(Math.imul(x,464051)+Math.imul(y,14589131)+Math.imul(key+79,15485867))|0;
    v=Math.imul(v^(v>>>16),0x7feb352d);
    v=Math.imul(v^(v>>>15),0x846ca68b);
    return (v^(v>>>16))>>>0;
}

export function beam(s,x,y,u,v,k=timber,width=4){
    const along=abs(u-x)>abs(v-y);
    const t=round(width/2);
    for(let i=0;i<=width;i++){
        const c=i===0||i===width?edge:i===1?k[4]:i===width-1?k[1]:k[3];
        let a=along?0:i-t,b=along?i-t:0;
        s.line(x+a,y+b,u+a,v+b,c);
    }
    const n=max(abs(x-u),abs(y-v));
    for(let i=2;i<n-1;i++){
        let a=round(x+(u-x)*i/n),b=round(y+(v-y)*i/n);
        if(salt(a,b,19)%11<2)s.dot(a,b,k[2]);
        if(salt(a,b,8)%19<4)s.dot(a-(along?0:1),b-(along?1:0),k[5]);
    }
}
export function knot(s,x,y,style=0){
    s.box(x-2,y-2,5,5,edge);
    s.box(x-2,y-1,5,3,timber[2]);
    for(let j=-2;j<=1;j+=2){
        const slope=style?-1:1;
        s.line(x-2,y+j,x+2,y+j+slope,linen[3]);
        s.line(x-2,y+j,x,y+j,linen[5]);
    }
    s.dot(x+2,y,linen[2]);
}
export function hoop(s,x,y,rx,ry,p=timber){
    s.disc(x,y,rx,ry,edge);s.disc(x-1,y-1,rx-1,ry-1,p[3]);
    s.disc(x,y,rx-2,ry-2,p[1]);s.disc(x,y,rx-3,ry-3,p[4]);
    s.disc(x,y,rx-4,ry-4,p[2]);s.box(x-1,y-1,2,2,p[1]);
    s.box(x-3,y-ry+1,4,1,p[5]);s.dot(x-rx+1,y-1,p[5]);
}
export function arc(s,a,b,c,k,width=1){
    const n=max(8,2*(abs(c[0]-a[0])+abs(c[1]-a[1])));
    let last=a;
    for(let i=1;i<=n;i++) {
        let t=i/n,v=1-t,pt=a.map((m,j)=>round(v*v*m+2*t*v*b[j]+t*t*c[j]));
        for(let u=0;u<width;u++)s.line(last[0]+u,last[1],pt[0]+u,pt[1],k);
        last=pt;
    }
}
export function ellipseShadow(s,x,y,w,h,power=126){
    for(let j=-h;j<=h;j++)for(let i=-w;i<=w;i++){
        let t=1-(i/w)**2-(j/h)**2;
        if(t>0)s.dot(x+i,y+j,0x110b18,round(power*(.4+.6*t)));
    }
}
export function strokeMask(s,mask,x,y,palette){
    let rows=mask.trim().split('\n');
    for(let [j,line] of rows.entries())for(let [i,c] of [...line].entries()){
        if(c==='.')continue;
        if(!(c in palette))throw Error('Missing colour '+c);
        s.dot(x+i,y+j,palette[c]);
    }
}
