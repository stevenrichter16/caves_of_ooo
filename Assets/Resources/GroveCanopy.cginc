#ifndef COO_GROVE_CANOPY
#define COO_GROVE_CANOPY
#include "FoliageGust.hlsl"
#ifndef COO_TREE_WIND
#define COO_TREE_WIND _TreeWind
#endif
sampler2D _GroveRoof, _TreeProfiles;

// The roof stores openings and occluders on opposite sides of a byte.
// Decode before mixing. A single native-pixel edge survives in the middle
// of a narrow penumbra, including on the traveler and the elevated turf.
half2 GroveLeafEdge(float2 at)
{
    float2 texel = 1.0/float2(1280,600);
    float2 uv = at*texel;
    half mid = tex2D(_GroveRoof,uv).r;
    half4 sides = half4(
        tex2D(_GroveRoof,uv+texel*float2(-2,-1)).r,
        tex2D(_GroveRoof,uv+texel*float2( 1,-2)).r,
        tex2D(_GroveRoof,uv+texel*float2( 2, 1)).r,
        tex2D(_GroveRoof,uv+texel*float2(-1, 2)).r);
    half occlusion = .48*saturate((mid-.503)*2.05) + .13*dot(saturate((sides-.503)*2.05),half4(1,1,1,1));
    half holes = mid < .5 ? mid*2 : 0;
    holes = .60*holes + .20*dot(sides*(1-step(.5,sides)),half4(1,1,1,1));
    return half2(occlusion,holes);
}

