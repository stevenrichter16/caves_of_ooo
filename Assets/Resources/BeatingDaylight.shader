Shader "Hidden/CavesOfOoo/BeatingDaylight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Open air", 2D) = "black" {}
        _Grain ("Passing light", 2D) = "white" {}
        _DesertSun ("Low light, side, rain, phase", Vector) = (0,1,0,0)
        _ShelterLighting ("Tent light", Float) = 0
        _FireAndLamp ("Disclosed fire and lantern", Vector) = (-256,-256,-256,-256)
        _OpenLight ("World, cloud cover, dusk", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off Lighting Off ZWrite Off
        // The product of this light and the current drawing, preserving
        // the target alpha. Additive glints stay in the ordinary sky pass.
        Blend DstColor OneMinusSrcAlpha, Zero One
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Grain;
            float4 _MainTex_TexelSize, _DesertSun, _OpenLight;
            #define DESERT_NOISE(uv) tex2D(_Grain,uv)
            #include "BeatingLight.cginc"
            #include "BeatingHospitality.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half4 here=tex2D(_MainTex,i.uv);
                if(_ShelterLighting>.5)return shadeCamp(i.uv,here);
                clip(here.a-.5);
                // A real pool has its own surface light. Raised surfaces
                // receive this field at their actual elevation instead.
                clip(.57-here.r);
                float2 size=_MainTex_TexelSize.zw*float2(16,24);
                float2 p=floor(float2(i.uv.x,1-i.uv.y)*size)+.5;
                int kind=(int)round(255*here.g);
                half salt=step(.27,here.r)*step(here.r,.48);
                // Exposed sand and its adjoining solid share the rain grade.
                half3 light=openLight(p,_OpenLight,_DesertSun.x,_DesertSun.y,salt,kind==7 ? 1.12 : kind==4 ? .58 : 0);
                if(kind==4 || kind==3)
                {
                    // Catch a thin strip of the exposed cap, keeping the
                    // face out of the direct beam at low angles.
                    half top=1-smoothstep(3,9,fmod(p.y,24));
                    half beam=top*_DesertSun.x*(1-_OpenLight.w)*(1-.78*_OpenLight.z);
                    light+=half3(.172,.114,.038)*beam;
                }
                // Split off the neutral component so values above unity
                // also work on eight-bit render targets.
                half neutral=min(1,min(light.r,min(light.g,light.b)));
                return half4(light-neutral,1-neutral);
            }
            ENDCG
        }
    }
}
