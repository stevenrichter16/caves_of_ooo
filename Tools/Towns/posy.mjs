// The Bower seen in the beds of Posy. Each increment is one native pixel.
// Opaque tesserae and holes only. The game supplies the ground between them.
import {Sheet, rgb, salt, abs, sin, cos, round, floor, min, max, PI, clamp} from './ink.mjs';
import {fileURLToPath} from 'node:url';

const s=new Sheet(384,216), tau=2*PI;
const coal=0x112022, deep=0x252425;
const amber=rgb('2a1f24 563024 82442b b96c34 d99643 eaa44f f7c275 ffe294');
const ochre=rgb('1c2023 412923 623522 97532b b06d2f d48a3d e9a946 f5cb63');
const hues=[
    rgb('351c28 5b2032 882637 b13939 d45342 f18e66 f3c58b'),
    rgb('44261b 734323 a46926 c38628 e2ac37 f9cc5e ffe69a'),
    rgb('122828 1b4132 2b6844 568444 91a648 bbc75d fbe896'),
    rgb('12212c 183d46 205955 2e8582 66bfa2 97dbc2 fff0b8'),
    rgb('151b2c 22274b 364775 5065a1 728ac1 99b7d2 f4e9d6'),
    rgb('241b2d 522237 843658 b6426d d97490 efa7a0 fce4bc')
];
function path([begin,...pieces]){
    const all=[begin];
    for(let m of pieces){
        let start=all.at(-1),end=m.slice(-2);
        let n=1;
        for(let i=0;i<m.length;i+=2)n+=max(abs(m[i]-start[0]),abs(m[i+1]-start[1]));
        for(let i=1;i<=n;i++){
            let v=i/n,u=1-v;
            all.push(start.map((a,j)=>m.length===2?a*u+v*end[j]:
                m.length===4?u*u*a+2*u*v*m[j]+v*v*end[j]:
                u*u*u*a+3*u*u*v*m[j]+3*u*v*v*m[j+2]+v*v*v*end[j]));
        }
    }
    return all;
}
function fill(p,brush){
    let q=path(p), ys=q.map(t=>t[1]);
    for(let y=floor(min(...ys));y<=max(...ys);y++){
        let xs=[];
        for(let i=0;i<q.length;i++){
            let [x1,y1]=q[i],[x2,y2]=q[(i+1)%q.length];
            if ((y1>y)===(y2>y)) continue;
            xs.push(x1+(y-y1)*(x2-x1)/(y2-y1));
        }
        xs.sort((a,b)=>a-b);
        for(let i=0;i<xs.length;i+=2)
            for(let x=Math.ceil(xs[i]);x<xs[i+1];x++)
                s.dot(x,y,typeof brush==='function'?brush(x,y):brush);
    }
}
function line(p,c,r=0){
    for(const [u,v] of path(p)){
        const x=round(u),y=round(v);
        if(!r)s.dot(x,y,c); else s.disc(x,y,r,r,c);
    }
}
function gravel(x,y,base,p=amber){
    const k=salt(x,y,14),j=salt(floor(x/3),floor(y/3),93);
    let i=base+(j%10<2?-1:j%7===2?1:0);
    return p[clamp(i+(k%9===0?1:k%11===0?-1:0),0,p.length-1)];
}
function chip(x,y,sz,k){
    const a=round(x),b=round(y);
    if(sz<2){s.dot(a,b,k[5]);return;}
    s.disc(a,b,sz,sz,k[1]);
    s.disc(a,b-1,sz-1,sz-1,k[3]);
    s.dot(a-1,b-1,k[6]);s.dot(a+1,b,k[4]);
}
function rose(x,y,r,k,phase=0){
    const count=r>=9?6:5;
    for(let i=0;i<count;i++){
        const p=phase+i*tau/count,a=round(x+cos(p)*r*.62),b=round(y+sin(p)*r*.62);
        const w=max(1,round(r*.47));
        s.disc(a,b+1,w+1,w+1,coal); s.disc(a,b,w,w,k[1]);
        s.disc(a,b-1,max(1,w-1),max(1,w-1),k[3]);
        if(w>=3){
            s.disc(a-1,b-1,w-2,w-2,k[4]);
            s.line(a-1,b-1,a+cos(p)*1.6,b+sin(p)*1.6,k[2]);
        }
        s.dot(a-1,b-w+1,k[5]);s.dot(a,b-w,k[4]);
    }
    chip(x,y,round(r/3),amber);
    if(r>8){s.disc(x,y,2,2,ochre[1]);s.box(x-1,y-2,2,2,amber[7]);s.dot(x+1,y,amber[5]);}
}
function chain(p,count,r,col,skip=0){
    const curve=path(p);let d=0;
    for(let i=1;i<curve.length;i++)d+=Math.hypot(curve[i][0]-curve[i-1][0],curve[i][1]-curve[i-1][1]);
    let k=0,left=d/(count-1),mark=0;
    for(let i=0;i<curve.length;i++){
        if(i)k+=Math.hypot(curve[i][0]-curve[i-1][0],curve[i][1]-curve[i-1][1]);
        if(k+.03<mark)continue;
        mark+=left;
        let [x,y]=curve[i];
        if(!skip || salt(round(x),round(y),1)%skip!==0)chip(x,y,r,col);
    }
}
function bezel(){
    const cx=198,cy=106;
    for(let k=0;k<3;k++){
        let rx=96-[0,4,10][k], ry=92-[0,4,10][k];
        const m=k===2?116:496;
        for(let i=0;i<m;i++){
            let a=tau*i/m,x=cx+cos(a)*rx,y=cy+sin(a)*ry;
            if(y>164 && x<212 || y>180 && x>251)continue;
            if(k===2){
                if(i%9===0)chip(x,y,2,ochre);else if(i%5)s.dot(x,y,ochre[4]);
            } else if(k===1){
                s.dot(x,y,ochre[2]);
                if(i%7<5)s.dot(x,y-1,ochre[5]);
            } else {
                s.dot(x,y+1,ochre[1]);s.dot(x,y,ochre[2]);
                if(i%23)s.dot(x,y-1,ochre[4+(salt(i,k,2)%3===0?1:0)]);
            }
        }
    }
    for(let [x,y] of [[198,13],[101,106],[294,106],[266,41],[130,41]]){
        s.box(x-3,y-3,7,7,coal);line([[x,y-4],[x+4,y],[x,y+4],[x-4,y],[x,y-4]],ochre[5]);chip(x,y,2,amber);
    }
}