// Native, north-down coordinates shared by the ground and character shaders.
// Trunks anchor the canopy. Passing banks of cloud travel much faster than
// individual leaves and can extinguish an entire patch of sunlight.
half GroveOpening(float2 p, float2 map, float3 motion, half cover, float3 breeze,
                  out half shaft, out half cloud, out half2 roof)
{
    float2 drift = motion.xy;
    float2 q = float2(p.x - .43*p.y, p.y);
    half crown = tex2D(_Grain,(p*float2(.009,.014)-drift*.003)/64).r;
    half fringe = tex2D(_Grain,(p*float2(.034,.046)-drift*.021)/64).g;
    half band = tex2D(_Grain,(q*float2(.033,.003)-drift*.008)/64).b;
    half slit = tex2D(_Grain,(q*float2(.168,.008)-drift*.032)/64).g;
    shaft = smoothstep(.42,.77,band*.62+slit*.38);
    shaft = shaft*.68 + smoothstep(.66,.88,slit)*smoothstep(.33,.72,band)*.32;
    // Keep the sharp cores of the rays. Break up the broad wash in
    // denser wood using the same slit sample on bodies and ground.
    shaft *= 1 - motion.z * (.67 - .67*smoothstep(.44,.82,slit));
    half weather = tex2D(_Grain,((p-drift*5.5)*float2(.005,.009))/64).a;
    cloud = smoothstep(.47,.80,weather*.84+fringe*.16);
    half openness = smoothstep(.33,.68,crown*.57 + fringe*.22 + band*.21 - cover*.30) * (1-.84*cloud);
    // The pitch is shared by the field, the bark and the travelers.
    // In low sun the far rank catches first and the near rank last.
    float rake = _GroveDrift.w * (1-.74*breeze.z);
    half angle = abs(rake);
    roof = 0;
    UNITY_BRANCH
    if (_GroveRoom.z == 1)
    {
        float2 d = map - _GroveRoom.xy;
        float style = abs(_GroveRoom.w);
        float phase = _GroveLight.w * .18;
        float2 air = float2(sin(phase + map.y*.023),sin(phase*.63 + map.x*.017));
        // A heavy bough, almost still. Looser leaves shift farther. Only the
        // floating drawing moves, always by whole native pixels.
        float2 above = float2(map.x,600-map.y);
        float2 lean = FoliageLean(above,6,1.18,_Seconds,COO_TREE_WIND);
        float2 shift = floor(.5 + air*float2(1.35,.9) + (fringe-.5)*2.4
            + float2(1.65,-1.12)*lean);
        shift += floor(.5+float2(-41,15)*rake);
        half2 projection = GroveLeafEdge(map-shift);
        half frond = projection.x;
        half window = projection.y;
        // A single opening slides across the rank. It dies before
        // reaching the spring. The next one starts in shade.
        float side = sign(_GroveRoom.w);
        float progress = frac(_GroveLight.w / 48 + .04);
        float duration = smoothstep(.03,.25,progress)*(1-smoothstep(.76,.98,progress));
        float path = -side*d.x;
        float track = path-.28*d.y;
        float across = 193-185*progress;
        float ahead = -207+326*progress;
        half key = 1-smoothstep(17,109,abs(track-across+24*(fringe-.5)));
        half aisle = 1-smoothstep(81,193,abs(d.y-ahead+19*(crown-.5)));
        half hush = smoothstep(16,68,path)*(1-smoothstep(145,198,path));
        half bright = key*aisle*hush*duration;
        half canopy = smoothstep(.27,.79,crown*.48+fringe*.32+band*.2);
        if (style == 2)
        {
            // Two low banks keep a long, oblique stretch of moss between them.
            bright = .35*(1-smoothstep(26,107,abs(d.y+.26*d.x)))*canopy;
            window = 0;
        }
        UNITY_BRANCH
        if (angle > .001)
        {
            // Seen between the trunks, a low broken blade of daylight
            // instead of the upright travelling break in the roof.
            float rowY = d.y+rake*(107+.16*d.x)+16*(fringe-.5);
            half blade = 1-smoothstep(15,72,abs(rowY));
            half ends = 1-smoothstep(103,287,abs(d.x-64*rake));
            half streak = blade*ends*(.60+.40*canopy);
            bright = lerp(bright,streak*(style==2 ? .48 : 1.16),angle);
            window = lerp(window,smoothstep(.42,.73,fringe*.6+crown*.4)*ends,angle);
        }
        half gaps = saturate(window*(.72+.39*fringe)+.19*smoothstep(.66,.82,fringe)*shaft);
        half sun = bright*(.41+.32*canopy+.44*gaps)*(1-cloud*.46);
        openness = saturate(.14+.27*canopy+.86*sun-.21*cover)*(1-.96*frond);
        roof = half2(frond, gaps * bright * (1-.54*cloud));
        shaft = (.12*shaft+.54*sun+.37*gaps*bright)*(1-.95*frond);
    }
    else if (_GroveRoom.z == 2)
    {
        // Keep a horizontal strip of diffuse light along the passage.
        // The sharp openings in this wood belong to the reflected sky.
        float2 d = map - _GroveRoom.xy;
        half reach = 1-smoothstep(22,110,abs(d.y + 45*(crown-.5)));
        reach = lerp(reach,1-smoothstep(16,86,abs(d.y+rake*(81+.17*d.x)+37*(crown-.5))),angle);
        openness = saturate(.18 + .37*reach + .22*fringe - .34*cover);
        shaft *= .19*reach;
    }
    else if (_GroveRoom.z == 3)
    {
        // A wide side light in a broken court, a low oblique one under
        // the big overhanging lip. These are fixed gaps in the roof.
        float2 d = map - _GroveRoom.xy;
        bool family = _GroveRoom.w == 1;
        float lip = d.y - 28 + d.x*(family ? -.54 : .13) + 55*(crown-.5);
        half wash = 1-smoothstep(13,family ? 152 : 97,abs(lip + (fringe-.5)*36));
        // Skim the oldest cap. Let the light slide under the near lip
        // at the other end of the day. Leave the actual notch open.
        float fold = d.y+34*rake+.15*d.x*rake+24*(fringe-.5);
        wash = lerp(wash,1-smoothstep(16,87,abs(fold)),angle);
        float2 swing = float2(.63+fringe, .44+band)*sin(.31*_GroveLight.w+.013*map.y);
        half2 projection = GroveLeafEdge(map-floor(swing+.5));
        half plate = projection.x;
        half seam = projection.y;
        half bridge = smoothstep(.08,.84,crown*.62+band*.38);
        half slip = seam*(.24+.76*bridge)*(1-cloud);
        slip += angle*.66*wash * smoothstep(.36,.73,band*.73+fringe*.27)*(1-plate);
        openness = saturate(.12 + wash*(.41+.43*fringe) + .17*band - .27*cover
            + .6*slip)*(1-.84*plate);
        shaft = ((.31 + .36*shaft)*wash*(1-.79*cloud)+.45*slip)*(1-.81*plate);
        roof = half2(plate,slip);
    }
    else if (_GroveRoom.z == 4)
    {
        float2 d = map - _GroveRoom.xy;
        bool work = _GroveRoom.w == 1;
        float width = work ? 139 : 96;
        float corner = work ? 0 : -153;
        float strip = d.x-.43*d.y - corner + (fringe-.5)*43;
        half raking = 1-smoothstep(49,width*1.65,abs(strip));
        half edge = 1-smoothstep(32,128,abs(d.y+42+(crown-.5)*81));
        // Lower than the seed heads, stray horizontal light revisits
        // the last worked furrow, leaving the far half of the plot still.
        half crossLight = 1-smoothstep(16,91,abs(d.y+84*rake+.17*d.x*rake+26*(fringe-.5)));
        raking = lerp(raking,crossLight*(.4+.7*smoothstep(.25,.7,crown)),angle);
        edge = lerp(edge,crossLight,angle);
        half ribbons = smoothstep(.24,.63,.57*slit+.43*fringe);
        // The heavy grain follows the passing gust well after the tips.
        // Anchor the stems. Weight increases toward their high ends.
        float weight = saturate((221-d.y)*.0033);
        float phase = .47*_GroveLight.w-map.x*.014*breeze.x+map.y*.006;
        float swell = sin(phase)*.50 + .25*sin(.65*phase) + (fringe-.5);
        float lean = (2+5.5*breeze.z)*weight*swell;
        float2 wind = floor(.5+lean*float2(breeze.x,.22*breeze.y)+float2(-58,19)*rake*weight);
        half seed = GroveLeafEdge(map-wind).x;
        half glean = edge*smoothstep(.39,.71,band+.22*fringe-.09*cloud);
        openness = saturate(.13+.64*raking+.26*edge-.26*cover+.26*glean)*(1-.85*seed);
        shaft = ((.18+.49*ribbons)*raking + .22*edge*(1-cloud)+.15*glean)*(1-.90*seed);
        roof = half2(seed,glean);
    }
    return openness;
}

