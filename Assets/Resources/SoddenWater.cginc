// Only the approved ground/foreground material calls this include. A single
// renderer often submits both in the same cell. Never tint the visitor above it.
// On the first frame of a step, a moving tile can line up exactly with
// the square it just left. That cell now advertises the water behind the
// animal. Accept the native pool only, on either endpoint or the dusk page.
bool FenReceiver(float2 uv,float water)
{
    float2 extent=_MainTex_TexelSize.zw/float2(16,24);
    if (extent.y==1 && extent.x==_FenSaltFrames.z)
    {
        float frame=floor(uv.x*extent.x)-_FenSaltFrames.w;
        return water==3 && frame>=0 && frame<4;
    }
    if (extent.x!=_FenWetPage.x || (extent.y!=_FenWetPage.y && extent.y!=2*_FenWetPage.y)) return false;
    float2 tile=floor(uv*extent);
    if (tile.y>=_FenWetPage.y) tile.y-=_FenWetPage.y;
    float slot=tile.x+tile.y*extent.x;
    if (water==1) return slot>=_FenWetPage.z && slot<_FenWetPage.w;
    return water==3 && slot>=_FenSaltFrames.x && slot<_FenSaltFrames.y;
}

float4 FenAt(float2 cell)
{
    float4 mark=round(255*SAMPLE_TEXTURE2D(_FenBank,sampler_FenBank,(cell+.5)*_Plants_TexelSize.xy));
    // Only actual spans and their piles break the sky in the lower water.
    if (mark.a>2) mark.a=0;
    return mark;
}

float4 SoddenPlate(float2 p)
{
    return SAMPLE_TEXTURE2D(_FenWeather,sampler_FenWeather,(p+.5)/float2(1536,768));
}

half4 FenLit(Varyings i,half3 rgb,half alpha)
{
    SurfaceData2D s;
    InputData2D d;
    InitializeSurfaceData(rgb*i.color.rgb,alpha*i.color.a,half4(1,1,1,1),half3(0,0,1),s);
    InitializeInputData(i.uv,i.lightingUV,d);
    return CombinedShapeLightShared(s,d);
}

// Tone the reflected sky in display values first. The dark pool still has
// chroma between the clouds, even at the height of the day.
half3 ReflectedLight(half u,half shallow)
{
    half night=_FenSky.x, evening=_FenSky.y, rain=_FenOrigin.w;
    half twilight=4*night*(1-night);
    half amber=twilight*evening;
    half silver=twilight*(1-evening);
    half3 shadow=lerp(half3(.044,.149,.151),half3(.066,.202,.234),shallow);
    half3 bed=lerp(shadow,half3(.039,.082,.135),night);
    half3 head=lerp(half3(.24,.382,.405),half3(.12,.215,.302),night);
    half3 sun=lerp(half3(.74,.807,.72),half3(.54,.749,.81),night);
    bed=lerp(bed,half3(.076,.102,.153),amber);
    head=lerp(head,half3(.64,.34,.309),amber);
    sun=lerp(sun,half3(1,.854,.616),amber);
    head=lerp(head,half3(.42,.52,.578),silver);
    sun=lerp(sun,half3(.858,.889,.858),silver);
    head=lerp(head,half3(.18,.30,.341)*(1-.30*night),rain*.89);
    sun=lerp(sun,half3(.55,.65,.647)*(1-.18*night),rain*.93);
    half3 c=lerp(bed,head,saturate(1.93*u));
    return lerp(c,sun,saturate((u-.51)*2.07));
}

// A passing flight in the high clouds. One group crosses the 1,536-pixel
// plate in just over 51 seconds. It disappears into deeper shade and never
// draws over a post, landing, loot or body. The camera is not a time source.
half PassingWings(float2 world,float lift,float stroke,half wake)
{
    float t=_Seconds;
    float2 heading=floor(float2(438+30*t,377-13*sin(.13*(t-1)))+.5);
    float2 group=world+floor(_FenSky.zw*float2(-.71,.71)+.5)-heading;
    float2 period=float2(1536,768);
    group-=floor(group/period+.5)*period;
    if (abs(group.x)>76 || abs(group.y)>39) return 0;
    float2 p=group+float2(72,32)+floor(float2(1.15*lift+stroke,.58*lift+3*wake)+.5);
    if (any(p<0) || any(p>=float2(144,64))) return 0;
    float frame=floor(frac(t/12)*144);
    float index=fmod(frame,48);
    float2 uv=(p+float2(fmod(index,8)*144,floor(index/8)*64)+.5)/float2(1152,384);
    half3 shading=SAMPLE_TEXTURE2D(_FenFlight,sampler_FenFlight,uv).rgb;
    return (frame<48 ? shading.r : frame<96 ? shading.g : shading.b)*(1-.96*saturate(wake));
}

