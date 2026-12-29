Shader "Hidden/CavesOfOoo/NearbyOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Body", 2D) = "white" {}
        _Box ("Atlas", Vector) = (0,0,1,1)
        _Flip ("Facing", Vector) = (1,1,1,1)
        _Mode ("Mode",Float) = 0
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
            float4 _MainTex_TexelSize, _Box, _Flip;
            float _Mode;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Input i)
            {
                Output o;
                float2 signOfCorner = sign(i.uv-(_Box.xy+_Box.zw*0.5)*_MainTex_TexelSize.xy);
                i.vertex.xy=(i.vertex.xy+signOfCorner/16.0)*_Flip.xy;
                o.vertex=UnityObjectToClipPos(i.vertex);
                o.uv=i.uv+signOfCorner*_MainTex_TexelSize.xy;
                return o;
            }
            float body(float2 p)
            {
                float2 offset=p-_Box.xy;
                if(any(offset<0) || any(offset>=_Box.zw)) return 0;
                return step(0.74,tex2D(_MainTex,p*_MainTex_TexelSize.xy).a);
            }
            half4 frag(Output i):SV_Target
            {
                float2 p=floor(i.uv*_MainTex_TexelSize.zw)+0.5;
                if(body(p)>0) discard;
                float edge=max(max(body(p+float2(1,0)),body(p-float2(1,0))),max(body(p+float2(0,1)),body(p-float2(0,1))));
                return half4(.48,.91,.73,edge*.38);
            }
            ENDCG
        }
    }
}
