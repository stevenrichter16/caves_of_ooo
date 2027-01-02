// Point-filtered disclosure comes before every light or reflection. Radiance
// and visibility share the 80 x 25 open-air map, including the real live bed.
float4 _DesertSun, _BrineReflection;

half4 desertColumn(float2 center)
{
    if(any(center<=0) || any(center>=1)) return 0;
    half4 value=tex2D(_MainTex,center);
    return value.a>.5 ? value : 0;
}

// The native corners vary by two pixels. Use the inner envelope
// of BeatingRelief.Ledge, including the full one-pixel tide stain.
// Extend through the seam only towards another visible liquid cell.
bool insideBrine(float x,float y)
{
    x=floor(x);
    y=floor(y);
    return x+y>=10 && x*2+y>=15;
}

half4 brineLight(float2 center,float2 p,float2 local)
{
    float night=_GroveLight.x;
    float wet=_Wind.z;
    // Only a disclosed dry neighbor makes an edge. Isolated seeps keep
    // their own, smaller contour, well clear of the long silver line.
    float2 source=sign(_Wind.xy+float2(.002,.002));
    float2 stepUV=_MainTex_TexelSize.xy;
    float2 dist=lerp(float2(16,24)-local,local,step(0,source));
    float fromY=0,fromX=0;
    if(dist.y>=2 && dist.y<10)
    {
        half4 bank=desertColumn(center+float2(0,source.y*stepUV.y));
        if(bank.a>.5 && bank.r<.75)
        {
            half left=desertColumn(center-float2(stepUV.x,0)).r;
            half right=desertColumn(center+float2(stepUV.x,0)).r;
            if(max(left,right)>.94 && (left>.94 || insideBrine(local.x,dist.y))
                && (right>.94 || insideBrine(16-local.x,dist.y)))
                fromY=1;
        }
    }
    if(dist.x>=2 && dist.x<7 && abs(_Wind.x)>.41)
    {
        half4 bank=desertColumn(center-float2(source.x*stepUV.x,0));
        if(bank.a>.5 && bank.r<.75)
        {
            half north=desertColumn(center+float2(0,stepUV.y)).r;
            half south=desertColumn(center-float2(0,stepUV.y)).r;
            if(max(north,south)>.94 && (north>.94 || insideBrine(dist.x,local.y))
                && (south>.94 || insideBrine(dist.x,24-local.y))) fromX=1;
        }
    }
    // The long waterline holds for a moment as two ripple trains align.
    // The crosswind bank keeps only short, occasional returns.
    float time=_Seconds;
    float seed=_DesertSun.w;
    float advance=.025*(dot(p,_Wind.xy)-600*_Wind.y)+seed;
    float front=1.93*time-advance;
    float lane=sin(.84*time+.031*seed+.003*p.x);
    half join=smoothstep(.54,.971,lane);
    float slope=sin(.075*p.x-2.15*time+.12*seed);
    float chop=sin(.22*p.x+2.80*time+.09*seed);
    float h=floor(4.5+(slope+.60*chop)*(1.11-.90*join))+.5;
    half slice=smoothstep(.04,.78,sin(.121*p.x-.8*time)+.48*chop+.20*sin(front)+join*.97);
    half threadLight=(abs(dist.y-h)<.5 ? 1 : 0)*slice*fromY;
    half echo=(abs(dist.y-h-3)<.5 ? 1 : 0)*fromY*smoothstep(.73,.94,sin(.24*p.x+1.7*time));
    float rim=floor(3.6+.67*sin(.121*p.y+time))+.5;
    half turn=(abs(dist.x-rim)<.5 ? 1 : 0)*fromX*smoothstep(.32,.82,sin(.16*p.y+.94*time));
    half3 silver=lerp(half3(.38,.85,.82),half3(.59,.89,1),night);
    half glint=(threadLight+.26*echo+.48*turn)*(.21+.77*join)*(.37+.63*night)*(1-.73*wet);
    half wash=(fromY*max(0,1-abs(dist.y-4)*.18)+fromX*max(0,1-abs(dist.x-4)*.25))*.058*night*join;
    // Reflect a broken strip of sky over the former strand. It crosses
    // only disclosed liquid. The far neck, ink-blue night and glint survive.
    float4 bed=_BrineReflection;
    float along=(p.x-bed.x)*bed.z;
    float across=p.y-bed.y-along*bed.w;
    half opening=1-smoothstep(7,152,abs(across+64*along-26+6*slope+3*chop));
    half film=step(.0001,bed.z)*(1-night)*(1-.56*wet)*opening
             *(.36+.17*saturate(along))*(.96+.04*chop);
    half streak=min(.92,glint+wash);
    half weight=film*(1-streak);
    half3 tint=lerp(half3(.085,.218,.262),half3(.236,.25,.32),saturate(along));
    return half4((silver*streak+tint*weight)/max(.0001,streak+weight),streak+weight);
}

