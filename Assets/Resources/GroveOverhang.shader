Shader "Hidden/CavesOfOoo/GroveOverhang"
{
    Properties
    {
        _TreeWind ("Foliage direction, strength and phase", Vector) = (0,0,0,0)
        _Seconds ("Presentation clock", Float) = 0
        _MainTex ("Elder atlas", 2D) = "black" {}
        _Sight ("Disclosed receivers", 2D) = "black" {}
        _Grain ("Foliage grain", 2D) = "white" {}
        _Exposure ("Disclosed lamps", 2D) = "black" {}
        _GroveRoom ("Clearing, formation and layout", Vector) = (0,0,0,0)
        _GroveRoof ("Roof silhouette", 2D) = "black" {}
        [HideInInspector] _TreeProfiles ("Tree silhouettes", 2D) = "black" {}
        _GroveDepth ("Canopy", 2D) = "black" {}
        _Tint ("Wood light", Color) = (1,1,1,1)
        _Focus ("Traveler", Vector) = (-100,-100,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Sight, _Grain, _Exposure, _GroveDepth;
            float4 _GroveLight, _GroveDrift, _Wind, _GroveRoom;
            float4 _TreeWind;
            float _Seed, _Seconds;
            #include "GroveCanopy.cginc"
            float4 _MainTex_TexelSize, _Sight_TexelSize, _Focus;
            half4 _Tint;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float2 pixel:TEXCOORD1; };
            Output vert(Input v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.pixel = v.vertex.xy * 16;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half4 wood = tex2D(_MainTex,i.uv) * _Tint;
                clip(wood.a-.001);
                float2 p = floor(i.pixel)+.5;
                float2 tile = p/float2(16,24);
                float2 cell = (floor(tile)+.5)*_Sight_TexelSize.xy;
                float height = floor(i.uv.y*_MainTex_TexelSize.w)+.5;
                float2 south = float2(0,_Sight_TexelSize.y);
                // At ground level the rear roots still receive the full sky.
                // Ease into the wood light over those pixels without painting
                // over another plant or the lifted edge of adjacent paving.
                if (height < 24)
                {
                    if (tex2D(_Sight,cell).b > .25 || tex2D(_Sight,cell-south).b > .75) discard;
                    wood.a *= smoothstep(2,24,height);
                }
                else if (height < 42 && tex2D(_Sight,cell-south).b > .75) discard;

                // An uninterrupted moving opening follows the actual feet.
                // Neither loot nor disclosed creatures should disappear in wood.
                float2 delta = p-_Focus.xy;
                half behind = smoothstep(14,32,height-delta.y);
                half opening = (1-smoothstep(13,34,length(delta*float2(1,.84))))*behind;
                float2 uv = tile*_Sight_TexelSize.xy;
                half4 around = tex2D(_Sight,uv);
                half raised = tex2D(_Sight,uv-.75*south).g;
                half item = smoothstep(.01,.28,max(around.r,raised));
                wood.a *= 1-max(opening,item);

                // Use the same drifting canopy as the floor. Wood catches a
                // little reflected light, never the lamp stem, mist or spores.
                float2 north = float2(p.x,_Sight_TexelSize.w*24-p.y)+_Seed;
                half shaft, cloud;
                half2 roof;
                half cover = tex2D(_GroveDepth,uv).r;
                half gap = GroveOpening(north,north-_Seed,_GroveDrift.xyz,cover,_Wind.xyz,shaft,cloud,roof);
                half sun = gap*shaft*(1-.8*_Wind.z)*(1-_GroveLight.x);
                half lamp = tex2D(_Exposure,uv).r;
                half shade = .84+.14*gap-.08*cloud-.09*cover;
                wood.rgb *= shade + sun*half3(.29,.19,.08)
                    + lamp*(.17+.42*_GroveLight.x)*half3(.15,.95,.84);
                // Only a disclosed foot owns wood. Its silhouette recedes into
                // fog continuously without ever sampling the hidden terrain.
                wood.rgb = lerp(half3(.003,.009,.017),wood.rgb,.18+.82*around.a);
                wood.a *= .64+.36*around.a;
                return wood;
            }
            ENDCG
        }
    }
}