// A wet cell under a branch remembers its slice. Resolve the nearest
// root on that side of the water, then check the projected source again:
// wave displacement can move the sample into a different crown slice.
bool BoleColumn(float4 stamp)
{
    return (stamp.g>=1 && stamp.g<=12) || (stamp.b>=32 && fmod(stamp.b-32,6)>=3);
}

half3 ReturnBough(half3 c, float2 cell,float2 uv,float sway,half wake,float4 n)
{
    // The mask clamps at its edges. Never let the final row cast
    // an image of itself into its own cell.
    float rows=_Plants_TexelSize.w-1-cell.y;
    if (n.r!=2 || rows<1) return c;
    float reach=27.5-uv.y;
    float row=1;
    if (!BoleColumn(n))
    {
        if (reach>12 || rows<2) return c;
        n=FenAt(cell+float2(0,2));
        if (n.r!=2 || !BoleColumn(n)) return c;
        row=2;
        reach+=24;
    }

    float v=n.g-1;
    float column=1;
    if (v<0 || v>=12)
    {
        // An empty lower side slice locates the visible root. A break
        // in the water or loss of sight on either side stops the echo.
        v=floor((n.b-32)/6);
        column=n.b-32-6*v-3;
        float4 root=FenAt(cell+float2(1-column,row));
        if (root.r!=2 || root.g!=v+1) return c;
    }
    float depth=reach*1.33;
    float strength=smoothstep(.8,18,reach);
    float2 q=float2(16*column+uv.x+sway*strength+5*wake,3+depth+sway*.9);
    if (q.y>=48 || q.x<0 || q.x>=48) return c;
    if (q.y>=24)
    {
        float part=floor(q.x/16);
        float2 source=cell+float2(part-column,row+1);
        if (rows<=row || source.x<0 || source.x>=_Plants_TexelSize.z) return c;
        float4 crown=FenAt(source);
        bool slice=crown.r==2 && crown.b==32+6*v+part;
        bool bank=part==1 && crown.r==0 && crown.b==1;
        if (!slice && !bank) return c;
    }
    half4 echo=SAMPLE_TEXTURE2D(_FenSnags,sampler_FenSnags,
                                 (floor(q)+float2(48*v+.5,.5))/float2(576,48));
    half3 ink=half3(.024,.057,.078)+echo.rgb*.135;
    return lerp(c,ink,echo.a*(1-.37*strength)*(1-smoothstep(32,46,depth))*(1-.85*saturate(wake)));
}

// Boughs part locally for the viewer. Keep a contact ring behind
// the bark in that opening as well. Use the occupied slice and the
// same wind deformation as the actual front branch.
bool OverhangingWood(float slice,float2 pixel,float2 local)
{
    float bole=floor(slice/6);
    float part=slice-6*bole;
    float row=part<3 ? 1 : 0;
    float flex=1.18*smoothstep(12,40,floor(local.y)+24*row);
    float margin=min(local.x,16-local.x);
    float shift=clamp(Bend(pixel,6+row,flex)*flex,-1.65,1.65)*smoothstep(0,2.25,margin);
    float u=local.x-clamp(shift,-.92*margin,.92*margin);
    float2 texel=float2(48*bole+16*fmod(part,3)+floor(u),24*row+floor(local.y));
    return SAMPLE_TEXTURE2D(_FenSnags,sampler_FenSnags,(texel+.5)/float2(576,48)).a>.5;
}

// Draw in the receiving water only. Limit the projection to one row
// and, at a diagonal corner, require both side cells to carry this water.
half3 WaterFigure(half3 c, float2 p, float2 cell, float water, float lift, float stroke, float ring)
{
    float2 d=p+.5-_FenPlane.xy;
    float depth=-d.y;
    if (water!=_FenPlane.z || depth<0 || depth>22 || abs(d.x)>14) return c;
    float2 boot=floor(_FenPlane.xy/float2(16,24));
    if (all(boot!=cell) &&
        (FenAt(float2(boot.x,cell.y)).r!=water || FenAt(float2(cell.x,boot.y)).r!=water)) return c;
    float spread=smoothstep(1,14,depth);
    float ripple=lift+.8*stroke;
    float2 refraction=float2(d.x+floor(.5+spread*(1.53*ripple+3.2*ring)),
                            1.32*depth+spread*(.93*ripple+1.9*ring));
    float opacity=.72-.32*spread;
    float3 ray=float3(refraction,1);
    float2 texel=floor(float2(dot(_FenAcross.xyz,ray),dot(_FenUp.xyz,ray)));
    if (any(texel<0) || any(texel>=_FenRect.zw)) return c;
    float2 uv=(_FenRect.xy+texel+.5)*float2(_FenAcross.w,_FenUp.w);
    half4 ink=SAMPLE_TEXTURE2D(_FenWalker,sampler_FenSnags,uv);
    half3 stain=half3(.026,.062,.074)+sqrt(max(0,ink.rgb))*half3(.59,.57,.46);
    return lerp(c,stain,ink.a*opacity*_FenPlane.w*(1-saturate(1.55*abs(ring))));
}

