// From the project root, run node Tools/Live16x24/MarketLanding/build.cjs.
// All coordinates here are in native pixels, measured from the upper left.
const fs = require('node:fs');
const { deflateSync, crc32 } = require('node:zlib');
const { createHash } = require('node:crypto');
const art = 'Assets/Art/MarketLanding/';
const sprites = new Map(), layout = [];
let canvas, seed;
const random = n => ((seed = Math.imul(seed, 1664525) + 1013904223 >>> 0) / 4294967296 * n) | 0;
const pick = a => a[random(a.length)];
const digest = key => createHash('sha256').update('MarketLanding/' + key).digest('hex');
const colors = new Map();
function rgba(hex) {
    if (!colors.has(hex)) colors.set(hex, Buffer.from(hex.length === 6 ? hex+'ff' : hex, 'hex'));
    return colors.get(hex);
}
function pixel(x,y,c) {
    x=Math.round(x); y=Math.round(y);
    if (x<0 || x>=canvas.w || y<0 || y>=canvas.h) return;
    const i=(y*canvas.w+x)*4, d=canvas.bytes, src=typeof c==='string'?rgba(c):c;
    if (src[3]===255 || !d[i+3]) {d.set(src,i);return;}
    const old=d[i+3]*(1-src[3]/255), a=old+src[3];
    for(let k=0;k<3;k++) d[i+k]=Math.round((src[k]*src[3]+d[i+k]*old)/a);
    d[i+3]=Math.round(a);
}
function rect(x,y,w,h,c) {
    for(let j=0;j<h;j++) for(let i=0;i<w;i++) pixel(x+i,y+j,c);
}
function line(x,y,u,v,c) {
    const n=Math.max(1,Math.abs(u-x),Math.abs(v-y));
    for(let i=0;i<=n;i++) pixel(x+(u-x)*i/n,y+(v-y)*i/n,c);
}
function path(c,...p) {
    for(let i=2;i<p.length;i+=2) line(p[i-2],p[i-1],p[i],p[i+1],c);
}
function poly(c,...p) {
    const ys=p.filter((_,i)=>i%2);
    for(let y=Math.min(...ys);y<=Math.max(...ys);y++) {
        const cross=[];
        for(let a=0;a<p.length;a+=2) {
            const b=(a+2)%p.length;
            if((p[a+1]>y)!==(p[b+1]>y))
                cross.push(p[a]+(y-p[a+1])*(p[b]-p[a])/(p[b+1]-p[a+1]));
        }
        cross.sort((a,b)=>a-b);
        for(let i=0;i<cross.length;i+=2)
            rect(Math.round(cross[i]),y,Math.round(cross[i+1])-Math.round(cross[i]),1,c);
    }
    path(c,...p,p[0],p[1]);
}
function oval(x,y,rx,ry,c) {
    for(let j=-ry;j<=ry;j++) {
        const a=Math.round(rx*Math.sqrt(1-(j/(ry+0.25))**2));
        rect(x-a,y+j,2*a+1,1,c);
    }
}
function sprite(name,w,h,draw) {
    if(sprites.has(name)) throw Error(name);
    seed=parseInt(digest(name).slice(0,8),16);
    canvas={name,w,h,bytes:Buffer.alloc(w*h*4)};
    draw(w,h);
    sprites.set(name,canvas);
}
let group;
function put(name,x,y,order,role='') {
    if(!sprites.has(name)) throw Error(name);
    layout.push({group,name,x,y,order,role});
}
function blit(s,x,y) {
    for(let j=0;j<s.h;j++) for(let i=0;i<s.w;i++) {
        const k=4*(j*s.w+i);
        if(s.bytes[k+3]) pixel(x+i,y+j,s.bytes.subarray(k,k+4));
    }
}
function png(file,{bytes,w,h}) {
    const data=Buffer.alloc((w*4+1)*h);
    for(let y=0;y<h;y++) bytes.copy(data,y*(w*4+1)+1,y*w*4,(y+1)*w*4);
    function int(n){const buf=Buffer.alloc(4);buf.writeUInt32BE(n);return buf;}
    function chunk(type,buf) {
        const b=Buffer.concat([Buffer.from(type),buf]);
        return Buffer.concat([int(buf.length),b,int(crc32(b))]);
    }
    fs.writeFileSync(file,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
        chunk('IHDR',Buffer.concat([int(w),int(h),Buffer.from([8,6,0,0,0])])),
        chunk('IDAT',deflateSync(data,{level:9})),chunk('IEND',Buffer.alloc(0))]));
}

