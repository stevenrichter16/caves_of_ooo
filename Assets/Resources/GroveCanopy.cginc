#ifndef COO_GROVE_CANOPY
#define COO_GROVE_CANOPY
// Native, north-down coordinates shared by the ground and character shaders.
// Trunks anchor the canopy. Passing banks of cloud travel much faster than
// individual leaves and can extinguish an entire patch of sunlight.
half GroveOpening(float2 p, float3 motion, half cover, out half shaft, out half cloud)
{
    float2 drift = motion.xy;
    float2 q = float2(p.x - .43*p.y, p.y);
    half crown = tex2D(_Grain,(p*float2(.009,.014)-drift*.003)/64).r;
    half fringe = tex2D(_Grain,(p*float2(.034,.046)-drift*.021)/64).g;
    half band = tex2D(_Grain,(q*float2(.033,.003)-drift*.008)/64).b;
    half slit = tex2D(_Grain,(q*float2(.168,.008)-drift*.032)/64).g;
    shaft = smoothstep(.42,.77,band*.62+slit*.38);
    shaft = shaft*.68 + smoothstep(.66,.88,slit)*smoothstep(.33,.72,band)*.32;
    // Keep the sharp cores of the rays. Break up the broad wash in
    // denser wood using the same slit sample on bodies and ground.
    shaft *= 1 - motion.z * (.67 - .67*smoothstep(.44,.82,slit));
    half weather = tex2D(_Grain,((p-drift*5.5)*float2(.005,.009))/64).a;
    cloud = smoothstep(.47,.80,weather*.84+fringe*.16);
    // Cluster the beams in clearings instead of stippling the whole map.
    return smoothstep(.33,.68,crown*.57 + fringe*.22 + band*.21 - cover*.30) * (1-.84*cloud);
}
#endif