// Interrupted highlights on moving capillary waves. Long, broken strokes
// cross the boundary of a reflected cloud, not individual asset rectangles.
half Crease(float2 p,float time,float wind)
{
    float2 st=(p+float2(-.52*time,.86*time))/float2(79,12);
    st.x+=.624*floor(st.y);
    float2 a=frac(floor(st)*float2(.697,.381)+floor(st).yx*float2(.133,.71));
    float2 b=(frac(st)-.5)*float2(79,12);
    float q=b.x-(a.y-.5)*31;
    float v=floor(b.y+(a.x-.5)*6+.35*sin(time*1.7+a.x*25+.095*q));
    float lamp=sin(time*1.47+a.x*20+a.y*11);
    float length=(7+18*a.x)*(1+.45*wind);
    float arc=q/length;
    float f=smoothstep(.04,.81,lamp+wind*.12);
    if (abs(arc)>1 || (q>1 && q<3 && a.y<.49)) return 0;
    return f*(v==0 ? .67 : (v==-1 ? -.33 : (v==2 && abs(arc+.35)<.37 ? .28 : 0)));
}

// Only the joint between two disclosed materials can carry the torn
// edge. Neither an unknown square nor a deck is a patch of bank.
bool FenJoin(float4 side,bool wet)
{
    if (wet) return side.r==0 && side.b==1 && side.g<17 && side.a==0;
    return side.r==1 || side.r==2;
}

// Both sides sample the same contact, in native pixels. Depth goes
// from dry (-8) to submerged (7). The next square continues the same
// long strip where this one ends, including across adjacent chunks.
float Shore(float2 p,float2 q,float4 n,float4 e,float4 s,float4 w,float4 diagonal,bool wet)
{
    float2 span=min(q,float2(16,24)-q);
    bool across=FenJoin(q.x<8 ? w : e,wet);
    bool along=FenJoin(q.y<12 ? s : n,wet);
    if (!across && !along)
        return length(span)<3.8 && FenJoin(diagonal,wet) ? 2 : 0;
    bool flat=along && (!across || span.y<span.x);
    float dist=flat ? span.y : span.x;
    if (across && along) dist-=.54*max(0,11-span.x-span.y);
    float depth=floor(wet ? dist : -dist);
    if (depth<-8 || depth>=8) return 0;
    float2 origin=p-floor(q);
    float row=flat ? origin.y/24 + step(12,q.y) : origin.x/16 + step(8,q.x);
    float aspect=flat ? ((q.y>=12)==wet ? 0 : 1) : ((q.x<8)==wet ? 2 : 3);
    float lane=row-6*floor(row/6);
    float x=flat ? p.x : p.y;
    float2 coord=float2(x+row*79,(aspect*6+lane)*16+8+depth);
    // Two stationary strips share a channel with the moving flock.
    // RGB and the lookup into the sky remain independent.
    return fmod(round(255*SAMPLE_TEXTURE2D(_FenFlight,sampler_FenFlight,(coord+.5)/float2(1152,384)).a),32);
}

// Pigment, not a new layer. The undercut is usually dark. Fibres hang
// into the far bank's reflection, while short tufts break the near one.
half3 BankInk(half3 original,float pen,half shallow)
{
    if (pen<=2) return pen==1 ? half3(.034,.065,.063) : half3(.066,.105,.119);
    if (pen<=7)
    {
        half clay=pen==7 ? .38 : (pen-3)*.33;
        half3 peat=lerp(half3(.106,.079,.062),half3(.585,.317,.148),clay);
        return lerp(peat,half3(.081,.134,.113)+half3(.234,.267,.153)*clay,shallow);
    }
    if (pen<=14)
    {
        half green=pen<12 ? (pen-8)*.30 : (pen-12)*.27+.26;
        half3 root=lerp(half3(.103,.132,.071),half3(.473,.535,.183),green);
        return pen==14 ? half3(.625,.572,.246) : root;
    }
    if (pen<=16) return lerp(original,half3(.423,.573,.512),pen==15 ? .86 : .34);
    return pen==17 ? half3(.294,.304,.123) : half3(.115,.185,.154);
}