// Shallows. Separate glints drift over dark, broken bands in the water.
group='Estuary';
sprite('water',160,144,(w,h)=>{
    rect(0,0,w,h,'01433b');
    for(let i=0;i<950;i++) rect(random(w),random(h),1+random(11),1+random(3),
        pick(['06372e70','03333070','04534458','0c584848','08393350']));
    for(let i=0;i<73;i++) {
        const x=random(w), y=random(h);
        rect(x,y,2+random(6),1,pick(['0a564c','1a6252','086151','114f47','116150']));
        if(i%3===0) rect(x-5,y+3,4,1,'145c4e');
    }
});
for(let y=0;y<432;y+=144) for(let x=0;x<640;x+=160) put('water',x,y,-500);
for(let f=0;f<5;f++) sprite('gleam'+f,320,160,(w,h)=>{
    seed=4509;
    for(let i=0;i<116;i++) {
        const t=(i+f)%5, x=random(w), y=random(h);
        rect(x+t,y,[1,3,6,3,2][t],1,['075b4a','146754','207c65','187763','116457'][t]);
    }
});
for(let y=0;y<320;y+=160) for(let x=0;x<640;x+=320) put('gleam0',x,y,-490,'glints');
function turf(w,h) {
    rect(0,0,w,h,'507e24');
    for(let i=0;i<w*h/8;i++) {
        const x=random(w),y=random(h);
        rect(x,y,1+random(5),1+random(3),pick(['386a2345','3c6e254a','77a01733','668e2846','65922c55']));
    }
    for(let i=0;i<w*h/55;i++) {
        const x=random(w),y=random(h),c=pick(['6e9426','799d22','416d25','467126']);
        rect(x,y,2,1,c);pixel(x+2,y-1,c);
    }
}
sprite('meadow',128,144,turf);
for(let i=0;i<5;i++) put('meadow',128*i,299,-460);
// Grass overhangs the crumbly bank on the far shore.
function bank(name,width,height,sections,north=false) {
    sprite(name,width,height,(w,h)=>{
        const contour=[];
        for(let i=0;i<sections.length;i+=2){
            const last=contour.length;
            while(contour.length<sections[i]) contour.push(sections[i+1]);
            if(last) {
                const gap=contour[last]-contour[last-1];
                for(let j=0;j<3;j++){
                    contour[last+j]-=Math.sign(gap)*(3-j);
                    contour[last-j-1]+=Math.sign(gap)*(3-j);
                }
            }
        }
        turf(w,h);
        const sign=north?1:-1;
        for(let x=0;x<w;x++) {
            const y=contour[x];
            for(let t=Math.min(h-1,Math.max(0,y));t>=0 && t<h;t+=sign) canvas.bytes[(t*w+x)*4+3]=0;
        }
        // Trace both stair treads and vertical corners.
        for(let x=0;x<w;x++){
            const a=contour[x], b=x?contour[x-1]:a;
            for(let y=Math.min(a,b);y<=Math.max(a,b);y++) {
                const end=y+(north?5:0)+random(3);
                rect(x-2,end+1,4,3,'032d2a96');
                if(random(6)===1) rect(x,end+4,random(6),1,'2e7760');
                rect(x-1,y-2,2,end-y+5,'303e22');
                rect(x,y-1,2,end-y+2,pick(['664924','77532b','806033','583d26']));
                if(north && random(4)===0) rect(x,end-2,2,2,'916c39');
                pixel(x,end-1,pick(['957a43','6c6538','534421']));
            }
        }
        for(let x=0;x<w;x++) {
            const a=contour[x], b=x?contour[x-1]:a;
            for(let y=Math.min(a,b);y<=Math.max(a,b);y++) {
                const t=y-random(3);
                rect(x-1,t,3,3,'355521');
                rect(x-1,t-1,2,3,pick(['547426','426523','597321','637f26']));
                rect(x,t-random(2),1,2,pick(['719025','7c9b29','4a7724']));
            }
        }
    });
}
bank('west-bank',199,72,[46,55,110,34,193,13,199,-13],true);
bank('east-bank',118,86,[8,-10,62,19,88,45,118,67],true);
bank('near-bank',640,47,[10,10,61,27,141,36,197,16,274,31,349,38,423,31,476,16,509,23,573,39,622,32,640,5]);
put('west-bank',0,0,-450);put('east-bank',522,0,-450);put('near-bank',0,260,-450);
sprite('tuft',19,15,()=>{
    oval(9,12,7,1,'375f24');
    for(const [x,y] of [[2,4],[17,4],[11,1],[0,8],[17,9],[7,6]]) {
        const m=Math.round((x+9)/2);
        path('234722',x,y+2,m,y+4,9,13);
        path('366324',x,y+1,m,y+3,9,12);
        path('729327',x,y,m,y+2,9,11);
        line(x,y,m,y+2,'90ac2c');
    }
});
for(const [x,y] of [[22,15],[58,16],[146,12],[34,36],[24,52],[549,14],[610,18],[623,42],[629,61],[159,294],[33,310],[53,322],[111,323],[176,313],[234,318],[379,314],[417,324],[453,304],[489,310],[598,324],[16,411],[44,421],[90,407],[144,414],[201,410],[283,422],[387,417],[444,409],[496,414],[552,410],[617,416]])
    put('tuft',x-9,y-14,-440);
for(let k=0;k<3;k++) sprite('causeway'+k,128,64,(w,h)=>{
    rect(0,3,w,57,'8c6a3d');
    for(let i=0;i<1800;i++)rect(random(w),3+random(57),2,2,pick(['75533659','a282514d','b28b504e']));
    for(let x=0;x<w;x++) {
        rect(x,random(3),1,4,'65512f');rect(x,1+random(3),1,3,'896537');
        rect(x,58,1,3+random(3),'684828');rect(x,56,1,random(5),'90713f');
        if(random(3)===0)rect(x,1,1,2,'567426');
    }
    for(let j=0;j<5;j++) for(let x=2;x<121;){
        const large=j===2 && random(3)!==0, l=Math.min(127-x,large?16+random(9):6+random(10));
        const t=large?10:5+random(3),y=10+10*j+random(3)-Math.floor(t/2);
        const c=pick(['ab9863','a39768','ad9f6a','a69a68','99935f']);
        rect(x+1,y+1,l-1,t,'765736');rect(x+1,y,l-2,t,c);rect(x,y+1,l,t-2,c);
        rect(x+2,y,l-4,1,'c8ad70');rect(x+2,y+t-1,l-4,1,'978353');
        for(let i=0;i<l/3;i++) pixel(x+random(l),y+random(t),pick(['82673e','cead6e','938454']));
        x+=l+3+random(3);
    }
    for(let i=0;i<122;i++) {
        const x=random(w), y=5+random(53);
        if(canvas.bytes[4*(y*w+x)]<155)rect(x,y,1+random(2),1,pick(['ab8951','dab471','c49859']));
    }
});
for(let i=0;i<5;i++) put('causeway'+[0,1,2,0,2][i],128*i,328,-430);

