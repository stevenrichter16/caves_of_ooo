Shader "Hidden/CavesOfOoo/FoliageWind"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _MaskTex ("Lighting mask", 2D) = "white" {}
        _NormalMap ("Normal map", 2D) = "bump" {}
        _Plants ("Wind surfaces by layer", 2D) = "black" {}
        _Blades ("Painted grass tips", 2D) = "black" {}
        _PoolRoof ("Distant grove canopy", 2D) = "black" {}
        _Reflection ("Pool, night, evening", Vector) = (0,0,0,0)
        [HideInInspector] _Exposure ("Open air and lamps", 2D) = "black" {}
        [HideInInspector] _GroveRoof ("Roof silhouette", 2D) = "black" {}
        [HideInInspector] _TreeProfiles ("Tree silhouettes", 2D) = "black" {}
        [HideInInspector] _GroveDepth ("Canopy and shade", 2D) = "black" {}
        [HideInInspector] _Grain ("Cloud grain", 2D) = "white" {}
        _Brush ("Foliage contacts", 2D) = "black" {}
        _ForestBed ("Exposed soil", 2D) = "black" {}
        [HideInInspector] _NearLeaves ("Front edge of undergrowth", Float) = 0
        _Channel ("Map channel", Vector) = (0,1,0,0)
        _Wind ("Direction, strength, phase", Vector) = (-1,0,1,0)
        _Seconds ("Presentation clock", Float) = 0
        _Feet ("Passing the palm", Vector) = (-100,-100,0,0)
        [HideInInspector] _SaltToSand ("Sand below chipped salt and dusk", Vector) = (1,1,1,0)
        [HideInInspector] _WaterToSalt ("Salt around brine", Vector) = (1,1,1,0)
        [HideInInspector] _Fruiting ("Great fan in view", Float) = 0
        [HideInInspector] _FlatsRipple ("Long fetch", Float) = 0
        [HideInInspector] _StepCount ("Water contacts", Float) = 0
        [HideInInspector] _WaderCount ("Bodies in the pool", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ COO_GROVE_DECK
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
                float2 pixel : TEXCOORD4;
                float onGrid : TEXCOORD5;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            TEXTURE2D(_Plants);
            SAMPLER(sampler_Plants);
            TEXTURE2D(_Blades);
            SAMPLER(sampler_Blades);
            TEXTURE2D(_ForestBed);
            SAMPLER(sampler_ForestBed);
            TEXTURE2D(_PoolRoof);
            SAMPLER(sampler_PoolRoof);
            TEXTURE2D(_Brush);
            SAMPLER(sampler_Brush);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float4 _Plants_TexelSize, _Blades_TexelSize, _Channel, _Wind, _Feet;
                float4 _SaltToSand, _WaterToSalt, _Reflection;
                float4 _GroveRoom, _GroveLight, _GroveDrift, _SkyWind, _DeckOrigin, _Exposure_TexelSize;
                float _Seed;
                float4x4 _WorldToMap;
                float _Seconds;
                float _StepCount, _NearLeaves, _FlatsRipple, _Fruiting;
                float4 _StepRings[16]; // Map pixel centre, radius and strength.
                float _WaderCount;
                float4 _Waders[32]; // Native feet, half-width, build.
            CBUFFER_END
            #include "GroveLowRoad.hlsl"
            #include "FoliageGust.hlsl"
            #if defined(COO_GROVE_DECK)
            sampler2D _Grain, _Exposure, _GroveDepth;
            #define COO_TREE_WIND _Wind
            #include "GroveCanopy.cginc"

            half4 UpperFigure(Varyings i, float2 size)
            {
                half4 body = CommonLitFragment(i, i.color);
                if (body.a <= 0 || _GroveLight.x >= 1) return body;
                // The badge belongs to the physical support. Light is
                // sampled higher, at the visible pixel on the raised body.
                float2 pixel = floor(i.pixel)+.5;
                float2 contact = floor((pixel-float2(0,_DeckOrigin.x))/size);
                float kind = round(255*SAMPLE_TEXTURE2D(_Plants,sampler_Plants,
                    (contact+.5)*_Plants_TexelSize.xy).a);
                if (kind != 27 && kind != 13 && kind != 14) return body;
                pixel.y += _DeckOrigin.y;
                float2 tile = pixel/size;
                float2 cell = (floor(tile)+.5)*_Exposure_TexelSize.xy;
                half4 local = tex2D(_Exposure,cell);
                if (local.a < .5 || any(cell < 0) || any(cell > 1)) return body;
                float2 map = float2(pixel.x,24*_Exposure_TexelSize.w-pixel.y);
                half2 depth = tex2D(_GroveDepth,tile*_Exposure_TexelSize.xy).rg;
                half shaft, cloud;
                half2 roof;
                half gap = GroveOpening(map+_Seed,map,_GroveDrift.xyz,depth.r,_SkyWind.xyz,shaft,cloud,roof);
                body.rgb = GroveBodyShade(body.rgb,map+_Seed,map,depth,gap,cloud,roof.x,_SkyWind.z,local.r,0);
                return body;
            }
            #endif

            Varyings Vert(Attributes v)
            {
                Varyings o = CommonLitVertex(v);
                o.color = v.color * unity_SpriteColor;
                float3 world = TransformObjectToWorld(v.positionOS);
                o.pixel = mul(_WorldToMap, float4(world,1)).xy * 16;
                // A translated or rotated actor can overlap vegetation in
                // the same tilemap. Only full, seated quads inherit the wind.
                float2 grid = o.pixel / float2(16,24);
                o.onGrid = all(abs(grid-round(grid)) < .0001);
                return o;
            }

            // The same gust reaches the water, grass and tree crowns in turn.
            float Gust(float2 p, float t, out float phase, out float across, out float eddy)
            {
                return FoliageGust(p,t,_Wind,phase,across,eddy);
            }

            float Bend(float2 p, float kind, float flex)
            {
                return FoliageBend(p,kind,flex,_Seconds,_Wind);
            }

            // Broken, shallow arcs in map space. Each has a lit lip and
            // a darker hollow just below it. Stagger the rows so adjacent
            // tiles never share a boundary or reset the travelling ripple.
            float Wavelets(float2 p, float2 spacing, float speed, float strength)
            {
                float2 field = (p - _Wind.xy * (_Seconds * speed)) / spacing;
                field.x += .57 * floor(field.y);
                float3 h = frac((floor(field).xyx + _Wind.w) * float3(.1031,.1030,.0973));
                h += dot(h, h.yzx + 33.33);
                float3 seed = frac((h.xxy + h.yzz)*h.zyx);
                float age = _Seconds * (1.62 + seed.z) + 6.283*seed.x;
                float life = smoothstep(-.60,.82,sin(age));
                float2 d = (frac(field)-.5 - (seed.xy-.5)*float2(.38,.34))*spacing;
                float span = spacing.x*(.105 + .08*seed.z + .04*strength) * (.45+.55*life);
                float end = saturate(span + .5 - abs(d.x));
                float y = d.y - lerp(.035,.005,_FlatsRipple)*d.x*d.x + .16*sin(d.x+age);
                float glint = saturate(1.13-abs(y));
                float hollow = saturate(1.22-abs(y+1.18));
                return end * life * (glint*(.62+.38*seed.y) - .37*hollow);
            }

            // A single sprite may include soil, reeds, lily pads or dock
            // timbers. Only displace between two water-coloured texels.
            bool WaterInk(float4 c)
            {
                return c.a > .95 && min(c.g,c.b) > 1.13*c.r && c.b > .42*c.g && c.g > .009;
            }

            // A foot displaces a shallow ellipse. The dark trough separates
            // the leading rim from a weaker echo as the wave spreads out.
            float Footprints(float2 p)
            {
                float wave = 0;
                [loop] for (int k = 0; k < (int)_StepCount; ++k)
                {
                    float4 ring = _StepRings[k];
                    float2 d = (p - ring.xy)*float2(1,1.85);
                    if (max(abs(d.x), abs(d.y)) > ring.z + 2) continue;
                    float dist = length(d);
                    float gap = ring.z - dist;
                    if (abs(gap-2) > 4.5) continue;
                    float arc = sin(dot(d,float2(.61,.85)) + .3*ring.x);
                    float lip = saturate(1.26 - abs(gap + .32*arc));
                    float hollow = saturate(1.4 - abs(gap-1.55));
                    float echo = saturate(1.18 - abs(gap-3.8)) * smoothstep(6,10,ring.z);
                    wave += ring.w * (lip*(.78+.31*arc) - .24*hollow + echo*(.31-.19*arc));
                }
                return clamp(wave,-.32,1);
            }

            float Ripple(inout Varyings i, float2 stepUV, float margin)
            {
                if (!WaterInk(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv))) return 0;
                float2 p = floor(i.pixel);
                float phase, across, eddy;
                float gust = Gust(p,_Seconds,phase,across,eddy);
                float wind = saturate((_Wind.z-.68)/.67);
                float force = _Wind.z * (.75 + .42*gust);
                // The desert surface holds broad gaps for the windward silver
                // line. Stretch the swell, never the rings made by a foot.
                float2 interval = lerp(float2(27,9), float2(52,19), _FlatsRipple);
                float wake = Wavelets(p, interval, 5.6, wind);
                wake += (.12+.56*wind) * Wavelets(p+float2(53,37), float2(18,7)+_FlatsRipple*float2(13,5), 8.3, wind);
                wake *= 1-_FlatsRipple*(.24-.11*wind);
                float roll = sin(.53*p.y + .09*p.x - 2.1*_Seconds + eddy + .55*sin(2*phase+.08*across));
                float offset = clamp(.48*force*roll,-.78,.78)*smoothstep(0,1.25,margin);
                float2 refraction = i.uv - stepUV*offset;
                if (WaterInk(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,refraction)))
                    i.uv = refraction;
                // Let the crest pick up a little sky colour. Bound the
                // contrast where several crests cross in a strong wind.
                float crest = clamp(force*wake,-.52,1.08);
                i.color.rgb *= 1 + .038*force*roll + min(0,crest) + max(0,crest)*float3(1.2,1.58,1.86);
                return Footprints(p+.5);
            }

            #include "GroveReflection.hlsl"

            // The same mask covers both palette endpoints and twilight.
            // Look back along the bend so a moving tip carries its
            // leading edge into the empty space and vacates the old edge.
            float GrassFlex(float2 uv, float2 stepUV, float sway, float press)
            {
                float2 pages = _MainTex_TexelSize.zw * _Blades_TexelSize.xy;
                if (abs(pages.x-1) > .001 || min(abs(pages.y-1),abs(pages.y-2)) > .001) return 0;
                float2 here = uv*pages;
                float2 next = here - sign(sway)*stepUV*pages;
                float tip = max(SAMPLE_TEXTURE2D(_Blades,sampler_Blades,here).r,
                                SAMPLE_TEXTURE2D(_Blades,sampler_Blades,next).r);
                if (press > 0)
                {
                    tip = max(tip,SAMPLE_TEXTURE2D(_Blades,sampler_Blades,2*next-here).r);
                    if (abs(sway) > 2)
                        tip = max(tip,SAMPLE_TEXTURE2D(_Blades,sampler_Blades,3*next-2*here).r);
                }
                return tip > 0 ? .36 + .64*tip : 0;
            }

            // Start on the side the walker touches. The nearest stems bow
            // first and the far tips trail by roughly one pose. The roots
            // share the wind's anchor even as two feet cross the same clump.
            float3 Contact(float4 hit, float2 local, float side, float seed, float kind)
            {
                float t = _Seconds - hit.w + .021;
                if (hit.z <= 0 || t < 0 || t >= 1) return 0;
                bool turf = kind == 1;
                float sweep = dot(hit.xy,(local-float2(8,12))*float2(.0028,.0018));
                float lag = .016 + .016*side*hit.x + .009*seed*side;
                float age = (t - (turf ? sweep : lag)) * (turf ? 1.30 : kind == 3 ? 1.13 : 1);
                float press = hit.z*smoothstep(0,.095,age)*(1-smoothstep(.155,.45,age));
                float spring = hit.z*smoothstep(.21,.42,age)*(1-smoothstep(.42,.91,age));
                float recoil = sin((13.6+.65*seed)*(age-.265))*spring;
                float lean = hit.x*(turf ? .72 : 1.18) + hit.y*(.29+.20*seed);
                float open = press*(turf ? 2.05 : 2.42) * (1 + .10*side*seed);
                float sway = press*lean - recoil*(.77*lean + side*(turf ? .92 : .63));
                return float3(sway,open,press);
            }

            float3 BrushMotion(float2 cell, float2 local, float side, float seed, float kind,
                               out float since, out float weight)
            {
                float2 lookup = (cell+.5)*_Plants_TexelSize.xy;
                lookup.y = .25*(lookup.y + abs(_Channel.a));
                float4 hit = SAMPLE_TEXTURE2D(_Brush,sampler_Brush,lookup);
                since = _Seconds-hit.w;
                weight = hit.z;
                float3 pose = Contact(hit,local,side,seed,kind);
                if (weight > 0 && since < .105)
                {
                    float4 last = SAMPLE_TEXTURE2D(_Brush,sampler_Brush,lookup+float2(0,.5));
                    float3 old = Contact(last,local,side,seed,kind);
                    pose += old*(1-smoothstep(0,.105,since));
                }
                return pose;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                const float2 size = float2(16,24);
                float2 cell = floor(i.pixel/size);
                float2 local = i.pixel - cell*size;
                float margin = min(local.x, size.x-local.x);
                float2 stepUV = ddx(i.uv) / max(.00001, ddx(i.pixel.x));
                float dy = ddy(i.pixel.y);
                float2 upUV = ddy(i.uv) / (abs(dy) > .00001 ? dy : 1);

                // On an occupied forest bank, keep the near figure's foot
                // but allow the hood to show through at the exact overlap.
                if (_Feet.z > 0)
                    i.color.a *= _Feet.w > 0 && i.onGrid >= .999
                        ? GroveWaterline(i.pixel,_Feet.xy,true) : GroveLowRoad(i.pixel,_Feet.xy,true);
                #if defined(COO_GROVE_DECK)
                if (i.onGrid < .999) return UpperFigure(i,size);
                #endif

                // Honey Bank goods have off-centre pivots. A terrace bush
                // reaches into both neighbours. Follow the actual frame,
                // including those overhangs, and keep the hive rigid.
                bool orchard = all(_MainTex_TexelSize.zw == float2(144,192))
                               && (_Channel.g + _Channel.a != 0);
                if (orchard)
                {
                    float2 frame = floor(i.uv*3);
                    if (frame.y != 1 || frame.x > 1) return _NearLeaves > 0 ? 0 : CommonLitFragment(i, i.color);
                    float2 inside = frac(i.uv*3)*float2(48,64);
                    bool deck = _Channel.a != 0;
                    float scale = 16.0 / (deck ? 36 : 56);
                    float2 origin = i.pixel - (inside-float2(24,deck ? 31 : 39))*scale;
                    cell = floor(origin/size);
                    margin = min(inside.x,48-inside.x)*scale;
                    local = inside * size / float2(48,64);
                }
                else if (i.onGrid < .999) return _NearLeaves > 0 ? 0 : CommonLitFragment(i, i.color);

                float4 art = SAMPLE_TEXTURE2D(_Plants, sampler_Plants, (cell+.5)*_Plants_TexelSize.xy);
                float kind = round(255 * dot(art, _Channel));
                // The nine orchard tiles share a parent, not nine timer
                // starts. Keep the edge of usable shelter in its real cells.
                // Only open shafts within the patch travel with the leaves.
                [branch] if (_Channel.r == 1 && kind >= 18 && kind <= 26)
                {
                    float slice = kind - 18;
                    float2 root = cell + float2(1-fmod(slice,3),floor(slice/3)-1);
                    float2 lean = FoliageLean(root*size+float2(8,40),7,1.18,_Seconds,_Wind);
                    float drift = lean.x + .38*lean.y;
                    // Dapple and Bower share a stride of fifteen. Move by
                    // atlas slots across row breaks, including the dusk page.
                    float2 grid = round(_MainTex_TexelSize.zw/size);
                    float2 tile = i.uv*grid;
                    float slot = dot(floor(tile),float2(1,grid.x)) + (drift < 0 ? -15 : 15);
                    half4 center = CommonLitFragment(i,i.color);
                    i.uv = (float2(fmod(slot,grid.x),floor(slot/grid.x))+frac(tile))/grid;
                    half4 sway = CommonLitFragment(i,i.color);
                    return lerp(center,sway,smoothstep(.025,.41,abs(drift)));
                }
                // The large oyster is rigid, even at its highest point.
                // Only the visible player's moving feet give a local cut.
                if (_Channel.b > 0 && kind == 12 && _Fruiting > 0)
                {
                    i.color.a *= GroveLowRoad(i.pixel,_Feet.xy,false);
                    return CommonLitFragment(i,i.color);
                }
                // Three slices across the fan are consecutive. One bend
                // runs across all six slices, pinned at the physical roots.
                if (_FlatsRipple > 0 && (all(_Channel == 0) || _NearLeaves > 0))
                {
                    float fan = round(255*art.b);
                    if (_NearLeaves > 0 && fmod(fan,32) >= 16)
                    {
                        // Behind the walker the original surface casts rings.
                        // In front, wait for the same footfall. The slot list
                        // belongs to this near layer only, latest arrival wins.
                        float slot=cell.y*_Plants_TexelSize.z+cell.x;
                        float age=1;
                        [loop] for (int k=0;k<(int)_StepCount;k++)
                            if (_StepRings[k].x==slot) age=_StepRings[k].y;
                        if (age<0) return 0;
                        if (fan<128) return CommonLitFragment(i,i.color);

                        float2 q=floor(local);
                        float heel=abs(q.x-7.5);
                        if (heel>6 || q.y>4) return 0;
                        // A single crest reaches the ankle on contact. A
                        // thin broken line stays over the submerged soles.
                        float stroke=2+step(4.5,heel);
                        if (age<.17 && heel>=1.5) stroke+=1;
                        if (q.y>stroke || (q.y<stroke && heel>4.5)) return 0;
                        if (!WaterInk(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv)))
                        {
                            // At a shallow, angled edge only a narrow tongue
                            // laps up around the planted boots. Borrow the
                            // water immediately behind them on this same tile.
                            if (q.y<1 || heel>3.5) return 0;
                            float2 lipUV=i.uv+upUV*4+stepUV*sign(7.5-q.x)*2;
                            if (!WaterInk(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,lipUV))) return 0;
                            i.uv=lipUV;
                        }
                        half4 cuff=CommonLitFragment(i,i.color);
                        if (q.y==stroke && q.x!=8 && q.x!=12)
                        {
                            half lift=.14h+smoothstep(.0h,.22h,cuff.g)*.21h;
                            if (age<.12) lift+=.18h;
                            if (q.x>=9) lift*=.67h;
                            cuff.rgb=lerp(cuff.rgb,half3(.33h,.63h,.69h),lift);
                        }
                        return cuff;
                    }
                    if (all(_Channel == 0) && fan > 0)
                    {
                        fan = fmod(fan,16);
                        bool occupiedBank = fan >= 8;
                        fan = fmod(fan,8);
                        if (fan >= 1 && fan <= 3)
                        {
                            float height = local.y + (fan == 1 ? 24 : 0);
                            float flex = fan == 3 ? smoothstep(5,20,height) : smoothstep(9,43,height);
                            float amount = floor(.5 + Bend(floor(i.pixel),5,flex)*flex*(fan == 3 ? 1.6 : 2.7));
                            float inside = fan == 3 ? local.x : fmod(i.uv.x*_MainTex_TexelSize.z,48);
                            float reach = fan == 3 ? 16 : 48;
                            if (inside-amount < 0 || inside-amount >= reach) return 0;
                            i.uv -= stepUV*amount;
                            // Foliage can cross an adjacent tile. The
                            // clearance tracks the shown foot between tiles.
                            float2 foot=floor(i.pixel)+.5-_Feet.xy;
                            float behind=smoothstep(4,13,abs(foot.x)+.61*abs(foot.y-2));
                            if(occupiedBank)
                                behind=min(behind,smoothstep(2,7,abs(local.x-8)+.47*local.y));
                            i.color.a *= behind;
                            return CommonLitFragment(i,i.color);
                        }
                    }
                }
                // A single point-sampled plate across the chunk. Multiply
                // the original color so local and seasonal lighting still
                // act on the mark. No material change on fog or coatings.
                // The open desert shares the print slot. Three high alpha bits
                // identify the native floor that can carry a specialized stroke.
                // The remaining bits hold opacity. A dry rut can never keep
                // drawing through replaced paving, water, a coating or memory.
                if (kind >= 32)
                {
                    half4 earth = SAMPLE_TEXTURE2D(_ForestBed, sampler_ForestBed, i.pixel/size*_Plants_TexelSize.xy);
                    float code = round(255.0 * earth.a);
                    float surface = floor(code / 32);
                    float weight = (code - 32 * surface) / 31;
                    half3 pigment = earth.rgb * (255.0h / 128.0h);
                    // A coated floor keeps its material color. This does
                    // not admit a tread, print or drift under the hazard.
                    if (kind >= 128) { kind-=128; weight=0; }
                    float palette = floor((kind - 32) / 8);
                    float material = kind - 32 - palette * 8;
                    // Bleached strata cover even the sand in the pans. Retain
                    // its actual grain and the value step into the solid crust.
                    // Work in linear light, before the normal tile lighting.
                    half3 bed = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                    if (material == 4)
                    {
                        // The actual flake carries reflected light right up to
                        // its broken edge. Its surrounding sand stays as dark
                        // as the loose bed in the next tile.
                        half flake=smoothstep(.31h,.52h,bed.g);
                        i.color.rgb *= lerp(_SaltToSand.rgb,1.0h,flake);
                        if (surface==4) weight*=flake;
                    }
                    if (palette == 1)
                    {
                        // Use the painted bank value, not a flat color per
                        // cell. A shoulder eroded into sand must stay eroded.
                        half3 rock = half3(.60h,.392h,.372h) + half3(.50h,.59h,.383h)*bed.g;
                        i.color.rgb *= lerp(bed,rock,.86h) / max(bed,.006h);
                    }
                    else if (palette == 2)
                    {
                        i.color.rgb *= half3(.91h,.92h,1.17h);
                        // A passing veil changes only the visibility of the
                        // fixed impression, on loose sand, shingle or clay.
                        if (surface == 7 && (material == 0 || material == 5 || material == 6))
                        {
                            float w=.0049*dot(i.pixel,_Wind.xy)+_Wind.w*.185;
                            half reveal=smoothstep(.42,.97,sin(.161*_Seconds-w));
                            weight*=lerp(.51h,1.12h,reveal)*(1-.43h*_SaltToSand.w);
                            surface=0;
                        }
                    }
                    else if (palette == 3)
                    {
                        i.color.rgb *= half3(.94h,1.04h,1.27h);
                        // The ancient red stain is continuous across actual
                        // flakes. Elsewhere restore the underlying wind marks.
                        // A live coating has already suppressed both.
                        if (surface==5 && weight>0)
                        {
                            half deposit=material==4 ? smoothstep(.31h,.52h,bed.g) : 0;
                            pigment=lerp(pigment,half3(.88h,.62h,.555h),deposit*weight);
                            weight=1;
                            surface=0;
                        }
                    }
                    else if (palette == 4)
                        // Where packed approaches cross the wind-scoured
                        // street, let the polished grain carry the join.
                        i.color.rgb *= material==1 ? half3(.92h,.85h,1.03h) : half3(.95h,.91h,1.08h);
                    // At night a dark wheel line can be only two values
                    // away from its bed. Keep the short scuffs pale and the
                    // shoulder continuous where the two ruts diverge.
                    else if (palette == 5 && surface == 2 && material == 2)
                    {
                        half track=saturate((.94h-pigment.g)*7.0h);
                        // Leave the drift at the pavement boundary alone.
                        // Only the dark wheel channels need a deeper core.
                        half rut=saturate((.866h-pigment.g)*13.0h);
                        pigment*=1-_SaltToSand.w*(.092h*track+.18h*rut);
                    }
                    if (surface == 0 || surface == material)
                        i.color.rgb *= lerp(1.0h, pigment * pigment, weight);
                    return CommonLitFragment(i, i.color);
                }
                // Dry brush only. All four health stages retain their own
                // tile. A small page holds 3 x 16 drawings x 4 stages.
                // Back and ankle layers sample the same drawing under a body.
                if ((kind == 29 && _NearLeaves <= 0 && _Channel.g == 1) ||
                    (kind == -28 && _Channel.g == -1) || (kind == 28 && _Channel.g == 1 && _NearLeaves > 0))
                {
                    float phase,across,eddy;
                    float gust=Gust(cell*size+float2(8,4),_Seconds,phase,across,eddy);
                    float wave=dot(cell,float2(5.29,9.83))+.62*gust;
                    float frame=floor(frac((_Seconds*12+wave)/16)*16);
                    float pull=_Wind.x*_Wind.z*(.34+max(0, gust));
                    float lean=pull<-.35 ? 0 : pull>.35 ? 2 : 1;
                    float2 page=_MainTex_TexelSize.zw/size;
                    float slot=fmod(floor(i.uv.x*page.x),4)+4*(frame+16*lean);
                    float2 uv=(float2(fmod(slot,32),floor(slot/32))+frac(i.uv*page))/float2(32,6);
                    if(kind==28 && (local.y>6 || abs(local.x-8)<3)) return 0;
                    half4 fire=SAMPLE_TEXTURE2D(_ForestBed,sampler_ForestBed,uv)*i.color;
                    SurfaceData2D surface;
                    InputData2D input;
                    InitializeSurfaceData(fire.rgb,fire.a,half4(1,1,1,1),half3(0,0,1),surface);
                    InitializeInputData(i.uv,i.lightingUV,input);
                    return CombinedShapeLightShared(surface,input);
                }
                if (kind == 28 && _Channel.g == 1) return CommonLitFragment(i,i.color);
                if (kind == 30 && _FlatsRipple > 0 && _Channel.g == 1 && _NearLeaves <= 0)
                {
                    // Guest cloth on a rigid cross staff. A gust gathers
                    // weight in the belly, then runs out to the torn hem.
                    // The pole, both ties, the top edge and its foot stay put.
                    float2 q = floor(local);
                    float row = 23-q.y;
                    if (q.x >= 5 && row > 4 && row < 19)
                    {
                        float free = saturate((q.x-4)*.10);
                        float fringe = smoothstep(4,12,row);
                        float phase, across, eddy;
                        float time = _Seconds-.17*free;
                        float flow = Gust(cell*size+float2(3,17),time,phase,across,eddy);
                        float push = smoothstep(-.14,.63,flow);
                        float whip = sin(4.63*time-1.91*phase+.024*across+.76*eddy);
                        float lift = free*free*(2.45*push-.64+.84*whip+.33*_Wind.y)
                            - 3.05*free*(1-free)*(push+.30*eddy);
                        float pull = floor(.5+fringe*lift*min(1.35,_Wind.z));
                        i.uv -= pull*upUV;
                        i.color.rgb *= 1+.065*push*fringe*sin(.92*q.x-3*time+phase);
                    }
                    return CommonLitFragment(i,i.color);
                }
                if (kind == 31)
                {
                    // Heat already exists on this ash bed. Pick out a
                    // fissure between the coals, keeping coverage and the
                    // separate board hazard intact.
                    half4 bed = CommonLitFragment(i,i.color);
                    float phase=dot(cell,float2(4.03,1.27));
                    float2 q=floor(local);
                    float ridge=floor(4.5+sin(phase+.67*q.x));
                    float warm=.83+.17*sin(phase+.87*_Seconds);
                    if(q.y==ridge && q.x>=4 && q.x<=10)
                        bed.rgb+=warm*half3(.21,.023,.006);
                    if(q.y==ridge+1 && q.x==floor(8+3*sin(phase)))
                        bed.rgb+=warm*half3(.49,.135,.014);
                    return bed;
                }
                if (kind >= 16)
                {
                    kind -= 16;
                    half4 soil = SAMPLE_TEXTURE2D(_ForestBed, sampler_ForestBed, i.pixel/size*_Plants_TexelSize.xy);
                    half3 pigment = soil.rgb*(255.0h/128.0h);
                    i.color.rgb *= lerp(1.0h, pigment*pigment, soil.a);
                }
                // A covered plant moves to the layer behind the body.
                // The negative channel reads that plant without bending the walker.
                bool occupied = kind == 13 || kind == 14;
                if (_NearLeaves > 0)
                {
                    if (occupied) kind -= 10;
                    if (kind != 3 && kind != 4) return 0;
                }
                else if (kind < 0) kind = -kind-10;
                // The landing's outer ring lives on the decoration map
                // (zero channel). Leave the turf beneath it untouched.
                if (all(_Channel == 0)) kind = round(255*art.r) == 11 ? 10 : 0;
                if (kind == 15)
                {
                    // Only the visible texels of a stocked tar seep. A
                    // tilted crescent breaks from copper into violet over
                    // the dense black body. No entry ring or blue water.
                    half4 tar = CommonLitFragment(i,i.color);
                    float2 q=floor(local);
                    float phase=cell.x+3.7*cell.y;
                    float swing=sin(.83*_Seconds+phase);
                    float bend=q.x-floor(7.5+2.8*sin(phase));
                    float bead=floor(7.2-.085*bend*bend+.22*bend+.60*swing);
                    half heat=min(.48,8*tar.r+1.65*tar.b);
                    tar.rgb*=half3(.55,.47,.82);
                    if(q.y==bead && bend>=-4 && bend<=5)
                        tar.rgb+=heat*lerp(half3(1.16,.52,.23),half3(.36,.18,.66),smoothstep(-3,2,bend));
                    if(q.y==bead+1 && bend>=-2 && bend<=0)
                        tar.rgb+=heat*half3(1.58,1.11,.56);
                    if(q.y==bead+2 && bend>=1 && bend<=4)
                        tar.rgb+=heat*half3(.23,.40,.58);
                    if(q.y==4 && q.x>=5 && q.x<10)
                        tar.rgb+=heat*half3(.33,.14,.74);
                    return tar;
                }
                if (kind == 10)
                {
                    // A disclosed oasis joins its real underlying sand.
                    // The warm outside of the shore shares the lee pigment
                    // with dry neighbours. Fronds and actors stay separate.
                    if (_FlatsRipple>0 && art.b>.50)
                    {
                        // A single mask bit identifies a real native brine
                        // edge, including a submerged bank under an actor.
                        half3 bank=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                        if (bank.r>.42h && bank.r>bank.b)
                        {
                            // The front body is sorted above the wet floor.
                            // When a visitor displaces it onto the background,
                            // the same wash already reaches the bank there.
                            i.color.rgb *= _WaterToSalt.rgb;
                            half4 salt=CommonLitFragment(i,i.color);
                            // Same water wash as WetGround at half saturation,
                            // leaving the little dry fingers free of sky glints.
                            salt.rgb=lerp(salt.rgb,half3(.015h,.059h,.096h),.48h*_WaterToSalt.w);
                            return salt;
                        }
                    }
                    else if (_Channel.r > 0 && round(255*art.b) >= 32)
                    {
                        half3 q = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                        if (q.r > .53h && q.r > 1.7h*q.g && q.g < .38h)
                        {
                            half4 bed = SAMPLE_TEXTURE2D(_ForestBed,sampler_ForestBed,i.pixel/size*_Plants_TexelSize.xy);
                            float code = round(bed.a*255);
                            half3 cast = bed.rgb*(255.0h/128.0h);
                            bool gravel = round(255*art.b) >= 96;
                            i.color.rgb *= gravel ? half3(.684h,.598h,1.018h) : half3(.91h,.92h,1.17h);
                            if (code < 32) i.color.rgb *= lerp(1.0h,cast*cast,code/31);
                            return CommonLitFragment(i,i.color);
                        }
                    }
                    float foot = Ripple(i,stepUV,margin);
                    half4 water = CommonLitFragment(i, i.color);
                    UNITY_BRANCH
                    if (_Reflection.x > 0)
                        water.rgb = GroveReflection(i.pixel,i.uv,water.rgb,foot);
                    // Borrow the local light so a wake falls into shade too.
                    water.rgb *= 1 + 1.7*min(0,foot);
                    water.rgb += min(.12,water.g) * max(0,foot) * half3(2.1,3.8,3.4);
                    return water;
                }
                else if (kind > 0 && kind <= 9)
                {
                    // The trunk and upper slices share one height curve.
                    // Low shrubs give sooner than trees. Reeds flex further.
                    float y = floor(local.y);
                    float flex = kind == 9 ? .34*smoothstep(9,22,y) :
                                 kind == 2 ? .88*smoothstep(4,15,y) :
                                 kind == 3 ? 1.26*smoothstep(4,21,y) :
                                 kind == 4 ? .94*smoothstep(6,17,y) :
                                 kind == 5 ? 1.02*smoothstep(9,22,y) :
                                 kind == 1 ? 1 : 1.18*smoothstep(12,40,y+24*(kind-6));
                    float sway = Bend(i.pixel,kind,flex);
                    float shift = clamp(sway*flex,-1.65,1.65);
                    float pressure = 0;
                    if (kind == 1 || kind == 3 || kind == 4)
                    {
                        float seed = frac(dot(cell,float2(.38197,.75488)))*2-1;
                        float split = 8 + .76*seed;
                        float side = local.x < split ? -1 : 1;
                        float since, weight;
                        float3 brush = BrushMotion(cell,local,side,seed,kind,since,weight);
                        pressure = saturate(brush.z);
                        if (kind == 1)
                        {
                            float bend = sway + brush.x + brush.y*side;
                            flex = GrassFlex(i.uv,stepUV,bend,pressure);
                            float reach = .96 + 2.4*pressure;
                            shift = clamp(bend*flex,-reach,reach);
                        }
                        else
                        {
                            // Bend the outer leaves less so the crown stays
                            // round. Keep an uneven notch between inner leaves.
                            float breeze = clamp(sway*flex,-1.65,1.65);
                            float centre = split + breeze + brush.x*flex;
                            float u = local.x-centre;
                            float gap = brush.y*flex;
                            float fan = 1 - .78*smoothstep(2,7,abs(u));
                            shift = clamp(breeze + brush.x*flex + sign(u)*gap*fan,-3.8,3.8);
                            if (pressure > 0)
                            {
                                float opening = gap*(.56+.21*sin(1.82*y+cell.x));
                                i.color.a *= saturate(abs(u)-opening+.68);
                                float dip = pressure*flex*(1.60-.65*smoothstep(1,6,abs(u)));
                                i.uv += upUV*min(dip,max(0,23.5-local.y)*(orchard ? .42 : 1));
                                // A darker inside face and a glint on the leaves
                                // turning outwards. Keep berries and stems intact.
                                float edge = smoothstep(.5,3,abs(u));
                                i.color.rgb *= 1 + pressure*flex*lerp(-.17,.095,edge);
                            }
                            if (_NearLeaves > 0)
                            {
                                if (!occupied && (weight <= 0 || since > .38)) return 0;
                                // Show the toe through the centre. Only the low
                                // lobes overlap the body, clear of eyes and gear.
                                float tooth = frac(floor(local.x)*.38197+seed);
                                float edge = (kind == 3 ? 6 : 7) + floor(tooth*3);
                                edge += orchard ? 2.5 : 0;
                                if (weight < .73) edge -= 3;
                                edge -= (2.5+pressure)*(1-smoothstep(1,4,abs(u)));
                                if (y > edge || abs(u) < 1.4 || y < 2) return 0;
                                // Pick out just the tips crossing the boots.
                                i.color.rgb *= 1 + .26*saturate(1.35-edge+y)*smoothstep(.1,.8,tooth);
                                if (!occupied) i.color.a *= 1-smoothstep(.14,.38,since);
                            }
                        }
                    }
                    // Preserve crisp texels at every zoom and taper the
                    // outside two pixels before reaching the atlas border.
                    float travel = shift * smoothstep(0,2.25,margin);
                    float2 restUV = i.uv;
                    i.uv -= stepUV * clamp(travel,-.92*margin,.92*margin);
                    if (kind == 1 && flex > 0)
                    {
                        float2 pages = _MainTex_TexelSize.zw * _Blades_TexelSize.xy;
                        // Shorten the high strokes while they lie under a foot.
                        // Use the same coverage check on the way back up.
                        i.uv += upUV*min(.93*pressure*flex*flex,max(0,23.5-local.y));
                        float tip = SAMPLE_TEXTURE2D(_Blades,sampler_Blades,i.uv*pages).r;
                        // A broad bend can jump across gaps between blades.
                        // Leave intervening specks of soil at their original UV.
                        if (pressure > 0 && tip == 0 && SAMPLE_TEXTURE2D(_Blades,sampler_Blades,restUV*pages).r == 0)
                            i.uv = restUV;
                        i.color.rgb *= 1 + (.16*abs(shift) + .60*pressure)*tip;
                    }
                }
                return CommonLitFragment(i, i.color);
            }
            ENDHLSL
        }
    }
}