// Removed turves and the short scrape of a loaded basket. One strip
// follows a standing cut. The opposite side of an exposed pool has only
// the loose chips. Use the disclosed surface in this render, never a plan.
half3 CutSoil(half3 base,float2 coord)
{
    float pen=floor(round(255*SAMPLE_TEXTURE2D(_FenFlight,sampler_FenFlight,
        (coord+.5)/float2(1152,384)).a)/32);
    if(pen<1) return base;
    half3 earth=pen==1 ? half3(.298,.263,.161) : pen==2 ? half3(.263,.204,.153) :
        pen==3 ? half3(.153,.118,.106) : pen==4 ? half3(.361,.212,.149) :
        pen==5 ? half3(.514,.278,.173) : pen==6 ? half3(.675,.435,.212) : half3(.769,.608,.357);
    return lerp(base,earth,pen>3 ? .92 : .72);
}

half3 WorkedEdge(half3 c,float2 cell,float2 p,float2 q,float4 n,float4 e,float4 s,float4 w)
{
    // One tight apron on either side of the real loading end. A scraper
    // cannot reach around a blind corner or across a missing stringer.
    float2 corner=float2(q.x<8 ? -1 : 1,q.y<12 ? -1 : 1);
    float2 board=float2(0,0);
    if(e.g==18 || w.g==18) board.x=e.g==18 ? 1 : -1;
    else if(n.g==18 || s.g==18) board.y=n.g==18 ? 1 : -1;
    else if (FenAt(cell+corner).g==18) board=corner;
    float2 coord=float2(0,0);
    bool end=any(board!=0);
    if (end)
    {
        float x=(p.x-floor(q.x))/16+board.x;
        float column=x-24*floor(x/24);
        coord=float2(48*column+16,312)+floor(q)-board*float2(16,24);
    }
    else
    {
        bool face=s.g==17;
        float row=(p.y-floor(q.y))/24;
        float span=face ? 8 : 4;
        float lane=row-span*floor(row/span);
        coord=float2(p.x+row*103,lane*24+(face ? floor(q.y) : 215-floor(q.y)));
    }
    return end || s.g==17 || n.r==1 ? CutSoil(c,coord) : c;
}

half3 FenTurfColor(float4 moss,out half3 moss2)
{
    float tone=floor(10*saturate(.15+.72*moss.b+.16*(moss.a-.5)+.046*(moss.g-.5)))*.1;
    half3 shade=half3(.173,.175,.136);
    half3 moss1=half3(.267,.327,.174);
    moss2=half3(.485,.529,.278);
    if (_FenOrigin.z==1 || _FenOrigin.z==4)
    {
        shade=half3(.105,.167,.154);
        moss1=half3(.217,.321,.174);
        moss2=half3(.405,.506,.247);
    }
    if (_FenOrigin.z==5)
    {
        shade=half3(.222,.144,.118);
        moss1=half3(.322,.318,.152);
        moss2=half3(.525,.555,.261);
    }
    if (_FenOrigin.z==6)
    {
        shade=half3(.119,.143,.115);
        moss1=half3(.246,.318,.192);
        moss2=half3(.478,.520,.281);
    }
    half3 c=lerp(shade,moss1,saturate(2*tone));
    c=lerp(c,moss2,saturate((tone-.5)*2));
    return c;
}

half3 FenGrassLight(half3 c,float night,float rain)
{
    float copper=4*night*(1-night)*_FenSky.y;
    c=lerp(c,c*half3(.45,.75,.93)+half3(.009,.04,.104),night);
    c*=lerp(half3(1,1,1),half3(1.43,1.045,.91),copper);
    c*=lerp(half3(1,1,1),half3(.83,.92,1.047),rain);
    return c;
}