function ripples(cx,y,rx) {
    oval(cx,y,rx,3,'032e2a98');
    for(const sign of [-1,1]){
        path('308773',cx+sign*(rx-1),y-3,cx+sign*(rx+1),y,cx+sign*(rx-2),y+2,cx+sign*4,y+3);
        pixel(cx+sign*rx,y+1,'68a88a');
    }
    rect(cx-5,y+4,11,1,'216e5b');
    rect(cx-4,y+7,8,1,'365f34');
    rect(cx-3,y+10,5,1,'235735');
}
for(let k=0;k<3;k++)sprite('rushes'+k,36,55,()=>{
    ripples(17,41,14);
    for(let i=0;i<8;i++) {
        const x=7+i*3, u=x+i-4, y=10+random(16),m=Math.round((x+u)/2);
        for(let j=-1;j<=1;j++)path('05332a',x+j,41,m+j,y+6,u+j,y);
        path(pick(['386527','54832a','446c20']),x,40,m,y+5,u,y);
        path(pick(['92a52f','719b29']),m,y+7,u,y,u-1,y+1);
    }
    for(const [x,y] of (k===0?[[11,3],[23,7]]:k===1?[[17,6]]:[[15,5],[23,13]])){
        rect(x,12+y,1,28-y,'60812c');
        oval(x,y+5,2,6,'463816');rect(x-1,y+1,3,9,'ac7023');
        rect(x-1,y+1,1,7,'e2ae37');rect(x,y+1,1,4,'ffec83');pixel(x,y,'ffd86a');
    }
});
for(const [x,y,k] of [[54,101,1],[33,106,2],[141,65,0],[469,63,2],[501,43,0],[611,169,1],[591,174,2],[45,274,1],[28,270,0],[609,291,0]])
    put('rushes'+k,x-17,y-41,-420);
for(let k=0;k<2;k++)sprite('pad'+k,22,15,()=>{
    oval(10,8,10,5,'02332b');oval(10,7,9,5,'30471d');oval(10,6,9,4,'668823');
    oval(9,5,7,3,'77971c');path('a1af2c',2,5,6,3,9,3);rect(12,4,4,1,'9eac2f');
    poly('28441e',10,6,9-5*k,11,12-4*k,11);
    path('4d751e',5,7,10,6,11,3);pixel(10,6,'bbc745');rect(6,13,11,1,'11604a');
});
for(const [x,y,k] of [[54,128,1],[68,118,0],[435,38,0],[450,29,1],[58,244,0],[72,256,1],[562,285,0],[574,276,1]])
    put('pad'+k,x-10,y-6,-413+k);

