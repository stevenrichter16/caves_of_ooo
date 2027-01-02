import {village} from './loom.mjs';
import {shelter} from './loose-end/hoops.mjs';
import {frame} from './loose-end/racks.mjs';
import {crock,mat,work} from './loose-end/work.mjs';
import {lengthOfCloth} from './loose-end/seams.mjs';
import {stitcher} from './loose-end/households.mjs';

const set=village('LooseEnd','st=EWCY','apbjqgkldroc','arc');
set.runs('a',(s,key,x,y)=>{
    const family=(y+1)/5-1;
    shelter(s,[0,2,3,6][family],([16,14,19,16][family]-x)*16+8);
});
set.runs('r',(s,key,x,y)=>frame(s,y/5-1));
set.runs('pbjqgkldoc',work);
set.runs('s',(_,key,x,y,n)=>lengthOfCloth(set,x,y,n));
set.pack(({x,y,layer,key})=>{
    if(layer==='cast')return stitcher(key);
    if(layer==='floor')return mat(x,y);
    if(key==='~')return crock(layer==='water');
},process.env.PROOF);