half4 SoddenGrass(Varyings i,float2 cell,float2 local,float4 mark)
{
    float2 p=floor(i.pixel)+_FenOrigin.xy;
    // The 5-bit root field leaves three bits for a cut or laid stem.
    // No extra texture, material, per-square decoration or drawing pass.
    float4 moss=SoddenPlate(p);
    float rootByte=round(moss.a*255);
    moss.a=floor(rootByte/8)/31;
    float bladeID=fmod(rootByte,8);
    float4 north=FenAt(cell+float2(0,1));
    float4 south=FenAt(cell-float2(0,1));
    float4 east=FenAt(cell+float2(1,0));
    float4 west=FenAt(cell-float2(1,0));
    float2 q=floor(local)+.5;
    float d=min(min(FenJoin(north,false) ? 24-q.y : 32,FenJoin(south,false) ? q.y : 32),
                min(FenJoin(east,false) ? 16-q.x : 32,FenJoin(west,false) ? q.x : 32));
    float fringe=d+3*(moss.a-.49)+2.8*(moss.b-.5);
    float night=_FenSky.x, rain=_FenOrigin.w;
    half3 moss2;
    half3 c=FenTurfColor(moss,moss2);
    // Damp turf beside brine sits level with the liquid. The undercut
    // of the deep mire would put a second wall around a narrow pool.
    if (mark.b==1 && mark.g==0 && mark.a==0 && (east.r==3 || west.r==3 || north.r==3 || south.r==3))
    {
        // Stop the damp stain before a dry corner. A narrow channel
        // rounds back inside its own cell before the tile boundary.
        float x=min(east.r==3 ? 16-q.x : 32,west.r==3 ? q.x : 32);
        float y=min(north.r==3 ? 24-q.y : 32,south.r==3 ? q.y : 32);
        float taper=x<y ? min(q.y,24-q.y) : min(q.x,16-q.x);
        float wet=min(x,y)+6*(moss.a-.49)+6*(moss.g-.5);
        float stain=smoothstep(.5,5.5,taper)*(1-smoothstep(0,3.8,wet));
        c=lerp(c,half3(.074,.136,.111)+.035*moss.b,.61*stain);
    }
    // Look across the boundaries of a stand. A group has one damp skirt
    // with torn margins, rather than a new dark rectangle at every root.
    if (mark.g==16 || north.g==16 || south.g==16 || west.g==16 || east.g==16)
    {
        float edge=min(min(north.g==16?40:24-q.y,south.g==16?40:q.y),
                       min(east.g==16?40:16-q.x,west.g==16?40:q.x));
        float reach=min(min(north.g==16?24-q.y:40,south.g==16?q.y:40),
                        min(east.g==16?16-q.x:40,west.g==16?q.x:40));
        float field=(mark.g==16?edge:-reach)+10*(moss.a-.54)+4*(moss.g-.45);
        float root=smoothstep(-6,8,field);
        c=lerp(c,half3(.098,.186,.157)+.066*moss.b,root*.83);
        if(field>0 && moss.a>.57 && moss.g>.54) c=lerp(c,half3(.36,.401,.163),.64);
    }
    // Dry chaff in groups. The short stems have already been bent or
    // shorn. Taller living grass takes the real wind and foot pressure below.
    if (bladeID>0 && mark.g<17 && d>1.5)
    {
        half3 straw=bladeID<2 ? c*.63 :
                     bladeID<3 ? half3(.126,.166,.117) :
                     bladeID<4 ? half3(.315,.207,.147) :
                     bladeID<5 ? half3(.257,.332,.141) :
                     bladeID<6 ? half3(.544,.595,.268) :
                     bladeID<7 ? half3(.60,.434,.216) : half3(.843,.667,.358);
        float presence=.57+.27*smoothstep(.24,.75,moss.b);
        if (bladeID>=5) presence=.88;
        c=lerp(c,straw,presence*(mark.g==16 ? .41 : 1));
    }
    if (_FenOrigin.z==5 && mark.g==0 && mark.b==1)
        c=WorkedEdge(c,cell,p,q,north,east,south,west);
    if (mark.g>=17) c*=.88;
    if (mark.g==18) c=lerp(c,half3(.458,.344,.212),.51);
    if (north.g>=17 && north.g<=18)
        c*=.65+.35*smoothstep(.5,11,24-q.y+moss.g*2);
    float pen=0;
    if (_FenOrigin.z!=5 && mark.b==1 && mark.g<17 && mark.a==0 &&
        (d<8 || all(min(q,float2(16,24)-q)<4)))
    {
        float2 corner=float2(q.x<8 ? -1 : 1,q.y<12 ? -1 : 1);
        pen=Shore(p,q,north,east,south,west,FenAt(cell+corner),false);
    }
    if (pen>0) c=BankInk(c,pen,_FenOrigin.z==1);
    else if (fringe<6)
    {
        if (fringe<.93) c=half3(.098,.115,.086);
        else if (fringe<2.9) c=lerp(half3(.155,.143,.102),half3(.237,.256,.134),moss.b);
        else if (moss.a>.54) c=lerp(c,moss2,.76);
    }
    c=FenGrassLight(c,night,rain);
    // Keep the pointed blades the original wind and foot shader has bent.
    float2 ratio=_MainTex_TexelSize.zw*_Blades_TexelSize.xy;
    half tip=SAMPLE_TEXTURE2D(_Blades,sampler_Blades,i.uv*ratio).r;
    // Tag 1 in the R8 heights reserves an opaque clay pixel on an
    // occupied bed. It lies below all bent blades (85+).
    bool mineral=tip>0 && tip<.01;
    if (!mineral && tip>0 && (moss.b>.29 || d<9))
    {
        half3 blade=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
        half luminance=saturate(dot(blade,half3(.52,1.22,.26)));
        c*=.63+.94*luminance+.33*tip;
        if (tip>.55 && moss.b>.63) c+=half3(.127,.131,.039)*(1-.56*night);
    }
    // Give the native bed and the surrounding turf one lighting path.
    half3 tint=c*c;
    if (mineral)
        tint=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
    else if (mark.b>=3)
    {
        // Worn ground round an actual post or fire keeps its authored marks.
        float2 h=float2(fmod(mark.b,3)*16+q.x,floor((mark.b-3)/3)*24+24-q.y);
        h-=float2(23,20);
        h.x+=h.y*.33;
        float wear=1-smoothstep(296,519,dot(h,h*float2(1,3)));
        tint=lerp(tint,SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb,wear);
    }
    return FenLit(i,tint,1);
}

