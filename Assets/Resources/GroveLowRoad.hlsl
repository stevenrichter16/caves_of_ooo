#ifndef COO_GROVE_LOW_ROAD
#define COO_GROVE_LOW_ROAD
// Coordinates relative to the displayed soles in native map pixels. Keep
// the contact at the rim. The two horizontal profiles deliberately differ.
// The bank opens broadly. Someone standing on it keeps both shoulders.
half GroveLowRoad(float2 pixel, float2 soles, bool raised)
{
    float2 d = floor(pixel) + .5 - soles;
    half side = raised ? 1 - smoothstep(4,9,abs(d.x)) : 1 - smoothstep(6,15,abs(d.x));
    half body = smoothstep(1.5,4,d.y) * (1 - smoothstep(20,25,d.y));
    return 1 - (raised ? .91h : .93h) * side * body;
}
#endif
