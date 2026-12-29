// Register each ImageGen cutout in one continuous plane first, so neither
// the relief shading nor thin motifs start again at an interior cell seam.
// Run from the project root with Node and ImageMagick 7.
const {execFileSync} = require('node:child_process');
const src = 'ArtSource/Live16x24/HoneyBank/Styles/';
const dst = 'Assets/Resources/Sprites/Live16x24/honey-bank-terraces-';
const width = 576, height = 492;
const magick = (args, input) => execFileSync('magick', args, {input, maxBuffer: 12*1024*1024});

// Landmark coordinates on half-scale proofs. Left/right stairs, the two
// bridges, the front flight and both shoulders of the curved lower terrace.
const xMarks = [0,32,64,96,128,160,192,224,256,352,512,544,576];
const yMarks = [12,60,156,204,252,300,348,396,444,492];
const studies = {
    woodcut:    [[63,90,116,143,214,225,257,302,327,403,580,609,638],
                 [8,65,162,182,246,296,351,398,444,497]],
    folklore:   [[62,91,117,142,212,218,254,299,325,398,583,610,638],
                 [5,63,165,180,242,296,344,397,441,488]],
    pastoral:   [[65,90,107,141,214,219,254,306,329,402,584,608,633],
                 [2,62,171,173,240,281,355,405,450,486]],
    miniatures: [[65,91,121,144,209,219,255,301,325,402,585,609,634],
                 [10,66,161,185,244,292,345,397,442,491]],
    fossil:     [[59,80,110,130,215,220,255,322,326,405,584,613,643],
                 [4,64,163,179,242,299,350,402,443,496]],
    hybrid:     [[63,91,109,141,216,220,255,303,330,400,585,612,639],
                 [8,65,162,182,243,296,349,397,444,490]]
};

// Column 2–3 near the north lookout and column 7 at the south corner
// need different widths above and below the large lawn.
function interpolate(points, values, position) {
    let k = 1;
    while (k+1 < points.length && position > points[k]) ++k;
    const t = (position-points[k-1])/(points[k]-points[k-1]);
    return values[k-1]*(1-t)+values[k]*t;
}
function limits(points, values, start, end) {
    return Array.from({length:end-start+1}, (_,i)=>2*interpolate(points,values,i+start));
}
function register(name, xs, ys) {
    const pixels = magick([src+name+'.png','-depth','8','rgba:-']);
    if (pixels.length !== 1429*1101*4) throw Error('Check source size for '+name);
    const art = Buffer.alloc(width*height*4);
    // Column 0 has one flight and column 1 has a low wall below it.
    // The flower border needs headroom near the main bridge, while the
    // short span on the left keeps its four evenly spaced treads.
    const Y = Array.from({length:width}, (_,x)=>{
        const a=ys.slice();
        a[2] = interpolate([0,32,66,128,576],[a[2],a[2],151,151,151],x);
        a[3] = interpolate([0,64,78,116,128,576],[213,213,201,201,ys[3],ys[3]],x);
        a[4] = x<=128 ? 243 : interpolate([128,256,460,512,576],[243,253,253,a[4],a[4]],x);
        return limits(yMarks,a,12,height);
    });
    for (let y=12; y<height; ++y) {
        const anchors = xs.slice();
        anchors[2] = interpolate([12,60,147,243,296,330,492],
            [xs[2]-2,xs[2]-2,114,106,108,122,122],y);
        anchors[3] = interpolate([12,215,280,360,395,492],
            [(xs[2]+xs[4])/2,166,154,153,xs[3]-2,xs[3]-2],y);
        anchors[4] = interpolate([12,232,345,492],[xs[4],xs[4],185,176],y);
        anchors[5] = interpolate([12,232,345,492],[241,241,222,xs[5]],y);
        anchors[6] = interpolate([12,232,345,492],[268,268,255,xs[6]],y);
        anchors[7] = interpolate([12,320,375,444,492],[290,290,292,xs[7],xs[7]],y);
        anchors[8] = interpolate([12,332,348,492],[314,314,xs[8]+2,xs[8]+2],y);
        anchors[11] = (xs[10]+xs[12])/2;
        const X = limits(xMarks,anchors,0,width);
        for (let x=0; x<width; ++x) {
            const top=Y[x][y-12], bottom=Y[x][y-11];
            const left=X[x], right=X[x+1];
            let a=0,r=0,g=0,b=0;
            for (let j=Math.floor(top); j<bottom; ++j) {
                const h=Math.min(j+1,bottom)-Math.max(j,top);
                for (let i=Math.floor(left); i<right; ++i) {
                    const k=4*(1429*j+i);
                    const weight=(Math.min(i+1,right)-Math.max(i,left))*h*pixels[k+3];
                    a+=weight;
                    r+=weight*pixels[k]; g+=weight*pixels[k+1]; b+=weight*pixels[k+2];
                }
            }
            const alpha=Math.round(a/((bottom-top)*(right-left)));
            if (alpha>12) art.set([Math.round(r/a),Math.round(g/a),Math.round(b/a),alpha],4*(y*width+x));
        }
    }
    return art;
}

