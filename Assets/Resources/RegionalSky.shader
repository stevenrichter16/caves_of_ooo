Shader "Hidden/CavesOfOoo/RegionalSky"
{
    Properties
    {
        [PerRendererData] _MainTex ("Open air", 2D) = "black" {}
        _Grain ("Cloud grain", 2D) = "white" {}
        _Air ("Sky, daylight, heat, phase", Vector) = (0,1,0,0)
        _GroveLight ("Nightfall, rain, setting sun, travel", Vector) = (0,0,0,0)
        _Wind ("Direction", Vector) = (-1,0,0,0)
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
            sampler2D _MainTex, _Grain;
            float4 _MainTex_TexelSize, _Air, _Wind, _GroveLight;
            float _Seconds;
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

            half4 grove(float2 p, float2 uv, half edge, half localLight)
            {
                half night = _GroveLight.x;
                half wet = _GroveLight.y;
                half twilight = 4 * night * (1 - night);

                // Raking light follows the upper-left highlights on the bark.
                // The long openings stay put while leaves tremble across them.
                float2 q = float2(p.x - .43*p.y, p.y);
                float2 sway = _Wind.xy * _GroveLight.w;
                half canopy = field(p*float2(.017,.030), sway*float2(.011,.016));
                half shaft = field(q*float2(.041,.004), sway*float2(.017,.002));
                half leaf = tex2D(_Grain,(p*float2(.15,.24) - sway*.19)/64).a;
                half opening = smoothstep(.43,.80,canopy*.62 + shaft*.38);
                half beam = smoothstep(.48,.85,shaft) * (.36 + .64*opening);
                half fleck = smoothstep(.66,.80,leaf) * smoothstep(.38,.69,canopy);

                half3 horizon = lerp(half3(.97,.56,.32),half3(1,.36,.12),_GroveLight.z);
                half3 sun = lerp(half3(.84,.68,.24),horizon,twilight);
                half3 moon = half3(.15,.35,.57);
                half3 ray = lerp(sun, moon, smoothstep(.50,.94,night));
                ray = lerp(ray,half3(.24,.44,.48),wet*.86);
                half light = (.145*beam + .038*opening + .12*fleck*(.19+beam))
                    * (1-.72*wet) * (1-.59*night);
                half shade = (.22 + .11*wet + .09*night) * (1-opening) * (1-beam);
                half3 cool = lerp(half3(.001,.007,.012),half3(.005,.003,.022),twilight);

                // The moving stem and its reflection share a 3/8 Hz pulse.
                // Offset the pool towards the roots, keeping its centre clear.
                half3 lamp = tex2D(_MainTex,uv+float2(0,.21)*_MainTex_TexelSize.xy).rgb;
                // Bilinear neighbours must not spill around an occluder.
                lamp *= step(.5/255,localLight);
                float a = _Seconds * 2.35619449;
                half pulse = dot(2*lamp.gb-lamp.rr,half2(sin(a),cos(a)));
                half spill = (lamp.r + .14*pulse) * (.058 + .134*night + .032*wet)
                           * (.68 + leaf*.35);
                // Leave the violet stem in silhouette. Light gathers in a
                // shallow ellipse just under the roots, broken by the loam.
                float2 local = frac(uv*_MainTex_TexelSize.zw) - .5;
                half source = smoothstep(.70,.98,localLight);
                half stem = source*(1-smoothstep(.08,.42,abs(local.x)))
                                  *(1-smoothstep(.27,.50,abs(local.y)));
                half foot = (1 - smoothstep(.08,.5,length(float2(local.x,(local.y+.37)*3.6))))
                          * smoothstep(.80,.96,lamp.r);
                light *= 1-.74*stem;
                spill *= 1-.95*stem;
                spill += foot*(.04+.11*night)*(.65+leaf);
                half3 glow = lerp(half3(.009,.26,.26),half3(.16,.88,.46),lamp.r*lamp.r);
                shade *= 1-lamp.r;
                half opacity = shade + light + spill;
                half3 tint = (shade*cool + ray*light + glow*spill)/max(.001,opacity);
                return half4(tint, (floor(opacity*64+.5)/64) * lerp(.48,1,edge));
            }

            half4 frag(Output i):SV_Target
            {
                float2 cell = (floor(i.uv*_MainTex_TexelSize.zw)+.5)*_MainTex_TexelSize.xy;
                half4 sampleCell = tex2D(_MainTex,cell);
                clip(sampleCell.a-.5);
                float2 size=_MainTex_TexelSize.zw*float2(16,24);
                float2 uv=(floor(i.uv*size)+.5)/size;
                float2 p=float2(uv.x,1-uv.y)*size+_Air.w;
                float2 wind=_Seconds*_Wind.xy;
                float2 d=float2(5,5)/size;
                half edge=tex2D(_MainTex,uv+float2(d.x,0)).a*tex2D(_MainTex,uv-float2(d.x,0)).a
                         *tex2D(_MainTex,uv+float2(0,d.y)).a*tex2D(_MainTex,uv-float2(0,d.y)).a;
                half a;
                half3 rgb;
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
                    // Low, torn banks over peat. Summit cloud is deeper,
                    // whiter and split into separate sunlit shelves.
                    bool high=_Air.x>3.5;
                    float2 s=high?float2(.011,.034):float2(.013,.073);
                    float2 q=p*s;
                    q.y+=.42*tex2D(_Grain,(p-wind*4)/float2(2400,4000)).a;
                    half n=field(q,wind*s*(high?10:6));
                    half rim=smoothstep(.54,.82,n);
                    a=smoothstep(.43,.84,n)*(high?.35:.18);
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
                    return grove(p,uv,edge,sampleCell.r);
                }
                // Feather into the visible side of cover and sight edges.
                half opacity=floor(a*36+.5)/36;
                return half4(rgb,opacity*_Air.y*lerp(.4,1,edge));
            }
            ENDCG
        }
    }
}
