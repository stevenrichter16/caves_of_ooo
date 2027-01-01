Shader "Hidden/CavesOfOoo/GroveBank"
{
    Properties
    {
        [PerRendererData] _MainTex ("Bank", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _Feet ("Low road and far side of a span", Vector) = (-100,-100,0,0)
        _Exposure ("Open air and lamp phase", 2D) = "black" {}
        _GroveRoom ("Clearing, formation and layout", Vector) = (0,0,0,0)
        _GroveRoof ("Roof silhouette", 2D) = "black" {}
        [HideInInspector] _TreeProfiles ("Tree silhouettes", 2D) = "black" {}
        _GroveDepth ("Canopy and shade", 2D) = "black" {}
        _Grain ("Cloud grain", 2D) = "white" {}
        _Wind ("Wind and cloud cover", Vector) = (0,0,0,0)
        _GroveLight ("Nightfall, rain, setting sun, travel", Vector) = (0,0,0,0)
        _GroveDrift ("Cloud drift", Vector) = (0,0,0,0)
        _TreeWind ("Foliage direction, strength and phase", Vector) = (0,0,0,0)
        _Seconds ("Presentation clock", Float) = 0
        _Seed ("Sky offset", Float) = 0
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Feet;
                float4 _Wind, _TreeWind, _GroveLight, _GroveDrift, _Exposure_TexelSize, _GroveRoom;
                float _Seed, _Seconds;
                float4x4 _WorldToMap;
            CBUFFER_END
            #include "GroveLowRoad.hlsl"
            #include "GroveCanopy.cginc"

            half3 BankLight(half3 ink, float2 pixel)
            {
                // A bank tile extends up by less than one cell. Require open
                // air at the drawn pixel and its possible southern support.
                // No current light may travel onto last-seen masonry.
                float2 grid = _Exposure_TexelSize.xy;
                float2 tile = pixel / float2(16,24);
                float2 cell = (floor(tile)+.5)*grid;
                if (any(cell < 0) || any(cell > 1) || cell.y < grid.y) return ink;
                half4 air = tex2D(_Exposure,cell);
                if (air.a < .5 || tex2D(_Exposure,cell-float2(0,grid.y)).a < .5) return ink;
                float2 map = float2(pixel.x,24*_Exposure_TexelSize.w-pixel.y);
                half2 depth = tex2D(_GroveDepth,tile*grid).rg;
                half shaft, cloud;
                half2 roof;
                half gap = GroveOpening(map+_Seed,map,_GroveDrift.xyz,depth.r,_Wind.xyz,shaft,cloud,roof);
                half night = _GroveLight.x;
                half sun = (1-night)*(1-.84*_Wind.z);
                half2 projected = GroveCast(map,depth.g,shaft);
                half shade = saturate(.46*(1-gap)+.30*roof.x+.17*depth.r+.18*projected.x+.07*cloud+.32*projected.y);
                // The bank already has the hours of darkness painted into
                // its palette. Keep both the lip and its dark underside.
                ink *= 1-shade*(1-night)*(1-.36*_Wind.z)*(1-.7*air.r)*half3(1,.88,.61);
                half beam = (.085*gap*shaft+.10*roof.y)*sun*(1-projected.x)*(1-roof.x)*(1-.85*projected.y);
                half3 key = lerp(half3(1,.77,.3),half3(1,.38,.13),saturate(-_GroveDrift.w));
                return ink + key*beam*smoothstep(.006,.09,max(ink.r,ink.g))*(1-ink);
            }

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
                // Across the far side of a span a walker in the pool and
                // a walker on the boards otherwise have identical footing.
                turf.a *= _Feet.z > 0 ? GroveWaterline(i.pixel,_Feet.zw,false)
                    : GroveLowRoad(i.pixel,_Feet.xy,false);
                if (_GroveRoom.z > 0 && _GroveLight.x < 1 && turf.a > 0)
                    turf.rgb = BankLight(turf.rgb,floor(i.pixel)+.5);
                return turf;
            }
            ENDHLSL
        }
    }
}