// Joinery, worn faces and coiled hemp.
const ink='291a0f',dark='533416',wood='87521d',oak='ae732b',edge='d4973e',gold='f4c458',sun='ffe891';
function beam(x,y,w,h,vertical=false) {
    rect(x,y,w,h,ink);rect(x+1,y+1,w-2,h-2,dark);
    rect(x+1,y+1,w-3,h-3,wood);rect(x+1,y+1,w-3,h-4,oak);
    rect(x+1,y+1,w-3,1,gold);rect(x+1,y+2,1,h-5,edge);
    if(vertical){
        rect(x+2,y+2,1,h-5,edge);
        rect(x+w-4,y+2,2,h-5,'784820');
    }
    for(let i=0;i<w*h/38;i++) {
        const u=x+2+random(w-5),v=y+2+random(h-5);
        rect(u,v,vertical?1:Math.min(1+random(8),x+w-2-u),vertical?Math.min(2+random(8),y+h-3-v):1,
            pick(['59331850','ffd55938','6738134a']));
    }
}
function cap(x,y,w=13) {
    beam(x,y,w,w+2,true);rect(x+1,y+1,w-2,w-4,edge);
    rect(x+2,y+2,w-4,w-6,'bf812d');rect(x+3,y+3,w-6,w-8,'b57626');
    rect(x+1,y+1,w-2,1,gold);rect(x+1,y+1,1,w-4,gold);
    rect(x+1,y+w-4,w-2,1,'e8ad46');pixel(x+1,y+1,sun);
    rect(x+2,y+w-1,w-4,1,'895829');
}
function coil(cx,y,r=6) {
    for(const [a,c] of [[0,ink],[1,'996126'],[2,'f4c865'],[3,'a3722d'],[4,ink],[5,gold],[6,'ab722d'],[7,ink]]) {
        path(c,cx-r,y+a,cx-r+3,y+a+2,cx+r-3,y+a+2,cx+r,y+a);
        if(a===2||a===5) {pixel(cx-3,y+a+2,sun);pixel(cx+2,y+a+2,sun);}
    }
    rect(cx-r,y,1,8,ink);rect(cx+r,y,1,8,ink);
}
function pin(x,y) {
    oval(x,y,1,1,ink);pixel(x,y,'a88048');pixel(x,y-1,sun);
}
group='Pier';
sprite('pile',26,52,()=>{
    ripples(13,37,10);beam(7,5,13,35,true);rect(8,8,11,30,'25180b66');
    beam(5,4,17,13,true);coil(13,17,7);
    rect(3,0,20,15,'1c140e80');rect(7,29,1,8,'b3843a');
});
for(const x of [101,148,213,261,351,402,469,509])put('pile',x-13,198,-400);
sprite('rim',76,16,()=>{
    rect(0,0,76,16,'241b10');rect(0,3,76,11,'573719');rect(0,12,76,2,'72481e');
    for(let x=0;x<76;x+=15)rect(x,3,2,11,'2e1a0e');
});
for(let i=0;i<5;i++)put('rim',87+i*76,195,-385);
put('rim',448,195,-384);
function decking(w,h) {
    rect(0,0,w,h,'523115');
    for(let y=0;y<h;y+=11){
        rect(0,y,w,10,pick(['9a6428','a0692a','9d6528','986027','9e682b']));
        rect(0,y,w,1,'805122');rect(0,y+1,w,1,'b17530');rect(0,y+9,w,1,'8c5721');
        for(let i=0;i<w/5;i++){
            const x=random(w),v=y+1+random(8);
            rect(x,v,1+random(18),1,pick(['5a30121f','ffc34f23','ffd05b1b','592b1020']));
        }
        for(let x=random(99);x<w;x+=80+random(80)){
            rect(x,y,1,10,'6a3c18a8');rect(x+1,y+1,1,9,'d18c3396');
            for(let u of [x-2,x+3]) {pixel(u,y+4,'684019');pixel(u,y+5,'d99136');}
        }
    }
}
sprite('deck',426,88,(w,h)=>{
    decking(w,h);rect(0,0,w,12,'301a0c5a');rect(0,12,w,6,'47260742');
    rect(0,0,14,h,'2a1a114a');rect(w-12,0,12,h,'26190c33');
});
put('deck',93,111,-381);
sprite('gangway',84,124,(w,h)=>{
    rect(0,30,w,93,'2c2116');rect(1,33,w-2,87,'674018');rect(3,32,w-6,86,'905927');
    decking(w,99);rect(0,0,11,99,'2a180946');rect(w-13,0,13,99,'2a180950');
});
put('gangway',265,188,-380);
sprite('handrail',72,30,()=>{
    for(let x=1;x<70;x+=12) beam(x,7,7,19,true);
    beam(0,20,72,8);rect(1,21,69,4,'331d0c70');beam(0,1,72,10);
});
for(let x of [92,156,219,282,353,410,447]) put('handrail',x,94,-370+x%5);
sprite('stanchion',18,38,()=>{
    rect(4,7,14,30,'32190657');beam(1,5,13,30,true);
    rect(2,12,10,21,'25170b63');cap(1,0);
});
for(let x of [92,281,354,412,470,520])put('stanchion',x-7,89,-360);
sprite('side',14,103,()=>{
    beam(2,1,10,101,true);
    for(let y of [0,48,89])cap(0,y);
});
for(let x of [85,514]) put('side',x,89,183);
sprite('curb',181,14,()=>{
    for(let i=0;i<12;i++)beam(i*15,1,16,12);
    rect(2,8,177,3,'57341076');
});
put('curb',90,192,201);put('curb',342,192,201);
sprite('bollard',16,20,()=>{beam(1,5,14,15,true);cap(1,0,14);});
for(let x of [92,148,213,402,469,521]) put('bollard',x-8,189,202);
sprite('banister',16,112,()=>{
    rect(2,2,14,108,'1c11094d');beam(2,8,11,101,true);
    for(const y of [0,45,85]){
        beam(1,y+9,13,17,true);rect(2,y+10,11,12,'351d0c66');cap(0,y,14);
    }
});
put('banister',263,185,280);put('banister',337,185,280);
sprite('stairs',70,60,()=>{
    rect(1,5,68,41,'24190860');rect(11,8,48,51,'1f19115f');
    rect(13,5,44,51,'2a1b10');
    for(let j=0;j<4;j++){
        const y=6+j*12;
        rect(14,y,42,11,'79603b');rect(14,y,42,7,'ceb070');rect(14,y,42,1,'ac8d56');
        rect(14,y+6,42,1,'fce098');rect(14,y+7,42,1,'685438');
        for(let i=0;i<19;i++)rect(14+random(37),y+random(6),5,1,'ad885337');
    }
    for(let x of [3,55]){beam(x,6,12,37,true);cap(x,0,12);}
});
put('stairs',272,277,282);

