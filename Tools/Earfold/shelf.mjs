// A continuous whorl. Coordinates are in gameplay cells, with y downward.
// All the folds share an undercroft. Individual ribs converge like a fan
// from the rolled lip to one root. Only the back of a cap can rise beyond
// an occupied cell. Its narrow light edge stays above the solid footprint.
import {Sheet} from './ink.mjs';
import {mark} from './plan.mjs';

const {round, floor, ceil, sin, abs, min, max, sqrt, PI}=Math;
const clamp=(x,a,b)=>max(a,min(b,x));
const mix=(a,b,r)=>a+(b-a)*r;
const black=0x130d19;
const cellar=[0x211223,0x31192d,0x43203a,0x53283e,0x643147,0x7e4050];
const top=[0x201125,0x33172e,0x502048,0x732f58,0x973662,0xc74968,0xec6c70,0xff996b];
const pleat=[0x190f20,0x30172c,0x44243e,0x662f43,0x824046,0xa4563c,0xd0763e,0xed943e,0xffc551];
const rim=[0x572237,0x8b3643,0xc55945,0xf07849,0xff9f54,0xffc16d,0xffdc94];
const tone=(list,v)=>list[clamp(round(v),0,list.length-1)];
function salt(x,y=0,b=0) {
    let n=Math.imul(x,162109)^Math.imul(y,725479)^Math.imul(b,997);
    n=Math.imul(n^(n>>>16),-1640531527);
    return ((n^(n>>>11))>>>0)/4294967296;
}
function under(x,y){
    return mark(floor(x/16),floor(y/24))==='#';
}
const span=(x,y)=>under(x,y)||mark(floor(x/16),floor(y/24))==='.' && under(x,y+23);
const capHeight=(a,b,x,peak)=>{
    const t=clamp((x-a)/(b-a),0,1);
    if(t<peak)return 1-sqrt(1-((peak-t)/peak)**2);
    return 1-sqrt(1-((t-peak)/(1-peak))**2);
};

