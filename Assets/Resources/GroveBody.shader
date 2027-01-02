Shader "Hidden/CavesOfOoo/GroveBody"
{
    Properties
    {
        [PerRendererData] _MainTex ("Body", 2D) = "white" {}
        _Exposure ("Open air and lamp phase", 2D) = "black" {}
        _GroveRoom ("Clearing, formation and layout", Vector) = (0,0,0,0)
        _GroveRoof ("Roof silhouette", 2D) = "black" {}
        _GroveDepth ("Canopy and shade", 2D) = "black" {}
        _Grain ("Cloud grain", 2D) = "white" {}
        _Wind ("Wind and cloud cover", Vector) = (0,0,0,0)
        _GroveLight ("Nightfall, rain, setting sun, travel", Vector) = (0,0,0,0)
        _GroveDrift ("Cloud drift", Vector) = (0,0,0,0)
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

            sampler2D _Grain, _Exposure, _GroveDepth;
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Wind, _GroveLight, _GroveDrift, _Exposure_TexelSize, _GroveRoom;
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
                    UNITY_BRANCH
                    if(_GroveRoom.z==6 && (_GroveRoom.w>=5 && _GroveRoom.w<=8) && tex2D(_GroveDepth,cell).r>.98)
                    {
                        float2 at=float2(pixel.x,24*_Exposure_TexelSize.w-pixel.y);
                        half hit=HallWindows(at+_Seed,at,_GroveDrift.xy,_GroveDrift.w,_Wind.z);
                        half occluded=tex2D(_GroveDepth,tile*_Exposure_TexelSize.xy).g;
                        half rim=1-SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+up).a;
                        half3 tint=lerp(half3(1,.82,.51),half3(.41,.67,.90),_GroveLight.x);
                        body.rgb=body.rgb*(.91+.105*hit-.14*occluded)+tint*hit*(.028+.098*rim);
                        if(_GroveRoom.w==6)
                            body.rgb+=half3(1,.62,.21)*LampOnPage(at)*(.038+.14*rim)*(1-.60*occluded);
                        else if(_GroveRoom.w==7)
                            body.rgb+=half3(1,.45,.13)*FireOnCloth(at,_Seconds)*(.092+.23*rim)*(1-.60*occluded);
                    }
                    return body;
                }

                half top = 1-SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+up).a;
                half left = 1-SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv-across).a;
                half right = 1-SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+across).a;
                // The body, cast and Earfold sheets pack frames edge-to-edge.
                // An adjacent pose must not erase a highlight.
                float2 sheet = _MainTex_TexelSize.zw;
                if ((sheet.x == 64 && (sheet.y == 384 || sheet.y == 96)) ||
                    (_GroveRoom.w >= 3 && _GroveRoom.z == 3 && sheet.x == 512))
                {
                    float2 at = floor(frac(i.uv*sheet/float2(16,24))*float2(16,24));
                    float column = across.x < 0 ? 15-at.x : at.x;
                    left = column < .5 ? 1 : left;
                    right = column > 14.5 ? 1 : right;
                    top = at.y > 22.5 ? 1 : top;
                }
                half rim = max(top,.68*left);
                float2 uv = tile * _Exposure_TexelSize.xy;
                float2 p = float2(pixel.x,24*_Exposure_TexelSize.w-pixel.y)+_Seed;
                half2 depth = tex2D(_GroveDepth,uv).rg;
                half shaft, cloud;
                half2 roof;
                half gap = GroveOpening(p,p-_Seed,_GroveDrift.xyz,depth.r,shaft,cloud,roof);
                half night = _GroveLight.x;
                half sun = gap*(1-depth.g)*(1-.76*_Wind.z)*(1-night);
                half3 gold = lerp(half3(1,.67,.20),half3(1,.36,.09),4*night*(1-night)*_GroveLight.z);
                // Keep the face dark and do not bleach bright eyes or highlights.
                half value = max(body.r,max(body.g,body.b));
                half pigment = smoothstep(.022,.25,value)*(1-smoothstep(.69,.98,value));
                half3 bounce = rim * (.012+night*.012) * half3(.36,.69,1);
                bounce += gold*sun*(.063*rim+.095*pigment);
                if (((_GroveRoom.z == 3 && _GroveRoom.w >= 3) ||
                    (_GroveRoom.z == 6 && _GroveRoom.w >= 1)) && local.r > .5/255)
                {
                    half3 tint;
                    float2 delta;
                    half pool = FoldLamp(local.rgb,frac(tile)-.5,p-_Seed,_Seconds,tint,delta);
                    half edge = lerp(right,left,smoothstep(-4,4,delta.x));
                    edge = max(edge,top*smoothstep(-1,6,delta.y));
                    bounce += tint*pool*(.087+.17*night)*(.67*edge+.35*pigment);
                }
                else if (local.r > .5/255)
                {
                    half3 lamp = tex2D(_Exposure,uv+float2(0,.21)*_Exposure_TexelSize.xy).rgb;
                    float a = _Seconds * 2.35619449;
                    half pulse = dot(2*lamp.gb-lamp.rr,half2(sin(a),cos(a)));
                    half reflected = (lamp.r+.17*pulse)*(.068+.125*night);
                    half3 colour = half3(.08,.84,.53);
                    bounce += colour*reflected*(.52*max(left,right)+.46*pigment);
                }
                body.rgb += bounce*(1-body.rgb);
                return body;
            }
            ENDHLSL
        }
    }
}