// The provisioner's stand.
group='Provisioner';
sprite('rug',87,43,()=>{
    rect(1,2,85,40,'3e2816ac');rect(0,1,84,40,'59602a');
    rect(2,3,80,36,'bd8c34');rect(3,4,78,34,'35451d');rect(5,6,74,30,'58682a');
    for(let i=0;i<750;i++)pixel(5+random(73),6+random(29),pick(['5d702e','506128','485423']));
    for(let x=2;x<84;x+=4)for(let y of [2,39]) {
        rect(x,y-2,1,4,'796433');line(x-1,y-1,x,y+1,'de9f3c');pixel(x+1,y,'945e2a');
    }
    for(let y=5;y<39;y+=3)for(let x of [1,82])rect(x,y,2,1,'cda042');
});
put('rug',130,144,-300);
sprite('grain-stand',72,23,()=>{
    rect(1,8,70,14,'20150665');rect(4,6,66,12,'1d140b88');
    for(let x of [6,57])beam(x,6,9,14,true);
    beam(3,0,64,15);rect(5,4,60,7,'96612a');rect(5,11,60,1,edge);
});
put('grain-stand',137,156,159);
sprite('grain-cask',31,35,()=>{
    oval(15,29,15,5,'26140876');oval(15,25,14,7,ink);rect(1,9,29,17,ink);
    for(let x=-13;x<=13;x++) {
        const y=25+Math.round(5*Math.sqrt(1-x*x/176));
        const c=x<-10||x>=10?'72421e':x>5?'925b25':'b7742d';
        rect(15+x,9,1,y-8,c);
        if((x+13)%4===0)rect(15+x,9,1,y-8,'623516');
        else if((x+13)%4===1)rect(15+x,9,1,y-8,'f8bb4855');
        for(const d of [y-14,y-5]){
            rect(15+x,d,1,4,'372112');pixel(15+x,d+1,Math.abs(x)>10?'736248':'b8a470');
            pixel(15+x,d+2,'655439');
        }
    }
    oval(15,8,14,8,ink);oval(15,8,13,7,'cb8734');oval(15,7,12,6,'f3bb58');
    oval(15,7,11,5,'4e2b14');oval(15,9,9,4,'b08c58');oval(15,9,8,3,'e2be81');
    for(let i=0;i<82;i++){
        const x=random(15)-7;pixel(15+x,6+random(5)+Math.floor(Math.abs(x)/4),pick(['e3c691','ffeda7','f9da9e','fff5c5']));
    }
    path('855020',5,11,9,13,21,13,25,11);rect(11,14,9,1,gold);
});
for(let x of [143,172])put('grain-cask',x,134,166);
sprite('smoke-rack',129,97,()=>{
    beam(6,10,117,8);
    for(let x of [7,121]) {
        rect(x-7,79,15,16,'1a0e0899');beam(x-7,78,15,15,true);
        beam(x-5,3,11,83,true);rect(x-3,16,1,65,'ffd15253');
        coil(x,47);coil(x,10);
        path(gold,x-5,11,x+5,16);cap(x-5,1,11);
    }
});
put('smoke-rack',107,76,170);
for(let k=0;k<3;k++) sprite('smoked-cut'+k,19,48,()=>{
    const d=[43,37,35][k], e=10-k;
    poly('32170f',8,10,13,10,14,20,17,d-12,15,d-1,12,d+2,4,d-3,1,d-11,5,22);
    poly('71301d',9,12,12,12,13,21,15,d-12,14,d-1,11,d,5,d-4,3,d-11,6,22);
    poly('a14525',9,16,11,18,10,25,13,d-9,11,d-2,6,d-6,4,d-12);
    path('d4783f',10,16,9,22,6,d-12,e,d-5,e,d-2);
    path('f2ab5e',8,22,5,d-12,e-2,d-6);path('c96537',4,d-7,7,d-5,7,d-3);
    path('4d2116',13,20,11,26,14,d-8,12,d-1);
    rect(7,0,5,13,ink);rect(8,1,3,7,oak);rect(8,2,2,5,gold);pixel(9,1,sun);
    path('ad9a5f',9,8,10,12,8,14,6,13);
});
for(const [i,x] of [133,151,171,192,212].entries())put('smoked-cut'+[0,1,0,1,2][i],x-9,86,171);
group='Freight';
sprite('tea-chest',32,43,()=>{
    rect(2,2,30,41,'1b10097f');rect(0,0,29,40,ink);
    for(let y of [0,19]){
        rect(1,y+1,27,19,y===0?'cb8e37':'8a5521');rect(2,y+2,25,1,y===0?gold:'ca852e');
        rect(4,y+4,21,13,ink);rect(5,y+5,19,11,y===0?'90521b':'603513');
        for(let k=0;k<3;k++) {
            rect(5,y+5+k*4,19,1,'4a240e8c');
            rect(6,y+6+k*4,18,1,'f6ae4538');
        }
        for(let k=0;k<5;k++)line(5+k,y+15,19+k,y+5,[ink,y===0?gold:edge,oak,oak,wood][k]);
        rect(1,y+1,1,18,y===0?gold:oak);rect(1,y+18,27,1,y===0?'ffce69':'b77d34');
        rect(1,y+19,27,1,dark);pixel(2,y+2,gold);pixel(26,y+17,dark);
    }
});
put('tea-chest',399,108,148);put('tea-chest',388,141,181);put('tea-chest',417,141,182);
function wicker(width,height) {
    const w=width-3,h=height-3,m=w>>1;
    rect(1,6,w+1,h-6,'25150386');oval(m+1,h-2,m,4,'21130789');
    for(let y=h-8;y>=8;y-=3){
        oval(m,y+3,m,5,'654016');rect(0,y,w+1,3,ink);oval(m,y+2,m-1,5,'9c671c');
        oval(m,y+1,m-2,5,'bc8429');oval(m,y,m-3,5,'dba83d');
        for(let i=0;i<13;i++)pixel(3+random(w-6),y+4+random(3),pick(['f2c24e','b38528','ecc959']));
        rect(1,y,3,4,'56351477');rect(w-3,y,3,4,'44271385');
    }
    for(let j=0;j<12;j++){
        const a=[5,3,2,1,0,0,0,0,0,1,2,4][j];
        rect(a,j+1,w+1-2*a,1,ink);if(!j)rect(a,j,w+1-2*a,1,ink);rect(a+1,j+1,w-1-2*a,1,'c79435');
        for(let i=0;i<8;i++)pixel(a+2+random(w-3-2*a),j+1,pick(['f9cd61','edb84a','8a601b']));
    }
    for(let j=0;j<3;j++)path([dark,gold,'926020'][j],1,9+j,5,7+j,w-5,7+j,w-1,9+j);
    for(let x of [m-1,w-5,3])rect(x,10,3,h-13,'46261052');
    for(let j=-2;j<=2;j++) {
        const c=['1f210b','94a02e','687a1f','435318','2d240c'][j+2];
        if(h>30) {
            path(c,m+j,0,m+j,h);
            path(c,3,3+j,m,10+j,w-3,3+j);
            path(c,1,18+j,m,10+j,w-1,18+j);
        } else {
            for(let x of [8,w-8])path(c,x-2+j,1,x+j,9,x+j,h);
        }
    }
    if(h>30){oval(m,10,3,2,'414018');rect(m-2,9,4,1,'b1ad45');}
}
sprite('straw-bale',35,49,wicker);put('straw-bale',449,130,178);


