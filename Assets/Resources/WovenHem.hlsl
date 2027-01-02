#ifndef COO_WOVEN_HEM
#define COO_WOVEN_HEM

// Shared between visible thread and the low contour. The two materials use
// the very same wind sample and presentation time, including between turns.
float SurfaceGust(float4 wind, float2 p, float t, out float phase, out float across, out float eddy)
{
    across = dot(p, float2(-wind.y, wind.x));
    phase = .025*dot(p, wind.xy) + wind.w;
    eddy = sin(.71*t - .39*phase + .017*across);
    float front = 1.93*t - phase + .58*eddy;
    float tail = sin(front + .42*sin(front));
    float push = smoothstep(-.52,1,tail);
    float swell = .70 + .30*sin(1.17*t - .79*phase - .009*across);
    float wet = saturate((wind.z-.68)/.67);
    return swell*(.98*push - .28 + .20*eddy + .15*wet);
}

float HemLift(float2 pixel, float row, float4 wind, float seconds)
{
    if (row < 7 || row > 22 || wind.z <= .01) return 0;
    float phase, across, eddy;
    float2 p=float2(floor(pixel.x/6)*6,floor(pixel.y/24)*24+8);
    float gust=SurfaceGust(wind,p,seconds,phase,across,eddy);
    float wave=2.75*seconds-.053*(floor(pixel.x)+.5)*wind.x+.29*floor(pixel.y/24)+.45*eddy;
    float lift=smoothstep(7,16,row)*min(1.3,wind.z)*
        (.84*sin(wave)+.32*sin(1.9*wave+.21*floor(pixel.y/24))+.68*gust);
    return clamp(floor(.5+lift),-1,min(2,23-row));
}
#endif
