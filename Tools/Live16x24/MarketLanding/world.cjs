// Build with node Tools/Live16x24/MarketLanding/build.cjs --world.
// Match 32 x 48 art pixels to one native game cell. Retain native actor scale.
module.exports = function({sprites,layout,sprite,pixel,rect,turf,png,stamp}) {
    const folder='Assets/Resources/Sprites/Live16x24/';
    const width=19*32, height=10*48;
    const dynamic=new Set(['grain-cask','tea-chest','straw-bale','skiff','wake','fall',
        'sling','derrick','smoke-rack','smoked-cut0','smoked-cut1','smoked-cut2']);
    const fixed=layout.filter(s=>s.group!=='Quay' && !dynamic.has(s.name)).sort((a,b)=>a.order-b.order);
    function noise(x,y) {
        const n=Math.imul(x,36969)^Math.imul(y,72013);
        return ((Math.imul(n^(n>>>9),7351531)>>>15)%7)-3;
    }

    // The western pond is enclosed. Keep the native farm rows on the east,
    // including both sides of the ripening beds. Fade only the dry verge.
    for(let f=0;f<3;f++)sprite('land'+f,width,height,()=>{
        turf(width,height);
        for(let x=0;x<width;x++){
            const top=x<120?85:x<183?65:x<268?46:x<375?27:x<517?49:x<556?73:99;
            const y=top+Math.round(noise(x>>2,21)/2);
            rect(x,y,1,335-y,'263d22');
            rect(x,y,1,6,noise(x,7)>1?'63441f':'86572f');
            rect(x,y-3,1,5,noise(x,9)>0?'486928':'668328');
            rect(x,y-4+noise(x,1),1,3,'547926');
            pixel(x,y+3,noise(x,3)>0?'574422':'927341');
            if(x<183||x>=530)continue;
            const s=sprites.get('water');
            for(let j=y+7;j<75;j++) {
                const k=(j*160+x%160)*4;
                pixel(x,j,s.bytes.subarray(k,k+4));
            }
        }
        for(const s of fixed){
            if(s.name==='water' && s.y>288)continue;
            if(s.role==='glints' && s.x>=640)continue;
            const name=s.role==='glints'?'gleam'+[0,2,4][f]:s.name;
            stamp(name,s.x+((s.x>570 && s.name.startsWith('rushes'))?-26:0),s.y+59);
        }
        // A submerged shelf replaces the square end of each water strip.
        for(let y=80;y<356;y++)for(const east of [false,true]){
            const inset=(y<143?14:y<210?9:y<308?4:y<326?11:19)
                +Math.round(noise(east?33:22,y>>2)/2);
            for(let i=0;i<inset+4;i++){
                const x=east?width-i-1:i;
                pixel(x,y,i>=inset+2?'243f21':i>=inset?(noise(x,y)<0?'7a5929':'644623'):
                    i>inset-4?'435d1f':noise(x,y)>1?'558329':'4e7b25');
            }
        }
        for(const [x,y] of [[67,38],[162,35],[422,18],[554,42]])stamp('tuft',x,y);
    });

    // Pack the animated frames together per cell, independently of the
    // disclosed creature, terrain memory, spilled liquids or overlay items.
    sprite('terrain',width,height*3,()=>{
        for(let n=0;n<19*10;n++)for(let f=0;f<3;f++){
            const s=sprites.get('land'+f);
            const k=3*n+f;
            for(let j=0;j<48;j++)for(let i=0;i<32;i++){
                const x=n%19*32+i,y=Math.floor(n/19)*48+j;
                const src=4*(y*width+x);
                const edge=Math.min(x,width-1-x,y,height-1-y);
                const fade=y>=389&&y<447?24:y>=80&&y<356?13:30;
                const a=Math.max(0,Math.min(1,(edge+noise(x,y))/fade));
                const [r,g,b]=s.bytes.subarray(src,src+3);
                pixel((k%19)*32+i,Math.floor(k/19)*48+j,[r,g,b,Math.round(255*a)]);
            }
        }
    });
    png(folder+'market-terrain.png',sprites.get('terrain'));

    // Inverse sample the sling about the iron eye. The line can pivot
    // independently of the suspended load as the weight catches up.
    function hang(x,y,angle) {
        const body=sprites.get('sling'),c=Math.cos(angle),s=Math.sin(angle);
        for(let j=-10;j<49;j++)for(let i=-30;i<=30;i++){
            const u=Math.round(i*c+j*s)+17,v=Math.round(j*c-i*s)+5;
            if(u<0||u>=body.w||v<0||v>=body.h)continue;
            const p=(v*body.w+u)*4;
            if(body.bytes[p+3])pixel(x+i,y+j,body.bytes.subarray(p,p+4));
        }
    }
    function hoist(x,y,f) {
        const lowering=f>=40, t=(f%40)/39;
        const ease=t*t*(3-2*t), rise=51*(lowering?1-ease:ease);
        const impulse=Math.min(1,t*6)*(1-t)**1.3*(lowering?-1:1);
        const sway=.19*impulse*Math.sin(4.5*Math.PI*t);
        const lag=.17*impulse*Math.sin(4.5*Math.PI*t-1);
        const length=84-rise;
        const ex=Math.round(61+length*Math.sin(sway)),ey=Math.round(33+length*Math.cos(sway));
        stamp('wake',x+6,y+156);stamp('skiff',x+10,y+134);
        // Preserve the two wooden rims while the brass pulley turns.
        for(let j=0;j<ey-31;j++) {
            const u=Math.round(61+(ex-61)*j/(ey-33));
            [ '291a0f','b97b32','ffda77','946126','291a0f' ].forEach((color,i)=>
                pixel(x+u-2+i,y+33+j,(j+Math.round(rise))%5===0 && i===2?'a76925':color));
        }
        stamp('derrick',x+6,y+4);
        for(let i=0;i<3;i++){
            const angle=i*Math.PI*2/3+rise/6;
            for(let j=2;j<=5;j++)pixel(x+58+j*Math.cos(angle),y+32+j*Math.sin(angle),j===5?'f7d36a':'603414');
        }
        hang(x+ex,y+ey,sway+lag);
    }
    sprite('goods',10*128,128+8*176,()=>{
        stamp('porter0',48,13);
        stamp('grain-cask',128+49,8);
        stamp('tea-chest',256+60,0);stamp('tea-chest',256+49,16);
        stamp('tea-chest',384+46,16);stamp('straw-bale',512+47,5);
        for(const s of layout.filter(s=>s.name.startsWith('smoke')))
            stamp(s.name,640+s.x-109,s.y-55);
        stamp('porter1',768+48,13);
        for(let f=0;f<80;f++)hoist(f%10*128,128+Math.floor(f/10)*176,f);
    });
    png(folder+'market-goods.png',sprites.get('goods'));
};