// west, east, left end, crest, right end, root, light, displacement, crest fraction
const fans=[
    // North rim and recesses above the beds. The high gill in the west
    // has a long quiet answering fold over the blanket racks.
    [20.5,26.7,4.49,3.39,3.61,4.94,.38,-.09],
    [23.6,28.2,3.92,3.08,3.76,4.35,.42,.08,.57],
    [26.4,32.9,3.88,3.02,3.89,4.18,.71,.07,.42],
    [30.6,35.1,3.88,3.51,3.99,4.31,.30,.04,.49],
    [37.6,43.8,3.80,3.41,3.69,4.09,.26,.11,.6],
    [32.2,40.6,3.91,3.24,3.84,4.96,.56,-.08,.52],
    [40.6,47.4,3.76,3.15,3.90,4.31,.75,-.09,.39],
    [44.1,49.3,3.83,3.29,3.70,4.18,.56,.10,.50],
    [47.4,53.1,3.75,3.04,4.20,4.20,.47,.12,.68],
    [50.2,55,3.66,3.54,4.76,5.31,.84,.07,.4],
    [53.1,57.9,4.72,4.21,4.86,5.31,.47,-.01,.51],
    [55.67,61.6,4.81,4.02,5.54,6.28,.95,-.17,.49],
    [59.2,63.5,5.84,5.09,5.98,6.12,.24,.05,.59],
    [61.9,66.9,5.94,5.15,6.62,7.29,.76,.15,.45],
    [64.5,70.4,5.96,6.04,6.92,7.31,.34,.06,.67],
    [67.4,72.3,6.77,6.83,8.54,8.2,.71,.12,.42],
    [69.8,74.96,7.94,8.24,9.72,9.94,.39,.06,.45],
    [72.2,74.94,9.63,9.24,9.77,9.94,.22,-.08,.34],
    // North-west workshop and laundry. Smaller brackets step down
    // the inside of a single tall trunk instead of a row of pillars.
    [14.6,21.6,5.23,4.12,4.54,5.22,.53,-.03,.55],
    [16.4,23.45,4.67,3.96,4.63,5.13,.86,-.09,.41],
    [21.33,26.3,4.75,3.10,3.84,5.21,.97,.06,.47],
    [11.7,17.8,6.22,5.18,4.84,6.38,.41,-.12,.58],
    [8.3,13.9,7.59,6.22,5.67,7.69,.83,-.16,.49],
    [6.7,11.3,8.5,7.32,7.46,8.80,.31,-.08,.54],
    [5.1,9.26,9.97,8.52,8.79,10.2,.51,.0,.62],
    [5.05,7.98,11.49,9.63,9.83,12.34,.31,-.11,.53],
    [4.98,8.01,12.38,11.25,12.21,13.61,.79,.07],
    [4.98,7.37,13.95,12.99,13.77,15.49,.32,.06],
    [5.05,8.94,14.95,14.83,15.75,16.87,.35,.12,.43],
    [6.08,10.15,15.71,15.80,16.94,18.13,.39,.1,.40],
    // Copy desk and the south cut.
    [7.34,11.4,16.74,16.99,17.96,18.51,.62,.1,.41],
    [8.89,13.35,18.58,17.91,18.72,19.43,.40,.13],
    [11.82,15.72,19.54,19.11,19.89,20.67,.51,-.06],
    [9.41,13.57,18.73,18.10,19.58,20.29,.91,-.14],
    [13.6,18.6,20.12,20.15,21.75,21.20,.56,.08,.43],
    [16.9,21.67,21.77,21.25,21.78,22.23,.31,.11,.55],
    [20.17,26.02,21.67,21.10,21.68,22.38,.79,-.12,.56],
    [24.8,30,21.63,21.21,21.85,22.3,.45,.05,.32],
    // Southeast, folding away above the awning into a narrow tongue.
    [39,43.15,21.75,21.06,21.46,22.18,.89,-.10,.43],
    [41.34,47.53,21.64,21.26,20.82,22.34,.26,-.09],
    [45.82,51.23,21.75,20.37,20.61,22.22,.49,-.06],
    [49.2,55.2,20.73,20.14,19.79,21.34,.45,.06],
    [52.9,59.1,20.54,19.28,18.92,20.29,.72,-.04],
    [56.5,62.9,19.27,18.10,18.27,19.29,.80,-.12,.54],
    [60.6,65.75,18.42,17.39,16.69,18.41,.41,-.04],
    [63.25,69.17,17.46,16.25,16.08,17.31,.79,-.11],
    [66.9,72.5,15.89,15.10,14.65,16.31,.38,-.09],
    [69.81,74.99,14.66,14.31,14.70,15.26,.25,-.05,.37],
    // Back of the stage and the lit west gill.
    [22.75,27.4,10.84,9.49,9.64,11.34,.51,-.14,.59],
    [26.30,31.3,9.84,8.69,8.64,10.31,.54,-.08],
    [28.5,34.02,8.62,8.13,8.67,9.14,.36,.12,.42],
    [32.1,40.3,8.78,8.0,8.83,9.42,.44,-.09,.43],
    [43.3,49.11,8.60,8.83,9.77,10.14,.31,.08,.54],
    [38.7,46.56,8.92,8.03,9.30,10.17,.98,.06,.50],
    [47.9,51.67,9.81,10.04,11.42,11.98,.54,.07,.38],
    [50.1,53.74,11.69,11.15,12.63,12.9,.43,.15],
    [52.1,55.1,12.19,12.11,13.32,14.57,.66,.04],
    [52.35,55.1,14.38,13.36,14.10,15.25,.29,-.07],
    [50.9,54.96,15.27,14.31,14.73,15.49,.62,-.07],
    [47.84,52.86,16.14,15.24,14.81,16.93,.68,-.06],
    [42.84,48.57,16.93,16.18,15.75,17.36,.40,.08],
    [34.5,39.9,16.62,16.37,17.77,17.91,.46,.09,.33],
    [38.5,45.12,16.64,16.13,16.72,18.25,.38,-.12],
    [36.62,40.43,16.93,16.71,17.71,18.03,.35,-.03],
    [32.96,35.36,15.71,15.31,16.36,16.72,.54,.06],
    [20.59,24.85,11.68,10.34,10.07,11.42,.41,-.12],
    [18.48,22.34,12.26,11.17,10.83,13.2,.4,-.05],
    [17.02,20.91,13.51,12.04,12.83,14.42,1,-.05,.50],
    [16.99,19.76,14.65,14.00,14.83,15.15,.61,.17],
    [18.71,22.13,15.14,15.09,15.7,16.67,.3,.1,.37],
    [20.66,24.1,16.67,16.09,16.82,17.27,.49,.09],
    [22.86,24.98,17.56,17.18,17.79,18.36,.4,-.10],
];

