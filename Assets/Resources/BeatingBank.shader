Shader "Hidden/CavesOfOoo/BeatingBank"
{
    Properties
    {
        [PerRendererData] _MainTex ("Desert shelf", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        _Feet ("Traveler below and above", Vector) = (-100,-100,-100,-100)
        _Plants ("Disclosed surfaces", 2D) = "black" {}
        _OpenAir ("Visible sky", 2D) = "black" {}
        _Grain ("Passing light", 2D) = "white" {}
        _OpenLight ("World, cloud cover, dusk", Vector) = (0,0,0,-1)
        _DesertSun ("Low light, side, rain, phase", Vector) = (0,1,0,0)
        _Sail ("First cloth tile, offset, dry", Vector) = (-32,0,0,0)
        _Wind ("Direction, strength, phase", Vector) = (1,0,0,0)
        _Seconds ("Presentation clock", Float) = 0
        _SliceHeight ("Pixels per masonry slice", Float) = 48
        _Station ("Caravan sail", Float) = 0
        _CourtFog ("Street fog", 2D) = "black" {}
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
            TEXTURE2D(_Plants);
            SAMPLER(sampler_Plants);
            TEXTURE2D(_OpenAir); SAMPLER(sampler_OpenAir);
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            TEXTURE2D(_CourtFog); SAMPLER(sampler_CourtFog);
            #define DESERT_NOISE(uv) SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv)
            #include "BeatingLight.cginc"
            #undef DESERT_NOISE
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Feet, _Wind, _Sail;
                float4 _OpenLight, _DesertSun, _OpenAir_TexelSize;
                float4 _Plants_TexelSize, _CourtFog_TexelSize;
                float4x4 _WorldToMap;
                float _Seconds, _SliceHeight, _Station;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                SetUpSpriteInstanceProperties();
                v.positionOS=UnityFlipSprite(v.positionOS,unity_SpriteProps.xy);
                Varyings o=CommonUnlitVertex(v);
                o.color=v.color*_Color*unity_SpriteColor;
                o.pixel=mul(_WorldToMap,float4(TransformObjectToWorld(v.positionOS),1)).xy*16;
                return o;
            }

            // A short stream skims the top, breaking into grains at the tail.
            // Compute on the integer map grid, independent of the slice below.
            half Sand(float2 p,float lift)
            {
                float across=dot(p,float2(-_Wind.y,_Wind.x));
                float phase=.025*dot(p,_Wind.xy)+_Wind.w;
                float eddy=sin(.71*_Seconds-.39*phase+.017*across);
                float front=1.93*_Seconds-phase+.58*eddy;
                float gust=smoothstep(-.3,.94,sin(front+.42*sin(front)));
                float along=p.x*(_Wind.x<0 ? -1 : 1);
                float t=floor(_Seconds*14);
                float stream=frac((along-4*t+p.y*.78)*.0108);
                float tail=1-smoothstep(.0,.42,stream);
                float n=frac(52.982*frac(dot(p,float2(.06711,.005837))-t*.161));
                float h=3+floor(.9+sin(.082*along-.27*t));
                float delta=abs(lift-h);
                float fine=delta<.5 ? .86 : delta<1.5 ? .35 : .10;
                return (half)((n<fine*tail ? 1 : 0)*gust*saturate(_Wind.z*1.42));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=floor(i.pixel)+.5;
                // The high portico vault needs 76 pixels. Read weather and
                // light at the same owning cell all the way to its crown.
                float2 size=float2(16,_SliceHeight);
                float2 atlas=floor(i.uv*_MainTex_TexelSize.zw/size);
                float slot=atlas.x+16*atlas.y;
                float h=floor(i.uv.y*_MainTex_TexelSize.w)-size.y*atlas.y-18;
                bool pole=slot>=_Sail.x && slot<_Sail.x+27;
                float2 rest=i.uv;
                if(pole && _Sail.y>0)
                {
                    float shifted=slot+_Sail.y;
                    float row=floor(shifted/16);
                    i.uv+=(float2(shifted-16*row,row)-atlas)*size*_MainTex_TexelSize.xy;
                }
                half4 bank=CommonUnlitFragment(i,i.color);
                if(pole && _Feet.z>=0 && h>=0)
                {
                    // A peg caught behind a moving character must not
                    // continue out of the hood or between the boots. Reveal
                    // the cool part of this exact deck, never open air.
                    float2 toSoles=p-_Feet.zw;
                    half reach=1-smoothstep(5,11,abs(toSoles.x));
                    half height=smoothstep(-17,-6,toSoles.y)*(1-smoothstep(24,32,toSoles.y));
                    // The curved hem may glance the toes, but the cloth
                    // behind the shoulders should hold between its poles.
                    float u=fmod(slot-_Sail.x,3)*16+fmod(p.x,16);
                    half panel=smoothstep(9,14,u)*(1-smoothstep(31,35,u));
                    half heel=.83h*smoothstep(-7,-1,toSoles.y)*(1-smoothstep(1,8,toSoles.y));
                    // The waystation has short fluted posts. Retain the
                    // foot of the post and part of its collar under a boot.
                    if(_Station>.5)
                    {
                        reach=1-smoothstep(7,12,abs(toSoles.x));
                        height=smoothstep(-8,-2,toSoles.y)*(1-smoothstep(16,24,toSoles.y));
                        heel=smoothstep(-9,-2,toSoles.y)*(1-smoothstep(3,11,toSoles.y));
                    }
                    height=lerp(height,heel,panel);
                    if(reach*height>.001h)
                    {
                        float baseSlot=_Sail.w+fmod(slot-_Sail.x,9);
                        float row=floor(baseSlot/16);
                        i.uv=rest+(float2(baseSlot-16*row,row)-atlas)*size*_MainTex_TexelSize.xy;
                        half4 shade=CommonUnlitFragment(i,i.color);
                        bank.rgb=lerp(bank.rgb,shade.rgb,.94h*reach*height);
                        // A small bed of darker sand anchors the visible sole.
                        float2 q=toSoles*float2(.14,.34);
                        bank.rgb*=1-(.28h+.14h*_Station)*(1-smoothstep(.3,1.25,dot(q,q)));
                    }
                }
                // Recover the owning cell from the source slice. A screen
                // coordinate can lie one row north of the visible foot.
                float2 cell=floor((p-float2(0,h+18))/float2(16,24));
                if (_OpenLight.w>=0 && bank.a>.5)
                {
                    half4 air=SAMPLE_TEXTURE2D(_OpenAir,sampler_OpenAir,(cell+.5)*_OpenAir_TexelSize.xy);
                    if(air.r>.59 && air.r<.69)
                    {
                        float2 surface=float2(p.x,_OpenAir_TexelSize.w*24-p.y+18);
                        half3 light=openLight(surface,_OpenLight,_DesertSun.x,_DesertSun.y,0,1);
                        bank.rgb*=light;
                        // Only the four worn noses catch moonlight. The
                        // ground above a cut shares its neighbors' value.
                        if(air.r>.65 && h>=-12 && h<=7)
                        {
                            half nose=1-step(2,fmod(h+12,6));
                            half middle=1-smoothstep(4,8,abs(fmod(p.x,16)-8));
                            bank.rgb*=1+half3(1.02,.83,.52)*_OpenLight.w*nose*middle;
                        }
                    }
                }
                if(_SliceHeight>48 && bank.a>.1h)
                {
                    // Move just the near fringe up by one block. Respect the
                    // owning row even on the arch and the masonry beneath.
                    // Full fog already has its own fixed memory tint.
                    float2 pos=float2(p.x,24*cell.y+clamp(h+.5,1.5,22.5));
                    half veil=SAMPLE_TEXTURE2D(_CourtFog,sampler_CourtFog,pos*_CourtFog_TexelSize.xy).a;
                    if(veil<.99h) bank.rgb*=lerp(half3(1,1,1),half3(.38,.49,.72),veil);
                }
                if(_Sail.z>0 && h>=2 && h<7 && bank.a>.5)
                {
                    float value=round(255*SAMPLE_TEXTURE2D(_Plants,sampler_Plants,(cell+.5)*_Plants_TexelSize.xy).a);
                    if(value==12)
                        bank.rgb=lerp(bank.rgb,half3(1,.84,.52)*i.color.rgb,.74h*Sand(p,h));
                }
                float2 d=p-_Feet.xy;
                half side=1-smoothstep(6,15,abs(d.x));
                half body=smoothstep(1.5,4,d.y)*(1-smoothstep(20,25,d.y));
                bank.a*=1-.93h*side*body;
                return bank;
            }
            ENDHLSL
        }
    }
}
