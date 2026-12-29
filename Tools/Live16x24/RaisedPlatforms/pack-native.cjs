// Native pixel pass for the registered ImageGen sheets. Run after both
// pack.cjs scripts. No 32 PPU atlas is loaded by the native renderer.
const {execFileSync} = require('node:child_process');
const root = 'Assets/Resources/Sprites/Live16x24/';
function magick(args,input) {
    return execFileSync('magick',args,{input,maxBuffer:12*1024*1024});
}
function read(name,w,h) {
    const data=magick([root+name+'.png','-depth','8','rgba:-']);
    if(data.length!==w*h*4) throw Error('Check registration for '+name);
    return data;
}
function save(name,w,h,data) {
    if(data.length!==w*h*4) throw Error('Bad native sheet size');
    magick(['-size',w+'x'+h,'-depth','8','rgba:-','-strip','PNG32:'+root+name+'-native.png'],data);
}

// Shared ramps keep the flowers, leaves, post caps and rope consistent
// across biomes. Favor connected shades over high frequency dithering.
function rgb(hex) { return [0,2,4].map(i=>parseInt(hex.slice(i,i+2),16)); }
const colors = `
201511 332016 492916 623719 814720 a15b24 bd7229 d28a36 e7a44b f4c066 ffda83 ffe9ae
24270e 363d0d 435710 556c0e 687e0d 7d9314 95a72b b3b833 c8d753 e6e593
183522 244c2b 335d2a 446e27 537f2b 6b9236 8dad4d b1bb6b 24553c 1c6951 397e56 56935a
212016 42321b 66501b 896515 a97f12 c69720 e6b325 ffd458 ffec9e
331d19 512a20 793322 9b4425 c15a2e df7541 f59957 ffbe72 ffd796
3d3129 574233 715944 8b7154 a78965 be9f75 d4b88a e5ce9e f6dfad fff1cd
3d2422 644136 805549 9e7462 b79378 d2aa8c e5bd9e f8d5b2
241b27 493448 754c62 9c6387 d284af f2adda f9c7e2 fff8e8
22202a 35343d 424550 565964 707581 8f939d a8abba c9c6cc e0dce1 f0ebee
76626b 977773 ae8c82 c3a497 dbbfb1 e9d4c7 fbece1 586b92 8092ae adc7e1 d2e2f4 f1f8ff
391b12 6d2418 9e2b13 cc4015 ef571f ff9350`.trim().split(/\s+/).map(rgb);
function ink(r,g,b) {
    let best, min=Infinity;
    for(const c of colors) {
        const d=3*(c[0]-r)**2+5*(c[1]-g)**2+2*(c[2]-b)**2;
        if(d<min) {min=d;best=c;}
    }
    // Retain some of the local color where two similar ramp values
    // meet. A hard choice here turns grass into checkerboard speckle.
    return best.map((v,i)=>Math.round(.56*v+.44*[r,g,b][i]));
}
function luma(data,i) {return (3*data[i]+6*data[i+1]+data[i+2])/10;}
function native(source,w,h) {
    const out=Buffer.alloc(w*h*4);
    for(let y=0;y<h;y++) for(let x=0;x<w;x++) {
        const dst=(y*w+x)*4, p=dst*2+y*w*8;
        let alpha=0,r=0,g=0,b=0,light=p,dark=p;
        for(const q of [p,p+4,p+8*w,p+8*w+4]) {
            const a=source[q+3];
            if (!a) continue;
            if (!alpha || luma(source,q)<luma(source,dark)) dark=q;
            if (!alpha || luma(source,q)>luma(source,light)) light=q;
            alpha+=a; r+=a*source[q]; g+=a*source[q+1]; b+=a*source[q+2];
        }
        if(alpha<112)continue;
        r/=alpha; g/=alpha; b/=alpha;
        const mean=(3*r+6*g+b)/10;
        // Preserve one-pixel glints and deep joints when a strand is
        // narrower than a sample. Keep flat areas quiet.
        const hi=luma(source,light)-mean, lo=mean-luma(source,dark);
        const key=hi>lo ? light : dark;
        const emphasis=Math.min(.62,Math.max(0,(Math.max(hi,lo)-22)/112));
        // Merge similar neighboring grass and sand into small clusters.
        // Exclude strong edges so shadows and flower centers survive.
        if(hi+lo<46 && x>0 && y>0 && x<w-1 && y<h-1) {
            let weight=3;
            r*=weight; g*=weight; b*=weight;
            for(const offset of [-8*w,16*w]) for(let i=-1;i<=2;i++) {
                const q=p+offset+4*i;
                if(source[q+3]<200 || Math.abs(luma(source,q)-mean)>25) continue;
                r+=source[q]; g+=source[q+1]; b+=source[q+2]; weight++;
            }
            r/=weight; g/=weight; b/=weight;
        }
        const mix=(v,c)=> v+emphasis*(source[key+c]-v);
        out.set(ink(mix(r,0),mix(g,1),mix(b,2)),dst);
        out[dst+3]=alpha>=620 ? 255 : Math.round(alpha/4);
    }
    return out;
}

