// Light across stretched goat felt. Disclosed sources share the same
// 80 x 25 point map as the weather. Red admits a covered interior, green
// describes a visible caster, alpha continues to admit the sky alone.
float _ShelterLighting;
float4 _FireAndLamp, _OtherFire;

half campCast(float2 p,float2 size,float t)
{
    if(any(p<0) || any(p>=size))return 0;
    float2 uv=p/size;
    half4 sampleAt=tex2D(_MainTex,float2(uv.x,1-uv.y));
    int kind=(int)round(255*sampleAt.g);
    if(kind==0 || max(sampleAt.a,sampleAt.r)<.5)return 0;
    float2 f=frac(p/float2(16,24))*float2(16,24);
    float dx=abs(f.x-8);
    if(kind==9 || kind==10)
    {
        half halfWidth=t>.51?(kind==9?6:4):1.5;
        return (1-smoothstep(halfWidth,halfWidth+1.2,dx))*step(abs(f.y-20),3.8);
    }
    if(kind==8)return 1-smoothstep(7,8.5,dx);
    if(kind==2)return (1-smoothstep(4.1,6.3,abs(f.y-18)))*step(t,.92+.09*step(dx,3));
    if(kind==3)return 1-smoothstep(5.1,6.7,dx);
    if(kind==4)return (1-smoothstep(1.5,3,abs(f.x-4)))*step(abs(f.y-19),4);
    // The body owns its shadow. The logical destination must not cast
    // another at the far end of an unfinished step.
    if(kind==5)return 0;
    return (1-smoothstep(5.1,8.4,dx+.37*abs(f.y-17)))*step(t,kind==6?.71:.36);
}

