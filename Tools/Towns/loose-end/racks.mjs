import {edge, timber as w, linen, lake, rust, beam, knot, salt, abs, sin, round, clamp, min, max, floor} from '../ink.mjs';

function star(p,x,y,col,kind) {
    const dot=(a,b,weight=0)=> {
        p(a,b,col[4+weight]);
        if(weight===1)p(a+1,b,col[3]);
    };
    const line=(a,b,u,v,weight=0)=>{
        let n=max(1,abs(u-a),abs(v-b));
        for(let i=0;i<=n;i++)dot(a+round((u-a)*i/n),b+round((v-b)*i/n),weight);
    };
    const dia=(a,b,r)=>{
        for(let j=-r;j<=r;j++){
            const d=r-abs(j);
            dot(a-d,b+j,0);dot(a+d,b+j,1);
        }
    };
    if(kind==='root'){
        line(x,y+7,x,y-4,1);dia(x,y-6,2);
        for(let k of [-1,1]){
            line(x,y+6,x+k*6,y+2,1);line(x+6*k,y+2,x+6*k,y-2,1);
            line(x+k*2,y+4,x+k*11,y+4);line(x+k*11,y+4,x+k*13,y+2,1);
            line(x,y,x+k*9,y-7);line(x+k*6,y-4,x+k*11,y-4);
            dia(x+k*12,y-4,1);dia(x+k*9,y-7,1);
            dia(x+k*6,y,1);dia(x+k*8,y+6,1);
        }
    }else if(kind==='spores'){
        for(let i=-1;i<=1;i++){
            const u=x+i*10,v=y+(i===0?-6:0);
            line(u,v+3,u,v+11,1);line(u,v+9,u+2,v+11);
            for(let j=0;j<=3;j++)line(u-(j+1),v+j,u+(j+1),v+j);
            line(u-5,v+4,u+5,v+4,1);
            p(u-1,v+2,rust[2]);p(u+2,v+3,rust[3]);dot(u-1,v+6);dot(u+2,v+6);
        }
    }else if(kind==='north'||kind==='sun'){
        dia(x,y,kind==='north'?1:3);
        for(let a=-1;a<=1;a++)for(let b=-1;b<=1;b++){
            if(a===0&&b===0)continue;
            const l=a*b?6:9;
            if(kind==='north'){
                line(x+2*a,y+2*b,x+a*l,y+b*l,1);
                if(a*b===0){
                    line(x+a*4,y+b*4,x+a*6+2*b,y+b*6+2*a);
                    line(x+a*4,y+b*4,x+a*6-2*b,y+b*6-2*a);
                }
            } else {
                line(x+4*a,y+4*b,x+a*l,y+b*l);
                const m=a*b?5:6;
                dia(x+a*m,y+b*m,1);
            }
        }
    } else if(kind==='spark'){
        line(x-2,y,x+2,y);line(x,y-2,x,y+2);dot(x,y,1);
    } else if(kind==='leaves'){
        for(let k of [-6,5]){
            line(x+k,y+8,x+k+1,y-8,1);
            for(let side of [-1,1])for(let j=0;j<4;j++){
                let u=x+k,v=y+5-j*3;
                line(u,v,u+4*side,v-3,1);
                line(u+side,v,u+4*side,v-2);
            }
        }
    } else if(kind==='bud'){
        for(let side of [-1,1]){
            line(x,y+5,x+side*7,y-5,1);line(x+side*3,y,x+side*10,y,1);
            dia(x+side*8,y-6,2);dia(x+side*12,y,2);
            line(x+side*4,y+5,x+side*7,y+3);
            dia(x+side*8,y+4,1);
        }
        line(x,y+6,x,y-2,1);dia(x,y-4,2);
    }
}
function hanging(s,a,b,base,colour,motif,num,index) {
    const length=b-a;
    const y=10+(num+index)%2;
    const ends=[];
    for(let x=a;x<=b;x++){
        let u=x-a;
        const light=sin(.34*u+.17*index)+.6*sin(.62*u);
        const d=min(u,b-x);
        const side=d<3;
        const tip=36+round(1.1*sin(6.2*u/length+num)+1.8*sin(.21*u+index))
            -floor(4*max(0,1-d*.26))+salt(x>>1,num)%3;
        let rise=y+round(.56*sin((u+1)*.16));
        ends.push(tip);
        s.box(x,rise,1,tip-rise+2,edge);
        for(let v=rise;v<=tip;v++){
            let shade=base===linen?4:3;
            const m=v-rise;
            if(m<2)shade+=2;
            else if(m<4)shade++;
            else if(m===4)shade--;
            if(side)shade-=2;
            if(light<-.97 || v>tip-3)shade--;
            if(light>.91 && !side)shade++;
            const speck=salt(x>>1,v>>1,num);
            if((speck&31)===19)shade--;
            if((speck&63)===1)shade++;
            if(d===1||d===4||v===tip-2){
                s.dot(x,v,d===4?colour[3]:d===1?base[5]:linen[3]);
            }else s.dot(x,v,base[clamp(shade,0,6)]);
        }
        if(salt(x,index,43)%5!==2){
            const l=1+salt(x>>1,num,1)%5;
            s.box(x,tip+1,1,l,x%3===0?linen[2]:linen[3+(x%2)]);
            if(u%7===0)s.dot(x,tip+1,linen[5]);
        }
    }
    const n=motif==='spark'?floor((length-7)/10):motif==='root'||motif==='bud'?floor((length-6)/28):motif==='north'?3:1;
    const dye=(x,v,col)=>{
        if(x<a+4||x>b-4||v>=ends[x-a]-1||v<=y+3)return;
        if(colour===lake && col===lake[4])col=lake[2];
        if(colour===lake && col===lake[5])col=lake[3];
        if(colour===rust && col===rust[4])col=rust[2];
        if(colour===rust && col===rust[5])col=rust[3];
        s.dot(x,v,col);
    };
    for(let i=0;i<n;i++){
        let x=round(a+5+(i+.5)*(length-10)/n),centre=y+14;
        if(motif==='spark')for(let j=0;j<3;j++)star(dye,x,centre-6+j*6,colour,motif);
        else star(dye,x,centre,colour,motif);
    }
    // Old brass tacks on two loops, no freestanding stars or light sources.
    for(let x of [a+2,b-3]){
        s.box(x,y-1,2,5,w[1]);s.box(x,y-1,1,4,w[4]);s.dot(x,y,w[5]);
    }
}