// A profile in the resin, the forefinger separated from the mouth.
// Keep the strokes broad enough that a walker cannot erase a whole feature.
function effigy(){
    let face=[[179,72],[185,40,220,36,231,58],[238,68,235,73,240,79],[244,85,251,90,251,91],
        [250,94,244,94],[242,96,246,99],[244,102],[246,104],[244,107,243,108],[249,118,242,120],
        [218,118,211,130],[204,140,216,153],[186,140],[169,124],[188,90],[181,76]];
    line([...face,face[0]],amber[0],2);
    fill(face,(x,y)=>{
        let c=(x>224 || y<79)?5:4;
        if(x>235&&y>=94)c=4;
        if(y>112&&y<131&&x>196)c=3;
        if(x<204)c=2;
        if((x-215)**2+(y-91)**2*1.7<124)c=5;
        if(x>=239&&y<=93||x>=233&&y<72)c=6;
        return gravel(x,y,c);
    });
    line([[232,62],[237,72],[236,74],[243,85,250,91]],amber[6]);
    line([[245,95],[241,94,240,95]],amber[2]);
    // Lip, rising eyebrow and a dark cut under the heavy upper lid.
    fill([[245,98],[241,99],[235,101],[242,105],[246,104],[243,102]],hues[0][3]);
    line([[238,101],[244,101]],amber[0]);line([[241,104],[244,104]],amber[6]);
    line([[214,75],[222,67,233,73]],amber[2],1);line([[219,71],[231,73]],amber[1]);
    fill([[213,79],[221,82,234,78],[229,84,222,85],[216,84]],amber[1]);
    line([[211,78],[220,85,233,80]],deep,1);
    line([[215,82],[211,82]],deep);line([[219,84],[215,86]],amber[1]);
    s.dot(226,81,amber[7]);s.line(226,83,229,82,ochre[3]);
    s.disc(218,99,3,2,amber[4]);s.dot(217,97,hues[0][4]);
    // Her loose strands are sorted stones, never a flat crescent.
    const locks=[
        [[206,46],[211,67,173,69,152,98],[132,124,145,155,190,162],[219,167,222,183,214,196]],
        [[209,53],[219,79,154,82,162,120],[165,135,187,136,203,146],[232,161,241,184,223,203]],
        [[202,59],[192,68,128,85,129,121],[129,148,155,157,175,164],[198,172,198,195,179,207]],
        [[212,55],[194,82,207,86,197,101],[190,111,167,116,181,132],[188,140,210,142,217,151]]
    ];
    for(let i=0;i<locks.length;i++){
        let q=locks[i],w=[4,6,3,3][i];
        line(q,amber[0],w+1);line(q,ochre[3],w);line(q,ochre[4],w-1);
        line(q,ochre[i%2?5:6],w-3);
        chain(q,[30,46,39,24][i],1,ochre,4);
    }
    for(let [x,y,r,h]of [[195,43,10,1],[176,53,14,0],[154,70,11,5],[146,90,7,1],[137,82,5,0],
        [195,58,6,3],[164,52,6,1],[177,76,5,1],[162,156,7,1],[190,159,9,0],[202,173,5,4],[182,186,6,1],
        [201,112,4,3],[145,139,5,3],[138,111,6,1],[173,136,5,0],[167,89,4,3],[175,173,4,5]])rose(x,y,r,hues[h],y/9);
    line([[201,115],[201,119]],ochre[4]);chip(201,120,2,hues[3]);
    let finger=[[239,177],[242,166,241,157],[241,150,248,145],[252,139,255,116,261,105],[264,104,265,109],
        [261,132],[271,130],[275,135,268,139],[273,141,270,144],[266,145],[268,149],[264,152],
        [262,161,255,165],[248,176]];
    line([...finger,finger[0]],amber[0],2);
    fill(finger,(x,y)=>gravel(x,y,(x+0.2*y)<281?5:4));
    line([[254,128],[259,112,261,106]],amber[6]);s.dot(262,109,amber[7]);
    line([[270,138],[262,137,258,141]],amber[2]);line([[267,144],[261,144,259,148]],amber[2]);
    line([[266,149],[262,149,259,153]],amber[2]);
    line([[242,165],[252,167]],ochre[1],1);line([[242,164],[252,166]],ochre[6]);
    chip(248,165,3,hues[0]);
}

