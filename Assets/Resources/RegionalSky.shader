Shader "Hidden/CavesOfOoo/RegionalSky"
{
    Properties
    {
        [PerRendererData] _MainTex ("Open air", 2D) = "black" {}
        _Grain ("Cloud grain", 2D) = "white" {}
        _Air ("Sky, daylight, heat, phase", Vector) = (0,1,0,0)
        _Wind ("Direction", Vector) = (-1,0,0,0)
        _Seconds ("Presentation clock", Float) = 0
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
            float4 _MainTex_TexelSize, _Air, _Wind;
            float _Seconds;
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }

            // Three overlapping scales, each advancing at its own speed.
            // Break the broad contours into small stepped pixel clusters.
            half field(float2 p, float2 travel)
            {
                half a=tex2D(_Grain,(p-travel)/64).r;
                half b=tex2D(_Grain,(2.7*p-3.2*travel)/64).g;
                half c=tex2D(_Grain,(7.1*p-6.0*travel)/64).b;
                return .57*a+.29*b+.14*c;
            }
            half4 frag(Output i):SV_Target
            {
                clip(tex2D(_MainTex,i.uv).a-.5);
                float2 size=_MainTex_TexelSize.zw*float2(16,24);
                float2 uv=(floor(i.uv*size)+.5)/size;
                float2 p=float2(uv.x,1-uv.y)*size+_Air.w;
                float2 wind=_Seconds*_Wind.xy;
                half a;
                half3 rgb;
                if (_Air.x < .5)
                {
                    // Broad passing shadows, leaving the sunny gaps untouched.
                    float2 s=float2(.012,.023);
                    half n=field(p*s,wind*s*14);
                    a=smoothstep(.41,.79,n)*.28;
                    rgb=half3(.005,.013,.020);
                }
                else if (_Air.x < 1.5 || _Air.x > 3.5)
                {
                    // Low, torn banks over peat. Summit cloud is deeper,
                    // whiter and split into separate sunlit shelves.
                    bool high=_Air.x>3.5;
                    float2 s=high?float2(.011,.034):float2(.013,.073);
                    float2 q=p*s;
                    q.y+=.42*tex2D(_Grain,(p-wind*4)/float2(2400,4000)).a;
                    half n=field(q,wind*s*(high?10:6));
                    half rim=smoothstep(.54,.82,n);
                    a=smoothstep(.43,.84,n)*(high?.35:.18);
                    rgb=high ? lerp(half3(.32,.50,.60),half3(.84,.93,.94),rim)
                             : lerp(half3(.13,.25,.23),half3(.36,.53,.46),rim);
                }
                else if (_Air.x < 2.5)
                {
                    // Thin strata lift off the salt only at Height. Warm
                    // scudding dust continues in cooler hours.
                    float2 s=float2(.013,.076);
                    half n=field(p*s,wind*s*24);
                    half mirage=tex2D(_Grain,float2(p.x*.043,p.y*.56+_Seconds*4.5)/64).a;
                    a=.17*smoothstep(.48,.83,n)+_Air.z*.16*smoothstep(.70,.97,mirage)*smoothstep(.4,.75,n);
                    rgb=lerp(half3(.70,.34,.095),half3(1,.86,.55),mirage);
                }
                else
                {
                    // Shafts of filtered light under the fungal canopy.
                    float2 q=float2(p.x+.39*p.y,p.y);
                    float2 s=float2(.047,.005);
                    half n=field(q*s,wind*s*3);
                    a=smoothstep(.55,.88,n)*.135;
                    rgb=half3(.49,.67,.34);
                }
                // Feather into the visible side of cover and sight edges.
                float2 d=float2(5,5)/size;
                half edge=tex2D(_MainTex,uv+float2(d.x,0)).a*tex2D(_MainTex,uv-float2(d.x,0)).a
                         *tex2D(_MainTex,uv+float2(0,d.y)).a*tex2D(_MainTex,uv-float2(0,d.y)).a;
                half opacity=floor(a*36+.5)/36;
                return half4(rgb,opacity*_Air.y*lerp(.4,1,edge));
            }
            ENDCG
        }
    }
}
