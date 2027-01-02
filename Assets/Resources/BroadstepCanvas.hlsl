#ifndef COO_BROADSTEP_CANVAS
#define COO_BROADSTEP_CANVAS

// Deck material only. The last two 72px rows hold the stalls and the
// guest hollows, one column per owner. All other art takes the usual
// object path, including items dropped under a visitor on this level.
bool BroadstepCanvas(inout Varyings i)
{
    float2 size=_MainTex_TexelSize.zw;
    if (!all(size==float2(512,384))) return false;
    float2 native=floor(i.uv*size);
    if (native.y>=144) return false;
    float h=fmod(native.y,72);
    if (_Feet.z==0)
    {
        // Behind the cart, lift a fold locally from just below the boots.
        // Keep its wheels, stock and mast feet seated on the foreground.
        float2 d=floor(i.pixel)+.5-_Feet.xy;
        half open=(1-smoothstep(8,17,abs(d.x)))*smoothstep(-12,-5,d.y)*(1-smoothstep(20,27,d.y));
        i.color.a*=1-.91h*open*smoothstep(12,22,h);
    }
    // A two-row slice stops at pixel 47 when its backdrop is hidden.
    if (h<48) return true;

    // BroadstepPlan packs in reading order. Two four-column guest niches
    // (8..11,21..24) are turf and never take the wind. The last cart
    // straddles an atlas row. Use consecutive pixel positions on both sides.
    float u=native.x+(native.y<72?512:0);
    if ((u>=128 && u<192) || (u>=336 && u<400)) return true;
    float width=u>=192 && u<336 ? 144 : 128;
    float start=u<128 ? 0 : u<336 ? 192 : u<528 ? 400 : 528;
    float x=u-start;
    float pins=smoothstep(14,35,min(x,width-1-x));
    float top=smoothstep(48,56,h)*(1-smoothstep(68,71,h));
    float phase=.057*floor(i.pixel.x)*_Wind.x+.015*start+_Seconds*2.4;
    float lift=sin(phase)+.37*sin(phase*.31+start);
    // No filtered subpixels. Ease to zero at both posts and the tackle.
    i.uv.y+=round(lift*pins*top*min(1.23,_Wind.z))/_MainTex_TexelSize.w;
    return true;
}

#endif
