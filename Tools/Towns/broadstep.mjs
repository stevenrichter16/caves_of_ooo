import {village} from './loom.mjs';
import {Sheet} from './ink.mjs';

const set=village('Broadstep','=','ahwjqofkur','o','bml');
set.runs('bml',(s,k,x,y)=>{
    const end=s.w-1, left=k==='m';
    if(k==='b'){
        s.box(0,42,s.w,28,0x45342b);
        s.box(2,40,s.w-4,5,0x7e9034);
        s.box(4,51,s.w-8,14,0x1c121a);
        return;
    }
    s.box(0,55,s.w,8,0xbb7344);
    for(let x of [15,end-16]){
        s.disc(x,66,5,5,0x37191a);
        s.box(x,21,3,39,0xb7814a);
    }
    for(let i=0;i<=end;i++){
        const n=i/end,d=left?n:1-n;
        s.box(i,8+Math.floor(18*d),1,1+Math.floor(21*(1-Math.abs(d*2-1))),0x16a490);
    }
});
set.runs('ahwjqofkur',(s,k)=>{
    if(k==='o'){
        s.box(4,3,8,44,0xc296ac);
        return;
    }
    s.box(0,10,s.w,12, k==='w'?0x48746a:0xc78740);
});
set.pack(({layer,key})=>{
    let s=new Sheet(16,24);
    if(layer==='cast'){
        s.box(3,4,10,18,0x954453);
        s.box(3,6,10,6,0x201527);
        s.dot(7,9,0xffddc8);s.dot(10,9,0xffddc8);
    }else if(key==='=')s.box(0,2,16,19,0x985236);
    else s.disc(8,16,8,6,layer==='water'?0x20afaf:0x765348);
    return s;
},process.env.PROOF);
