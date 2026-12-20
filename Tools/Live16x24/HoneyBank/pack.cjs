// Run at the project root with Node and ImageMagick 7. The original ImageGen
// art stays in ArtSource. Only the two point-filtered sheets ship in the game.
const {execFileSync} = require('node:child_process');
const source = 'ArtSource/Live16x24/HoneyBank/';
const output = 'Assets/Resources/Sprites/Live16x24/honey-bank-';
function magick(args, input) {
    return execFileSync('magick', args, {input, maxBuffer: 16 * 1024 * 1024});
}
function write(name, w, h, data) {
    if (data.length !== w*h*4) throw Error('Unexpected sheet size');
    magick(['-size', w+'x'+h, '-depth', '8', 'rgba:-', '-strip', 'PNG32:'+output+name+'.png'], data);
}

// Register the timber joints, landings and posts with the two existing
// spans. This leaves each cell at exactly 32x48, including the short stairs.
function cuts(points, length) {
    let j = 0;
    return Array.from({length: length+1}, (_, i) => {
        while (points[j+1][0]<i) j++;
        const [x,u]=points[j], [y,v]=points[j+1];
        return u+(v-u)*(i-x)/(y-x);
    });
}
const xs=cuts([[0,131],[32,202],[64,259],[96,313],[160,442],[192,511],
    [224,574],[256,632],[352,800],[512,1126],[544,1190],[576,1264]],576);
const ys=cuts([[0,0],[24,57],[72,160],[168,337],[216,420],[264,507],
    [312,598],[348,670],[398,772],[456,866],[492,955],[512,1002]],512);
const src=magick([source+'terraces.png','-depth','8','rgba:-']);
if (src.length!==1428*1101*4) throw Error('Check the terrace registration points');
const terrain=Buffer.alloc(576*512*4);
// Area sample in premultiplied alpha, including the thin petals and ropes.
for(let y=0;y<512;y++) for(let x=0;x<576;x++){
    let r=0,g=0,b=0,a=0;
    for(let j=Math.floor(ys[y]); j<ys[y+1]; j++){
        const h=Math.min(ys[y+1],j+1)-Math.max(ys[y],j);
        for(let i=Math.floor(xs[x]); i<xs[x+1]; i++){
            const k=(j*1428+i)*4;
            const weight=h*(Math.min(xs[x+1],i+1)-Math.max(xs[x],i))*src[k+3];
            r+=weight*src[k]; g+=weight*src[k+1]; b+=weight*src[k+2]; a+=weight;
        }
    }
    const alpha=Math.round(a/((xs[x+1]-xs[x])*(ys[y+1]-ys[y])));
    if(alpha>0) terrain.set([Math.round(r/a),Math.round(g/a),Math.round(b/a),alpha],4*(576*y+x));
}
// Project a short contact shadow from the silhouette. All alpha is sliced
// with its owner, so opening the bridge also clears its shadow.
const body=Buffer.from(terrain);
for(let y=1;y<512;y++) for(let x=0;x<576;x++){
    const k=(y*576+x)*4;
    if(body[k+3]===255) continue;
    let shade=0;
    for(let j=1;j<=9 && j<=y;j++)for(let i=-2;i<=6;i++){
        if(x-i<0 || x-i>=576) continue;
        const d=(i-j*.4)**2+(j*.68)**2;
        shade+=Math.max(0,1-d/38)*body[k-4*(576*j+i)+3];
    }
    const s=shade*.009*(1-body[k+3]/255);
    if (s<1)continue;
    const a=body[k+3]+s;
    for(const [i,c] of [26,17,6].entries())terrain[k+i]=Math.round((body[k+i]*body[k+3]+s*c)/a);
    terrain[k+3]=Math.round(a);
}
// Allocate each source pixel once. The empty margin in every sprite is
// room for a projecting post, a curved corner, and the wall below the deck.
// Rows are relative to the north lookout. Include the three side flights.
const rows=[[2,3],[0,3],[1,3],[2,3],[2,15],[2,17],[1,7],[3,7],[3,6]];
const tiles=Buffer.alloc(18*64*9*128*4);
const cells=[];
for(const [row,[lo,hi]] of rows.entries())for(let col=lo;col<=hi;col++){
    const left=col*32, top=24+row*48;
    const last=!rows[row+1] || col<rows[row+1][0] || col>rows[row+1][1];
    // The short bridge's top lintel and both feet belong to the span.
    const edge=row===2?154:row===3?244:top+48;
    cells.push({row,col,left,top,start:row===3?154:row===4&&col<4?244:top,
        end:last?top+84:edge});
}
for(let y=0;y<512;y++) for(let x=0;x<576;x++){
    const k=(y*576+x)*4;
    if(!terrain[k+3])continue;
    let owner, best=Infinity;
    for(const cell of cells){
        const dx=x-cell.left,dy=y-cell.top;
        if(dx< -16 || dx>=48 || dy< -24 || dy>=104)continue;
        const d=Math.max(-dx,0,dx-31)**2+Math.max(cell.start-y,0,y-cell.end+1)**2;
        if(d<best){owner=cell;best=d;}
    }
    if(!owner && terrain[k+3]<25)continue; // outside the shadow gutter
    if(!owner)throw Error('Unassigned terrain at '+x+','+y);
    const u=owner.col*64+16+x-owner.left,v=owner.row*128+24+y-owner.top;
    tiles.set(terrain.subarray(k,k+4),4*(v*18*64+u));
}
write('terraces',18*64,9*128,tiles);

// Give the individual pickups and living plants a consistent foot line.
// The two baskets share a rim height and the candle keeps its saucer fixed.
const props=Buffer.alloc(144*192*4);
const slots=[
    [90,32,268,358,32,44], [464,130,326,246,28,21], [882,82,304,294,30,30],
    [56,457,328,324,39,39], [457,457,332,324,39,39], [908,498,267,266,23,22],
    [90,908,258,266,22,23], [500,841,253,333,22,30], [875,894,305,268,22,19]
];
for (const [n,[left,top,w,h,width,height]] of slots.entries()){
    const pixels=magick([source+'harvest.png','-crop',w+'x'+h+'+'+left+'+'+top,'+repage',
        '-filter','Lanczos','-resize',width+'x'+height+'!', '-depth','8','rgba:-']);
    const cx=n%3*48+24, foot=Math.floor(n/3)*64+49;
    const x0=cx-Math.floor(width/2),y0=foot-height;
    for(let y=-6;y<=6;y++)for(let x=-22;x<=22;x++){
        const r=((x-1)/(width*.61))**2+((y+2)/5.1)**2;
        if(r<1)props.set([33,16,3,Math.round(170*(1-r))],4*((foot+y)*144+cx+x));
    }
    for(let y=0;y<height;y++)for(let x=0;x<width;x++){
        const k=4*((y+y0)*144+x+x0), j=4*(y*width+x);
        const a=pixels[j+3], s=props[k+3]*(1-a/255);
        if(!a)continue;
        for(let c=0;c<3;c++) props[k+c]=Math.round((pixels[j+c]*a+props[k+c]*s)/(a+s));
        props[k+3]=Math.round(a+s);
    }
}
write('harvest',144,192,props);