// A wind line opens, drifts a few pixels and breaks up before the next
// one catches light. Space them in world rows, across cell boundaries.
half SaltFlash(float2 p,half gust)
{
    float row=floor(p.y/10);
    float seed=frac(row*.6543+.117);
    float h=p.y-row*10-floor(2+6*seed);
    if (h>1 || h< -2) return 0;
    float flow=_Seconds*(.27+.13*seed)+row*.8193;
    float age=frac(flow);
    float pulse=smoothstep(.03,.35,age)*(1-smoothstep(.63,.96,age));
    float travel=floor((age-.5)*(2+6*_Wind.z)*_Wind.x+.5);
    float spacing=15+floor(4*seed);
    float x=floor(frac((p.x+row*17.92-travel+floor(flow)*7)/spacing)*spacing);
    float tip=floor(2+3*pulse);
    half spark=h==0 && x<tip ? .8 :
               h==-2 && x>=1 && x<4 ? .31 :
               h==1 && x==tip+1 ? .57 : 0;
    return spark*pulse*(.81+.28*gust);
}

// The end of a salt run rounds back into grass. Only disclosed neighbors
// of equal supply join. A few low blades hang over a wet, broken west lip.
half3 FenSalt(float2 p,float4 bed,float left,float right,float up,float down,
              float4 west,half3 sky,half light,half stroke,half gust,half foot)
{
    float x=floor(p.x*.5)*2, y=floor(p.y*.5)*2;
    float bend=sin(y*.196+.061*x)+.48*sin(y*.43+x*.033);
    float bow=-1.52*bend;
    float reach=1.53-.74*sin(y*.547+x*.056);
    float bar=sin(p.x*.44+y*.056)+.65*sin(x*.86);
    float chip=floor((bed.b-.5)*3+(bed.a-.5)*3+(bed.g-.5)*2+.5);
    float side=min(left-reach+bow,right-reach-bow);
    float end=min(up+bar,down-bar)-1.12;
    float depth=min(min(side,end),(side+end)*.78-3.68)+.62*chip;
    float grain=bed.g+.68*bed.b+.28*bed.a;
    float crust=sin(.28*y+.19*x)+.68*sin(.58*y-.47*x)+.53*(grain-.98);
    half night=_FenSky.x,rain=_FenOrigin.w;
    half edge=saturate(1.28-.35*depth);
    half3 cold=lerp(half3(.053,.195,.284),half3(.31,.58,.61),
        saturate(.33+.45*edge+stroke*.24+.43*(bed.b-.44)+.28*light));
    half3 pool=lerp(cold,min(sky,half3(.54,.72,.8)),.16+.21*step(.3,light));
    half flash=SaltFlash(p,gust);
    half wrinkle=Wavelets(p-_FenOrigin.xy,float2(39,11),3.4,rain);
    pool+=(half3(.49,.55,.52)*flash+half3(.27,.39,.39)*wrinkle)*smoothstep(.04,2,depth);
    pool=lerp(pool,half3(.119,.272,.255)+grain*.045,.66*saturate(1.57-depth));
    half3 tips;
    half3 soil=FenTurfColor(bed,tips);
    if (depth<0) pool=lerp(half3(.076,.157,.131)+.038*grain,soil,saturate(.04-.60*depth));

    // Flat, angular islands of mineral. No rails between them.
    float ridge=crust+.5*sin(.25*x+.17*y);
    if(ridge>.51 && depth>-1.22 && depth<.51+1.32*(ridge-.51))
    {
        pool=grain>.95?half3(.624,.684,.569):half3(.382,.516,.478);
        if(depth<-.47) pool*=.71;
        if(ridge>1 && grain>1.11 && depth>-.02) pool=half3(.899,.854,.719);
    }
    else if(depth<1 && depth>-.2 && grain>.79 && crust>-.28)
        pool=lerp(pool,half3(.4,.584,.542),.65);

    if (left<6 && FenJoin(west,true))
    {
        float root=left-reach+bow;
        if (root<1.3 && crust<.55)
            pool*=.63+.37*saturate(abs(root-.28));
        float v=floor(frac((p.y+floor(p.x/16)*7.0+.5)/29)*29);
        float u=floor(left);
        if ((v==1+u && u<5) || (v==18-u && u<3) || (v==2 && u<3))
            pool=half3(.064,.106,.082);
        if ((v==2+u && u<4) || (v==19-u && u<3))
            pool=u<1 ? soil : tips*.86;
    }
    pool*=lerp(half3(1,1,1),half3(.62,.81,.98),night);
    pool*=lerp(half3(1,1,1),half3(.83,.94,1.025),rain);
    // An indentation can leave several pixels of exposed ground on
    // the inside of this tile. Give it the light of the adjacent bank.
    pool=lerp(pool,FenGrassLight(soil,night,rain),smoothstep(1.2,3.1,-depth));
    return lerp(pool,half3(.812,.94,.94),saturate(foot*.72)*smoothstep(-1,1,depth));
}

