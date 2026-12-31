#ifndef COO_GROVE_REFLECTION
#define COO_GROVE_REFLECTION
// Called only on the live water surface of a current fen. Refract the
// overhead drawing, never a neighbouring cell, the shore, or another body.
half3 GroveReflection(float2 pixel, float2 uv, half3 lit, float foot)
{
    float2 pages = _MainTex_TexelSize.zw * _Blades_TexelSize.xy;
    if (abs(pages.x-1) > .001 || min(abs(pages.y-1),abs(pages.y-2)) > .001) return lit;
    half depth = SAMPLE_TEXTURE2D(_Blades,sampler_Blades,uv*pages).r;
    if (depth <= 0) return lit;
    float2 p = floor(pixel) + .5;
    float phase, across, eddy;
    float gust = Gust(p,_Seconds,phase,across,eddy);
    half shower = saturate((_Wind.z-1.04)*3.3);
    float row = floor(p.y*.5);
    float stripe = frac(52.982 * frac(row*.06711 + floor(p.x*.017)*.00584));
    // The long hold is deliberate. The water closes the fine joints first,
    // then a gust travels along the bank or a foot cuts across the image.
    float wave = sin(.44*row + p.x*.018 - 2.23*_Seconds + .38*eddy);
    float crease = smoothstep(.17,.60,gust) + .42*shower;
    float shear = (wave*.9 + 2.7*(stripe-.5)) * (.52 + 2.36*crease);
    float split = foot * (8 + 9*stripe);
    float2 shift = floor(float2(shear + split,foot*4 + crease*wave*.8) + .5);
    float2 north = float2(p.x,24*_Plants_TexelSize.w-p.y);
    half code = SAMPLE_TEXTURE2D(_PoolRoof, sampler_PoolRoof, (north+shift)/float2(1280,600)).r;
    half limb = saturate((code-.51)*2.16);
    half sky = code < .5 ? saturate(code*2.12) : 0;
    half night = _Reflection.y;
    half twilight = 4*night*(1-night);
    // This is a return of the cold sky, not a local source. Keep the
    // permanent shore dark, including the duckweed and its low ochre flecks.
    half3 sun = lerp(half3(.39,.72,.56),half3(.62,.43,.22),twilight*(.54+.40*_Reflection.z));
    sun = lerp(sun,half3(.055,.195,.24),night);
    sun = lerp(sun,sun*half3(.44,.65,.82),shower);
    half light = saturate(lit.g*17 + .18);
    half body = (.085 + .74*sky)*(.90+.10*wave);
    half3 pool = lit*(1-.7*sky) + light*sun*body;
    pool = lerp(pool,lit*half3(.37,.42,.61),limb*(.93-.2*shower));

    // Crisp one-pixel lines turn back at different depths. Skip a strip
    // every few rows so the calm image is legible for more than one pose.
    float strip = floor((p.y+3)/9);
    float n = frac(64.873 * frac(strip*.0731+_Wind.w*.031));
    float place = frac((p.x+28*n + 1.7*wave - _Seconds*2.2*_Wind.x)/76);
    float band = abs(frac((p.y+3)/9)*9 - (1.5+floor(6*n)));
    float dash = (1-step(.28,band)) * (1-smoothstep(.06,.24,abs(place-.45)));
    half flicker = smoothstep(-.16,.90,sin(1.25*_Seconds+phase*.6+8*n));
    half gleam = dash * flicker * (.1+.68*sky+.14*limb);
    pool += gleam * lerp(half3(.93,.96,.64),half3(.19,.56,.70),night);
    return lerp(lit,pool,depth);
}
#endif