// Each lobe is a separate carving. Ratios choose the shape, not a scale
// applied to a texture. Ridge widths and the contour always stay in pixels.
function carve(p,row,i,mode) {
    let [a,b,L,C,R,B,heat,shear=0,peak=.5]=row;
    if(heat<.54)heat*=.72;
    const occupied=(C<5 || B>18 && a<15 || a===38.7 || a===17.02 || a===61.9);
    const turned=B>15&&B<18.3&&a>25 || B>21.5&&heat<.72;
    C+=.095;
    a=round(a*16); b=round(b*16)-1;
    L*=24; C*=24; R*=24; B*=24;
    const w=b-a, mid=peak+shear, cx=a+mid*w;
    let v=[];
    for(let x=a;x<=b;x++) {
        const t=(x-a)/w, rise=capHeight(a,b,x,peak);
        const swell=sin(PI*t);
        const edge=mix(C,t<peak?L:R,rise*.52+(t<peak?(peak-t)/peak:(t-peak)/(1-peak))**1.92*.48);
        const lip=round(edge+1.04*sin(t*10+i*5)*swell+.58*sin(x*.38+i));
        const strata=occupied ? 4.2+5*heat : turned ? 3.8 : 0;
        const height=(7.8+min(5.3,w*.062)+strata)*powSwell(swell);
        const cap=round(lip-height+sin(t*8+i)*swell*1.6);
        v.push({lip,cap,t,swell,edge});
    }
    function powSwell(t){return .25+.75*max(0,t)**.58}
    // A few fluted shafts extend right up the underside. The outer few
    // turn back into shadow while the middle two catch the light.
    const n=max(4,round(w/(occupied?7.35:9.28)));
    const foot=clamp(mid,.25,.75);
    const stem=round(a+foot*w);
    const light=clamp(heat*1.3-.23,0,1);
    function front(u,r) {
        // Ribs spring nearly vertically, then sweep back under the rim.
        const end=stem+(u-w*foot)*(.23-.13*heat);
        const bottom=B+1.4*sin((a+u)*.23+i);
        const t=1-r;
        let x=round(end+(a+u-end)*t**(1.63+.72*heat));
        let y=round(mix(bottom,v[u].lip-2,t));
        return [x,y];
    }
    function strip(left,right,bias,width,level,ambient) {
        let thickness=right-left;
        for(let k=72;k>=0;k--) {
            let r=k/72;
            const start=min(w,round(left+thickness*bias)),stop=min(w,round(left+thickness*(bias+width)));
            let [x,y]=front(start,r), [X,Y]=front(stop,r);
            const glow=cosine(r-.23);
            const shadow=clamp((.25-r)*12,0,1.8);
            const strength=level*(1-r*.21-r*r*.46);
            const color=mode===1?tone(pleat,2+3*heat):
                tone(pleat,clamp(strength+ambient+glow*.62-shadow,0,8));
            p.line(x,y,X,Y,color);
            p.line(x,y-1,X,Y-1,color);
        }
    }
    function cosine(x){return Math.cos(PI*x)}
    for(let j=0;j<n;j++) {
        const x0=round(j*w/n),x1=round((j+1)*w/n);
        const local=.64+.6*salt(i,j,3);
        const flare=.25+.75*sin(PI*(j+.5)/n);
        const gleam=local*flare;
        const ambient=.05+heat*.9;
        const glow=gleam*(2.01+light*3.06);
        strip(x0,x1,0,1,.1,.02);
        strip(x0,x1,.03,.79,1.12+glow*.41,ambient*.5);
        strip(x0,x1,.18,.40,.67+glow*.72,ambient);
        strip(x0,x1,.24+salt(i,j)*.15,.04,1.9+glow+heat*.5,ambient);
    }
    // Thin rear brackets break up the crown. Their shadows turn the
    // underside of the next cap into a single dark overhang.
    if (w>40 && i%5!==3) {
        const start=.08+salt(i,3)*.25, stop=.62+salt(i,5)*.36;
        for(let u=ceil(start*w);u<=stop*w;u++){
            const {cap}=v[u];
            const s=(u/w-start)/(stop-start);
            const d=round((4+salt(i)*3)*sin(PI*s)**.64);
        for(let k=0;k<=d;k++){
            let value=k===0?black:tone(top,k===1?5.6:k===2?4:1.56);
                p.dot(a+u,cap-d+k,value);
            }
        }
    }
    for(let u=0;u<=w;u++){
        const x=a+u,{lip,cap,t,swell}=v[u];
        const level=.50+.34*sin(t*PI+i*1.79)+.27*sin(t*PI*2.33+i);
        const up=cap+round(.33*(lip-cap)+.9*sin(t*8+3*i));
        const line=round(lip-2.8-2.3*swell+1.3*sin(6*t+i));
        for(let y=cap-1;y<=lip+2;y++){
            let f=3;
            if(y<cap)f=-2;
            else if(y===cap)f=4.7+level*1.6;
            else if(y<up)f=3+level;
            else if(y===up)f=2;
            else if(y===up+1&&lip-up>=6)f=4+level;
            else if(y<line)f=1.2+level;
            else f=2.15+2.35*(y-line)/max(1,lip-line);
            if(mode>1 && y>cap && y<lip-1){
                if(salt(x>>1, y>>1,i)>.88)f+=.5;
                if(salt(x>>2, y,i)>.94)f-=.65;
            }
            let paint=f<0 ? black : tone(top,f);
            if(y>=lip-1){
                const candle=1.04+heat*.91+swell+level;
                paint=tone(rim,candle+(y===lip?1.18:y===lip-1?.39:-.76)+
                    (salt(x>>1,i,2)>.82?.65:0));
                if(y===lip+1 && salt(x>>2,i)<.18)paint=tone(pleat,.78+heat*1.3);
            }
            if(mode===1)paint=y>=lip-1?rim[5]:y<up?top[4]:top[2];
            // Never let a gold rim cross grass. Only the dark rounded
            // crown can project over the back of its own standing shelf.
            if(y>=lip-1 && !under(x,y))paint=tone(top,2);
            if(!under(x,y)&&y%24<2)paint=black;
            if (y===lip+2)paint=black;
            p.dot(x,y,paint);
        }
        if(mode>1&&u>2&&u<w-1&&salt(x,i,44)>.926&&lip-cap>7){
            p.dot(x,lip-3,tone(rim,3+heat));p.dot(x,lip-2,rim[4]);
        }
    }
}

