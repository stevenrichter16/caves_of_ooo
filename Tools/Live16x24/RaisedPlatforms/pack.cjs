// Run at the repository root with Node + ImageMagick 7. Each source has
// different headroom, deck depth and wall height. Pin the two deck edges
// to rows 12 and 120 before the renderer takes slices across a terrace.
const {execFileSync} = require('node:child_process');
const pastoral = process.argv.includes('--pastoral');
const source = 'ArtSource/Live16x24/RaisedPlatforms/'+(pastoral ? 'Pastoral/' : '');
const output = 'Assets/Resources/Sprites/Live16x24/raised-platforms'+(pastoral ? '-pastoral' : '')+'.png';
const W = 1024, H = 672, atlas = Buffer.alloc(W*H*4);
function magick(args, input) {
    return execFileSync('magick', args, {input, maxBuffer: 16*1024*1024});
}
function crop(file, x0, y0, x1, y1, w, h, left, top) {
    const data = magick([source+file+'.png', '-crop',
        (x1-x0)+'x'+(y1-y0)+'+'+x0+'+'+y0, '+repage', '-filter','Box',
        '-resize', w+'x'+h+'!', '-depth','8','rgba:-']);
    if (data.length !== w*h*4) throw Error('Bad region in '+file);
    for (let y=0;y<h;y++) for (let x=0;x<w;x++) {
        const src=(y*w+x)*4, dst=((y+top)*W+x+left)*4;
        const alpha=data[src+3];
        if (alpha<64) continue;
        data.copy(atlas,dst,src,src+3);
        atlas[dst+3]=alpha>=164?255:alpha;
    }
}
// [left, right, crown, north edge, front of deck, foot]
const slabs = pastoral ? {
    banks: [[38,736,85,124,353,445],[794,1500,92,124,353,444],
        [41,737,547,604,825,929],[794,1493,557,611,826,928]],
    works: [[39,729,98,119,354,443],[802,1491,97,120,355,453],
        [32,732,576,604,828,931],[801,1499,557,606,830,930]],
    wilds: [[35,732,78,119,337,427],[801,1499,69,116,335,430],
        [35,731,565,606,820,926],[800,1500,563,605,826,925]]
} : {
    pastures: [[45,727,60,93,366,469],[806,1488,53,93,366,470],
        [45,727,533,591,853,959],[806,1489,536,580,852,959]],
    courts: [[66,701,52,81,336,449],[813,1462,53,80,331,452],
        [58,707,534,558,812,953],[805,1477,532,563,810,951]],
    wilds: [[71,715,52,87,345,439],[817,1465,50,90,337,440],
        [70,714,550,576,822,941],[817,1466,541,576,835,942]]
};
let row=0;
for (const [file,regions] of Object.entries(slabs)) {
    regions.forEach(([l,r,top,back,face,bottom],col)=>{
        crop(file,l,top,r,back,256,12,col*256,row);
        crop(file,l,back,r,face,256,108,col*256,row+12);
        crop(file,l,face,r,bottom,256,32,col*256,row+120);
    });
    // Eight pixels of soft grounding under each front, in its own tile.
    for(let y=0;y<8;y++) for(let x=0;x<W;x++) {
        const i=((row+152+y)*W+x)*4;
        atlas.set([26,15,10,Math.round((8-y)*18*atlas[i-4*W*(y+3)+3]/255)],i);
    }
    row+=160;
}
// Keep the long cross-section and the center of the large peat flats at
// higher resolution. These can cover many more cells than the margins.
if (pastoral) {
    crop('wilds',126,651,645,773,512,192,512,480);
    crop('works',142,658,620,781,448,112,0,560);
} else {
    crop('wilds',119,603,666,791,512,192,512,480);
    crop('pastures',138,653,633,760,448,112,0,560);
}

// The outer eight pixels of a broad front stair belong to its two neighbors.
// Side treads rise to the east. The western flight is reflected in the game.
const flights = pastoral ? [[60,384],[500,830],[945,1276],[1387,1717]]
                         : [[62,398],[498,838],[936,1276],[1377,1718]];
flights.forEach(([l,r],i)=>{
    const file = pastoral ? 'steps' : 'flights';
    crop(file,l,pastoral?65:62,r,406,48,48,i*64,480);
    crop(file,l,pastoral?515:498,r,811,32,76,256+i*64,480);
    // Project the four actual tread tops onto the side elevation. From
    // above, each needs a full foot of depth, with the riser on its left.
    for (let n=0;n<4;n++) for(let y=0;y<43;y++) for(let x=0;x<8;x++) {
        const dx=256+i*64+8*n+x, dy=480+(3-n)*10+y;
        const u=i*64+(pastoral ? 13+Math.floor(y*22/43) : 4+Math.floor(y*40/43));
        const v=480+(pastoral ? [5,14,23,32] : [1,14,26,38])[n]+[9,7,5,4,3,2,1,0][x];
        const src=(v*W+u)*4, dst=(dy*W+dx)*4;
        if (y===0 || y===42 || x===0) atlas.set([55,32,19,255],dst);
        else if (atlas[src+3]) atlas.copy(atlas,dst,src,src+4);
    }
});
magick(['-size',W+'x'+H,'-depth','8','rgba:-','-strip','PNG32:'+output],atlas);
