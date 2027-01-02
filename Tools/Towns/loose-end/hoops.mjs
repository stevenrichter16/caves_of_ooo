// Each cover bends across actual ash hoops. The lit band climbs the
// transverse curve. A patch, a roll or a line of pins sits on that curve.
import {edge, timber as w, linen, lake, rust, leaf, beam, knot, hoop, arc, salt, abs, sin, cos, max, min, round, floor, sqrt, clamp} from '../ink.mjs';

const darker=[0x241524,0x3e2431,0x5e342e,0x754038,0x9e5c40,0xd18455];
function roll(s,x,y,length,red,flip=false) {
    const h=6;
    for(let i=0;i<length;i++) {
        const u=x+i;
        const v=y-round(1.5*sin(i/length*3.14));
        const p=(i<length*.32||i>length*.72)?linen:red;
        s.box(u,v-h,1,h*2+1,edge);
        for(let j=-h+1;j<h;j++){
            let t=j<-3?4:j<0?5:j<2?4:j<4?3:1;
            if(i%7===0||i%11===1)t--;
            if(salt(i,j)%8===0)t--;
            s.dot(u,v+j,p[max(1,t)]);
        }
    }
    hoop(s,flip?x+length-1:x,y,6,6,red);
    for(let t of [.21,.79]) {
        let u=x+round(length*t),v=y-1;
        s.line(u-1,v-h,u+1,v+h,w[1]);s.line(u,v-h+1,u+2,v+h-1,linen[4]);
        s.box(u-1,v-4,3,2,linen[5]);s.dot(u+2,v+5,w[1]);
    }
}

