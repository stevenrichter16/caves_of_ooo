Shader "Hidden/CavesOfOoo/RegionalSky"
{
    Properties
    {
        [PerRendererData] _MainTex ("Open air", 2D) = "black" {}
        _Grain ("Cloud grain", 2D) = "white" {}
        _Air ("Sky, daylight, heat, phase", Vector) = (0,1,0,0)
        _DesertSun ("Low light, side, rain, phase", Vector) = (0,1,0,0)
        _GroveLight ("Nightfall, rain, setting sun, travel", Vector) = (0,0,0,0)
        _GroveRoom ("Clearing, formation and layout", Vector) = (0,0,0,0)
        _GroveRoof ("Roof silhouette", 2D) = "black" {}
        _GroveDepth ("Canopy, shadow, damp ground and bark", 2D) = "black" {}
        _GroveDrift ("Continuous wind travel", Vector) = (0,0,0,0)
        _FenRoom ("Reading tent, supply room, bunk room and width", Vector) = (0,0,0,0)
        _FenLight ("Nightfall, setting sun, mist travel XY", Vector) = (0,0,0,0)
        _Wind ("Direction and cloud cover", Vector) = (-1,0,0,0)
        _ArchiveWater ("Salt-Vault waterline", Float) = 0
        _Seconds ("Presentation clock", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Grain, _GroveDepth;
            float4 _GroveDrift, _GroveRoom, _FenRoom;
            float4 _MainTex_TexelSize, _Air, _Wind, _GroveLight, _FenLight;
            #include "GroveCanopy.cginc"
            float _Seconds, _ArchiveWater;
            #include "BeatingSky.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }

            // Three overlapping scales, each advancing at its own speed.
            // Break the broad contours into small stepped pixel clusters.
            half field(float2 p, float2 travel)
            {
                half a=tex2D(_Grain,(p-travel)/64).r;
                half b=tex2D(_Grain,(2.7*p-3.2*travel)/64).g;
                half c=tex2D(_Grain,(7.1*p-6.0*travel)/64).b;
                return .57*a+.29*b+.14*c;
            }

            // Fade only at a boundary with an unlit neighbour. A dim cell is
            // still part of the pool, so it must meet a bright cell seamlessly.
            half poolEdge(float2 centre, float2 local)
            {
                float2 stepUV = sign(local) * _MainTex_TexelSize.xy;
                half3 adjacent = half3(
                    tex2D(_MainTex,centre+float2(stepUV.x,0)).r,
                    tex2D(_MainTex,centre+float2(0,stepUV.y)).r,
                    tex2D(_MainTex,centre+stepUV).r);
                half2 border = smoothstep(.06,.5,abs(local));
                half3 shadow = (1-step(.5/255,adjacent)) * half3(border,border.x*border.y);
                return 1-max(max(shadow.x,shadow.y),shadow.z);
            }

            half4 grove(float2 p, float2 uv, float2 cell, half edge, half4 airCell)
            {
                half3 exposure=airCell.rgb;
                half night = _GroveLight.x;
                half wet = _Wind.z;
                half twilight = 4 * night * (1 - night);

                float2 drift = _GroveDrift.xy;
                half4 forest = tex2D(_GroveDepth,uv);
                half shaft, cloud;
                half2 roof;
                half opening = GroveOpening(p,p-_Air.w,_GroveDrift.xyz,forest.r,shaft,cloud,roof);
                half leaf = tex2D(_Grain,(p*float2(.15,.24)-drift*.19)/64).a;
                half lace = smoothstep(.30,.80,leaf);
                half bark = smoothstep(.12,.91,forest.a);
                half shadow = smoothstep(.02,.81,forest.g*(.88+.22*lace));
                half clear = (1-.84*wet)*(1-.82*night);
                half beam = shaft*(opening*.81+.19*(1-cloud)*(1-forest.r))*(1-.95*shadow);
                half fleck = smoothstep(.75,.95,leaf) * opening;

                half3 horizon = lerp(half3(1,.52,.26),half3(1,.31,.095),_GroveLight.z);
                half3 sun = lerp(half3(1,.73,.31),horizon,twilight);
                half3 ray = lerp(sun, half3(.14,.33,.74),smoothstep(.50,.94,night));
                ray = lerp(ray,half3(.32,.54,.68),wet*.84);
                half light = (.014*opening + (.147+.073*lace)*beam +
                              .116*fleck*(.23+shaft)) * clear;
                light = min(.183,light);
                // The core shadow is directional even under broken leaf cover.
                // Dim the loam more than the silhouette of the bark itself.
                half shade = (.32+.09*wet+.04*night)*(1-opening) + .15*cloud*clear
                           + .14*forest.r + .38*shadow*(.34+.66*clear);
                shade = min(.72,shade)*(1-.36*bark);
                half3 cool = lerp(half3(.001,.010,.019),half3(.012,.004,.029),twilight);
                UNITY_BRANCH
                if (_GroveRoom.z == 1)
                {
                    half cut = roof.x;
                    half lip = roof.y;
                    half shine = (.023*opening + .127*beam + .244*lip*(.69+.31*lace)) * clear;
                    light = min(.31,shine*(1-.86*shadow)*(1-.96*cut));
                    shade = (.48+.085*cloud-.48*opening+.27*cut+.16*forest.r+.32*shadow)
                        * (1-.43*bark);
                    shade = clamp(shade,0,.79)*(1-.29*night);
                    cool = lerp(half3(.001,.014,.023),half3(.003,.012,.031),night);
                    ray = lerp(half3(1,.80,.27),horizon,twilight);
                    ray = lerp(ray,half3(.10,.26,.55),smoothstep(.50,.90,night));
                    ray = lerp(ray,half3(.16,.36,.46),wet*.8);
                }
                else if (_GroveRoom.z == 2)
                {
                    cool = half3(.001,.013,.022);
                    light = (.011*opening+.026*beam)*clear;
                    shade = (.40-.33*opening+.17*forest.r+.34*shadow)*(1-.35*bark);
                }
                else if (_GroveRoom.z == 3)
                {
                    cool = half3(.009,.002,.021);
                    light = (.008*opening+.086*beam+.084*fleck*shaft+.105*roof.y)*clear*(1-.67*shadow);
                    shade = (.44-.39*opening+.21*forest.r+.31*shadow+.24*roof.x)*(1-.4*bark);
                    shade = min(.72,shade)*(1-.25*night);
                    ray = lerp(half3(1,.45,.13),ray,night+.35*wet*(1-night));
                    if (_GroveRoom.w >= 3)
                    {
                        // Keep the ochre pleats and ivory drum separate
                        // from the broken, paler light in the air.
                        light = (.009*opening+.146*beam+.063*fleck+.055*roof.y)
                            * clear*(1-.66*shadow);
                        shade = min(.74,.43-.41*opening+.15*forest.r+.35*shadow+
                            .28*roof.x)*(1-.32*night)*(1-.43*bark);
                        ray = lerp(half3(1,.754,.32),ray,night+.36*wet*(1-night));
                        cool = half3(.002,.012,.026);
                    }
                }
                else if (_GroveRoom.z == 4)
                {
                    cool = half3(.004,.009,.022);
                    light = (.010*opening+.083*beam+.037*fleck+.035*roof.y)*clear*(1-.78*roof.x);
                    shade = (.46-.44*opening+.17*forest.r+.29*shadow+.23*roof.x)*(1-.39*bark);
                    shade = min(.72,shade)*(1-.25*night);
                    ray = lerp(half3(1,.54,.16),ray,night+.43*wet*(1-night));
                }
                else if (_GroveRoom.z == 5)
                {
                    cool=half3(.002,.009,.022);
                    light=(.009*opening+.159*beam+.059*fleck)*clear*(1-.65*bark);
                    // Let a few moonlit gaps remain over the path. Keep
                    // them weaker than a real local light, even in fog.
                    light+=.019*night*opening*(1-shadow)*(1-wet);
                    shade=min(.64,.50-.46*opening+.13*forest.r+.36*shadow)*(1-.42*bark)*(1-.35*night);
                    ray=lerp(half3(1,.68,.24),ray,night+.64*wet*(1-night));
                }
                else if (_GroveRoom.z == 6)
                {
                    cool=half3(.002,.010,.027);
                    light=(.013*opening+.139*beam+.039*fleck)*clear*(1-.82*bark);
                    light+=.021*night*opening*(1-wet)*(1-shadow);
                    shade=saturate(.48-.48*opening+.38*shadow+.10*forest.r)*(1-.44*bark)*(1-.31*night);
                    ray=lerp(half3(1,.77,.40),ray,night+.66*wet*(1-night));
                    if(_GroveRoom.w==0 && airCell.a<.5)
                    {
                        // Reflected light at a flooded threshold. The bank
                        // shades the upper planks. No direct shaft indoors.
                        half lip=smoothstep(.28,.49,(uv.y-cell.y)*_MainTex_TexelSize.w);
                        shade+=.22*lip*(1-.41*night);
                        light*=.27;
                    }
                    else if(_GroveRoom.w==1)
                    {
                        light*=1.19;
                        shade*=1.12-.20*opening;
                    }
                    else if(_GroveRoom.w==9)
                    {
                        half east=smoothstep(-102,258,p.x-_Air.w-_GroveRoom.x);
                        ray=lerp(half3(1,.69,.24),ray,max(east,night+.60*wet*(1-night)));
                        cool=lerp(half3(.013,.012,.029),half3(.019,.038,.05),east);
                        light*=1.34-.65*east;
                        shade*=1.06-.19*opening;
                    }
                    else if(_GroveRoom.w==8)
                    {
                        // Warm exposed timbers, cool damp earth in the lee.
                        // All three aisles share their light with live bodies.
                        ray=lerp(half3(1,.71,.28),ray,night+.67*wet*(1-night));
                        cool=half3(.003,.013,.021);
                        light*=1.21;
                        shade*=1.02-.25*opening;
                    }
                    else if(_GroveRoom.w==7)
                    {
                        ray=lerp(half3(1,.73,.38),ray,night+.78*wet*(1-night));
                        cool=half3(.017,.008,.037);
                        light*=1.48;
                        shade*=1.14-.26*opening;
                    }
                    else if(_GroveRoom.w==6)
                    {
                        cool=half3(.008,.015,.032);
                        light*=1.26;
                        shade*=1.13-.23*opening;
                        ray=lerp(half3(1,.89,.66),ray,night+.7*wet*(1-night));
                    }
                    else if(_GroveRoom.w==5)
                    {
                        ray=lerp(half3(1,.83,.50),ray,night+.64*wet*(1-night));
                        cool=half3(.01,.014,.034);
                        light*=1.30;
                        shade*=1.06-.15*opening;
                    }
                    else if(_GroveRoom.w==2)
                    {
                        ray=lerp(half3(.99,.86,.55),ray,night+.67*wet*(1-night));
                        cool=half3(.002,.022,.028);
                        light*=1.11;
                    }
                }
                // The early opening leaves cool air along the floor.
                // Sunset sinks into the warmer underside of the leaves.
                half lowSun = _GroveDrift.w*(1-wet);
                half rising = saturate(lowSun);
                half last = saturate(-lowSun);
                ray = lerp(ray,half3(.99,.65,.34),rising);
                ray = lerp(ray,half3(.99,.315,.135),last);
                cool = lerp(cool,half3(.004,.020,.048),rising);
                cool = lerp(cool,half3(.023,.004,.033),last);
                light *= 1+.36*rising+.62*last;
                // Narrow bands drift just above wet soil. Displace them around
                // the roots, then cut the densest part out of the timber.
                float2 low = (p-drift*1.35)*float2(.019,.094);
                half curl = tex2D(_Grain,((p-drift*.69)*float2(.039,.052))/64).b;
                low.y += .6*curl;
                half wisp = tex2D(_Grain,low/64).r;
                half fog = smoothstep(.47,.85,wisp*.77+curl*.23) * forest.b
                         * (.094+.043*wet+.012*night) * (1-.78*bark);
                fog *= 1+1.02*rising-.32*last;
                if (_GroveRoom.z == 2) fog *= .34 + .41*wet;
                half3 vapour = lerp(half3(.28,.45,.43),half3(.068,.20,.29),night);
                vapour = lerp(vapour,ray,beam*.6);

                if(_GroveRoom.z==6 && _GroveRoom.w==9)
                {
                    float2 at=p-_Air.w;
                    half east=smoothstep(-45,306,at.x-_GroveRoom.x+49*(curl-.5));
                    half veil=smoothstep(.35,.81,wisp*.71+.29*curl);
                    // A single veil along the bank. The water already
                    // contributes a low wisp to the edge and the shallows.
                    half shore=smoothstep(.39,.87,forest.b);
                    fog*=1-.35*shore;
                    fog+=east*veil*(.113+.025*wet+.024*night)*(1-.87*bark)*(1-.79*shore);
                    vapour=lerp(vapour,lerp(half3(.50,.52,.53),half3(.13,.21,.29),night),east);
                }

                // The moving stem and its reflection share a 3/8 Hz pulse.
                // Offset the pool towards the roots, keeping its centre clear.
                half3 lamp = 0;
                float2 local = (uv-cell)*_MainTex_TexelSize.zw;
                bool street = _GroveRoom.z == 6 && _GroveRoom.w >= 1;
                bool fold = (_GroveRoom.z == 3 && _GroveRoom.w >= 3) || street;
                half localLight = fold ? 0 : exposure.r;
                // Only a lit cell can receive the offset pool. Avoid its four
                // additional texture reads on the rest of the forest floor.
                if (localLight >= .5/255)
                {
                    lamp = tex2D(_MainTex,uv+float2(0,.21)*_MainTex_TexelSize.xy).rgb;
                    lamp *= poolEdge(cell,local);
                }
                float a = _Seconds * 2.35619449;
                half pulse = dot(2*lamp.gb-lamp.rr,half2(sin(a),cos(a)));
                half spill = (lamp.r + .17*pulse) * (.034 + .151*night + .027*wet)
                           * (.46 + leaf*.33 + .32*lace);
                // Leave the violet stem in silhouette. Light gathers in a
                // shallow ellipse just under the roots, broken by the loam.
                half source = smoothstep(.70,.98,localLight);
                half stem = source*(1-smoothstep(.08,.42,abs(local.x)))
                                  *(1-smoothstep(.27,.50,abs(local.y)));
                half foot = (1 - smoothstep(.07,.48,length(float2(local.x,(local.y+.36)*3.6))))
                          * source;
                light *= 1-.88*stem;
                spill *= 1-.98*stem;
                spill += foot*(.05+.17*night)*(.61+leaf+.26*pulse);
                half3 glow = lerp(half3(.005,.20,.26),half3(.16,.89,.48),lamp.r*lamp.r);
                glow = lerp(glow,half3(.48,1,.72),foot*.72);
                // Occupied shelf. The hanging tips cast warm light from
                // above the furniture, the low blue buds graze the step.
                if (fold && exposure.r >= .5/255)
                {
                    float2 delta;
                    half bloom = FoldLamp(exposure,local,p-_Air.w,_Seconds,glow,delta)*poolEdge(cell,local);
                    // The high-hung lamps of the open market catch timber
                    // and wet fabric at night. The tip remains a point source.
                    half amber = street ? .148 : _GroveRoom.w == 4 ? .24 : .081;
                    spill = bloom*(.022+amber*night+.013*wet)*(.85+.21*lace);
                    shade *= 1-.73*bloom;
                }
                shade *= 1-lamp.r*(1-.72*stem);
                // Retain the dark core of a root. Broken, cool light clings
                // to the foliage and bark on the side facing a living column.
                half catchLight = bark*(.57+.43*curl)*(1-.58*bark);
                half bounce = catchLight*(.14+.86*lace)*(lamp.r+.17*pulse)*(.030+.13*night)*(1-stem);
                light *= 1-.58*bark;
                spill *= 1-.76*bark;
                UNITY_BRANCH
                if(_GroveRoom.z==6 && _GroveRoom.w==8)
                {
                    fog*=.48;
                    // BankMist reaches 255 only on the actual disclosed
                    // pool. Sample its cell centre before using filtered light.
                    UNITY_BRANCH
                    if(tex2D(_GroveDepth,cell).b>.99)
                    {
                        float2 at=p-_Air.w;
                        float sway=79*_GroveDrift.w;
                        float tilt=(at.y-485)*.126;
                        float bandA=at.x-482-sway-tilt;
                        float bandB=at.x-858-.71*sway+1.4*tilt;
                        half slow=tex2D(_Grain,(at*float2(.031,.072)+_Seconds*float2(-.21,.31))/64).r;
                        half rip=tex2D(_Grain,(at*float2(.125,1.24)+_Seconds*float2(-.88,.60))/64).g;
                        half flecks=tex2D(_Grain,(at*float2(.38,.91)-_Seconds*float2(-.51,.71))/64).b;
                        float broad=min(abs(bandA),abs(bandB));
                        half focus=1-smoothstep(2,77,broad);
                        half glint=1-smoothstep(2,19,abs(broad-5+19*(slow-.5)));
                        half shiver=smoothstep(.56,.85,rip*.61+flecks*.39);
                        half flicker=smoothstep(.67,.91,flecks*.46+rip*.54);
                        half pool=step(abs(bandB),abs(bandA));
                        half blind=1-smoothstep(1,58,abs(at.y-480-93*pool));
                        half sunPath=.3+.58*blind+.16*slow;
                        half shimmer=(1.08*glint*flicker+.24*shiver+.03)*focus*sunPath+.04*flicker;
                        light=light*.23+shimmer*(1-.84*wet)*(1-.38*night)*(1-.69*shadow);
                        ray=lerp(half3(1,.62,.205),half3(.18,.51,.68),saturate(night+.81*wet));
                        shade*=.64;
                    }
                }
                half opacity = shade + light + spill + fog + bounce;
                half3 tint = (shade*cool + ray*light + glow*spill + vapour*fog + half3(.11,.84,.49)*bounce)/max(.001,opacity);
                return half4(tint, (floor(saturate(opacity)*128+.5)/128) * lerp(.48,1,edge));
            }

            // Long breaks in the cloud lie across the floodplain. The bank
            // catches diffuse light, open water returns the broken sky itself.
            half4 fen(float2 p, float2 uv, half edge, half water)
            {
                half night = _FenLight.x;
                half rain = _Wind.z;
                half amber = 4 * night * (1-night);
                float2 drift = _FenLight.zw;
                float2 low = float2(p.x-.28*p.y,p.y);
                half sky = field(low*float2(.010,.014),drift*float2(.006,.008));
                half gap = smoothstep(.36,.74,sky);
                half clear = (1-rain*.87);
                half3 horizon = lerp(half3(1,.55,.31),half3(1,.32,.105),_FenLight.y);
                half3 sun = lerp(half3(.83,.75,.39),horizon,amber);
                half3 light = lerp(sun,half3(.21,.51,.85),smoothstep(.54,.95,night));
                light = lerp(light,half3(.28,.48,.55),rain*.91);

                // Long wisps skim along the waterline. A soft inner bank and
                // a ragged upper edge keep the peat dark between the strands.
                float2 q = (p-drift)*float2(.013,.066);
                q.y += .52*tex2D(_Grain,(p-drift*.6)/float2(3100,4300)).a;
                half mist = field(q,drift*float2(.002,.009));
                half veil = smoothstep(.51,.82,mist);
                half3 surface = tex2D(_MainTex,uv).rgb;
                half basin = surface.r;
                // The trunk, its upper silhouette and the dark streak under
                // its roots interrupt the reflection. Sample in map space.
                float2 row = float2(0,_MainTex_TexelSize.y);
                half upper = tex2D(_MainTex,uv-.72*row).g;
                half under = tex2D(_MainTex,uv+.63*row).g;
                half trunk = smoothstep(.07,.48,max(surface.g,max(upper*.86,under*.69)));
                half fog = veil * (.057+.040*basin+.039*rain) * (1-.37*night) * (1-.77*trunk);
                half3 vapour = lerp(half3(.21,.42,.38),half3(.085,.24,.32),night);
                vapour = lerp(vapour,light,clear*gap*.57);

                // The wet-ground pass and the night atlas already shade
                // the banks. Leave room for grass detail between the wisps.
                half bank = 1 - basin;
                half shade = (.36+.13*rain+.085*night) * (1-gap*.93) + .10*trunk;
                shade *= 1 - bank * night * (.13 + .44*rain);
                half3 cool = lerp(half3(.002,.012,.018),half3(.002,.006,.019),night);
                // Keep the strongest copper on open crests. A thinner veil
                // over flowering ground preserves the dark pixel outlines.
                half spill = clear * smoothstep(.47,.79,sky) * (.092+.080*amber) * (1-.72*night)
                           * (1-.92*trunk) * (1-.81*basin) * (1-.77*amber*bank);
                half glint = 0;
                if (water > .5)
                {
                    // Broken strips of reflected light. Keep the last
                    // bright crest away from a bank, roof or hidden neighbour.
                    half deep = smoothstep(.55,.92,basin) * (1-trunk);
                    half wave = tex2D(_Grain,(p*float2(.14,.82)-drift*.13)/64).a;
                    half ripple = tex2D(_Grain,(p*float2(.061,.36)+drift*.18)/64).b;
                    half lane = smoothstep(.41,.73,sky + .27*(ripple-.5));
                    half crest = smoothstep(.70,.84,wave*.68+ripple*.32);
                    glint = deep * lane * (.021 + .61*crest) * (1-.61*rain) * (1-.46*night);
                    shade += deep*(1-lane)*.14;
                }
                // The fire catches in the low vapour. The existing hearth
                // sprite still supplies its core and the sparks above it.
                half flame = surface.b;
                half pulse = .86 + .085*sin(_Seconds*5.3) + .055*sin(_Seconds*9.7);
                half ember = flame * (.036+.20*night) * pulse * (.57 + mist);
                shade *= 1-.83*flame;
                half opacity = shade + spill + fog + glint + ember;
                half3 shine = lerp(light,half3(.84,1,.92),.36*(1-amber));
                half3 tint = (cool*shade + light*spill + vapour*fog + shine*glint
                             + half3(1,.245,.034)*ember)/max(.001,opacity);
                return half4(tint,saturate(opacity)*lerp(.4,1,edge));
            }

            // One diffuse opening in wet linen over the two felt leaves,
            // then the narrow high windows of storage and the bunk house.
            // Pin the shape to room coordinates. It never follows the camera.
            half4 linen(float2 at, half fixture)
            {
                half night=_FenLight.x;
                half rain=_Wind.z;
                half amber=4*night*(1-night);
                half sky = (1-.78*rain)*(1-.84*night);
                float side=lerp(-.30,.45,_FenLight.y);
                float2 local=at-float2(_FenRoom.x,72);
                half light=0,shadow=0,soft=0;
                if(at.x<_FenRoom.y-112)
                {
                    float across=local.x+local.y*side;
                    float fall=smoothstep(4,42,local.y)*(1-smoothstep(126,161,local.y));
                    float2 q=(local-float2(150,87))/float2(147,104);
                    soft=saturate(1-dot(q,q));
                    float high=abs(across-164);
                    float cut=1-smoothstep(18,39,high);
                    float trim=1-smoothstep(4,10,abs(across-223));
                    half band=lerp(.72,1,field(at*.005,_FenLight.zw*.003));
                    light=(cut*.094+trim*.068)*fall*band;
                    shadow=.10+(1-soft)*.34-.12*cut*fall*sky;
                }
                else
                {
                    bool bunk=at.x>_FenRoom.z-100;
                    float2 q=at-float2(bunk?_FenRoom.z:_FenRoom.y,bunk?144:132);
                    float proj=q.x+side*q.y-9;
                    half slit=1-smoothstep(6,18,abs(abs(proj)-13));
                    float2 offset=q/float2(104,79);
                    soft=saturate(1-dot(offset,offset));
                    light=(.04+.16*slit)*soft;
                    shadow=.07+.20*(1-soft);
                }
                half tint=(light+.019*soft)*sky*(1-.48*fixture)*.72;
                half dark=saturate(shadow+.04*rain)*(1-.38*night)*(1-.72*tint);
                half moon=soft*night*.070;
                half3 warm=lerp(half3(1,.84,.55),half3(1,.52,.24),amber);
                half3 cool=half3(.022,.026,.055);
                half opacity=tint+dark+moon;
                return half4((cool*dark+warm*tint+half3(.25,.57,.73)*moon)/max(.001,opacity),opacity);
            }

            half4 frag(Output i):SV_Target
            {
                float2 cell = (floor(i.uv*_MainTex_TexelSize.zw)+.5)*_MainTex_TexelSize.xy;
                half4 sampleCell = tex2D(_MainTex,cell);
                UNITY_BRANCH
                if(_Air.x==5 && _FenRoom.w>0 && sampleCell.a<.5)
                {
                    // Unfiltered exposure first. A covered cell has no air.
                    // Neither a blank slot nor a pool may receive this light.
                    clip(min(sampleCell.r-.01,.08-sampleCell.r));
                    float2 size=_MainTex_TexelSize.zw*float2(16,24);
                    float2 q=floor(i.uv*size)+.5;
                    return linen(float2(q.x,size.y-q.y),step(.035,sampleCell.r));
                }
                UNITY_BRANCH
                if(sampleCell.a<.5 && _Air.x==3 && _GroveRoom.z==6 && (_GroveRoom.w>=5 && _GroveRoom.w<=9))
                {
                    // Test the unfiltered cell centre first. Edge filtering is
                    // reserved for shadow softness on a disclosed floor.
                    clip(tex2D(_GroveDepth,cell).r-.98);
                    float2 extent=_MainTex_TexelSize.zw*float2(16,24);
                    float2 q=floor(i.uv*extent)+.5;
                    half4 depth=tex2D(_GroveDepth,q/extent);
                    float2 at=float2(q.x,extent.y-q.y);
                    half stripe=HallWindows(at+_Air.w,at,_GroveDrift.xy,_GroveDrift.w,_Wind.z);
                    half moon=_GroveLight.x;
                    half warm=(1-moon)*stripe;
                    half blue=moon*stripe;
                    half shade=(.205-.242*stripe+.39*depth.g)*(.93-.31*moon);
                    half gleam=(.105*warm+.069*blue)*(1-depth.g)*(1-.6*depth.a);
                    half opacity=saturate(shade)+gleam;
                    half3 tint=lerp(half3(1,.82,.50),half3(.41,.67,.90),moon);
                    half3 fill=half3(.017,.022,.051);
                    if(_GroveRoom.w==6 || _GroveRoom.w==7)
                    {
                        half lamp=_GroveRoom.w==7?1.28*FireOnCloth(at,_Seconds):LampOnPage(at);
                        half3 core=_GroveRoom.w==7?half3(1,.355,.054):half3(1,.573,.19);
                        half amber=lamp*(.066+.074*moon)*(1-.49*depth.g);
                        half dark=saturate(shade)*saturate(1-.86*lamp);
                        opacity=dark+gleam+amber;
                        return half4((fill*dark+tint*gleam+core*amber)/max(.001,opacity),opacity);
                    }
                    return half4(lerp(fill,tint,gleam/max(.001,opacity)),opacity);
                }
                // Only wet, disclosed floors participate in the reflection.
                // Sample the unfiltered centre. Covered land and fog stay out.
                UNITY_BRANCH
                if(sampleCell.a<.5 && _Air.x==3 && _GroveRoom.z==6 && _GroveRoom.w==0)
                    clip(tex2D(_GroveDepth,cell).b-.99);
                else clip(sampleCell.a-.5);
                float2 size=_MainTex_TexelSize.zw*float2(16,24);
                float2 uv=(floor(i.uv*size)+.5)/size;
                UNITY_BRANCH
                if (_ArchiveWater>.5 && sampleCell.b>.99)
                    return archiveRiver(uv,size);
                UNITY_BRANCH
                if (_Air.x == 6) return desert(cell,uv,size,sampleCell);
                float2 p=float2(uv.x,1-uv.y)*size+_Air.w;
                float2 wind=_Seconds*_Wind.xy;
                float2 d=float2(5,5)/size;
                half edge;
                // The grove and fen use bilinear filtering. With a point mask
                // the far-side samples stay inside this exposed cell (alpha 1).
                UNITY_BRANCH
                if (_Air.x == 3 || _Air.x == 5)
                {
                    edge=tex2D(_MainTex,uv+float2(d.x,0)).a*tex2D(_MainTex,uv-float2(d.x,0)).a
                        *tex2D(_MainTex,uv+float2(0,d.y)).a*tex2D(_MainTex,uv-float2(0,d.y)).a;
                }
                else
                {
                    d *= sign(uv-cell);
                    edge=tex2D(_MainTex,uv+float2(d.x,0)).a*tex2D(_MainTex,uv+float2(0,d.y)).a;
                }
                UNITY_BRANCH
                if (_Air.x == 5) return fen(p,uv,edge,sampleCell.r);
                half a = 0;
                half3 rgb = 0;
                if (_Air.x < .5)
                {
                    // Broad passing shadows, leaving the sunny gaps untouched.
                    float2 s=float2(.012,.023);
                    half n=field(p*s,wind*s*14);
                    a=smoothstep(.41,.79,n)*.28;
                    rgb=half3(.005,.013,.020);
                }
                else if (_Air.x < 1.5 || _Air.x > 3.5)
                {
                    // Low, torn banks over the foothills. Summit cloud is deeper,
                    // whiter and split into separate sunlit shelves.
                    bool high=_Air.x>3.5;
                    float2 s=high?float2(.011,.034):float2(.013,.073);
                    float2 q=p*s;
                    q.y+=.42*tex2D(_Grain,(p-wind*4)/float2(2400,4000)).a;
                    half n=field(q,wind*s*(high?10:6));
                    half rim=smoothstep(.54,.82,n);
                    a=smoothstep(.43,.84,n)*(high?.35:.18);
                    // Let the darkest wing and beak pixels hold through a
                    // passing summit bank. Ease back to the ordinary cloud
                    // before the edge of this visible cell.
                    if (high && sampleCell.b > .5)
                    {
                        float2 local=(uv-cell)*_MainTex_TexelSize.zw;
                        a*=lerp(.19,1,smoothstep(.055,.25,dot(local,local)));
                    }
                    rgb=high ? lerp(half3(.32,.50,.60),half3(.84,.93,.94),rim)
                             : lerp(half3(.13,.25,.23),half3(.36,.53,.46),rim);
                }
                else if (_Air.x < 2.5)
                {
                    // Thin strata lift off the salt only at Height. Warm
                    // scudding dust continues in cooler hours.
                    float2 s=float2(.013,.076);
                    half n=field(p*s,wind*s*24);
                    half mirage=tex2D(_Grain,float2(p.x*.043,p.y*.56+_Seconds*4.5)/64).a;
                    a=.17*smoothstep(.48,.83,n)+_Air.z*.16*smoothstep(.70,.97,mirage)*smoothstep(.4,.75,n);
                    rgb=lerp(half3(.70,.34,.095),half3(1,.86,.55),mirage);
                }
                else
                {
                    return grove(p,uv,cell,edge,sampleCell);
                }
                // Feather into the visible side of cover and sight edges.
                half opacity=floor(a*36+.5)/36;
                return half4(rgb,opacity*_Air.y*lerp(.4,1,edge));
            }
            ENDCG
        }
    }
}
