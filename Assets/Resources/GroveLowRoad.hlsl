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

// A wet foot on the north bank has almost the same screen position as
// a dry one above it. Open toward the water, keeping the front beam whole.
half GroveWaterline(float2 pixel, float2 soles, bool raised)
{
    float2 d = floor(pixel)+.5-soles;
    // Leave the far rail and a trace of each aligned plank. A vertical
    // empty slot moving across the boards reads as a broken bridge.
    half above = smoothstep(-6,-2,d.y)*(1-smoothstep(9,19,d.y));
    half flank = smoothstep(-3,11,d.y);
    half x = abs(d.x) - flank;
    half side = raised ? 1-smoothstep(3,8,x) : 1-smoothstep(5,12,x);
    half opening = raised ? .84h : .88h-.22h*smoothstep(1,7,d.y);
    return 1 - opening*side*above;
}
#endif