half4 shadeCamp(float2 uv,half4 here)
{
    clip(max(here.a,here.r)-.5);
    float2 size=_MainTex_TexelSize.zw*float2(16,24);
    float2 p=floor(float2(uv.x,1-uv.y)*size)+.5;
    int kind=(int)round(255*here.g);
    half inside=step(.5,here.r);
    half wet=_OpenLight.z;
    half night=_OpenLight.w;
    half eclipse=_DesertSun.x;
    half side=_DesertSun.y;
    half3 light=openLight(p,_OpenLight,eclipse,side,0,0);
    // Low sun extends the projecting corners of the visible cloth.
    // The last fraction of the penumbra carries less color.
    bool post=_ShelterLighting>2.5;
    bool mineral=_ShelterLighting>1.5;
    float2 drift=float2(7+side*(11+11*eclipse),9+eclipse*8);
    if(post)
        drift=float2(10+side*(12+14*eclipse),12+eclipse*8);
    else if(mineral)drift*=1.19;
    half nearSet=max(campCast(p-.20*drift,size,.20),campCast(p-.43*drift,size,.43));
    half farSet=max(.91*campCast(p-.67*drift,size,.67),.76*campCast(p-.91*drift,size,.91));
    half shade=max(nearSet,farSet);
    // Long masonry corners should end in a diagonal. Intermediate samples
    // only along a projected edge, with the same disclosed caster test.
    if(post && kind!=8 && shade<.98 && night<.87)
    {
        half nearEdge=max(campCast(p-.105*drift,size,.105),campCast(p-.32*drift,size,.32));
        half farEdge=max(.95*campCast(p-.55*drift,size,.55),.83*campCast(p-.79*drift,size,.79));
        shade=max(shade,max(nearEdge,farEdge));
    }
    half air=(1-night*.61)*(1-.62*wet);
    float2 within=frac(p/float2(16,24))*float2(16,24);
    if(kind==8)
    {
        // The calcified upper arris scatters sun onto the face. A
        // neighboring block cannot lay a full shadow over its top.
        shade*=.14;
        light+=half3(.095,.074,.051)*(1-smoothstep(1,9,within.y))*air;
    }
    else if(kind==2 || kind==3)
    {
        shade*=.24;
        light+=half3(.2,.135,.084)*(1-smoothstep(2,11,within.y))*air;
    }
    else if(kind==5 || kind==6)
    {
        shade*=.52;
        light=lerp(light,1,.21);
    }
    // Warm threads catch narrow bars of sun under the veil. The bars
    // belong to the world, so a pan of the camera cannot shift them.
    if(post && inside>.5)
    {
        // Warm reflected clay, plum beyond the lintel. A broad shaft of
        // light shows the dry weave in the counting room.
        float q=p.x-p.y*(.2+side*.29);
        float seam=abs(frac(q/167)*167-72);
        half beam=1-smoothstep(8,25,seam);
        half3 clay=lerp(half3(.84,.75,.91),half3(1.03,.96,1.08),night);
        light=lerp(light,1,.36)*clay+half3(.24,.185,.12)*beam*air;
        if(kind==5)light=lerp(light,1,.49);
    }
    else if(inside>.5 && mineral)
    {
        // Porcelain bounce and one thin bar at the face of a window.
        float q=p.x-p.y*(.15+side*.17);
        float seam=abs(frac(q/92)*92-46);
        half3 salt=lerp(half3(.66,.82,.95),half3(.92,.97,1.04),night);
        light=lerp(light,1,.39)*salt+half3(.20,.16,.12)*(1-smoothstep(2,9,seam))*air;
        if(kind==5)light=lerp(light,1,.40);
    }
    else if(inside>.5)
    {
        float q=p.x-p.y*(.23+side*.11);
        float ray=abs(frac(q/77)*77-38.5);
        half strip=(1-smoothstep(5,15,ray))+.33*(1-smoothstep(1,3,abs(ray-19)));
        half3 felt=lerp(half3(.51,.61,.86),half3(.94,.94,1.02),night);
        light=lerp(light,1,.44)*felt+half3(.34,.23,.061)*strip*air;
        if(kind==5)light=lerp(light,1,.39);
    }
    if(post)
    {
        // Very long, low crests across exposed sand. World-anchored and
        // independent of the moving cloud field. Keep the wheel line flat.
        if(inside<.5 && kind!=8)
        {
            half lay=smoothstep(813,1062,p.x);
            float2 grain=float2(p.x*.0049,(p.y+p.x*.31)*.016);
            half distant=DESERT_NOISE(grain/64).g;
            half sharp=DESERT_NOISE(float2(grain.x*.83,grain.y*2.18+distant*.63)/64).r;
            half ridge=.68*distant+.32*sharp;
            half lee=smoothstep(.27,.62,ridge)-.51;
            half edge=1-smoothstep(.01,.05,abs(ridge-.57));
            light+=(half3(.24,.20,.15)*lee+half3(.079,.065,.047)*edge)*lay*air;
        }
        light*=1-shade*half3(.48,.61,.39)*air;
    }
    else light*=1-shade*half3(.40,.44,.34)*air;
    // No source survives leaving sight or using up the real lamp.
    float2 fire=(p-_FireAndLamp.xy)*float2(1,.91);
    float2 lamp=(p-_FireAndLamp.zw)*float2(1.09,.95);
    float2 stove=(p-_OtherFire.xy)*float2(1,.91);
    half glow=saturate(1-min(dot(fire,fire),dot(stove,stove))/3249);
    half wick=saturate(1-dot(lamp,lamp)/2704);
    half heat=max(glow*glow,wick*wick)*(1-inside)*(1-.36*wet);
    if(post && inside>.5)
    {
        float2 bed=(p-_OtherFire.zw)*float2(1,.90);
        half ember=saturate(1-dot(bed,bed)/4660);
        heat=ember*ember;
    }
    light+=heat*lerp(half3(.28,.108,.028),half3(1.65,.88,.14),night);
    half neutral=min(1,min(light.r,min(light.g,light.b)));
    return half4(light-neutral,1-neutral);
}