export function spiral({mode=2,raise=true}={}) {
    const p=new Sheet(1280,600);
    const rock=new Sheet(1280,600);
    for(let x=0;x<1280;x++){
        for(let row=0;row<25;row++){
            if(!under(x,row*24))continue;
            let bottom=row;
            while (bottom<24 && under(x,(bottom+1)*24))bottom++;
            const start=row*24,end=(bottom+1)*24-1;
            const feet=round(end-1-.96*sin(x*.27)-1.44*salt(x>>2,start,33));
            for(let y=start+6;y<=feet;y++){
                let distance=100;
                for(let d=1;d<12;d++)if(!under(x-d,y)||!under(x+d,y)){distance=d;break;}
                const shadow=min(5,end-y);
                if((end-y)<(10-distance)*.81+(salt(x>>2,y,3)*1.6))continue;
                let u=x+floor(2.05*sin((y+2*x)/27))+floor(.75*sin(y*.17));
                let facet=salt(u>>2,start);
                let z=1.2+2.38*facet+.38*sin(y*.26+u*.09);
                if(u%4===0)z-=1.63;
                if(u%4===1)z+=.8;
                if(5>shadow)z-=.6*(5-shadow);
                if(y<start+10)z--;
                rock.dot(x,y,tone(cellar,z));
            }
            row=bottom;
        }
    }
    // Shorter lobes grow behind the hard corners on the steep approaches.
    // The little outer ends of the spiral are rounded back into the stem.
    const curls = [
        [14.97,17.33,4.68,4.16,4.6,5.1,.43,-.12],
        [58.6,61.05,4.64,4.12,4.85,5.23,.14,.06,.68],
        [12.01,14.67,5.73,5.17,5.67,6.24,.51,-.13,.32],
        [63.9,66.02,5.76,5.16,5.84,6.14,.45,.02],
        [9,11.74,6.86,6.16,6.6,7.73,.27,-.1,.33],
        [7,9.33,7.84,7.11,7.69,8.68,.38,-.06,.33],
        [24.06,27.42,9.79,9.12,9.69,10.16,.50,-.02,.33],
        [72.8,74.98,14.54,14.13,14.66,15.3,.37,.1],
        [61.01,63.88,17.69,17.12,17.6,18.56,.23,.10,.37],
        [57.1,59.51,18.66,18.16,18.68,19.25,.48,.06],
        [53.02,55.60,19.72,19.15,19.8,20.3,.27,.1,.35],
        [17.18,19.80,21.68,21.06,21.64,22.08,.41,-.09,.26],
        [27.14,30,21.66,21.12,21.78,22.06,.55,.05,.7]
    ];
    curls.forEach((spec,i)=>carve(p,spec,i+73,mode));
    // Relief passes are ordered from the backs of the bays towards the path.
    fans.forEach((spec,i)=>carve(p,spec,i,mode));
    const solid=(x,y)=>under(x,y) || (raise && span(x,y));
    const out=new Sheet(1280,600);
    // Turn each hanging margin under itself. The cut in the bottom
    // terminates in a shaded, tapering root and never covers free ground.
    const trim=new Map();
    function baseAt(x,y){
        let row=floor(y/24);
        if(!under(x,y))row++;
        while (row<25 && under(x,(row+1)*24))row++;
        let key=row*1280+x;
        if(trim.has(key))return trim.get(key);
        const end=24*(row+1)-1;
        let drop=0;
        for(let side of [-1,1]) {
            for(let d=1;d<=23;d++){
                if(under(x+side*d,end))continue;
                const deep=under(x+side*d,end-24);
                drop=max(drop,(deep?17:8)*(1-d/24)**1.44);
                break;
            }
        }
        if(row===9&&x>1150)drop=max(drop,14*((x-1150)/50)**2);
        if(row===14&&x>1140)drop=max(drop,16*((x-1140)/60)**2);
        // Run the lower gills into the inset fittings. No narrow sliver
        // of green between the underside of the lip and the bedding.
        const fitting=mark(x>>4,row+1);
        const cut='bhf'.includes(fitting)?end:round(end-drop-.61-.96*sin(x*.27)-1.13*salt(x>>2,row,33));
        trim.set(key,cut);
        return cut;
    }
    for(let y=0;y<600;y++)for(let x=0;x<1280;x++){
        if(!solid(x,y))continue;
        let color=p.get(x,y),base=rock.get(x,y);
        if(color<0 && base>=0) {
            // A naked corner of the square footprint must not poke out
            // at a bend. Let the silhouette above decide where the root is.
            for(let k=1;k<=29;k++) {
                if(p.get(x,y-k)<0)continue;
                color=base; break;
            }
        }
        // Keep solid shadow in the back of the sleeping alcove, even
        // between two curved petals that finish just short of their base.
        if(color<0 && under(x,y) && mark(x>>4,floor(y/24)+1)==='b')color=black;
        if(color<0)continue;
        if(!under(x,y) && color!==black && !top.includes(color))continue;
        let remaining=baseAt(x,y)-y;
        if(remaining<0)continue;
        if (mode && under(x,y)) {
            // A bed is built into the shadow of a shallow scallop.
            // Keep every rib on the occupied shelf or the actual bed.
            const row=floor(y/24);
            if (mark(x>>4,row+1)==='b' && (row===5||row===6||row===3)) {
                let j=row===5?58:row===6?63:(x<46*16?44:46);
                const t=(x-16*j+.5)/32;
                const style=j===44?0:j===46?1:j===58?2:3;
                const across=style%2===0?t:1-t;
                const side=floor(across*32);
                const inset=round([7,7,13,11][style]*sin(PI*t)**.54*(.77+.36*across));
                const depth=inset-remaining;
                if (depth>0) {
                    // Darker at the crown. Reflected apricot picks out
                    // a handful of ribs in the curl behind the pillows.
                    const rib=(side+round((14-side)*remaining*.024))%5;
                    const glow=clamp(1-abs(side-10)*.056,0,1);
                    const shade=depth<2?0:1+(rib<=1?4:rib===2?2.5:1)*glow;
                    color=depth===1?black:tone(pleat,shade);
                } else if(depth>=-2 && !top.includes(color) && !rim.includes(color))
                    color=depth===0?cellar[1]:pleat[depth===-1?(across<.37?4:2):1];
            }
            else if (remaining===0)color=black;
            else if (remaining<4 && pleat.includes(color))color=tone(pleat,pleat.indexOf(color)-4+remaining);
        }
        out.dot(x,y,mode?color:0xffe5ba);
    }
    // Rolled undersides seen from the back, where two curves stop on
    // opposite sides of a slice. Only dark cap colours can sit above
    // open moss. Preserve every pixel belonging to the front petal.
    function turn(u,v,rows) {
        rows.forEach((row,j)=>[...row].forEach((c,i)=>{
            const x=u+i,y=v+j;
            if(c==='.' || out.get(x,y)!==-1 || !solid(x,y))return;
            out.dot(x,y,mode?(c==='#'?black:top[Number(c)]):0xffe5ba);
        }));
    }
    if(raise) {
        // The close turn left of the empty mat, then the shoulder
        // between the last two sleeping bays.
        turn(279,299,[
            '......111','.....1111','....11111','...111211',
            '...112211','..1122211','..1123211','.11233211',
            '112332211','122322111','123221111','132211111','221111111'
        ]);
        turn(848,92,['1111..','11111.','122211','222211']);
    }
    turn(765,386,['##.','###','###']);
    for(let y=0;y<600;y++)for(let x=0;x<1280;x++){
        if(out.get(x,y)!==-1 || !solid(x,y))continue;
        const near=(i,j)=>out.get(i,j)!==-1 && out.get(i,j)!==black;
        if(near(x,y+1)||near(x,y-1)||near(x-1,y)||near(x+1,y))out.dot(x,y,black);
    }
    if(mode===2) skirts(out);
    return out;
}