function scuff(){
    // Shallow horizontal wear and strays of turf. Keep the eyelid,
    // lips and fingertip readable while breaking the broad strokes.
    const cut=(x,y)=>x>206 && y>64 && y<87 || x>230&&y>82&&y<110;
    const gold=new Set([...amber,...ochre]);
    for(let y=12;y<212;y++)for(let x=96;x<298;x++){
        const c=s.get(x,y);
        if(!gold.has(c) || cut(x,y)) continue;
        let r=c>>16,g=c>>8&255,b=c&255;
        const k=salt(x,y,208);
        // Short laid courses rubbed back into the earth.
        let grain=salt(floor((x+2*y)/5),y,52);
        let factor=(grain%14===0?.66:grain%5===1?.92:.83)+(k%8===0?.06:0);
        if(r>100)s.dot(x,y,(round(r*factor)<<16)|(round(g*(factor+.01))<<8)|round(b*factor+6));
    }
    const shoots=[[118,75],[130,105],[145,110],[152,121],[137,140],[163,144],
        [165,124],[189,103],[181,93],[179,126],[191,137],[189,149],[201,157],[211,173],
        [225,165],[229,191],[204,185],[187,196],[191,181],[216,94],[201,89],[209,122],
        [228,114],[257,156],[240,175],[126,151],[259,126],[144,67],[218,54],[133,118]];
    for(const [x,y] of shoots){
        const k=salt(x,y,978),w=k%6+3;
        for(let j=-3;j<w+1;j++){
            let u=x+j,v=y+(j<2?0:1);
            if(j<w-1)s.dot(u,v,-1);
            if(j>0&&j<w-2)s.dot(u,v+1,-1);
            if(j<1)s.dot(u,v-1,-1);
        }
        if(k%4!==1) {
            s.line(x-1,y,x-3,y-2,0x25422b);
            s.dot(x-3,y-3,0x688544);
            s.line(x,y,x+1,y-3,0x2f552f);
            s.dot(x+1,y-3,0x789746);
            s.line(x+2,y,x+3,y-1,0x3f682b);
        }
    }
}

