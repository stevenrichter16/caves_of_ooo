// The Central Exchange. Author the dial at its full footprint in native
// pixels. A discrete break between the lapis tiles also cuts the brass.
// No stretched faces, camera-dependent grain or generated-image pixels.
import {Sheet,rgb,clamp,salt} from './ink.mjs';
import {readFileSync,writeFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
const {atan2,abs,cos,sin,PI,hypot,floor,round,min,max}=Math;
const brass=rgb('472925 6d3a23 965629 bf803c d8a354 f2c77d ffe4aa');
const madder=rgb('482629 5f3329 83432a 9a5732 af663b c48453 e1a670');
const chalk=rgb('552e29 754632 975f40 ae7b52 ca9660 dbb377 e5ca98');
const lapis=rgb('211d31 2f263b 383045 3c3f5c 505879 827979 bca285');
const charcoal=rgb('2d222c 483635 654538 785443 947353 b29162 cdae7b');
const w=432,h=360,cx=w/2,cy=h/2,s=new Sheet(w,h);
const tau=PI*2, mod=(x,n)=>x-n*floor(x/n);
const multiple=(k,x,y)=>salt(floor(x/k),floor(y/k),k);
const patch=(x,y,key)=>salt(floor((x+2*sin(y*.11))/9),floor((y+2*cos(x*.12))/6),key);
const bins=[
    [16,8,brass],[22,10,lapis],[28,16,brass],[41,24,lapis],[65,24,chalk],
    [88,24,chalk],[96,40,lapis],[102,40,brass],[108,40,lapis],
    [124,38,madder],[139,38,madder],[153,44,madder],[160,48,brass],
    [173,54,lapis],[187,54,lapis],[193,60,chalk],[198,60,madder],
    [203,72,brass],[215,79,madder]
];
for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const u=x-cx,v=(y-cy)*1.39,d=hypot(u,v);
    if(d>215)continue;
    const a=mod(atan2(v,u)/tau+.25,1);
    let ring=bins.findIndex(([radius])=>d<=radius);
    let [outer,n,c]=bins[ring],inner=ring===0?0:bins[ring-1][0];
    let shift=ring===10?.56:ring===13?.28:ring===15?.5:0;
    let sweep=ring===4||ring===5;
    const j=floor(a*n+shift),run=mod(a*n+shift,1),circ=d*tau/n;
    const gap=min(run,1-run)*circ,side=min(d-inner,outer-d),joint=min(side,gap);
    let shade=3,mark=salt(ring,j,48),noise=patch(x,y,7);
    if(sweep){
        c=j%6===3?lapis:j%3===0||j%3===2?chalk:madder;
        if(abs(u)<46 && v<0)c=charcoal;
        if(abs(v)<47 && u<0)c=chalk;
    }
    if(ring===13||ring===14){
        if(mod(j,9)<2 || (j%6===2&&ring===13))c=chalk;
        if(mod(j,9)===8||mod(j,9)===2)c=charcoal;
    }
    if(ring===11&&j%4===2)c=charcoal;
    if(ring===15&&j%6<3)c=madder;
    if(ring===7 && j%5===0)c=chalk;
    if(ring===18&&mark%4===1)continue;
    let fracture=patch(x,y,12);
    if(d>135&&((mark%29===7&&joint<2)||(noise%9===1&&joint<2&&side>1)))continue;
    if(ring>=15 && (fracture%11===2||mark%21===4))continue;
    if(ring>=18 && d>205+noise%10)continue;
    if(mark%3===2)shade--;
    if(mark%6===1)shade++;
    if(c===brass)shade=4+(mark%3===0?1:0);
    if(gap<.53 || side<.63)shade=c===lapis?1:0;
    else if((run*circ<1.5&&v<0)||outer-d<1.7)shade+=1;
    else if((1-run)*circ<1.35 || d-inner<1.6)shade-=1;
    if(fracture%11===4&&multiple(3,x,y)%3<2)shade--;
    if(noise%5===2&&multiple(2,x,y)%4===3)shade++;
    if(salt(x,y,3)%17===1)shade--;
    if(ring===16&&j%2===0&&joint>.8)c=brass;
    if(side>1.6 && (ring===13||ring===14) && j%9===4){
        if(abs((run-.5)*circ)+abs(d-173)<5){c=brass;shade=4;}
    }
    if(ring===11 && j%4===2 && abs((run-.5)*circ)<1 && joint>1)c=chalk;
    s.dot(x,y,c[clamp(shade,0,6)]);
}

