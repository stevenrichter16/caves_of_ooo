Shader "Hidden/CavesOfOoo/SoddenBridge"
{
    Properties
    {
        [PerRendererData] _MainTex ("Timber", 2D) = "white" {}
        _WetShelf ("Night on high turf",Float) = -1
        _MaskTex ("Lighting mask", 2D) = "white" {}
        _NormalMap ("Normal map", 2D) = "bump" {}
        _FenBank ("Disclosed spans", 2D) = "black" {}
        _Feet ("Walker below", Vector) = (-100,-100,0,0)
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
                float2 pixel : TEXCOORD4;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            TEXTURE2D(_FenBank);
            SAMPLER(sampler_FenBank);
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float4 _Feet;
                float _WetShelf;
                float4x4 _WorldToMap;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o = CommonLitVertex(v);
                o.color = v.color * unity_SpriteColor;
                o.pixel = mul(_WorldToMap,float4(TransformObjectToWorld(v.positionOS),1)).xy*16;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 beam = CommonLitFragment(i,i.color);
                if (_WetShelf==0) return beam;
                float2 d = floor(i.pixel)+.5-_Feet.xy;
                if (_WetShelf<0 && (abs(d.x)>30 || d.y>34 || d.y< -16)) return beam;
                // A painted top extends into the next row. Recover the
                // owning 16x48 slice before testing its disclosed support.
                float row = fmod(floor(i.uv.y*_MainTex_TexelSize.w),48);
                float2 origin = float2(floor(i.pixel.x/16),round((i.pixel.y-row)/24));
                float support = SAMPLE_TEXTURE2D(_FenBank,sampler_FenBank,(origin+.5)/float2(80,25)).a;
                if (_WetShelf>0)
                {
                    // Use the actual shelf's disclosed support. The projected
                    // rim can sit a row north of the square that owns it.
                    if (round(255*support)!=3) return beam;
                    half3 pigment=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                    half brick=smoothstep(.008h,.085h,pigment.r-1.12h*pigment.g);
                    half value=dot(pigment,half3(.36,.59,.05));
                    // Light breaks at tuft tips and split bindings.
                    // Keep the wet cut below them dark and warm.
                    half3 reflection=lerp(half3(.052,.171,.22),half3(.26,.096,.068),brick);
                    half wet=smoothstep(.155h,.4h,value);
                    beam.rgb+=(value*reflection+half3(.065,.092,.121)*wet)*_WetShelf;
                    return beam;
                }
                if (support < .5/255) return beam;
                // Reveal the water at the walker's feet and let the grain
                // reappear a plank at a time, without fading the far deck.
                float cut = smoothstep(-16,-5,d.y)*(1-smoothstep(21,34,d.y));
                float strip = floor(i.pixel.x*.25)*4+2;
                cut *= 1-smoothstep(10,28,abs(strip-_Feet.x));
                beam.a *= 1-.96*cut;
                return beam;
            }
            ENDHLSL
        }
    }
}
