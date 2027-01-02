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
            #pragma multi_compile_local _ MARKET_TURF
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
                float _MarketWet;
            CBUFFER_END
            #include "GroveLowRoad.hlsl"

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
                #if MARKET_TURF
                bool bare = abs(i.color.a-253.0/255.0)<.002;
                if (bare) i.color.a=1;
                #endif
                half4 turf = CommonUnlitFragment(i,i.color);
                #if MARKET_TURF
                // Short horizontal catches in the tops of the moss. Attached
                // to the lifted world so no ripple slides when the camera does.
                if (bare && _MarketWet>=0 && turf.g>turf.r)
                {
                    float2 p=floor(i.pixel);
                    float2 cluster=floor(p/float2(12,6));
                    float3 h=frac(cluster.xyx*float3(.1031,.1030,.0973));
                    h+=dot(h,h.yzx+33.33);
                    float3 q=frac((h.xxy+h.yzz)*h.zyx);
                    float t=frac(_MarketWet*(.68+q.y*.43)+q.z);
                    float2 spot=abs(p-cluster*float2(12,6)-floor(q.xy*float2(8,6))-float2(2,0));
                    half lit=(spot.y<.5 && spot.x<=1+q.x*2 && q.z<.32)?saturate(1-abs(t-.16)*6):0;
                    turf.rgb=turf.rgb*half3(.93,.98,1.08)+half3(.16,.22,.23)*lit;
                }
                #endif
                // Follow the native step across tile seams. The bottom two
                // pixels overlap the boots, keeping them on the low road.
                turf.a *= GroveLowRoad(i.pixel,_Feet.xy,false);
                return turf;
            }
            ENDHLSL
        }
    }
}
