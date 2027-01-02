import {Sheet} from '../Earfold/ink.mjs';
import {village} from './loom.mjs';
const set=village('LooseEnd','st=EWCY','apbjqgkldroc','arc');
set.pack(({x,y,layer,key})=>{
    const s=new Sheet(16,24);
    if(layer==='cast'){
        s.box(4,10,9,10,0x975349);s.box(4,4,9,7,0xdccb99);
        s.box(5,20,3,3,0x332328);s.box(10,20,3,3,0x332328);
    }else if(layer==='floor')s.box(0,9,16,10,key==='='?0xce9657:0x9d5030);
    else if(layer==='crown')s.box(0,13,16,11,key==='a'?0xe4bd82:0x908463);
    else if(key==='a')s.box(0,0,16,24,x%2?0xb34d32:0xe3bf74);
    else if(key==='r')s.box(0,0,16,24,0x46797a);
    else s.box(1,8,14,15,key==='~'?0x439293:0xa07956);
    return s;
});