// Water gathers in a few deep seams. A little green lives on the foot
// of the bracket itself. The open turn, feet of the cast, lamps and
// the empty mat are kept clean. Never add a pixel to the silhouette.
function skirts(p) {
    const dye=[0x191723,0x313126,0x46532b,0x6d7b2d,0x9ea135,0xd1b94f];
    const leaves=[
        ['   44  ','54 32 4',' 432243',' 132321','  1211 '],
        ['    54   ',' 54 32 44','  432 331',' 412322  ',' 2311112 '],
        ['  4 4','44332',' 2211'],
        ['    5  ','   43  ','   32  ',' 4 32 3','3223242',' 122212'],
        ['     44','  54331','433112 ',' 2211  '],
        ['  44   ','  33  4',' 423341','32122  ',' 2111  ']
    ];
    for (let [x,y,offset,types] of [
        [12,6,13,[4,2]],[7,12,5,[3,0]],[6,15,3,[1,2]],
        [9,18,7,[0]],[12,19,6,[3,1]],[16,20,6,[5,2]],
        [19,21,4,[4,0,2]],[24,21,7,[2]],[41,21,11,[1,3]],
        [48,21,13,[4]],[56,19,1,[5,2]],[68,16,4,[1,0]],
        [71,9,14,[4,1]],[53,4,5,[5,3]],[35,4,7,[0,4]],
        [24,10,1,[2,5]],[31,8,12,[1]],[46,9,1,[4,2]],
        [50,15,10,[0,1]],[38,17,11,[3,5,2]],[21,16,10,[0,2]]
    ]){
        let left=16*x+offset-3;
        for (let i of types) {
            let pattern=leaves[i],mid=left+(pattern[0].length>>1),v=y*24+23;
            while(v>y*24 && p.get(mid,v)<0)v--;
            for(let j=0;j<pattern.length;j++)for(let k=0;k<pattern[j].length;k++){
                const c=pattern[j][k],u=left+k,r=v-pattern.length+j;
                if(c===' '||!under(u,r)||p.get(u,r)<0||p.get(u,r)===black)continue;
                p.dot(u,r,dye[Number(c)]);
            }
            left+=pattern[0].length-1;
        }
    }
}