export function frame(s,index){
    const end=s.w-1;
    // Both legs are entirely inside the fixed end slices.
    for(let flip of [false,true]){
        const x=flip?end-8:8,k=flip?-1:1;
        beam(s,x+k,12,x+k*6,40,[...w.slice(0,2),w[1],w[2],w[3],w[4]],3);
    }
    beam(s,6,27,end-7,27,[...w.slice(0,2),w[1],w[2],w[3],w[4]],3);
    beam(s,1,13,end-1,13,w);
    for(let flip of [false,true]){
        const x=flip?end-8:8,k=flip?-1:1;
        beam(s,x+k,6,x-k*5,44,w);
        knot(s,x,13,flip);knot(s,x-2*k,28,1);
        s.box(x-k*5-2,42,5,3,w[1]);s.box(x-k*5-2,42,4,1,w[3]);
        s.box(x-1,5,4,2,w[4]);s.box(x-1,5,3,1,linen[5]);
    }
    if(index===3){
        s.line(0,6,7,9,lake[4]);s.line(7,9,22,18,lake[3]);
        s.line(1,6,6,8,lake[5]);s.box(20,16,2,6,lake[4]);
        s.line(4,10,10,13,lake[4]);s.box(7,16,6,1,lake[5]);
    }
    const panels=[
        [[.59,linen,lake,'root'],[1,rust,linen,'spores']],
        [[.57,rust,linen,'sun'],[1,lake,linen,'spark']],
        [[.61,lake,linen,'north'],[1,linen,rust,'leaves']],
        [[.45,linen,rust,'bud'],[.7,lake,linen,'sun'],[1,rust,linen,'leaves']]
    ][index];
    let u=18;
    for(let [j,[endAt,base,accent,kind]] of panels.entries()){
        let v=round(18+(end-36)*endAt);
        hanging(s,u,v,base,accent,kind,index,j);
        u=v+8;
    }
}