// Thumb studies 0..5. Versions 0, 2 and 3 keep an open counter visible.
function construction(i,t) {
    switch(i) {
        case 0:return [11-3*t+1.5*sin(t*5),34-4*t+3*sin(3*t),.95];
        case 1:return [5+14*abs(2*t-1),33+3*abs(2*t-1),.22];
        case 2:return [8+6*t+1.6*sin(t*10),35+4*t-9*sin(3.14*t)**6,1.15];
        case 3:return [15-7*t+1.1*sin(t*8),38-5*t-6*sin(3.14*t)**4,1.08];
        case 4:return [6+12*(.5-.5*cos(4*3.14*t)),35+4*t,.2];
        case 5:return [6+12*t,28+13*t,.1];
        default:return [10+3*sin(5*t),35-7*abs(sin(2*3.14*t))**3,1];
    }
}
export function shelter(s,style,light) {
    const width=s.w;
    const end=width-26;
    const rise=u=>construction(style,u/end);
    const left=8;
    const poles=[left,round(end*(style===2?.29:.4)),round(end*.71),end+1];
    const shape=u=>rise(clamp((u-left)/(end-left),0,1)*end);
    const side=round(shape(end)[0]);
    // Open end. Dark returns leave a clear, lit edge on the last hoop.
    s.box(end+2,side+14,19,47-side-14,0x170f20,185);
    for(let [x,v] of [[end+21,side+17],[left+14,24],[round(end*.76),18]]){
        beam(s,x,v,x,44,darker);
        s.box(x-2,43,6,3,w[0]);
    }
    for(let j=0;j<=23;j++) {
        const r=j/23;
        const y=side+round(16*(1-sqrt(max(0,1-r*r))));
        s.line(end+j,y,end+j,y+4,edge);
        s.box(end+j,y+1,1,2,j<15?w[4]:w[2]);
        if(j%5===0)s.dot(end+j,y,w[5]);
    }
    beam(s,end,47,end+20,43,darker,3);
    beam(s,end+19,34,end+19,47,darker,3);
    // Paint the low interior rail only on real roof cells. A missing
    // workbench must never leave an apparent replacement behind.
    for(let x=left;x<end;x++){
        s.box(x,42,1,6,0x170f1a,215);
        if(x%53>=2)s.dot(x,45,0x583128);
    }
    // A shadow inside the roof, never below the people.
    for(let x=left-1;x<end+3;x++){
        let taper=round(3*cos(x*.067));
        s.box(x,25,1,22,0x241325,191);
        s.box(x,30,1,11+taper,0x170f1a,234);
    }
    for(let x of poles){
        beam(s,x,19,x,47,x===left||x>end?w:darker);
        if(x>end||x===left)beam(s,x,46,x+(x===left?12:-11),30,w,3);
    }
    beam(s,left-3,35,end+4,32,darker,3);
    const lengths=[[40,25,27,22,35,36,23,26],[29,18,25,20],[22,25,38,30,19,41,28],[40,17,27,39,27],[22,43],[16,22],[32,23,26,17,35,16,21]][style];
    let edges=[],dx=-13;
    while(dx<=width+30){
        edges.push(dx);
        dx+=lengths[(edges.length-1)%lengths.length];
    }
    function colour(t,hue){
        return hue[clamp(t,0,6)];
    }
    const ties=[];
    for(let u=left-1;u<=end;u++) {
        let [ridge,hem,bend]=shape(u);
        const x0=round(ridge);
        const h=round(hem)-x0;
        // Shaded selvage separates weight and unsupported fringe.
        let sector=edges.findLastIndex(i=>i<=u);
        let off=u-edges[sector],diff=edges[sector+1]-u;
        let red=(sector+style)%2===0;
        const pallet=red?rust:linen;
        let ripple=round(1.6*sin(3.14*off/(off+diff)));
        const shag=salt(u>>1,style,7)%4===0?2:0;
        const bottom=h+shag+ripple;
        // Cover lies above the beam. Ribs run towards the viewer.
        for(let v=-1;v<=bottom;v++){
            let t=v/h;
            const lean=round(15*bend*(1-sqrt(max(0,t)))+1.9*sin(.013*u+3.14*t));
            const x=u+lean;
            const y=x0+v;
            const r=salt(u>>1,v>>1,style);
            let light=t<.05?4:t<.20?5:t<.48?4:t<.84?3:2;
            if(t<.35 && u<end*.41 && u%12<6)light++;
            if(u>19 && u<59 && t<.28 && style===0)light--;
            if(off<2||diff<2)light=off===0?1:diff<2?light-1:light+1;
            else if(off===3 || diff===3)light+=red?1:0;
            else if(off%8===1&&t>.18)light-=1;
            else if(off%8===2 && t<.81)light+=r%3!==0?1:0;
            if(t>.4 && abs(sin(t*13+u*.032))>.95 && r%3===0)light--;
            if(r%17===2)light--;
            if((style===3||style===2)&&v>=h-6&&v<h-3 && (u+v)%6<3)light=red?5:2;
            if(v===bottom||v===-1)light=-1;
            if(v===bottom-1 && u%4===2)light=4;
            let c=light<0?edge:colour(light,pallet);
            // Join consecutive integer projections on sloping strips.
            s.box(x-1,y,2,1,c);
            if(v<=0)s.dot(x,y-1,edge);
            if(v===bottom && off===1)ties.push([x,y]);
        }
        if(salt(u,0,1)%7===2) {
            const j=round(hem)+ripple;
            const h2=2+salt(u,1)%5;
            s.box(u,j,1,h2,pallet[2]);
            if(h2>3)s.dot(u,j+3,pallet[4]);
        }
    }
    // The forward faces of the hoops carry the two outer legs.
    for(let x of [left,end+1]){
        let [ridge,hem,bend]=shape(x);
        const v=round(hem)+2;
        const tail=x+round(15*bend)+1;
        const c=x===left?w:darker;
        arc(s,[x-1,v],[x-1,ridge+2],[tail+1,ridge-1],edge,5);
        arc(s,[x,v],[x,ridge+3],[tail,ridge],c[3],3);
        arc(s,[x,v-2],[x,ridge+1],[tail,ridge],w[5]);
        beam(s,tail-1,round(ridge)+2,tail+6,round(ridge)-3,w);
        knot(s,tail,round(ridge)+1,x===left);
        knot(s,x,v-1,1);
        s.dot(x+2,v-3,linen[5]);
        if(x>end){
            beam(s,x,v,x,47);
            beam(s,x,46,x+20,43,w,3);
        }
    }
    for(let [i,[x,y]] of ties.entries()) {
        if(i%2!==0||x<left+6||x>end-4 || abs(light-x)<7)continue;
        const drop=min(45,y+4+salt(i,style,2)%7);
        s.box(x,y,1,max(0,drop-y),linen[2]);
        s.dot(x,y+1,linen[5]);s.box(x-1,drop,3,2,w[1]);s.dot(x,drop,linen[4]);
        if(style===3 && i===2) {
            for(let j=0;j<8;j++)s.line(x+j,y,x+j,drop+(j%3),j%2===0?lake[3]:lake[4]);
        }
    }
    // Visible lamp thread ends on the real LightSourcePart.
    s.box(light-1,round(shape(light)[1])-1,2,8,edge);
    s.box(light,round(shape(light)[1]),1,5,w[4]);
    if(style===0)roll(s,34,8,49,rust);
    if(style===2){
        roll(s,28,9,34,linen,true);
        beam(s,end-45,12,end+17,14,w,3);
        knot(s,end-20,13);
        for(let i=0;i<4;i++){
            const x=end-35+i*8;
            s.box(x,7,4,5,edge);s.box(x+1,7,2,4,i<2?rust[4]:leaf[4]);
            s.box(x+1,6,2,1,w[5]);
        }
    }
    if(style===3)roll(s,end-66,8,38,rust,true);
    if(style===6) {
        roll(s,30,10,36,linen);
        roll(s,76,12,23,lake,true);
    }
}