// The depth field already contains only disclosed trees. Its green channel
// is the broad, soft shade. Resolve the narrower trunk and clumps of leaves
// from the root at the centre of each upstream cell, in native pixels.
half GroveRootShadow(float2 foot, float2 caster, float reach, half lace)
{
    if (any(caster < 0) || caster.x >= 80 || caster.y >= 25) return 0;
    float2 uv = (caster+.5) / float2(80,25);
    float code = floor(tex2D(_GroveDepth,float2(uv.x,1-uv.y)).a*255+.5);
    UNITY_BRANCH
    if (code < 224) return 0;
    half center = foot.x-caster.x*16-8;
    half tall = step(240,code);
    half scale = .73+.16*abs(_GroveDrift.w);
    float height = reach/scale+1;
    if (height >= 26+24*tall) return 0;

    // Use the same world point, wind phase and lag as the foliage.
    // The projection can bend at the crown, never under the foot.
    float flex = 1.02+.16*tall;
    float2 crown = float2(caster.x*16+8,(24-caster.y)*24+22+18*tall);
    float2 sway = FoliageLean(crown,5,flex,_Seconds,COO_TREE_WIND);
    // Leave a footprint wider than the linear filter on the near edge.
    half2 bend = smoothstep(6,20+17*tall,height)*clamp(sway*flex,-1.65,1.65);
    // Looking north the crown sways sideways. Projected onto the floor
    // the same gust also shortens or lengthens it in a headwind.
    half across = center-bend.x*(1.36+.28*tall);
    height += 1.08*bend.y;
    // An elder continues offscreen. Never put a small crown at its foot.
    if (code == 255)
        return (1-smoothstep(2.8,8,abs(across)))*(1-smoothstep(19,44,reach+bend.y));
    float2 local = float2(24+across*lerp(1.12,1.39,tall),height);
    if (local.x < .5 || local.x > 47.5 || height > 23.5+24*tall) return 0;
    float2 tile = float2(code-224-16*tall,tall);
    half ink = tex2D(_TreeProfiles,(tile*48+local)/float2(768,96)).r;
    half edge = 1-smoothstep(14,16,abs(center));
    return ink*edge*(1-smoothstep(8,27,height)*(.27-.21*lace));
}