function fans(){
    for(let wing of [-1,1])for(let row=-1;row<=1;row++){
        let hue=wing<0?row+1:4-row;
        let u=198+wing*(row===0?103:92),v=106+row*43;
        let colors=hues[hue];
        for(let n=-2;n<=2;n++){
            let dx=wing*(n===0?68:abs(n)===1?56:40),dy=row*31+n*11;
            let x=u+dx,y=v+dy;
            if(y<8||y>206)continue;
            const h=Math.hypot(dx,dy),a=dx/h,b=dy/h;
            const at=(d,w)=>[x-d*a+w*b,y-d*b-w*a];
            const q=abs(n)===2?.72:1;
            let p=[[x,y],at(5*q,5*q),at(12*q,4*q),at(24*q,0),at(12*q,-5*q),at(6*q,-5*q)];
            const stalk=[[u+6*wing,v+round(n*1.5)],at(15*q,0)];
            line(stalk,deep,1);line(stalk,colors[2]);line([...p,p[0]],coal,1);
            fill(p,(x1,y1)=>gravel(x1,y1,(x1-x)*b-(y1-y)*a>0?2:3,colors));
            line([at(10*q,4*q),at(4*q,3*q),at(1,0)],colors[4]);
            line([at(13*q,-2*q),at(17*q,0),at(7*q,0)],colors[3]);
            s.dot(...at(7*q,-2*q),colors[6]);
            if(abs(n)<2){
                chip(...at(9*q,-1),2,colors);
                chip(...at(27*q,0),2,ochre);
                chip(...at(33*q,0),1,colors);
            }
        }
        chip(u,v,3,ochre);
        for(let i=0;i<12;i++){
            let t=salt(hue,i,5),x=u+wing*(12+t%55),y=v+row*13+(t%51-24);
            if(s.get(x,y)===-1 && s.get(x+1,y)===-1)chip(x,y,i%3===1?2:1,colors);
        }
    }
}

function arrange(){
    bezel();effigy();scuff();fans();
    const bed=new Sheet(1280,480);
    // Tall outer circles unwind into the room approaches rather than
    // outlining a path. Alternating bands are deliberately left almost bare.
    function thread(p,h,scale,precious=false){
        const k=hues[h],curve=path(p);
        let left=0;
        for(let i=1;i<curve.length;i++){
            const [x,y]=curve[i];
            left-=Math.hypot(x-curve[i-1][0],y-curve[i-1][1]);
            if(left>0)continue;
            const id=salt(round(x),round(y),h+16);
            left=scale*(2.5+(id%7)*.52);
            if(id%49===0){left+=17;continue;}
            if(id%11===0 && i>15){
                let b=new Sheet(20,20);
                bloom(b,9,8,k,id);
                bed.stamp(b,round(x)-9,round(y)-8);
            } else {
                const d=id%5===0 && precious?amber:k;
                bed.dot(x+1,y+1,coal);
                bed.dot(x,y,d[2+id%3]);
                if(id%4===1){
                    bed.dot(x+1,y,d[3]);bed.dot(x+1,y-1,d[5]);
                } else if(id%3===0)bed.dot(x-1,y+1,ochre[3]);
            }
        }
    }
    function bloom(b,x,y,k,id){
        let v=2+id%2;
        for(let i=0;i<5;i++){
            const a=i*tau/5+id%3;
            let u=x+cos(a)*v,w=y+sin(a)*v;
            b.disc(u,w+2,2,1,coal);b.disc(u,w,2,2,k[1]);b.disc(u,w-1,1,1,k[3]);
            b.dot(u-1,w-1,k[4]);
        }
        b.disc(x,y,2,2,k[0]);b.disc(x,y-1,1,1,ochre[5]);b.dot(x,y-2,amber[7]);
    }
    // Loops to the west. A raspberry crown and a yellow return.
    thread([[614,201],[506,245,427,140,331,211],[293,236,202,217,145,162],[79,100,58,65]],0,1.25,true);
    thread([[510,81],[407,22,340,58,258,116],[185,170,211,321,142,337],[69,355,13,312,20,251],[22,207,48,218]],1,1.23,true);
    thread([[456,95],[320,66,278,173,290,224]],0,1.6);
    thread([[234,391],[248,429,300,428,326,408],[415,357,434,382,460,404],[516,457,565,424,597,398]],1,1.08);
    thread([[552,203],[509,254,356,236,340,310],[317,379,175,339,111,252],[44,163,-22,169]],2,1.16);
    thread([[276,83],[199,24,100,16,-5,42]],1,1.42);
    thread([[112,388],[58,375,-11,428]],2,1.35,true);
    // Two shooting arcs above the river dwellings, one fragment at the quay.
    thread([[786,74],[884,9,943,86,1032,66],[1183,21,1288,71]],4,.96,true);
    thread([[788,113],[892,50,973,157,1036,157],[1121,157,1136,155,1181,124],[1240,82,1233,30]],4,1.21);
    thread([[674,201],[720,251,853,175,915,178],[1030,189,1112,339,1222,314],[1260,305,1272,282,1292,277]],5,1.16,true);
    thread([[728,405],[820,368,874,325,981,327],[1088,330,1140,413,1262,414]],3,.94,true);
    thread([[558,319],[517,386,624,466,703,428],[812,378,865,446,920,437]],5,1.32);
    thread([[939,390],[1000,370,1062,444,1120,463]],3,1.52);
    thread([[857,234],[894,266,930,261]],3,1.04);
    // The workshop has a ground setting of its own. A worn oval of
    // fitted chips around two working places, with an open low side.
    const cx=625,cy=365;
    for(let y=-34;y<=34;y++)for(let x=-48;x<=48;x++){
        const d=Math.sqrt(x*x+2.13*y*y),r=salt(x,y,71),n=salt(floor(x/4),floor(y/3),20);
        if(d<37&&n%9 && (r%15!==0 || d<25)){
            let pal=[0x27372b,0x35372a,0x35372a,0x3e3827,0x343a2b,0x453827];
            bed.dot(cx+x,cy+y,pal[(n+(r%14===0?2:0))%pal.length]);
        }
        if((d>36&&d<39||d>42&&d<44)&&n%13>1&&y<23){
            const c=d>43||d<37?1:n%4===0?4:3;
            bed.dot(cx+x,cy+y,ochre[c]);
        }
        if(d>33&&d<35&&r%8<3)bed.dot(cx+x,cy+y,ochre[4]);
        if(d<28&&r%57===0)bed.dot(cx+x,cy+y,ochre[n%2+2]);
    }
    for(let h=0;h<6;h++){
        const p=PI+(h-1)*.59+(h<3?0:PI-1.77);
        const x=cx+round(44*cos(p)),y=cy+round(30*sin(p));
        if(y>cy+22)continue;
        bloom(bed,x,y,hues[h],h);
        for(let v=-3;v<=3;v++){
            const r=salt(h,v,13);
            let u=x+(r%17)-8,z=y+(r%11)-5;
            if(abs(x-u)>3)bed.dot(u,z,hues[h][3]);
        }
    }
    bed.stamp(s,448,0);
    return bed;
}

