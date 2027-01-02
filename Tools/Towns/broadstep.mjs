import {village} from './loom.mjs';
import {hands} from './broadstep/residents.mjs';
import {barrow} from './broadstep/barrows.mjs';
import {font,berth,rug,yard} from './broadstep/spring.mjs';

const set=village('Broadstep','=','ahwjqofkur','o','bml');
set.runs('ml',barrow);
set.runs('b',berth);
set.runs('ahwjqofkur',yard);
set.pack(({x,y,layer,key})=>{
    if(layer==='cast')return hands(key);
    if(key==='=')return rug(x,y);
    if(key==='~')return font(layer==='water');
},process.env.PROOF);
