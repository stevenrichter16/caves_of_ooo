// Packed in exactly the order used by FlatPixelGroveVillageCatalog.
// Draw multi-cell parts as panels before slicing. Empty sky is transparent.
import {readFileSync,writeFileSync} from 'node:fs';
import {Sheet} from '../Earfold/ink.mjs';
import {shade} from '../Earfold/shelf.mjs';

export function village(name, floor, solid, tall, canopies="") {
    const plan=readFileSync(new URL('../../Assets/Scripts/Gameplay/World/Generation/'+name+'Plan.cs',import.meta.url),'utf8');
    const rows=[...plan.matchAll(/"([^"]{80})", \/\/ \d\d/g)].map(m=>m[1]);
    if(rows.length!==25)throw Error('Expected an 80 x 25 plan');
    const [_,slug,cast]=plan.match(/Site,"([a-z-]+)","([A-Z]+)"/);
    const mark=(x,y)=>rows[y]?.[x]??' ';
    const slots=[...cast].map(key=>({key,layer:'cast'}));
    const panel = new Map(), over = [], stalls = new Map();
    const pose = new Map();
    const xy=(x,y)=>x+80*y;
    for(let key of cast) if(rows.join('').split(key).length!==2)throw Error('Missing or repeated home '+key);
    for(let y=0;y<25;y++)for(let x=0;x<80;x++){
        const key=mark(x,y);
        if(cast.includes(key)) pose.set(key,[x,y]);
        if(floor.includes(key))slots.push({x,y,key,layer:'floor'});
        if(key==='.' && tall.includes(mark(x,y+1)))slots.push({x,y,key:mark(x,y+1),layer:'crown'});
        if(canopies.includes(key))over.push({x,y,key});
        else if(solid.includes(key))slots.push({x,y,key,layer:'body'});
    }
    for(let layer of ['water','spent'])slots.push({layer,key:'~'});
    const anchors=slots.length;
    for(let mask=1;mask<=255;mask++)slots.push({layer:'shade',mask});

    function place(x,y,s) {
        if(s.w%16 || s.h%24)throw Error('Partial slice');
        for(let j=0;j<s.h/24;j++)for(let i=0;i<s.w/16;i++){
            const id=xy(x+i,y+j);
            if(panel.has(id))throw Error('Double exposure '+id);
            const tile=new Sheet(16,24);
            tile.stamp(s,0,0,16*i,24*j,16,24);
            panel.set(id,tile);
        }
    }
    function runs(keys,paint) {
        for(let y=0;y<25;y++)for(let x=0;x<80;x++){
            const key=mark(x,y);
            if(!keys.includes(key))continue;
            let count=1;
            while(mark(x+count,y)===key)count++;
            if(canopies.includes(key)){
                const s=new Sheet(16*count,72);
                paint(s,key,x,y,count);
                for(let i=0;i<count;i++) {
                    const col=new Sheet(16,72);
                    col.stamp(s,0,0,i*16,0,16,72);
                    stalls.set(xy(x+i,y),col);
                }
                x+=count-1;
                continue;
            }
            const high=tall.includes(key), s=new Sheet(16*count,high?48:24);
            if (paint(s,key,x,y,count)!==false) place(x,y-(high?1:0),s);
            x+=count-1;
        }
    }
    function pack(draw,proof){
        const start=24*Math.ceil(slots.length/32);
        const sheet=new Sheet(512,start+72*Math.ceil(over.length/32));
        const occupied=new Set(), map=new Sheet(1280,600);
        const castView=new Sheet(cast.length*20,24);
        for(let [i,slot] of slots.entries()){
            let {key,x,y,layer,mask}=slot;
            const id=xy(x,y);
            let tile=layer==='shade'?shade(mask):panel.get(id)??draw(slot);
            if(!tile || tile.w!==16 || tile.h!==24)throw Error('Missing '+JSON.stringify(slot));
            if(layer!=='shade' && !tile.rgba.some((v,k)=>k%4===3 && v))throw Error('Blank '+JSON.stringify(slot));
            sheet.stamp(tile,i%32*16,Math.floor(i/32)*24);
            if(layer==='cast')castView.stamp(tile,2+i*20,0);
            if(x!=null){
                occupied.add(id);
                map.stamp(tile,x*16,y*24);
            }
        }
        for(let [i,{x,y}] of over.entries()){
            const col=stalls.get(xy(x,y));
            if(!col?.rgba.some((v,k)=>k%4===3 && v))throw Error('Missing bank at '+x+','+y);
            sheet.stamp(col,i%32*16,start+Math.floor(i/32)*72);
            map.stamp(col,x*16,y*24-48);
        }
        for(let id of panel.keys())if(!occupied.has(id))throw Error('No owner for '+id);
        const url = new URL('../../Assets/Resources/Sprites/Live16x24/'+slug+'.png',import.meta.url);
        if(process.argv.includes('--check')){
            if(!sheet.png().equals(readFileSync(url)))throw Error('Stale atlas');
        } else sheet.save(url);
        if(proof){
            map.save(proof+'/Parts.png');
            castView.save(proof+'/People.png');
            writeFileSync(proof+'/Native.rgba',sheet.rgba);
        }
        console.log(slug,anchors,'slots plus 255 shadows',sheet.w,sheet.h);
        return sheet;
    }
    return {mark,slots,rows,pose,cast,runs,place,pack};
}
