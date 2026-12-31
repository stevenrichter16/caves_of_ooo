// Three scales of wind-driven light. The caller tests live exposure first.
// sky.xy is the map's world-pixel origin less the integrated wind travel.
// Apply a transmission factor to the underlying ink. A black line stays
// black in a passing band of light, and a moving pool cannot turn to haze.
half3 openLight(float2 p,float4 sky,float rake,float side,half salt,half relief)
{
    float2 ground=p+sky.xy;
    float2 q=float2(ground.x*.00265,(ground.y+ground.x*.345)*.00965);
    half4 reach=DESERT_NOISE(q/64);
    float pull=(reach.g-.5)*.68;
    float2 drawn=float2(q.x*.84,q.y*1.62+pull);
    half lane=DESERT_NOISE(drawn/64).a;
    half fringe=DESERT_NOISE(float2(q.x*1.78,q.y*6.8+pull*3)/64).b;
    half field=.51*reach.r+.37*lane+.12*fringe;
    half gap=smoothstep(.41,.68,field);
    half ray=smoothstep(.57,.78,field+.082*(fringe-.5));
    half overcast=1-smoothstep(.16,.53,field);
    half wet=sky.z;
    half night=sky.w;
    half day=1-night;
    half east=smoothstep(-.6,.55,side);
    half3 noon=half3(.22,.24,.24);
    half3 dawn=lerp(half3(.52,.13,-.084),half3(.428,.23,.017),east);
    half3 hot=lerp(noon,dawn,rake);
    half3 cool=lerp(half3(.224,.20,.036),half3(.255,.225,.115),wet);
    // Edges of thin cloud pass over wind-packed mineral shelves. Keep
    // whites on the salt distinct from the brighter faces of actual veins.
    half sun=day*(1-.51*salt)*(1-.35*wet)*(.1+.78*gap+.78*ray);
    half cloud=day*(.52+.79*rake+.49*wet)*overcast;
    half wetStone=wet*(.066+.083*reach.b+relief*(.276+.132*fringe))*(1-.47*night);
    half moon=night*(.05+.46*ray)*(.64+.36*salt)*(1-.7*wet);
    // Low sun reaches a few exposed facets first. The shaded bed
    // reflects cool sky in the east and rose clay at the western end.
    half first=rake*day*(1-.65*wet);
    half3 horizon=lerp(half3(-.16,-.194,.136),half3(-.56,-.24,.216),east);
    // A cool morning opens in comparatively narrow slits. The returning
    // light spreads farther across the lee at sunset. Keep the high salt
    // and a real stair distinct through both extremes.
    half opening=smoothstep(.485h,.64h,field+.087h*fringe);
    half3 rakeLight=lerp(half3(.348,-.047,-.16)*gap,
                         half3(.398,.204,.002)*opening,east);
    half3 low=first*(horizon+rakeLight)*(.99-.47*salt);
    low+=first*relief*(.27+.38*opening)*half3(.233,.113,-.05);
    sun*=1-.22*first*east;
    half3 skyBlue=moon*half3(.06,.25,.32);
    half3 twilight=night*(.09+.14*overcast)*half3(.95,.82,.53);
    return clamp(1+low+hot*sun+skyBlue-cool*cloud-wetStone*half3(1,.95,.63)-twilight,.35,1.64);
}
