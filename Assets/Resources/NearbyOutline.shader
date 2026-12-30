Shader "Hidden/CavesOfOoo/NearbyOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Body", 2D) = "white" {}
        _ContourAlpha ("Minimum outline coverage", Float) = 0.74
        _Box ("Atlas", Vector) = (0,0,1,1)
        _NearbyFacing ("Facing", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Box, _NearbyFacing;
            float _ContourAlpha;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Input i)
            {
                Output o;
                float2 signOfCorner = sign(i.uv-(_Box.xy+_Box.zw*0.5)*_MainTex_TexelSize.xy);
                i.vertex.xy=(i.vertex.xy+signOfCorner/16.0)*_NearbyFacing.xy;
                o.vertex=UnityObjectToClipPos(i.vertex);
                o.uv=i.uv+signOfCorner*_MainTex_TexelSize.xy;
                return o;
            }
            float coverage(float2 p)
            {
                float2 offset=p-_Box.xy;
                if(any(offset<0) || any(offset>=_Box.zw)) return 0;
                return tex2D(_MainTex,p*_MainTex_TexelSize.xy).a;
            }
            half4 frag(Output i):SV_Target
            {
                float2 p=floor(i.uv*_MainTex_TexelSize.zw)+0.5;
                // Preserve the visible ink, including the silk itself. Only
                // the surrounding contour changes for the spider's web.
                if(coverage(p)>=0.74) discard;
                float edge=max(max(coverage(p+float2(1,0)),coverage(p-float2(1,0))),
                               max(coverage(p+float2(0,1)),coverage(p-float2(0,1))));
                return half4(.48,.91,.73,step(_ContourAlpha,edge)*.38);
            }
            ENDCG
        }
    }
}
