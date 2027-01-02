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
    if(kind==2)return (1-smoothstep(4.1,6.3,abs(f.y-18)))*step(t,.92+.09*step(dx,3));
    if(kind==3)return 1-smoothstep(5.1,6.7,dx);
    if(kind==4)return (1-smoothstep(1.5,3,abs(f.x-4)))*step(abs(f.y-19),4);
    if(kind==5)return (1-smoothstep(3.4,6.1,dx+.38*abs(f.y-20)))*step(t,.63);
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
    float2 drift=float2(7+side*(11+11*eclipse),9+eclipse*8);
    half nearSet=max(campCast(p-.20*drift,size,.20),campCast(p-.43*drift,size,.43));
    half farSet=max(.91*campCast(p-.67*drift,size,.67),.76*campCast(p-.91*drift,size,.91));
    half shade=max(nearSet,farSet);
    half air=(1-night*.61)*(1-.62*wet);
    float2 within=frac(p/float2(16,24))*float2(16,24);
    if(kind==2 || kind==3)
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
    if(inside>.5)
    {
        float q=p.x-p.y*(.23+side*.11);
        float ray=abs(frac(q/77)*77-38.5);
        half strip=(1-smoothstep(5,15,ray))+.33*(1-smoothstep(1,3,abs(ray-19)));
        half3 felt=lerp(half3(.51,.61,.86),half3(.94,.94,1.02),night);
        light=lerp(light,1,.44)*felt+half3(.34,.23,.061)*strip*air;
        if(kind==5)light=lerp(light,1,.39);
    }
    light*=1-shade*half3(.40,.44,.34)*air;
    // No source survives leaving sight or using up the real lamp.
    float2 fire=(p-_FireAndLamp.xy)*float2(1,.91);
    float2 lamp=(p-_FireAndLamp.zw)*float2(1.09,.95);
    float2 stove=(p-_OtherFire.xy)*float2(1,.91);
    half glow=saturate(1-min(dot(fire,fire),dot(stove,stove))/3249);
    half wick=saturate(1-dot(lamp,lamp)/2704);
    half heat=max(glow*glow,wick*wick)*(1-inside)*(1-.36*wet);
    light+=heat*lerp(half3(.28,.108,.028),half3(1.65,.88,.14),night);
    half neutral=min(1,min(light.r,min(light.g,light.b)));
    return half4(light-neutral,1-neutral);
}
