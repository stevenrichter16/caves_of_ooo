Shader "Hidden/CavesOfOoo/WetGround"
{
    Properties
    {
        [PerRendererData] _MainTex ("Exposed surfaces", 2D) = "black" {}
        _Grain ("Rain wash", 2D) = "white" {}
        _Origin ("World offset, painted banks", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Grain;
            float4 _MainTex_TexelSize, _Origin;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }

            // All noise and reflections are fixed to world pixels. Four channels
            // of the small mask describe pool, hard surface, sand and exposure.
            half4 frag(Output i):SV_Target
            {
                half4 cell=tex2D(_MainTex,i.uv);
                clip(cell.a-.5);
                float2 dim=_MainTex_TexelSize.zw * float2(16,24);
                float2 p=floor(i.uv*dim)+_Origin.xy;
                // Point-filtered mask. At four pixels of reach, only the
                // nearer edge of each 16x24 cell can cross into water. The
                // opposite sample always equals cell.r and cancels below.
                float2 edge=sign(frac(i.uv*_MainTex_TexelSize.zw)-.5)*(4.0/dim);
                half shore=max(tex2D(_MainTex,i.uv+float2(edge.x,0)).r,
                               tex2D(_MainTex,i.uv+float2(0,edge.y)).r) * (1-cell.r)*(1-_Origin.z);
                // Long shallow dips catch more sky. Broken horizontal marks
                // suggest light on a film, without drawing new pool outlines.
                half hollow=tex2D(_Grain,p*float2(.020,.042)/64).r;
                half mottling=tex2D(_Grain,p*float2(.075,.125)/64).g;
                half broken=tex2D(_Grain,p*float2(.23,.44)/64).b;
                half glint=tex2D(_Grain,float2(p.x*.16,p.y+.5)/64).a;
                half pool=.50*hollow+.31*mottling+.19*broken+shore*.09;
                half wet=floor(saturate(pool)*8)*.125;
                half film=smoothstep(.58,.80,pool);
                half sheen=step(.73,glint)*step(.63,pool)*(.4+.6*broken);
                // Cool, dark soaked earth. Sand keeps a warm ochre undertone.
                half3 soil=lerp(half3(.002,.009,.016),half3(.087,.027,.010),cell.b);
                half a=.25+.47*wet+.09*shore;
                half3 sky=half3(.12,.235,.31);
                half reflection=film*(.27+.17*cell.g)+sheen*(.44+.16*cell.g);
                half3 rgb=lerp(soil,sky,reflection);
                half3 water=lerp(half3(.009,.045,.078),half3(.085,.225,.30),.16*wet+.40*sheen);
                return half4(lerp(rgb,water,cell.r),lerp(a,.48,cell.r));
            }
            ENDCG
        }
    }
}