half castDesert(half4 column,float2 q,float lean,float stretch)
{
    int kind=(int)round(column.g*255);
    if(kind==0 || column.a<.5) return 0;
    // The short plant behind a side flight is rooted four pixels
    // farther away. Its shadow still starts at that root.
    if(kind==9) { kind=2; q.y+=4; }
    bool slab=kind==4 || kind>=7;
    float dy=q.y-(slab?23:20);
    if(dy<0 || dy>19) return 0;
    float tall=kind==2?.46:kind==1?.74:kind==6?.76:kind==7?.61:1;
    float t=dy/(stretch*tall);
    if(t>1) return 0;
    float dx=q.x-8-dy*lean;
    float span=slab ? 8 : kind==1 ? 7-4*t : kind==5 ? 2+step(.6,t)*3 :
        kind==6 ? 5-2*t : kind==3 ? (t<.23?7:4) : 4;
    // Solid sand already has an attached contact. Keep the cast short.
    if(kind==7) return .22h*(1-t)*(1-smoothstep(3,8,abs(dx)));
    if(kind==1) dx-=t*3.5;
    if(kind==6 && t>.48 && dx>1 && dx<2.5) return 0;
    if(kind==2 && abs(dx)>1 && frac(dx*.37+t*.82)>.45) return 0;
    half cut=step(abs(dx),span);
    return cut*(slab?.86:kind==2?.57:1)*(.98-.33*t);
}

bool openToEmbers(half4 column)
{
    int kind=(int)round(column.g*255);
    return column.a>.5 && column.r<.56 && kind!=4 && (kind<7 || kind==9);
}

// The flame rests just south of center. At a radius of fifteen pixels
// only the nearer horizontal neighbor and the row to the north can reach.
// A closed corner, a wet bank or an unseen tile ends the light.
half emberPool(half4 cell,float2 p)
{
    if(cell.b==0 || !openToEmbers(cell)) return 0;
    float2 d=p-float2(8,16);
    return cell.b*(1-smoothstep(1,15,length(d)));
}

half4 desertGround(float2 center,float2 p,float2 size,half4 here,float2 local)
{
    float night=_GroveLight.x;
    float wet=_Wind.z;
    float rake=_DesertSun.x;
    float side=_DesertSun.y;
    float2 stepUV=_MainTex_TexelSize.xy;
    // Stay inside the original four disclosed samples, even at
    // sunrise. The furthest corner of a slab can travel one cell.
    float reach=4+15*rake;
    float lean=side*.83;
    float facing=lean>=0 ? 1 : -1;
    float2 lateral=float2(-facing*stepUV.x,0);
    float2 above=float2(0,stepUV.y);
    half4 up=desertColumn(center+above);
    half4 left=desertColumn(center+lateral);
    half4 across=desertColumn(center+above+lateral);
    half shade=castDesert(here,local,lean,reach);
    shade=max(shade,castDesert(up,local+float2(0,24),lean,reach));
    shade=max(shade,castDesert(left,local+float2(facing*16,0),lean,reach));
    if(up.a>.5 && left.a>.5)
        shade=max(shade,castDesert(across,local+float2(facing*16,24),lean,reach));
    // The foot of a north-south wall runs through a cell. Casting only
    // from its southern pixel leaves a detached triangle per block. Sweep
    // the side from the first visible cap to the last visible toe, using
    // the same four disclosed samples. Stop at a break or a doorway.
    bool sideWall=round(left.g*255)==4;
    bool aboveWall=up.a>.5 && left.a>.5 && round(across.g*255)==4;
    if(sideWall || aboveWall)
    {
        float lateralDistance=facing>0 ? local.x : 16-local.x;
        float along=lateralDistance/max(.001,abs(lean));
        float nearEnd=sideWall ? 0 : local.y+1;
        float farEnd=aboveWall && sideWall ? reach : local.y+(aboveWall ? 14 : -10);
        float travel=max(nearEnd,along);
        if(travel<=min(reach,farEnd))
            shade=max(shade,.86h*(.98h-.33h*travel/reach));
    }
    // A continuous ridge has one shadow at the toe. The surface behind
    // it must not receive the same cast again on every interior row.
    int surfaceId=(int)round(255*here.g);
    if(surfaceId==4 || surfaceId==7 || surfaceId==8) shade=0;
    shade*=.35*(1+.49*rake+.37*rake*(1-night))*(1-.61*wet)*(1-.48*night);
    // Cool air runs over the lee, with long gaps of raw sun. The band
    // drifts past the floor instead of breathing in the actor's spotlight.
    float2 wind=_Wind.xy;
    float along=dot(p,wind);
    float crosswind=dot(p-float2(0,size.y),float2(-wind.y,wind.x));
    float phase=.025*(along-size.y*_Wind.y)+_DesertSun.w;
    float eddy=sin(.71*_Seconds-.39*phase-.017*crosswind);
    float front=1.93*_Seconds-phase+.58*eddy;
    half gust=smoothstep(-.55,1,sin(front+.42*sin(front)));
    float2 strata=float2(along-_Seconds*61,crosswind+eddy*3+_Air.w);
    half stream=tex2D(_Grain,strata*float2(.012,.085)/64).b;
    half grain=tex2D(_Grain,strata*float2(.028,.28)/64).r;
    // The real sheltered side of a visible rock interrupts the veil.
    half obstacle=here.g>0 || here.r>.56 ? 1 : 0;
    half lee=desertColumn(center-float2(sign(wind.x)*stepUV.x,0)).g>0 ? 1 : 0;
    half openAir=(1-obstacle)*(1-.82*lee);
    half dust=_DesertSun.z>.5 ? 0 : openAir*(1-wet)*(.014+.19*gust)
        *smoothstep(.48,.89,stream*.7+grain*.3)*(1-.81*night);
    half heat=(1-rake)*(1-night)*(1-wet)*openAir*.075*gust*smoothstep(.69,.97,grain);
    // Linear blending can lift a dark pincer to the same value as sand.
    // Feather only the airborne veil across a disclosed creature. Keep
    // the top and base of its tile continuous with the passing stream.
    if ((here.r>.05 && here.r<.15) || (here.r>.43 && here.r<.5))
    {
        float2 q=(local-float2(8,13))*float2(.104,.078);
        half behind=.085+.915*smoothstep(.63,1.45,dot(q,q));
        dust*=behind;
        heat*=behind;
    }
    half slip=step(.27,here.r)*step(here.r,.48);
    half skyGlow=night*(.011+.013*slip)*(.42+.58*stream);
    half edge=slip*night*.015;
    half fire=0;
    if(openToEmbers(here))
    {
        half glow=emberPool(here,local);
        float dir=local.x<8 ? 1 : -1;
        float2 nearUV=float2(-dir*stepUV.x,0);
        half4 closeSide=dir==facing ? left : desertColumn(center+nearUV);
        glow=max(glow,emberPool(closeSide,local+float2(16*dir,0)));
        if(local.y<7)
        {
            glow=max(glow,emberPool(up,local+float2(0,24)));
            if(openToEmbers(up) && openToEmbers(closeSide))
            {
                half4 corner=dir==facing ? across : desertColumn(center+nearUV+above);
                glow=max(glow,emberPool(corner,local+float2(16*dir,24)));
            }
        }
        fire=glow*(.095+.39*night);
    }
    half3 ice=half3(.004,.009,.043);
    half3 air=lerp(half3(.91,.62,.36),half3(.085,.155,.37),night);
    half3 silver=half3(.35,.48,.79);
    half opacity=skyGlow+shade+edge+fire+dust+heat;
    half3 rgb=(ice*shade+air*(dust+skyGlow)+silver*edge
        +half3(1,.86,.63)*heat+half3(1,.27,.052)*fire)/max(.001,opacity);
    return half4(rgb,min(.76,opacity));
}

