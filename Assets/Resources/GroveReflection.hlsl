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
    // An intimate inlet can hold a whole silhouette between gusts.
    // Across the open reach a second, slower swell distorts the ends.
    float reach = _Reflection.x == 1 ? 1 : 0;
    float roll = sin(.21*row-.97*_Seconds+.029*p.x+eddy*.51);
    float shear = (wave*.90+3.2*(stripe-.5))*(.56+2.86*crease)+reach*roll*2.8;
    float split = foot * (12 + 10*stripe);
    float2 shift = floor(float2(shear + split,foot*4 + crease*wave*.8) + .5);
    float2 north = float2(p.x,24*_Plants_TexelSize.w-p.y);
    half code = SAMPLE_TEXTURE2D(_PoolRoof, sampler_PoolRoof, (north+shift)/float2(1280,600)).r;
    half limb = step(.5,code);
    half sky = saturate((code-limb*(128.0/255))*2.16);
    half night = _Reflection.y;
    half twilight = 4*night*(1-night);
    // This is a return of the cold sky, not a local source. Keep the
    // permanent shore dark, including the duckweed and its low ochre flecks.
    half3 sun = lerp(half3(.39,.72,.56),half3(.62,.43,.22),twilight*(.54+.40*_Reflection.z));
    sun = lerp(sun,half3(.055,.195,.24),night);
    sun = lerp(sun,sun*half3(.44,.65,.82),shower);
    // Jade absorbs the pale daytime skylight. The last light, rain,
    // branch breaks and bright wave crests keep their own responses.
    half skyWeight = (1-night)*(1-.60*twilight)*(1-.45*shower);
    sun *= 1 - half3(.44,.26,.15) * skyWeight;
    // Only reflected skylight takes the low sun. Let the cool pond
    // surround the pale reach at dawn and interrupt it in the evening.
    float rake = _Reflection.w*(1-shower);
    half pearl = 0;
    UNITY_BRANCH
    if (abs(rake) > .001)
    {
        float spanY = north.y + rake*(.155*(north.x-602)+24) + 3*wave;
        half lap = 1-smoothstep(6,49,abs(frac(spanY/146+.12)-.5)*146);
        pearl = lap*(.58+.42*stripe)*abs(rake);
        half3 rim = rake>0 ? half3(1,.80,.51) : half3(.98,.39,.21);
        sun = lerp(sun,half3(.22,.56,.57),abs(rake)*.67);
        sun = lerp(sun,rim,pearl);
    }
    half light = saturate(lit.g*17 + .18);
    half body = (.085 + .74*sky)*(.90+.10*wave+.34*pearl);
    half3 pool = lit*(1-.7*sky) + light*sun*body;
    // Water between the branch and dry land is continuous right to the
    // duckweed. The bank stays the darkest thing in the image. Break both
    // edges with uneven, thin ribbons of the undisturbed pool colour.
    // Let little arcs run through both edges of the wood at irregular
    // heights. No long straight stripes and no standing line at the bank.
    float lift = floor(1.45*wave + .55*roll);
    float lane = (p.y+lift+4)/23;
    float group = floor(lane);
    float jitter = frac(73.341*frac(.0783*group+.201*_Wind.w));
    float offsetY = frac(lane)*23-(floor(3+15*jitter)+.5);
    float drift = frac((p.x-4.3*_Seconds*_Wind.x)/99 + jitter*3.21 + .036*wave);
    half opening = 1-smoothstep(.085,.32,abs(drift-.5));
    half slit = (1-step(.8,abs(offsetY))) * (.20+.71*opening);
    half seam = 1-step(.62,abs(offsetY-3));
    slit += seam * saturate((jitter-.26)*1.8) * (.9-.9*opening);
    slit += .25*(1-step(1.25,abs(offsetY+2)))*opening*crease;
    half fallout = saturate(2.14*max(0,foot));
    half edge = smoothstep(.68,.99,depth);
    // Reflection is split by small opposing wave fronts even in a lull.
    // Run the broken returns through the trunk, not just in the clear water.
    // Each wave has a broad quiet interval before its neighbour catches.
    float waveRow = (p.y + floor(.82*roll+1.8*wave))*.0833333;
    float salt = frac(57.179*frac(floor(waveRow)*.1392+_Wind.w*.021));
    float slip = abs(frac((p.x-5.4*_Seconds*_Wind.x)/115+salt+.019*wave)-.5);
    half rip = (1-step(.049,abs(frac(waveRow)-.375)))*(1-smoothstep(.15,.43,slip));
    slit += rip*(.52+.3*salt);
    half3 dark = lit*half3(.52,.79,1.04) + light*sun*(.024+.090*sky+.056*crease);
    half film = .80+.085*wave+.042*(stripe-.5);
    pool = lerp(pool,dark,film*limb*edge*(1-saturate(max(slit,fallout)))*(1-.36*shower));
    // Only a planted foot catches this thin return. The old dark trough
    // and the dimmer echo continue beyond it in the shared water shader.
    half rim = max(0,foot) * light * (1-smoothstep(.07,.32,pool.g));
    pool += rim * lerp(half3(.132,.29,.215),half3(.032,.092,.13),night);

    // Crisp one-pixel lines turn back at different depths. Skip a strip
    // every few rows so the calm image is legible for more than one pose.
    float strip = floor((p.y+3)/9);
    float n = frac(64.873 * frac(strip*.0731+_Wind.w*.031));
    float place = frac((p.x+28*n + 1.7*wave - _Seconds*2.2*_Wind.x)/76);
    float band = abs(frac((p.y+3)/9)*9 - (1.5+floor(6*n)));
    float dash = (1-step(.28,band)) * (1-smoothstep(.06,.24,abs(place-.45)));
    half flicker = smoothstep(-.16,.90,sin(1.25*_Seconds+phase*.6+8*n));
    half gleam = dash * flicker * (.085+.63*sky+.083*limb);
    pool += gleam * lerp(half3(.93,.96,.64),half3(.19,.56,.70),night);
    return lerp(lit,pool,depth);
}
#endif
