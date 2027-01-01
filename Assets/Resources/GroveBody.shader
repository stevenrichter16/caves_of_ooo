Shader "Hidden/CavesOfOoo/GroveBody"
{
    Properties
    {
        [PerRendererData] _MainTex ("Body", 2D) = "white" {}
        _Exposure ("Open air and lamp phase", 2D) = "black" {}
        _Bowers ("Submitted ground cover", 2D) = "black" {}
        _GroveRoom ("Clearing, formation and layout", Vector) = (0,0,0,0)
        _GroveRoof ("Roof silhouette", 2D) = "black" {}
        [HideInInspector] _TreeProfiles ("Tree silhouettes", 2D) = "black" {}
        _GroveDepth ("Canopy and shade", 2D) = "black" {}
        _Grain ("Cloud grain", 2D) = "white" {}
        _Wind ("Wind and cloud cover", Vector) = (0,0,0,0)
        _GroveLight ("Nightfall, rain, setting sun, travel", Vector) = (0,0,0,0)
        _GroveDrift ("Cloud drift", Vector) = (0,0,0,0)
        _TreeWind ("Foliage direction, strength and phase", Vector) = (0,0,0,0)
        _Seed ("Sky offset", Float) = 0
        _Seconds ("Presentation clock", Float) = 0
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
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
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float2 pixel : TEXCOORD1;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            sampler2D _Grain, _Exposure, _GroveDepth, _Bowers;
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Wind, _TreeWind, _GroveLight, _GroveDrift, _Exposure_TexelSize, _GroveRoom;
                float4x4 _WorldToMap;
                float _Seed, _Seconds;
            CBUFFER_END
            #include "GroveCanopy.cginc"

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                SetUpSpriteInstanceProperties();
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(v);
                o.color = v.color * _Color * unity_SpriteColor;
                o.pixel = mul(_WorldToMap,float4(TransformObjectToWorld(v.positionOS),1)).xy * 16;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 body = CommonUnlitFragment(i,i.color);
                // Tangents follow screen left even when SpriteRenderer flips the body.
                // Use only neighbouring alpha. The edge stays INSIDE the native ink.
                float2 across = float2(sign(ddx(i.uv.x)) * _MainTex_TexelSize.x,0);
                float2 up = float2(0,_MainTex_TexelSize.y);
                if (body.a <= 0) return body;
                float2 pixel = floor(i.pixel) + .5;
                float2 tile = pixel / float2(16,24);
                float2 cell = (floor(tile)+.5)*_Exposure_TexelSize.xy;
                half4 local = tex2D(_Exposure,cell);
                if (any(cell < 0) || any(cell > 1)) return body;
                if (local.a < .5)
                {
                    // The summer bower really shelters the ground. Keep the
                    // sky, mist and rain out. Borrow only the reflected light
                    // of an actually submitted leaf patch under the body.
                    float slice = round(tex2D(_Bowers,cell).r*255)-18;
                    if (slice >= 0 && slice < 9 && _GroveLight.x < 1)
                    {
                        float drift = BowerDrift(floor(tile),slice,_Seconds,_TreeWind);
                        half leaf = tex2D(_Grain,(pixel-float2(drift,0))*.0035).a;
                        half light = smoothstep(.44,.78,leaf);
                        half gloss = smoothstep(.52,.94,max(body.r,max(body.g,body.b)));
                        half shade = (.39-.14*light)*(1-.39*gloss)*(1-_GroveLight.x)*(1-.36*_Wind.z);
                        body.rgb *= 1-shade*half3(1,.81,.46);
                    }
                    return body;
                }

                half top = 1-SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+up).a;
                half left = 1-SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv-across).a;
                half right = 1-SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+across).a;
                // The catalog's 4x16 body and 4x4 cast grids pack frames
                // edge-to-edge. An adjacent pose must not erase a highlight.
                float2 sheet = _MainTex_TexelSize.zw;
                if (sheet.x == 64 && (sheet.y == 384 || sheet.y == 96))
                {
                    float2 at = floor(frac(i.uv*sheet/float2(16,24))*float2(16,24));
                    float column = across.x < 0 ? 15-at.x : at.x;
                    left = column < .5 ? 1 : left;
                    right = column > 14.5 ? 1 : right;
                    top = at.y > 22.5 ? 1 : top;
                }
                // Light falls from the east at first and recedes to the west.
                half side = saturate(_GroveDrift.w);
                half rim = max(top,.68*lerp(left,right,side));
                float2 uv = tile * _Exposure_TexelSize.xy;
                float2 p = float2(pixel.x,24*_Exposure_TexelSize.w-pixel.y)+_Seed;
                half2 depth = tex2D(_GroveDepth,uv).rg;
                half shaft, cloud;
                half2 roof;
                half gap = GroveOpening(p,p-_Seed,_GroveDrift.xyz,depth.r,_Wind.xyz,shaft,cloud,roof);
                half night = _GroveLight.x;
                half sun = gap*(1-depth.g)*(1-.76*_Wind.z)*(1-night);
                half3 gold = lerp(half3(1,.67,.20),half3(1,.36,.09),4*night*(1-night)*_GroveLight.z);
                // Keep the face dark and do not bleach bright eyes or highlights.
                half value = max(body.r,max(body.g,body.b));
                half pigment = smoothstep(.022,.25,value)*(1-smoothstep(.69,.98,value));
                half3 bounce = rim * (.012+night*.012) * half3(.36,.69,1);
                half glint = _GroveRoom.z > 0 ? .076*shaft*rim : 0;
                bounce += gold*sun*(.063*rim+.095*pigment+glint);
                if (local.r > .5/255)
                {
                    half3 lamp = tex2D(_Exposure,uv+float2(0,.21)*_Exposure_TexelSize.xy).rgb;
                    float a = _Seconds * 2.35619449;
                    half pulse = dot(2*lamp.gb-lamp.rr,half2(sin(a),cos(a)));
                    half reflected = (lamp.r+.17*pulse)*(.068+.125*night);
                    half edge = .52*max(left,right);
                    if (_GroveRoom.z > 0)
                    {
                        float2 stepX = float2(_Exposure_TexelSize.x,0);
                        half fromEast = tex2D(_Exposure,cell+stepX).r-tex2D(_Exposure,cell-stepX).r;
                        half facing = lerp(left,right,saturate(.5+2*fromEast));
                        edge = .18*max(left,right)+.78*facing;
                    }
                    bounce += half3(.08,.84,.53)*reflected*(edge+.46*pigment);
                }
                body.rgb = GroveBodyShade(body.rgb,p,p-_Seed,depth,gap,cloud,roof.x,_Wind.z,local.r,rim);
                body.rgb += bounce*(1-body.rgb);
                return body;
            }
            ENDHLSL
        }
    }
}