// The skiff sits behind the hanging sling. Only the short fall of rope stretches.
group='Ferry';
sprite('wake',112,18,()=>{
    oval(55,7,52,7,'002f2a');
    path('258572',6,3,4,6,10,11,20,14,93,14,104,10,107,7,105,3);
    for(let i=0;i<26;i++)rect(10+random(90),12+random(5),2+random(5),1,pick(['2e745b','005344','379483','115b4c']));
});
put('wake',492,233,-397,'float');
sprite('skiff',106,37,()=>{
    poly(ink,0,12,8,9,15,3,98,3,105,1,103,17,97,29,87,35,17,35,5,30,0,24);
    poly('5d3919',1,15,14,4,101,4,101,16,94,29,86,33,17,33,7,29,1,23);
    poly('322011',5,16,16,6,99,6,93,20,85,25,17,25,6,21);
    for(let i=0;i<9;i++){
        const x=15+i*9;
        rect(x,9,8,14,'66401b');rect(x+1,10,5,13,'775120');rect(x+2,12,1,11,'805a2a');
    }
    for(let x of [22,67])beam(x,8,10,18,true);
    path('ad7834',3,14,16,5,99,5);
    for(let i=0;i<5;i++) path([dark,edge,'ab7331',wood,ink][i],1,15+i,10,22+i,19,24+i,84,24+i,92,21+i,98,14+i,101,8+i);
    path('9a672e',3,23,10,28,20,31,85,31,93,27,98,21);
    path('c59347',9,21,19,24,85,24,92,21,100,10);
    beam(96,0,10,10);beam(0,10,8,9);
});
put('skiff',496,211,-390,'float');
function rope(x,y,u,v) {
    const dx=Math.abs(v-y)>Math.abs(u-x)?1:0,dy=1-dx;
    for(let j=-2;j<=2;j++)line(x+j*dx,y+j*dy,u+j*dx,v+j*dy,[ink,'bb8634','ffda77','996525',ink][j+2]);
    const n=Math.max(Math.abs(u-x),Math.abs(v-y));
    for(let i=0;i<n;i+=4)pixel(x+(u-x)*i/n,y+(v-y)*i/n,'b97c30');
}
sprite('mooring',18,20,()=>{rope(3,1,4,7);rope(4,7,13,13);rope(13,13,11,16);});
put('mooring',496,206,209);
sprite('derrick',66,102,()=>{
    rect(1,80,29,20,'24160c99');beam(1,78,28,19);rect(3,90,24,1,gold);
    for(let x of [6,23])for(let y of [81,88,93])pin(x,y);
    for(let i=-4;i<5;i++)line(15,37+i,45,9+i,[ink,dark,edge,oak,oak,wood,wood,dark,ink][i+4]);
    poly(ink,7,6,63,2,63,12,7,16);
    for(let i=0;i<8;i++)line(9,7+i,61,3+i,[gold,edge,oak,oak,wood,wood,dark,'56371c'][i]);
    beam(9,3,12,83,true);coil(15,15,7);coil(15,63);coil(15,9,7);cap(10,0,11);
    rope(51,4,51,24);oval(52,29,8,8,ink);oval(52,28,7,7,'995c23');
    path('e4a33e',46,28,49,23,54,23,58,27);oval(52,28,3,3,dark);pin(52,28);
});
put('derrick',492,81,185);
sprite('fall',5,78,()=>rope(2,0,2,77));
put('fall',545,114,184,'rope');
sprite('sling',36,47,()=>{
    rope(17,5,3,25);rope(17,5,31,25);rope(17,5,11,25);rope(17,5,24,25);
    oval(17,5,5,5,ink);oval(17,4,4,4,gold);oval(17,4,2,2,dark);rect(16,0,2,4,sun);
    const prev=canvas;canvas={w:35,h:25,bytes:Buffer.alloc(35*25*4)};wicker(35,25);
    const parcel=canvas;canvas=prev;blit(parcel,1,20);
    for(let x of [9,23])rope(x+1,16,x,21);
});
put('sling',530,189,190,'load');