// Count connected masses twice. The back of a cap must neither hold two
// disconnected walls together nor bridge a real gap. Check the ink before
// slicing because a misplaced sliver can otherwise survive in another tile.
export function checkShelf(wall) {
    const width=wall.w, size=width*wall.h;
    for(const rootsOnly of [false,true]) {
        const fill=new Uint8Array(size);
        for(let i=0;i<size;i++) {
            if(!wall.rgba[i*4+3])continue;
            const x=i%width, y=floor(i/width);
            if(!under(x,y)) {
                const color=wall.get(x,y);
                if(!span(x,y) || (color!==black && !top.includes(color)))
                    throw new Error('Overhang on open ground at '+x+','+y);
                if(rootsOnly)continue;
            }
            fill[i]=1;
        }
        function flood(i,from,to) {
            const queue=[i];
            fill[i]=to;
            for(let j of queue) {
                for(let k of [j-1,j+1,j-width,j+width]) {
                    if(fill[k]!==from||abs(k%width-j%width)>1)continue;
                    fill[k]=to;
                    queue.push(k);
                }
            }
        }
        let count=0;
        for(let i=0;i<size;i++) {
            if(fill[i]!==1)continue;
            count++;
            flood(i,1,2);
        }
        if(count!==3)throw new Error('Expected two outer walls and one inner curl, found '+count);
        // All the negative space around the three masses is continuous.
        // A missed pixel between two brackets shows up as grass in play.
        if(!rootsOnly) {
            flood(0,0,3);
            const hole=fill.indexOf(0);
            if(hole!==-1)throw new Error('Enclosed gap at '+hole%width+','+floor(hole/width));
        }
    }
}

