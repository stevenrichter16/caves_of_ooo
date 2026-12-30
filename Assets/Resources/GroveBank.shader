Shader "Hidden/CavesOfOoo/GroveBank"
{
    Properties
    {
        [PerRendererData] _MainTex ("Bank", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _Feet ("Walker on the low road", Vector) = (-100,-100,0,0)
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Feet;
                float4x4 _WorldToMap;
            CBUFFER_END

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
                half4 turf = CommonUnlitFragment(i,i.color);
                // Follow the native step across tile seams. The bottom two
                // pixels overlap the boots, keeping them on the low road.
                float2 d = floor(i.pixel) + .5 - _Feet.xy;
                half side = 1 - smoothstep(6,15,abs(d.x));
                half body = smoothstep(1.5,4,d.y) * (1 - smoothstep(20,25,d.y));
                turf.a *= 1 - .93h * side * body;
                return turf;
            }
            ENDHLSL
        }
    }
}
