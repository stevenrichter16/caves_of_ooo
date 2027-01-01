// Run with Node 22.15+ from any directory. --proof <folder> also writes
// unlit native and two-times working views, separate from the packed sheet.
import {fileURLToPath} from 'node:url';
import {readFileSync,writeFileSync} from 'node:fs';
import {join} from 'node:path';
import {Sheet} from './ink.mjs';
import {layout,cast,rows,pack} from './plan.mjs';
import {castTile} from './cast.mjs';
import {spiral,checkShelf,shade} from './shelf.mjs';
import {spring} from './spring.mjs';
import {stage,linen,ivory,mat,bench,chair} from './theatre.mjs';
import {rug,runner,hoops,frame,propBench,wash,drape,bed,shelves,loads,desk,awning,counter} from './equipment.mjs';

const village=new Map();
const id=(x,y,layer)=>layer+':'+x+','+y;
function part(layer,x,y,panel) {
    if(panel.w%16||panel.h%24)throw new Error('Invalid panel size');
    for (let j=0;j<panel.h;j+=24)for(let i=0;i<panel.w;i+=16) {
        const slice=new Sheet(16,24),code=id(x+i/16,y+j/24,layer);
        slice.stamp(panel,0,0,i,j,16,24);
        if(village.has(code))throw new Error('Two owners at '+code);
        village.set(code,slice);
    }
}
part('floor',35,10,stage());
part('set',35,9,linen());
part('set',40,10,ivory());
part('floor',25,13,bench());
part('floor',46,14,chair());
part('set',19,5,hoops());
part('set',23,5,frame());
part('set',27,4,propBench());
part('set',17,5,drape(0));
part('set',41,4,drape(1));
part('set',63,19,drape(2));
part('set',8,10,wash(false));
part('set',8,14,wash(true));
part('set',44,4,bed(0)); part('set',46,4,bed(1));
part('set',58,6,bed(2)); part('set',63,7,bed(3));
part('floor',45,5,runner(0)); part('floor',57,7,runner(1));
part('floor',64,8,runner(2)); part('floor',60,21,runner(3));
part('set',61,8,loads());
part('set',10,21,desk());
const fount=spring(), spent=spring(1);
for (let j=0;j<2;j++)for(let i=0;i<2;i++){
    const tile=new Sheet(16,24);
    tile.stamp(fount,0,0,i*16,j*24,16,24);
    part(i&&j?'water':'set',7+i,18+j,tile);
}
const bowl=new Sheet(16,24);
bowl.stamp(spent,0,0,16,24,16,24);
part('empty',8,19,bowl);
part('set',59,19,awning());
part('set',58,20,counter(true)); part('set',61,20,counter(false));
const wall=spiral();
checkShelf(wall);
const art=new Map();
const used=new Set();
let raised=0;
for(let slot of layout) {
    const {x,y,key,layer}=slot;
    const tag=id(x,y,layer);
    let p;
    if(layer==='cast')p=castTile(key);
    else if(layer==='shade')p=shade(slot.mask);
    else if(layer==='crown'||key==='#') {
        p=new Sheet(16,24);
        p.stamp(wall,0,0,x*16,y*24,16,24);
    } else if(key==='m'||key==='o')p=mat(key==='o');
    else if(key==='h')p=shelves(y===20?x===10?2:3:x===57||x===48?4:x%2);
    else if('MIA'.includes(key))p=rug(x%3);
    else {
        used.add(tag);
        p=village.get(tag);
    }
    if(!p)throw new Error('Missing '+tag+' ('+key+')');
    let count=0;
    for(let i=3;i<p.rgba.length;i+=4)if(p.rgba[i])count++;
    if(!count)throw new Error('Empty '+tag);
    if(layer==='crown'&&count)raised++;
    if(key==='#'&&count<96)throw new Error('Less than a quarter-cell of rooted shelf at '+tag);
    art.set(slot,p);
}
for(let code of village.keys())if(!used.has(code))throw new Error('Extra part '+code);
const target=fileURLToPath(new URL('../../Assets/Resources/Sprites/Live16x24/earfold.png',import.meta.url));
const bytes=pack(s=>art.get(s)).png();
if (process.argv.includes('--check')) {
    if (!readFileSync(target).equals(bytes))throw new Error('Rebuild the sheet with node Tools/Earfold/render.mjs');
} else writeFileSync(target,bytes);
console.log(layout.length+' slices, '+raised+' visible crests, '+cast.length+' residents.');

const proof=process.argv.indexOf('--proof');
if(proof>=0) {
    const map=new Sheet(1280,600), out=process.argv[proof+1];
    map.box(0,0,1280,600,0x303919);
    for(let s of layout)if(s.layer!=='cast'&&s.layer!=='shade'&&s.layer!=='empty')map.stamp(art.get(s),s.x*16,s.y*24);
    rows.forEach((row,y)=>[...row].forEach((k,x)=>{
        if(cast.includes(k))map.stamp(castTile(k),x*16,y*24);
    }));
    map.save(join(out,'native.png'));
    const pair=new Sheet(map.w*2,map.h*2);
    for(let y=0;y<map.h;y++)for(let x=0;x<map.w;x++)pair.box(x*2,y*2,2,2,map.get(x,y));
    pair.save(join(out,'twice.png'));
}