// Project down and to the right, in the direction of a Grovelands shaft.
// The near core is short and dense, the outer edge softer and dirtier.
// Overlapping projections take the darker value. Never stack four coats.
export function shade(mask) {
    const p=new Sheet(16,24);
    for(let y=0;y<24;y++) for(let x=0;x<16;x++) {
        let opacity=0;
        for(let i=0,code=mask;i<4;i++,code>>=2) {
            const kind=code&3;
            if(!kind)continue;
            const u=x+16*(i&1), dy=y+24*(i>>1)-21;
            // A shelf turning up-screen has a shorter right shoulder.
            // Trace back along the ray before estimating the contact.
            const s=clamp((u-.43*max(0,dy+6))/16,0,1);
            const v=dy+(kind===3?round(1+11*s*s):0);
            if(v < -6)continue;
            const contact=max(0,1-((u-8)/11)**4-((v+.4)/5.6)**2);
            const t=(v+2)/(kind===1?10:16);
            const d=abs(u-7.5-.43*v);
            const foot=kind===1?8.1:10;
            const end=1-(d/foot)**2*.33+.12*salt(u>>2,v>>2,1);
            const core=clamp((foot+1.2-d)*.27,0,1);
            const reach=clamp((end-t)*3.5,0,1)*clamp(1+t*3,0,1);
            const spread=core*reach*(kind===1?75:85)*(1-.57*max(0,t));
            opacity=max(opacity,123*contact,spread);
        }
        const alpha=round(opacity/8)*8;
        if(alpha)p.dot(x,y,0x100e1d,alpha);
    }
    return p;
}