const bed=arrange();
const layout=[];
let cells=[];
for(let y=0;y<20;y++){
    let row='';
    for(let x=0;x<80;x++){
        let part=new Sheet(16,24);
        part.stamp(bed,0,0,16*x,24*y);
        let used=part.rgba.some(v=>v!==0);
        if(used)cells.push(part);
        row+=used?'#':'.';
    }
    layout.push(row);
}
const packed=new Sheet(512,24*Math.ceil(cells.length/32));
cells.forEach((cell,j)=>packed.stamp(cell,16*(j%32),24*floor(j/32)));
console.log(cells.length+' clips in '+packed.w+' × '+packed.h+' pixels');
import {readFileSync,writeFileSync} from 'node:fs';
const check=process.argv.includes('--check');
const publish=(location,bytes)=>{
    const path=fileURLToPath(new URL('../../Assets/'+location,import.meta.url));
    if(check){if(!readFileSync(path).equals(Buffer.from(bytes)))throw Error('Out of date '+location);}
    else writeFileSync(path,bytes);
};
publish('Resources/Sprites/Live16x24/posy-beds.png',packed.png());
const rows=layout.map(str=>'            "'+str+'",').join('\n');
publish('Scripts/Presentation/Rendering/PosyBedLayout.cs',
`// Generated by Tools/Towns/posy.mjs. A # stores a native 16 by 24
// piece of inlay. The rest use the plain grass beneath the piece.
namespace CavesOfOoo.Rendering
{
    internal static class PosyBedLayout
    {
        internal const int Pieces = ${cells.length}, PageHeight = ${packed.h};
        internal static readonly string[] Rows =
        {
${rows}
        };
    }
}
`);
if(process.env.PROOF)bed.save(process.env.PROOF+'/posy-bed.png');
