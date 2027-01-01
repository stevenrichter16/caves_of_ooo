// The same authored plan used by the builder and the in-game tile resolver.
import {readFileSync} from 'node:fs';
import {Sheet} from './ink.mjs';
const plan=readFileSync(new URL('../../Assets/Scripts/Gameplay/World/Generation/EarfoldPlan.cs',import.meta.url),'utf8');
export const rows=[...plan.matchAll(/"([A-Za-z#.\-=~*]{80})",/g)].map(m=>m[1]);
if(rows.length!==25)throw new Error('Expected the 80 x 25 Earfold plan');
export const mark=(x,y)=>rows[y]?.[x]??' ';
export const cast=plan.match(/const string Cast = "([A-Z]+)"/)[1];
for (let k of cast)if(rows.join('').split(k).length!==2)throw new Error('Expected one home for '+k);
export const layout=[...cast].map(key=>({key,layer:'cast'}));
for(let y=0;y<25;y++)for(let x=0;x<80;x++) {
    const key=mark(x,y);
    if('=D*OnXmoMIAg'.includes(key)) layout.push({x,y,key,layer:'floor'});
    if(key==='.' && mark(x,y+1)==='#') layout.push({x,y,key,layer:'crown'});
    if('#-*wfrblksaht'.includes(key)) layout.push({x,y,key,layer:'set'});
}
layout.push({layer:'water',x:8,y:19},{layer:'empty',x:8,y:19});
// Four feet, each absent, low, tall or turning away. Mask zero has no tile.
for(let mask=1;mask<256;mask++)layout.push({mask,layer:'shade'});
export function pack(paint) {
    const sheet=new Sheet(32*16,Math.ceil(layout.length/32)*24);
    for (const [i,slot] of layout.entries()) {
        const tile=paint(slot,i);
        if(!tile || tile.w!==16 || tile.h!==24)throw new Error('No 16x24 tile for '+JSON.stringify(slot));
        sheet.stamp(tile,i%32*16,Math.floor(i/32)*24);
    }
    return sheet;
}