// Actors share a baseline at y=45. Steps alternate the reaching leg and arm.
group='Quay';
const contour='211510',boot='53351c',coat='e69708',shade='a35808',light='ffc023';
function boots(phase,sideways=false) {
    for(let side of [-1,1]){
        const d=side*phase, x=16+side*5+(sideways ? 2*d : 0), y=43+d;
        rect(x-3,33,7,y-32,contour);rect(x-2,35,5,y-36,'613e22');
        rect(x-2,36,3,2,'89552c');oval(x+1,y,4,2,contour);
        rect(x-2,y-3,5,4,boot);rect(x,y-1,5,2,boot);
        rect(x-1,y,5,1,'765029');rect(x-1,y-2,2,1,'946639');
        rect(x-2,38,3,1,'83502c');pixel(x+1,y+1,'3d2818');
    }
}
function traveler(facing,phase,blink){
    boots(phase,facing==='east');
    const back=facing==='north', walk=phase!==0?1:0;
    function body() {
        if(!back) {
            oval(7,26,6,9,contour);rect(2,22,9,10,'784017');
            oval(7,22,4,5,'b96722');rect(3,24,6,1,dark);pin(5,23);
            rect(3,27,3,4,'904818');
        }
        const arm=26-phase*2;
        poly(contour,20,18,25,21,28,arm+2,27,arm+8,22,arm+9,19,28);
        poly(shade,22,21,24,22,27,arm+2,26,arm+6,23,arm+6);
        rect(25,arm+1,1,5,light);rect(24,arm+7,2,2,boot);
        poly(contour,11,15,22,17,24,23,24,30,26,36,21,38,8,38,6,36,8,23);
        poly('a65d06',12,18,21,19,23,25,23,30,24,35,20,37,10,36,8,34);
        poly(coat,15,19,21,21,22,26,21,29,23,34,19,36,11,35);
        poly(light,15,22,20,21,21,27,19,33,15,34,12,30);
        path('f9b319',20,24,20,26,19,28);rect(17,35,2,2,light);rect(20,35,1,3,contour);
        rect(10,29,14,3,contour);rect(11,30,11,1,'683519');rect(19,29,2,2,gold);
        const a=8-phase*2;
        poly(contour,10,20,14,23,a+3,34,a+1,37,a-3,35,a-4,30,a-2,25);
        poly(shade,10,22,13,23,a+2,32,a,35,a-3,33,a-2,28);
        poly(coat,11,23,12,24,a+1,32,a-2,32,a-2,29);
        path(light,10,24,a,29,a-1,31);rect(a-2,33,4,1,dark);rect(a-2,34,3,2,'75411c');
        if(back) {
            rect(9,18,14,18,contour);rect(10,20,12,14,'81451b');
            rect(11,20,10,12,'a45923');rect(12,29,8,4,'c5762a');
            rect(10,22,12,6,boot);rect(10,22,12,4,'d38132');pin(16,27);
            rect(11,22,1,3,gold);
        } else {
            path(contour,23,20,20,24,13,31);path('63300c',22,20,19,24,12,31);
            pixel(16,27,'be7021');
        }
        // Stitched hood, fall of the cowl and deep shadow inside the brim.
        poly(contour,6,10,9,5,13,1,21,1,25,5,28,12,27,18,23,22,17,24,11,22,6,17);
        poly(shade,7,11,11,5,14,2,21,2,24,5,27,12,26,17,22,21,16,23,10,20,7,16);
        poly(coat,8,10,12,4,15,2,21,2,24,6,26,12,22,18,16,20,10,17);
        poly(light,10,10,13,4,15,3,20,3,24,7,24,11,19,15,13,15);
        path('ffe36c',12,6,15,3,20,3,22,5);
        if(back) {
            path('c5760d',18,4,20,11,19,15);
            path('f5ae17',10,16,14,18,19,18,23,16);
            path('773605',10,18,14,20,19,20,23,18);
        } else {
            const u=facing==='south'?-3:0;
            oval(20+u,14,8,6,'b96b02');
            poly('241608',12+u,14,14+u,10,17+u,9,24+u,9,27+u,12,26+u,17,24+u,19,16+u,19,12+u,17);
            rect(15+u,12,11,5,'332616');rect(16+u,17,9,1,'543718');
            for(let x of [18+u,23+u]) {
                rect(x,13,1,blink?1:4,'fff6be');
                if(!blink)rect(x+1,13,1,3,'7d653a');
            }
            path('6c360b',10,17,15,20,23,20);
            path('ffca2e',10,18,15,21,22,21,24,20);
        }
    }
    body();
    if(walk) {
        const stride=canvas.w*4;
        canvas.bytes.copyWithin(0,stride,stride*39);
    }
}
for(const dir of ['east','south','north']) for(const [i,p] of [0,1,-1,0].entries())
    sprite(dir+i,32,48,()=>traveler(dir,p,i===3));
sprite('shade',27,10,()=>{
    oval(13,4,13,4,'2b190845');oval(13,4,10,3,'2113067c');
});
put('shade',291,174,105,'feet');put('east0',288,133,179,'hero');
function dockhand(blink) {
    boots(0);
    poly(contour,8,16,23,15,28,22,29,32,25,35,24,39,7,37,4,32,4,23);
    poly('83312a',8,17,22,16,27,23,28,30,25,32,22,36,9,35,5,30,5,24);
    path('af4842',23,18,26,23,26,27);rect(5,25,1,6,'542324');
    poly(contour,9,17,21,17,23,25,24,37,17,39,7,37,8,22);
    poly('b39259',9,19,20,19,21,27,23,36,17,37,8,36);
    rect(12,19,7,4,'842a23');rect(10,23,9,5,'d5b777');
    rect(10,30,10,6,'c9ad71');rect(9,29,13,1,'866039');rect(11,30,6,1,'f3d48d');
    for(let x of [5,24]){rect(x,28,4,2,contour);rect(x,30,3,3,boot);pixel(x,30,'bc7d45');}
    oval(15,12,10,9,contour);oval(15,12,9,8,'824624');oval(14,12,8,7,'4a2817');
    oval(15,12,7,6,'603820');rect(7,10,14,4,'2d1813');rect(9,17,8,1,'966139');
    oval(22,14,1,2,'a56739');
    for(let x of [10,15]){rect(x,12,1,blink?1:4,'fff5bc');pixel(x-1,12,'c79b5d');}
    poly(contour,5,9,7,4,12,1,20,1,24,4,26,10,24,13,7,11,3,10);
    poly('692121',6,9,8,5,12,2,20,2,23,5,25,10,23,11);
    poly('983532',7,8,9,5,13,2,19,2,22,5,23,9);
    path('bb5041',9,5,13,3,18,3);path('511e20',14,3,13,6,13,9);
    path('ab4836',5,9,12,8,22,10);rect(6,9,11,1,'732321');pixel(9,9,'e3a758');
}
for(let i=0;i<2;i++)sprite('porter'+i,32,48,()=>dockhand(i));
put('shade',354,161,104);put('porter0',352,121,167,'porter');