// The balance is an inlaid tracing with no contact shadow. Old paving
// cuts through the arms in the direction of the loaded carts.
const metal=(x,y,t)=>{
    const old=s.get(round(x),round(y));
    if(old<0 || old===madder[0] || old===chalk[0] || old===charcoal[0])return;
    if (patch(x,y,107)%19===2 && t!==1)return;
    s.dot(x,y,brass[t]);
};
function seam(x,y,u,v,c,thick=0){
    let n=max(abs(x-u),abs(y-v));
    for(let i=0;i<=n;i++){
        let a=x+(u-x)*i/n,b=y+(v-y)*i/n;
        for(let j=-thick;j<=thick;j++)metal(a+j,b,c);
    }
}
for(let dir of [-1,1]){
    for(let j=0;j<=92;j++){
        let a=cx+dir*j, top=cy-81+min(8,floor(j/4)),base=cy-68;
        for(let b=top;b<=base;b++)metal(a,b,b===base?1:b===top?5:b===top+1?4:3);
    }
    let m=cx+92*dir,n=cy-69;
    for(let k of [-27,0,27]){
        seam(m-1,n,m+k-1,n+46,1);
        seam(m,n,m+k,n+46,5);
    }
    for(let v=-11;v<12;v++)for(let u=-33;u<=33;u++){
        const r=hypot(u,v*3);
        if(r<=33)s.dot(m+u,n+48+v,(dir<0?madder:lapis)[r>31?1:r>27?4:v>2?3:2]);
        if(r>=29&&r<32)metal(m+u,n+48+v,v>0?3:5);
    }
    s.box(m-28,n+48,57,1,brass[5]);
    for(let v=-5;v<=5;v++)for(let u=-6;u<=6;u++){
        const r=hypot(u,v);
        if(r<6)metal(m+u,n+v,r<3?1:r<5?5:2);
    }
}
for(let y=cy-87;y<cy-29;y++){
    let d=round(2+abs(sin((y-38)*.126))*3);
    for(let a=-d;a<=d;a++)metal(cx+a,y,a===-d?1:a<0?5:a===d?1:3);
}
for(let v=-17;v<=17;v++)for(let u=-17;u<=17;u++){
    let r=hypot(u,v);
    if(r<16)metal(cx+u,cy-86+v,r>14?1:r>11?4:r>9?5:r>5?2:r>3?4:1);
}
for(let i=0;i<148;i++){
    const a=salt(i,24,11)%128/128*tau,r=175+salt(i,11,14)%38;
    const u=round(cx+r*cos(a)),v=round(cy+r*sin(a)/1.39);
    const l=4+salt(i,34,7)%16;
    if(salt(i,13,5)%4===0){
        for(let j=0;j<l;j++){
            let dx=round(j*sin(a)+sin(j*.8)),dy=round(-j*cos(a));
            s.dot(u+dx,v+dy,-1);
            if(j%3<2)s.dot(u+dx+1,v+dy,-1);
        }
    }else{
        let c=salt(i,12,5)%4===0?chalk[3]:madder[2];
        s.line(u,v,u+l/3,v+2,c);
        s.box(u-1,v-2,5,2,-1);
        s.box(u+2,v,5,1,-1);
    }
}

// A final pass loosens the perimeter where grass has lifted the chips.
// Keep the value of the two pans lower than that of a real pickup.
for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const old=s.get(x,y);
    if(old<0)continue;
    const d=hypot(x-cx,(y-cy)*1.39);
    if(d>184 && (d-184)*.009 > patch(x,y,22)%100/100 &&
        multiple(4,x,y)%6!==4)s.dot(x,y,-1);
    else if(d>175 && salt(x,y,19)%10<2 && multiple(5,x,y)%3===2)s.dot(x,y,madder[1]);
    else if(d<167 && old===brass[5] && patch(x,y,66)%6===0)s.dot(x,y,brass[3]);
}
const out=fileURLToPath(new URL('../../Assets/Resources/Sprites/Live16x24/tally-dial.png',import.meta.url));
if(process.argv.includes('--check')){
    if(!readFileSync(out).equals(s.png()))throw Error('Stale Exchange dial');
}else s.save(out);
