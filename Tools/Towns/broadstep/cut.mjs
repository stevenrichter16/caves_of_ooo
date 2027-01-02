import {arc,round,min,max,rgb} from '../ink.mjs';

// Rake-roof studies. Each edge is a quadratic cord. The outer corners
// must remain sharp even where the concave lower edge meets a pin.
export const silk=rgb('161629 123439 15494a 16685b 248368 3ca47c 69c590 9de49a dee8aa');
export function cloth(s,points,colour) {
    const w=s.w,h=s.h;
    let ends=[];
    for(let j=0;j<h;j++){
        ends.length=0;
        for(let i=0;i<points.length;i++){
            let [x,y]=points[i],[u,v]=points[(i+1)%points.length];
            if((y>j)!==(v>j))ends.push((j-y)*(u-x)/(v-y)+x);
        }
        ends.sort((a,b)=>a-b);
        for(let k=0;k<ends.length;k+=2){
            const start=max(0,round(ends[k])),stop=min(w-1,round(ends[k+1]));
            for(let i=start;i<=stop;i++)
                s.dot(i,j,typeof colour==='function'?colour(i,j):colour);
        }
    }
}
export const cuts=[
    // Bow, windward edge control, clew, leech, tack, belly.
    [[2,6],[56,20],[121,16],[92,27],[67,40],[39,30]],
    [[6,21],[37,23],[113,3],[86,23],[42,36],[25,27]],
    [[4,7],[64,19],[120,22],[66,32],[36,40],[31,21]],
    [[3,11],[32,21],[115,13],[104,28],[88,41],[47,28]],
    [[15,19],[47,15],[71,6],[92,14],[115,23],[59,44]],
    [[4,8],[40,22],[120,17],[76,40],[55,39],[31,28]]
];
export function curve(a,b,c,steps=40) {
    let pts=[];
    for(let k=0;k<=steps;k++){
        let t=k/steps,v=1-t;
        pts.push(a.map((m,j)=>v*v*m+2*v*t*b[j]+t*t*c[j]));
    }
    return pts;
}
export function turn(s,k,x,y,away=false) {
    return [round((away?127-x:x)*(s.w-1)/127),y];
}
export function outline(s,pts,c) {
    for(let j=0;j<pts.length;j++){
        const a=pts[j],b=pts[(j+1)%pts.length];
        s.line(...a,...b,c);
    }
}
export function arch(s,k,away=false){
    let q=cuts[k].map(p=>turn(s,k,...p,away)),[a,b,c,d,e,f]=q;
    return {q,pts:[...curve(a,b,c),...curve(c,d,e),...curve(e,f,a)]};
}
export function rough(s,k,phase){
    const {q:[a,b,c,d,e,f],pts}=arch(s,k);
    const p=phase?[0x16192c,0x437466,0xffdf86]:[0xf5eabe,0xf5eabe,0xf5eabe];
    const mid=k===2?31:k===4?70:k===5?52:60;
    for(let [x,y]of [[a[0]+1,a[1]+1],[c[0]-2,c[1]],[e[0],e[1]-2]]){
        s.box(x-1,y,3,63-y,p[0]);
        s.box(x-3,y,6,2,p[2]);
    }
    s.box(18,56,89,6,p[0]);
    for(let x of [32,91])s.disc(x,64,7,7,p[0]);
    s.box(28,44,24,11,p[1]);s.box(28,45,24,2,p[2]);
    s.box(66,49,31,7,p[1]);s.box(70,42,14,8,p[2]);
    if(k===1||k===5){
        let fly=k===1?[[14,8],[102,25],[72,36]]:[[27,13],[114,3],[77,28]];
        cloth(s,fly,p[0]);outline(s,fly,p[1]);
    }
    cloth(s,pts,p[1]);outline(s,pts,p[0]);
    arc(s,a,b,c,p[2]);
    arc(s,a,[mid,30],e,p[0]);
    if(k===4)s.box(55,17,38,24,p[0]);
}
