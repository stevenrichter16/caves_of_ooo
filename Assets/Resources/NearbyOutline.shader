Shader "Hidden/CavesOfOoo/NearbyOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Body", 2D) = "white" {}
        _ContourAlpha ("Minimum outline coverage", Float) = 0.74
        _Box ("Atlas", Vector) = (0,0,1,1)
        _Flip ("Facing", Vector) = (1,1,1,1)
        _Profile ("Shape and direction to player", Vector) = (0,0,0,0)
        _Edges ("Joined edges or stair orientation", Vector) = (0,0,0,0)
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
            float4 _MainTex_TexelSize, _Box, _Flip, _Profile, _Edges;
            float _ContourAlpha;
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
            float coverage(float2 p)
            {
                float2 offset=p-_Box.xy;
                if(any(offset<0) || any(offset>=_Box.zw)) return 0;
                return tex2D(_MainTex,p*_MainTex_TexelSize.xy).a;
            }
            half4 frag(Output i):SV_Target
            {
                float2 p=floor(i.uv*_MainTex_TexelSize.zw)+0.5;
                float2 foot=p-_Box.xy;
                float2 s=foot/_Box.zw-.5;
                float2 face=float2(_Profile.y,-_Profile.z);
                int shape=(int)_Profile.x; // NearbyInteractionCues.Shape
                const half3 mint=half3(.48,.91,.73);

                // A stair has two ends at different elevations. Pick out
                // just a single tread at the visible landing.
                if (shape==6)
                {
                    bool side=abs(_Edges.x)>.5;
                    float depth=side ? (_Edges.x<0?foot.x:_Box.z-foot.x) : foot.y;
                    float across=side ? abs(foot.y-9) : abs(foot.x-8);
                    float lip=side?2.5:(_Edges.z>.5?5.5:1.5);
                    float tread=abs(depth-lip)<.3 ? 1.0 : (abs(depth-lip-1)<.3 && across>4.0 ? .5 : 0.);
                    return half4(mint,tread*(1.-smoothstep(4.,7.,across))*.50);
                }
                // The shore can be a coating on grass. Leave the water
                // open and catch only the edge facing the dry cell.
                if (shape==5)
                {
                    if (any(foot<0) || any(foot>=_Box.zw)) discard;
                    float4 reach=float4(foot.x,_Box.z-foot.x,_Box.w-foot.y,foot.y);
                    float4 d=float4(-face.x,face.x,face.y,-face.y);
                    float4 runs=step(reach,1.0)*(1-_Edges)*step(.5,d);
                    float band=max(max(runs.x,runs.y),max(runs.z,runs.w));
                    float lateral=(runs.x+runs.y)>.5?abs(s.y):abs(s.x);
                    float fade=abs(face.x*face.y)>.5?.63:1.;
                    return half4(mint,band*.48*fade*(1.-smoothstep(.17,.53,lateral)));
                }
                // Preserve the visible ink, including the silk itself. Only
                // the surrounding contour changes for the spider's web.
                if(coverage(p)>=0.74) discard;
                float edge=max(max(coverage(p+float2(1,0)),coverage(p-float2(1,0))),
                               max(coverage(p+float2(0,1)),coverage(p-float2(0,1))));
                if (edge<_ContourAlpha) discard;
                if (shape==3 || shape==4)
                {
                    if ((_Edges.x>.5 && foot.x<1) || (_Edges.y>.5 && foot.x>_Box.z-1) ||
                        (_Edges.z>.5 && foot.y>_Box.w-1) || (_Edges.w>.5 && foot.y<1)) discard;
                }
                if (shape==4)
                {
                    if (foot.y>_Box.w-3) discard;
                    return half4(mint,.55*smoothstep(-.12,.30,dot(s,normalize(face))));
                }

                // One native pixel of light. Fade toward the canopy so a
                // large drawing reads as a single contact at its roots.
                float alpha=.045+.50*(1.-smoothstep(3.,14.,foot.y));
                if (shape==1)
                    alpha*=(1.-smoothstep(8.,19.,foot.y))*(1.-smoothstep(5.,13.,abs(foot.x-_Box.z*.5)));
                if (shape==2) alpha*=1.-smoothstep(13.,21.,foot.y);
                return half4(mint,alpha);
            }
            ENDCG
        }
    }
}