// Soft contact shadows travel with each prop, including when repositioned in
// the editor. Keep the local origin at the old corner, inside the padding.
function ground(name,x,y,width,height,opacity) {
    const s=sprites.get(name);
    const w=s.w+12,h=s.h+6;
    canvas={name,w,h,offset:6,bytes:Buffer.alloc(w*h*4)};
    for(let j=0;j<h;j++)for(let i=0;i<w;i++){
        const dx=Math.max(0,Math.abs(i-6-x)-width/2);
        const dy=Math.max(0,Math.abs(j-y)-height/2);
        const falloff=Math.max(0,1-Math.sqrt(dx*dx+dy*dy)/5);
        pixel(i,j,[29,16,6,Math.round(opacity*falloff*falloff)]);
    }
    blit(s,6,0);
    sprites.set(name,canvas);
}
ground('tea-chest',16,38,29,4,147);
ground('straw-bale',17,45,28,4,136);
ground('grain-cask',16,29,22,5,125);
ground('grain-stand',36,17,60,5,93);
ground('stanchion',7,34,12,2,92);
ground('banister',7,99,10,21,111);
ground('bollard',9,18,10,3,109);
ground('curb',91,11,174,5,106);
ground('derrick',16,96,26,3,102);
ground('stairs',36,44,46,20,101);

// Pack with a transparent gutter. Stable, name-based IDs let the sheet be
// repacked while preserving references on hand-edited scenes and prefabs.
function exportSheet() {
    const sheets=[...sprites.values()].sort((a,b)=>b.h-a.h);
    let x=2,y=2,row=0;
    for(const s of sheets){
        if(x+s.w+2>1024){x=2;y+=row+4;row=0;}
        s.x=x;s.y=y;row=Math.max(row,s.h);x+=s.w+4;
        s.id=BigInt.asIntN(64,BigInt('0x'+digest(s.name).slice(0,16)));
        s.guid=digest(s.name).slice(0,16).split('').reverse().join('')+'0800000000000000';
    }
    const h=y+row+2;
    canvas={w:1024,h,bytes:Buffer.alloc(1024*h*4)};
    for(const s of sheets)blit(s,s.x,s.y);
    const file=art+'Quayside.png';
    png(file,canvas);
    const meta=[
        'fileFormatVersion: 2','guid: '+digest('Quayside').slice(0,32),'TextureImporter:',
        '  internalIDToNameTable:',
        ...sheets.flatMap(s=>['  - first:','      213: '+s.id,'    second: '+s.name]),
        '  externalObjects: {}','  serializedVersion: 13','  mipmaps:','    enableMipMap: 0','    sRGBTexture: 1',
        '  isReadable: 0','  maxTextureSize: 2048','  textureSettings:','    serializedVersion: 2',
        '    filterMode: 0','    wrapU: 1','    wrapV: 1','    wrapW: 1','  nPOTScale: 0',
        '  spriteMode: 2','  spriteExtrude: 0','  spriteMeshType: 0','  spritePixelsToUnits: 32',
        '  spriteGenerateFallbackPhysicsShape: 0','  alphaUsage: 1','  alphaIsTransparency: 1',
        '  textureType: 8','  textureShape: 1','  platformSettings:','  - serializedVersion: 4',
        '    buildTarget: DefaultTexturePlatform','    maxTextureSize: 2048','    textureFormat: -1',
        '    textureCompression: 0','  spriteSheet:','    serializedVersion: 2','    sprites:',
        ...sheets.flatMap(s=>[
            '    - serializedVersion: 2','      name: '+s.name,'      rect:','        serializedVersion: 2',
            '        x: '+s.x,'        y: '+(h-s.y-s.h),'        width: '+s.w,'        height: '+s.h,
            '      alignment: 9','      pivot: {x: '+(s.offset?s.offset/s.w:0)+', y: 1}','      spriteID: '+s.guid,'      internalID: '+s.id]),
        '    nameFileIdTable:',...sheets.map(s=>'      '+s.name+': '+s.id),''
    ];
    fs.writeFileSync(file+'.meta',meta.join('\n'));
    fs.writeFileSync('Library/MarketLanding.json',JSON.stringify({items:layout},null,2)+'\n');
    console.log(sheets.length+' sprites, '+layout.length+' placements');
}
if (process.argv.includes('--world')) {
    require('./world.cjs')({sprites, layout, sprite, blit, pixel, rect, turf, png,
        stamp(name, x, y) {
            const s = sprites.get(name);
            blit(s, x - (s.offset || 0), y);
        }});
} else {
    fs.mkdirSync('Library',{recursive:true});
    fs.mkdirSync(art,{recursive:true});
    exportSheet();
}
