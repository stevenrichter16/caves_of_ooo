#ifndef COO_FOLIAGE_GUST
#define COO_FOLIAGE_GUST

// A single moving pressure front in map pixels (north is positive Y).
// Always evaluate a projected leaf at the point that cast it.
float FoliageGust(float2 p, float t, float4 wind, out float phase, out float across, out float eddy)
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

float2 FoliageLean(float2 p, float kind, float flex, float t, float4 wind)
{
    bool woody = kind >= 4;
    t -= woody ? .18 + .16*flex : .045*flex;
    float phase, across, eddy;
    float flow = FoliageGust(p,t,wind,phase,across,eddy);
    float wet = saturate((wind.z-.68)/.67);
    float rustle = sin((woody ? 3.1 : 4.6)*t - 1.64*phase + .061*across);
    flow += (.11 + .08*wet)*rustle*(woody ? flex*.65 : 1);
    return wind.z * (wind.xy*flow + .35*float2(wind.y,-wind.x)*eddy);
}

float FoliageBend(float2 p, float kind, float flex, float t, float4 wind)
{
    return FoliageLean(p,kind,flex,t,wind).x;
}

// The nine high-summer shelter cells all belong to one physical crown.
float BowerDrift(float2 cell, float slice, float t, float4 wind)
{
    float2 root = cell + float2(1-fmod(slice,3),floor(slice/3)-1);
    float2 lean = FoliageLean(root*float2(16,24)+float2(8,40),7,1.18,t,wind);
    return lean.x + .38*lean.y;
}
#endif
