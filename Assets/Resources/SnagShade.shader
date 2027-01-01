Shader "Hidden/CavesOfOoo/SnagShade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ground shadow", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _ShadePage ("First slot, count, width and height", Vector) = (0,0,0,0)
        _Wind ("Direction, strength, phase", Vector) = (0,0,0,0)
        _Seconds ("Presentation time", Float) = 0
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
            #include "FoliageGust.hlsl"
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _ShadePage, _Wind;
                float _Seconds;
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

            // Read a point in the original 48 x 48 drawing. Its six slots can
            // straddle an atlas row. Sample only that drawing, never a neighbour.
            half4 Ink(float2 location, float first, float2 grid)
            {
                float2 tile = (clamp(location,0,47)+.5)/float2(16,24);
                float slot = first + dot(floor(tile),float2(1,3));
                float2 at = frac(tile);
                at.y = 1-at.y;
                float2 uv = (float2(fmod(slot,grid.x),floor(slot/grid.x))+at)/grid;
                half4 c = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
                return half4(c.rgb*c.a,c.a);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Use the original unlit pass for masonry, contact marks
                // and other sheets, including the frozen last-seen terrain.
                float2 atlas = _MainTex_TexelSize.zw;
                const float2 size = float2(16,24);
                float2 grid = round(atlas/size);
                float2 tile = i.uv*grid;
                float slot = dot(floor(tile),float2(1,grid.x));
                float index = fmod(slot,max(1,_ShadePage.y))-_ShadePage.x;
                if (atlas.x!=_ShadePage.z || (atlas.y!=_ShadePage.w && 2*atlas.y!=_ShadePage.w)
                    || index<0 || index>=6 || _Wind.z<=0) return CommonUnlitFragment(i,i.color);

                float2 offset = float2(fmod(index,3),floor(index/3));
                float2 root = floor(i.pixel/size)+float2(1-offset.x,offset.y);
                float2 q = floor(frac(tile)*size);
                q.y = 23-q.y;
                q += offset*size;
                // Moss and trailing branches yield. Hold the trunk in
                // place. The neutral shadow has its darkest ink at (25,21).
                float edge = smoothstep(5,18,length((q-float2(25,21))*float2(1,1.5)));
                float2 lean = FoliageLean(root*size+float2(8,54),8,1.18,_Seconds,_Wind);
                float2 p = q - clamp(lean*float2(1.9,-.95),-2,2)*edge;
                float2 base = floor(p);
                half2 t = frac(p);
                float first = slot-index;
                half4 ink = lerp(lerp(Ink(base,first,grid),Ink(base+float2(1,0),first,grid),t.x),
                                 lerp(Ink(base+float2(0,1),first,grid),Ink(base+1,first,grid),t.x),t.y);
                return half4(ink.rgb/max(ink.a,.001h),ink.a)*i.color;
            }
            ENDHLSL
        }
    }
}