half GroveShadowRow(float2 map, float reach, half lace)
{
    float slope = .43-.26*_GroveDrift.w;
    float2 foot = map - float2(reach*slope,reach);
    float2 west = floor((foot-float2(8,0))/float2(16,24));
    return max(GroveRootShadow(foot,west,reach,lace),
               GroveRootShadow(foot,west+float2(1,0),reach,lace));
}

// x is diffuse shade, y the more sharply projected silhouette.
half2 GroveCast(float2 map, half broad, half lace)
{
    half2 result = half2(broad,0);
    UNITY_BRANCH
    if (broad >= .009)
    {
        // Softer tips can run several cells beyond the trunk of an elder.
        // Displace this outer shade along the same pressure front. Interpolate
        // opacity, never terrain UVs, and leave the dense base stationary.
        float2 world = float2(map.x,600-map.y);
        float2 drift = FoliageLean(world,6,1.18,_Seconds,COO_TREE_WIND);
        float2 offset = clamp(float2(2.5,1.55)*drift,-4,4)*(1-smoothstep(.25,.71,broad));
        half fringe = tex2D(_GroveDepth,(world-offset)/float2(1280,600)).g;
        result.x = lerp(broad,fringe,smoothstep(.009,.11,broad));
        float y = map.y-21;
        float reach = y-24*floor(y/24);
        half cast = max(GroveShadowRow(map,reach,lace),GroveShadowRow(map,reach+24,lace));
        result.y = cast*smoothstep(.009,.15,result.x);
    }
    return result;
}

// Receivers above the sky layer keep some scattered light in the shadow.
// Use the same leaf texture and branch edge as the ground in RegionalSky.
half3 GroveBodyShade(half3 ink, float2 p, float2 map, half2 depth, half gap, half cloud,
                     half roof, half rain, half lamp, half rim)
{
    if (_GroveRoom.z <= 0 || _GroveLight.x >= 1) return ink;
    half leaf = tex2D(_Grain,(p*float2(.15,.24)-_GroveDrift.xy*.19)/64).a;
    half lace = smoothstep(.30,.80,leaf);
    half2 projected = GroveCast(map,depth.g,lace);
    half branch = saturate(.63*smoothstep(.02,.81,projected.x*(.88+.22*lace))+.84*projected.y);
    half loss = .46*(1-gap) + .16*depth.r + .32*branch + .26*roof + .06*cloud;
    half shade = .60*smoothstep(.035,.78,loss)*(1-_GroveLight.x)*(1-.40*rain);
    // Leave the bright eyes, the edge of the hood and real lamplight legible.
    half glint = smoothstep(.49,.95,max(ink.r,max(ink.g,ink.b)));
    shade *= (1-.32*glint-.18*rim)*(1-.76*lamp);
    return ink * (1-shade*half3(1,.86,.55));
}
#endif