function shadow(body) {
    const result=Buffer.from(body);
    for (let y=12; y<height; y++) for (let x=0; x<width; x++) {
        const k=4*(y*width+x);
        if (body[k+3]===255) continue;
        let shade=0;
        for (let j=1; j<=9; j++) for (let i=-2; i<=6; i++) {
            if (x-i<0 || x-i>=width) continue;
            const d=(i-j*.4)**2+(j*.68)**2;
            shade+=Math.max(0,1-d/38)*body[k-4*(width*j+i)+3];
        }
        const s=shade*.009*(1-body[k+3]/255);
        if (s<1) continue;
        const a=body[k+3]+s;
        for (const [i,c] of [26,17,6].entries())
            result[k+i]=Math.round((body[k+i]*body[k+3]+s*c)/a);
        result[k+3]=Math.round(a);
    }
    return result;
}

// 54 supports plus three side flights. The fourth (south) threshold
// uses the game's street layer. Each pixel belongs to one fog/cutaway owner.
const rows=[[2,3],[0,3],[1,3],[2,3],[2,15],[2,17],[1,7],[3,7],[3,6]];
function pack(name, art) {
    const plane=shadow(art);
    const sheet=Buffer.alloc(width*96*rows.length*4);
    const slots=new Set();
    for (let y=12; y<height; y++) for (let x=0; x<width; ++x) {
        const k=4*(width*y+x);
        if (!plane[k+3]) continue;
        const col=Math.floor(x/32);
        // Prefer the walkable row, assigning the visible wall below to
        // the last row. The north bridge owns both of its projecting feet.
        let row=Math.floor((y-24)/48);
        if (col<=3 && y>=156 && y<244) row=3;
        const owns = n => rows[n] && col>=rows[n][0] && col<=rows[n][1] &&
            y>=12+n*48 && y<108+n*48;
        if (!owns(row)) row=owns(row-1) ? row-1 : row+1;
        if (!owns(row)) {
            if (art[k+3]>128) throw Error(name+' crosses the footprint at '+x+','+y);
            continue; // shadow or translucent fringe
        }
        const v=y-(12+row*48);
        plane.copy(sheet,4*((row*96+v)*width+x),k,k+4);
        if (art[k+3]>128) slots.add(row*18+col);
    }
    if (slots.size!==57) throw Error(name+' has '+slots.size+' occupied slots');
    console.log(name, slots.size+' frames at 32x96');
    magick(['-size','576x864','-depth','8','rgba:-','-strip','PNG32:'+dst+name+'.png'],sheet);
}
for (const [name,[xs,ys]] of Object.entries(studies)) pack(name,register(name,xs,ys));