half4 SoddenWater(Varyings i,float2 cell,float2 local,float4 mark)
{
    float2 p=floor(i.pixel);
    float2 global=p+_FenOrigin.xy;
    float2 uv=floor(local)+.5;
    float2 drift=_FenSky.zw;
    float night=_FenSky.x, rain=_FenOrigin.w;
    float foot=Footprints(p+.5);
    bool bark=false;
    if (mark.b>=32 && (foot!=0 || _FenPlane.z>0 && all(abs(p-_FenPlane.xy)<24)))
    {
        bark=OverhangingWood(mark.b-32,i.pixel,local);
        if (bark) foot=0;
    }
    float phase,across,eddy;
    float gust=Gust(p,_Seconds,phase,across,eddy);
    float stroke=SoddenPlate(global+floor(float2(-drift.x*1.8,drift.y*.52))).g-.5;
    float roll=sin(.38*p.y+.031*p.x-1.34*_Seconds+eddy+.6*sin(phase+.076*across));
    float lift=(_Wind.z+.57*gust)*(.83*roll+1.3*stroke);
    // A drifting sky and a ripple are different movements. The wind advances
    // the whole bank. A pushing foot buckles just a few reflected rows.
    float2 bend=float2(2.1*lift+6*stroke,lift*(1.5+rain)+foot*7.5);
    float2 displacement=floor(bend+float2(-drift.x,drift.y)*.71+.5);
    // Cracks of open water split the bright outline. Small groups of
    // horizontal pixels do more to suggest a surface than white noise.
    float streak=SoddenPlate(float2(global.x*.48,global.y*2)+floor(drift*.26)).g;
    if (streak>.74) displacement+=float2(0,floor(10*streak+6*sin(roll)));
    // The day values and the darker gaps behind them occupy one byte.
    // Decode the original levels so the new night leaves noon unchanged.
    float rank=floor(round(255*SoddenPlate(global+displacement).r)/16);
    half light=round((3*rank+step(6.5,rank))*6.375)/255;
    if (streak>.78 && light>.48) light*=.49;
    light=saturate((light-.124)*1.13);
    half shallow=mark.r==2;
    half3 c=ReflectedLight(light,shallow);
    float4 n=FenAt(cell+float2(0,1)),s=FenAt(cell-float2(0,1));
    float4 e=FenAt(cell+float2(1,0)),w=FenAt(cell-float2(1,0));
    float up=n.r==mark.r ? 48 : 24-uv.y;
    float down=s.r==mark.r ? 48 : uv.y;
    float left=w.r==mark.r ? 48 : uv.x;
    float right=e.r==mark.r ? 48 : 16-uv.x;
    float d=min(min(up,down),min(left,right));
    float4 bed=SoddenPlate(global);
    bed.a=floor(round(bed.a*255)/8)/31;
    float acrossBank=min(left,right);
    float alongBank=min(up,down);
    float pocket=1-smoothstep(0,15,acrossBank+alongBank);
    float fringe=d+3*(bed.a-.5)+3*(bed.b-.5)-2*pocket;
    // Let a strip of black, reflected turf continue past each projecting
    // corner. Follow the four disclosed diagonals as well as the banks.
    float2 toCorner=float2(uv.x<8 ? -1 : 1,uv.y<12 ? -1 : 1);
    float bevel=length(min(uv,float2(16,24)-uv));
    float4 diagonal=FenAt(cell+toCorner);
    if (diagonal.r!=mark.r)
        fringe=min(fringe,bevel+3*(bed.a-.5)+2);
    if (mark.r==3)
        c=FenSalt(global,bed,left,right,up,down,w,c,light,stroke,gust,foot);
    else
    {
        // The cloud front travels. The distant sky behind it stays still.
        // A wave can divide a point into a couple of horizontal fragments,
        // then restore it. Dissolve at any bank, footfall, deep cloud or rain.
        float clear=smoothstep(.67,1,night)*(1-rain)*(1-smoothstep(.12,.39,light));
        if (clear>0 && fringe>6)
        {
            float2 refract=floor(float2(1.7*lift+1.54*stroke,foot*4)+.5);
            float star=fmod(round(255*SoddenPlate(global+refract).r),16)/15;
            half3 silver=lerp(half3(.33,.511,.771),half3(.843,.971,.951),smoothstep(.21,.88,star));
            c+=silver*star*clear*smoothstep(6,18,fringe)*(1-.93*saturate(foot));
        }
        float glass=4*(1-night)*night*(1-rain);
        if (glass>0 && fringe>5 && light>.08)
        {
            half ink=PassingWings(global,lift,stroke,foot);
            c=lerp(c,half3(.036,.062,.094),.88*glass*ink*smoothstep(5,24,fringe)*smoothstep(.08,.41,light));
        }
        half3 steep=lerp(half3(.072,.115,.117),half3(.080,.223,.223),shallow);
        steep=lerp(steep,half3(.042,.103,.139),night);
        c=lerp(steep,c,smoothstep(1.3,19,fringe));
        float wrinkle=Crease(global,_Seconds,rain);
        if (shallow>0)
            c=ReturnBough(c,cell,uv,floor(lift*2.2+stroke*3+.5),foot,n);
        if (mark.a>0) c=lerp(c,half3(.038,.070,.094),.74);
        if (n.a>0)
        {
            float r=(24-uv.y)+3*lift;
            c*=.46+.54*smoothstep(-1,20,r);
            if (n.a==2 && r<18 && abs(uv.x-(4+round(lift*1.46)))<2.74)
                c=lerp(c,half3(.038,.057,.073),.86*(1-smoothstep(6,18,r)));
        }
        if (mark.g>=1 && mark.g<=12 && uv.y<7)
        {
            float track=abs(uv.x-8+stroke*2);
            if (uv.y<3 && track<7) c*=.60;
            if (uv.y<1 && track<5 && track>1)
                c=lerp(c,half3(.52,.77,.67),.58*(1-.5*night));
        }
        if (n.g==16 || n.g==17)
            c*=.38+.62*smoothstep(3,18,24-uv.y+stroke*4+bed.a*4);
        if (_FenPlane.z>0 && !bark)
            c=WaterFigure(c,p,cell,mark.r,lift,stroke,foot);
        c+=half3(.45,.49,.44)*wrinkle*smoothstep(.5,10,fringe);
        // Almost still, with an occasional paired stroke, darkest just behind
        // the crest. The wake carries the hue of the sky across the cloud edge.
        half wave=Wavelets(p,float2(46,17),4.8,rain)*(.55+.32*rain+.19*gust);
        c+=half3(.25,.295,.30)*(wave+min(.082,stroke*.18))*smoothstep(.7,6,fringe);
        c*=1-.30*(1-smoothstep(0,12,up+bed.a*3));
        if (fringe<15)
        {
            // An exposed tea stain on live bog mire, cool sediment in permanent
            // floodwater. Flecks of duckweed collect in the lee, away from open sky.
            half3 stain=lerp(half3(.42,.254,.129),half3(.218,.436,.409),shallow);
            float clot=bed.a+.49*bed.b+stroke*.11;
            float skin=clot-.069*d+.12*pocket;
            // Open water right up to a planted foot. A narrow floating
            // necklace breaks in the troughs. Leave each toe on the wet side.
            float tooth=bed.g+.16*roll;
            if (shallow==0 && d<8 && tooth>.55 && d>2.5)
                c+=half3(.083,.102,.097)*(1-smoothstep(3,8,d));
            float pen=0;
            if (_FenOrigin.z!=5 && mark.a==0 && mark.g==0)
                pen=Shore(global,uv,n,e,s,w,diagonal,true);
            if (pen>0)
            {
                half overcast=(1-.52*night)*(1-.14*rain);
                c=BankInk(c,pen,shallow)*overcast;
            }
            else if (fringe<.55 && d<2) c=half3(.034,.058,.074);
            else if (shallow>0 && fringe<3.4 && bed.g>.29)
                c=stain*(.67+.30*bed.a)*(1-.53*night);
            else if (shallow==0 && skin>.55 && d<5 && (tooth>.27 || d<1))
            {
                // Rusted, torn edges of a soft clot. No straight line of gold
                // that could be read as a plank or as the edge of a platform.
                c=lerp(half3(.148,.073,.085),stain,step(.65,skin)*.95);
                if (skin>.78 && bed.g>.57) c=half3(.765,.407,.213);
                if (skin>1.11) c=half3(.18,.123,.090);
                c*=1-.40*night;
            }
            else if (shallow>0 && skin>.60 && bed.g>.38)
                c=lerp(half3(.198,.286,.111),half3(.568,.622,.233),step(.83,skin))*(1-.45*night);
        }
        c*=1+min(0,foot)*1.3;
        c=lerp(c,half3(.86,.94,.875),saturate(foot*.81));
    }
    return FenLit(i,c*c,1);
}