half4 desert(float2 center,float2 uv,float2 size,half4 here)
{
    float2 p=float2(uv.x,1-uv.y)*size;
    float2 local=p-floor(p/float2(16,24))*float2(16,24);
    // The band between solid and brine is other open water. Only brine
    // carries the windward silver line.
    half4 light=half4(0,0,0,0);
    if(here.r>=.94) light=brineLight(center,p,local);
    else if(here.r<=.77) light=desertGround(center,p,size,here,local);
    return light;
}

// One or two pixel crests pass over the lowest visible part of a chair,
// lamppost or wader. The input comes from the submitted water bed, so
// darkness, oil, ice and remembered tiles cannot invent a wet silhouette.
half4 archiveRiver(float2 uv,float2 size,half4 here)
{
    float2 p=float2(uv.x,1-uv.y)*size;
    float2 local=p-floor(p/float2(16,24))*float2(16,24);
    half night=saturate(_ArchiveWater-1);
    half3 sea=lerp(half3(.04,.27,.32),half3(.026,.085,.165),night);
    half3 salt=lerp(half3(.64,.88,.77),half3(.20,.47,.54),night);
    int kind=(int)round(255*here.g);
    float time=_Seconds;
    float2 q=(p*float2(.12,.96)+float2(-1.22,.41)*time)/64;
    half wave=tex2D(_Grain,q).r;
    half crest=smoothstep(.79,.94,wave);
    if(kind!=4 && kind!=5 && kind!=7)
        return half4(salt,crest*.17);
    float dx=abs(local.x-8);
    half span=kind==4 ? 2.5 : kind==7 ? 6.5 : 5.5;
    float level=18.5+floor(saturate(.5+wave-.25)*1.28);
    float depth=local.y-level;
    half fill=step(0,depth)*step(dx,span)*step(local.y,22.55);
    half arc=(1-step(.51,abs(depth-floor(dx*.23))))*step(dx,7);
    half lower=(1-step(.51,abs(depth-3)))*step(dx,4)*step(.55,wave);
    half glint=max(arc*(.70+.3*wave),lower*.56);
    return half4(lerp(sea,salt,glint),max(.83*fill,.84*glint));
}