const atlas=native(read('raised-platforms',1024,672),512,336);
// At 16 PPU a front flight has four six-pixel steps. Keep a continuous
// shadow under each nose, a one-pixel light and a few deliberate joints.
const treads=[
    '30190f 6e3513 a95c1b c7792e e9a958 ffda83',
    '36251d 5e432d 946f4e b99168 d2b283 f7dca8',
    '4f211b 8a3821 b9552e da7444 f49a58 ffd182',
    '5c2d17 984818 c36b24 e69438 f8b84f ffe08a'
];
function dot(x,y,c) { atlas.set([...c,255],(y*512+x)*4); }
function tint(x,y,amount) {
    const k=(y*512+x)*4;
    for(let c=0;c<3;c++)atlas[k+c]=Math.max(0,Math.min(255,atlas[k+c]+amount));
}
// Recut narrow seams in the open walking area. The source has fractional
// plank widths, which can collapse into disconnected dots at native size.
for(let y=14;y<55;y++)for(let x=10;x<118;x++) {
    const grain=(x*17+y*13+Math.floor(y/6)*7)%19;
    const wood=x+128, row=80+y;
    const p=(row*512+wood)*4;
    if(atlas[p+1]>atlas[p])continue; // outlying leaves
    const seam=(x+2)%6;
    const shade=seam===0 ? -85 : seam===1 ? 16 : seam===5 ? -18 : 0;
    const sun=(Math.floor((x+2)/6)*7%16)-7;
    const light=(grain===1 ? -15 : grain%7===3 ? 7 : 0) + shade + sun;
    dot(wood,row,[213+light,139+Math.round(.86*light),62+Math.round(.52*light)]);
    if(seam===3 && (y===15 || y===53))dot(wood,row,[55,35,26]);
    if(seam===3 && (y===14 || y===52))dot(wood,row,[242,209,144]);
}
for(let y=17;y<48;y++)for(let x=12;x<116;x++) {
    const row=80+y, p=(row*512+x)*4;
    if(atlas[p+1]>atlas[p])continue;
    const course=Math.floor((y-1)/8), vertical=(y-1)%8;
    const u=x+7*(course%2), joint=u%16;
    const variation=(Math.floor(u/16)*19+course*11)%24-12;
    const amount=vertical===0 || joint===0 ? -63 : vertical===1 ? 20 : joint===1 ? 12 : 0;
    const level=amount+variation;
    for(let c=0;c<3;c++) atlas[p+c]=Math.round(.27*atlas[p+c]+.73*([214,183,139][c]+level));
    if((u*7+course*3)%13===0 && vertical===1)tint(x,row,-28);
}
for(const [m,ramp] of treads.entries()) {
    const c=ramp.split(' ').map(rgb), base=32*m;
    for(let n=0;n<4;n++) {
        const y0=240+n*6;
        for(let x=0;x<24;x++) for(let y=0;y<6;y++) {
            const side=Math.min(x,23-x)-[3,2,1,0][n];
            if(side<0) { atlas[((y0+y)*512+base+x)*4+3]=0; continue; }
            let tone=[2,3,4,5,1,0][y];
            if(!m && y===1 && (x+n*3)%14<4) tone=3;
            if(!m && y===2 && side===3) tone=0;
            if(m && x===[9,16,10,6][n] && y<5)tone=y===3 ? 3 : 2;
            if(side===0)tone=0;
            if(side===1 && y<4)tone=x<12 ? 1 : 3;
            if(n===0 && y===0)tone=0;
            dot(base+x,y0+y,c[tone]);
            if(side>1 && tone>1)tint(base+x,y0+y,((x*7+n*19+y*3)%13-6)*2);
        }
        // Eastbound treads are four pixels wide. Keep the supporting
        // wood or masonry below them from the side-view source.
        for(let x=0;x<4;x++)for(let y=0;y<22;y++) {
            const u=128+base+4*n+x,v=240+5*(3-n)+y;
            let tone=[0,3,5,4][x];
            if(!m && x===2 && (y===3 || y===18))tone=1;
            if(y===0 || y===21)tone=0;
            else if(y===20 && x>0)tone=2;
            dot(u,v,c[tone]);
        }
    }
}
save('raised-platforms',512,336,atlas);

// Honey Bank has its own registered composition. Its padded slots cover
// 32x64 world pixels around a 16x24 cell. Keep one 16x48 frame per owner.
// Move overflow at a shared edge to its neighbor only when that slot exists.
const bank=native(read('honey-bank-terraces',1152,1152),576,576);
const terrain=Buffer.alloc(288*432*4);
const slots=[];
for(let row=0;row<9;row++) for(let col=0;col<18;col++) {
    const origin=(row*64*576+col*32)*4;
    for(let y=0;y<64;y++) {
        const line=origin+4*576*y;
        if(bank.subarray(line,line+4*32).some(a=>a)) { slots.push({row,col,origin}); break; }
    }
}
if(slots.length!==57)throw Error('Check Honey Bank cell registration: '+slots.length);
for(const {row,col,origin} of slots) for(let y=0;y<64;y++)for(let x=0;x<32;x++) {
    const p=origin+(y*576+x)*4;
    if(!bank[p+3])continue;
    const u=x-8,v=y-6;
    const c=col+Math.floor(u/16), r=row+(v<0 ? -1 : v>=48 ? 1 : 0);
    if((c!==col || r!==row) && !slots.some(s=>s.col===c && s.row===r))continue;
    const dst=((r*48+v+(row-r)*24)*288+col*16+u)*4;
    bank.copy(terrain,dst,p,p+4);
}
save('honey-bank-terraces',288,432,terrain);
