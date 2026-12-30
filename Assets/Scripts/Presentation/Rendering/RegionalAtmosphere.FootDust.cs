using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal enum DustSurface : byte { None, Path, Soil, Sand }

    public partial class EnvironmentSpriteRenderer
    {
        // Called after the visible floor has been selected, including paths
        // painted into grass. A visitor can own the foreground over that floor.
        DustSurface DustBed(Zone zone, Cell cell, FlatPixelGreyboxGround kind, Tile ground)
        {
            if (kind is FlatPixelGreyboxGround.Water or FlatPixelGreyboxGround.WetSoil
                or FlatPixelGreyboxGround.StoneFloor) return DustSurface.None;
            if (kind == FlatPixelGreyboxGround.DrySoil) return DustSurface.Soil;
            if (DrawingFlats)
            {
                // Carpet and apron replace the earth on the camp courts.
                if (_beating.OnCampCourt(cell.X,cell.Y)) return DustSurface.None;
                // BeatingRelief just observed this visible cell. This also
                // distinguishes packed trails and shingle from hard salt pans.
                return zone.LastSeenTerrain[cell.Y*Zone.Width + cell.X] switch
                {
                    SeenTerrain.Sand or SeenTerrain.FrontierDust => DustSurface.Sand,
                    SeenTerrain.PackedTrail or SeenTerrain.FreightLane or SeenTerrain.Shingle
                        or SeenTerrain.GuestLane => DustSurface.Path,
                    SeenTerrain.DryClay => DustSurface.Soil,
                    _ => DustSurface.None
                };
            }
            if (_peatWorks != null && _peatWorks.TryFooting(ground, out var bed)) return bed;
            if (kind == FlatPixelGreyboxGround.Road) return DustSurface.Path;
            foreach (var floor in cell.Objects)
                if (floor.BlueprintName == "Sand" && FlatPixelFallbackCatalog.CurrentOwner(zone,cell,floor,out _))
                    return DustSurface.Sand;
            return DustSurface.None;
        }
    }

    internal sealed partial class RegionalAtmosphere
    {
        // Lives with the terrain renderer so multiple committed moves can
        // reach the same atmosphere frame. No particle objects or game ticks.
        internal sealed class FootDust
        {
            internal readonly DustSurface[] Ground = new DustSurface[Count];
            struct Scuff
            {
                internal int Slot, DX, DY;
                internal DustSurface Bed;
                internal uint Seed;
                internal bool Small, Arrival;
                internal float PushOff, Start, Lifetime, Strength;
                internal Vector2 Drift;
                internal Entity Walker;
                internal AnimatedEntityRenderer Actors;
            }
            readonly Scuff[] steps = new Scuff[24];
            int count;
            uint sequence;

            internal void Clear()
            {
                if (count > 0) Array.Clear(steps, 0, count);
                count = 0;
                sequence = 0;
            }

            internal void Step(Entity walker, AnimatedEntityRenderer actors, int from, int to, int dx, int dy, bool small)
            {
                // Kick out from the planted foot. A final scrape on leaving
                // loose earth only needs the departing foot.
                bool landing = Ground[to] != DustSurface.None;
                int slot = landing ? to : from;
                var bed = Ground[slot];
                if (bed == DustSurface.None) return;
                // Fast movement can cross a boundary and leave that same
                // patch before the landing is drawn. Keep just one scuff.
                if (!landing)
                    for (int i = count-1; i >= 0; i--)
                        if (steps[i].Slot == slot && steps[i].Walker == walker) return;
                if (count == steps.Length)
                {
                    count--;
                    Array.Copy(steps, 1, steps, 0, count);
                }
                steps[count++] = new Scuff
                {
                    Slot = slot, Bed = bed, DX = dx, DY = dy, Small = small, PushOff = -1, Start = -1,
                    Arrival = landing, Walker = landing ? walker : null, Actors = landing ? actors : null,
                    Seed = Mix((uint)slot ^ ++sequence * 1973u)
                };
            }

            bool Loose(RegionalAtmosphere air, int slot, DustSurface bed)
            {
                if (air.exposure[slot].a == 0 || Ground[slot] != bed) return false;
                int x = slot % Zone.Width, y = Zone.Height-1-slot/Zone.Width;
                var state = air.current.TileState.Get(x,y);
                return air.current.GetCell(x,y,WalkLevel.Upper) == null
                    && (state == null || state.Cold <= 0 && state.Coatings.Count == 0 && state.Residues.Count == 0);
            }

            internal void Draw(RegionalAtmosphere air, int tick)
            {
                if (count == 0) return;
                if (air.raining) { Clear(); return; }
                float time = (float)air.seconds;
                int kept = 0;
                for (int i = 0; i < count; i++)
                {
                    var s = steps[i];
                    if (!Loose(air, s.Slot, s.Bed)) continue;
                    int x = s.Slot % Zone.Width, y = Zone.Height-1-s.Slot/Zone.Width;
                    int footX = x*W+8, footY = y*H+22;
                    if (s.Start < 0)
                    {
                        // Use the nearest atmosphere frame to the footfall.
                        if (air.vegetation.BeforePlant(s.Walker, s.Actors, s.Slot, .5f/FramesPerSecond))
                        {
                            // Loose sand gives under the pushing foot immediately.
                            // Keep this flick at the old footprint until the next foot lands.
                            int source=s.Slot-s.DX+s.DY*Zone.Width;
                            var pushed=Ground[source];
                            bool sand=pushed==DustSurface.Sand && (air.openDesert || s.Bed==DustSurface.Sand);
                            if ((sand || air.openDesert && pushed==DustSurface.Path) && Loose(air,source,pushed))
                            {
                                if (s.PushOff < 0) s.PushOff = time;
                                ToeFlick(air, s, tick, footX-s.DX*W, footY-s.DY*H, time-s.PushOff);
                            }
                            steps[kept++] = s;
                            continue;
                        }
                        Launch(air, ref s, tick, time, footX, footY);
                    }
                    float age = time - s.Start;
                    // A held walk can leave just after planting. Keep the
                    // landing identity for one stride, then let go.
                    if (age >= .125f) s.Walker = null;
                    float t = age / s.Lifetime;
                    if (t >= 1) continue;
                    steps[kept++] = s;
                    if (t >= 0) Scatter(air, s, footX, footY, t);
                }
                if (kept < count) Array.Clear(steps, kept, count-kept);
                count = kept;
            }

            // Sample the gust crossing this foot at release. Match Gust in
            // FoliageWind.shader, whose map Y runs up from the south edge.
            static float Gust(RegionalAtmosphere air, int x, int y, float time, float speed)
            {
                var p = new Vector2(x, Height-y);
                var dir = new Vector2(air.breeze.x, -air.breeze.y);
                float phase = .025f*Vector2.Dot(p,dir) + air.salt%997;
                float across = Vector2.Dot(p,Vector2.Perpendicular(dir));
                float eddy = Mathf.Sin(.71f*time - .39f*phase + .017f*across);
                float front = 1.93f*time - phase + .58f*eddy;
                float tail = Mathf.Sin(front + .42f*Mathf.Sin(front));
                float push = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.52f,1,tail));
                float swell = .70f + .30f*Mathf.Sin(1.17f*time - .79f*phase - .009f*across);
                return swell*(.98f*push - .28f + .20f*eddy + .15f*speed*.45f/.67f);
            }

            static float Dryness(RegionalAtmosphere air, int tick)
            {
                if (air.window > 0 && RegionalWeather.IsRainWindow(WorldLocationContext.For(air.current).WorldSeed,
                    air.region, air.window-1))
                    return Mathf.SmoothStep(.29f, 1, tick % RegionalWeather.WindowTicks / (float)RegionalWeather.WindowTicks);
                return 1;
            }

            static float Light(RegionalAtmosphere air) =>
                air.band == DayBand.Dark ? .39f : air.band == DayBand.Height ? 1 : .76f;

            void ToeFlick(RegionalAtmosphere air, in Scuff s, int tick, int x, int y, float age)
            {
                float t = age * FramesPerSecond / 3;
                if (t >= 1) return;
                int side = s.DX != 0 ? -s.DX : (s.Seed & 1) == 0 ? 1 : -1;
                int toe = x + side * (s.Small ? 6 : 5);
                float fade = Dryness(air,tick) * Light(air) * (s.Small ? .72f : 1) * (1-t*t);
                if(air.openDesert)
                {
                    // A compressed heel, one dark crescent, two flying specks.
                    // Keep the head of the puff on the planted foot even for
                    // a broad paw. Never reach more than 2 px above it.
                    int offset=Math.Min(7,(s.Small?6:5)+R(3*t));
                    int head=x+side*offset;
                    int height=R(5*t*(1-t));
                    int dark=air.band==DayBand.Dark?0x382b50:0x7a3d36;
                    int high=air.band==DayBand.Dark?0xb6c9e5:0xffefbb;
                    if(Ground[s.Slot-s.DX+s.DY*Zone.Width]==DustSurface.Path) fade*=.72f;
                    air.Ink(x+(side<0?-7:4),y+1,3,1,dark,R(182*fade));
                    air.Ink(x+(side<0?-7:5),y,2,1,0xe19962,R(213*fade));
                    air.Dot(head,y-1,dark,R(198*fade));
                    air.Dot(head+side,y-height,high,R(239*fade));
                    air.Dot(toe-side,y-1-height,high,R(180*fade));
                    return;
                }
                air.Ink(side < 0 ? toe : toe-1,y+1,2,1,0x81431d,R(124*fade));
                air.Dot(toe + side*R(3*t),y-R(4*t*(1-t)),0xffdf94,R(178*fade));
            }

            // A gust carries the fines away from the heel. Later changes
            // in wind or daylight must not turn or relight an airborne puff.
            static void Launch(RegionalAtmosphere air, ref Scuff s, int tick, float time, int x, int y)
            {
                float dry = Dryness(air,tick);
                float wind = Mathf.Clamp01(air.current.CurrentWindSpeed/100f);
                float gust = Gust(air,x,y,time,wind);
                bool sand = s.Bed == DustSurface.Sand;
                s.Start = time;
                s.Actors = null;
                s.Lifetime = ((s.Small ? .28f : .34f) + (sand ? .04f : 0)) * (.72f+.28f*dry) * (1-.15f*wind);
                s.Strength = dry * Light(air);
                s.Drift = air.breeze * ((sand ? 2.8f : 1.5f) + 9*wind + 3.2f*gust) * (.55f+.45f*dry);
            }

            // A pressed mark under the sole, then loose grains displaced to
            // either side. Keep the whole motion within a few pixels of the floor.
            static void Scatter(RegionalAtmosphere air, in Scuff s, int x, int y, float t)
            {
                // Show the first grain with the scrape. Ease back into the
                // original arc so the last bounce still settles on time.
                bool sand = s.Bed == DustSurface.Sand;
                if (s.Arrival) t += (sand ? .20f : .12f)*(1-t)*(1-t);
                bool pale = sand || air.region == BiomeType.Beating;
                float size = s.Small ? .72f : 1;
                float strength = s.Strength * size * (s.Arrival ? 1 : .72f);
                if(air.openDesert && s.Arrival) strength*=1.22f;
                float side = s.DX != 0 ? s.DX : (s.Seed & 1) == 0 ? 1 : -1;
                float reach = .86f + ((s.Seed >> 1) & 7)*.04f;
                int earth = pale ? 0x81431d : 0x713d1c;
                int grit = pale ? 0xf2b466 : s.Bed == DustSurface.Soil ? 0xb47842 : 0xd49649;
                int edge = pale ? 0xffdf94 : 0xf1bd6d;
                if(air.openDesert)
                {
                    bool night=air.band==DayBand.Dark;
                    earth=night?0x362444:0x8f4740;
                    grit=night?0x8486ae:0xe79b68;
                    edge=night?0xc3cee6:0xffedb5;
                }
                float kick = Mathf.Clamp01(.22f + 7*t);
                int press = R(134*strength*kick*Mathf.Max(0,1-1.55f*t));
                // Bounding animals are shorter but their paws are wider apart.
                float stance = s.Small ? 4.8f : 3.8f;
                int toe = x + R(side*(stance - 1 + Mathf.Min(1,t*4)));
                int floor = y + 1;
                air.Ink(side < 0 ? toe : toe-1,floor,2,1,earth,press);
                air.Dot(toe+R(side),floor,grit,press);

                // The planted toe throws a little grit forward. A lighter
                // fleck skims downwind and skips once before settling.
                for (int i=0; i<(s.Small ? 2 : 3); i++)
                {
                    float u = i == 0 ? t : i == 1 ? (t-.08f)*1.2f : (t-.16f)*1.55f;
                    if (u <= 0 || u >= 1) continue;
                    float spread = u*(2-u);
                    float dir = i == 1 ? -side : side;
                    float distance = i == 0 ? 5.6f : i == 1 ? 4.3f : 2.8f;
                    float travel = dir * (stance + size*reach*distance*spread);
                    // Wind carries the downwind flecks, while the boot
                    // shelters the ones that skip against it.
                    float drift = u * (i == 2 ? .08f : dir*s.Drift.x < 0 ? .15f : .65f);
                    float hop = i == 0 ? (sand ? 2.1f : 1.65f) : i == 1 ? 1.15f : .45f;
                    float phase = Mathf.Min(1,u/.62f);
                    float height = hop * 4*phase*(1-phase);
                    if (i == 0 && u > .62f)
                    {
                        float bounce = (u-.62f)/.38f;
                        height = .75f*4*bounce*(1-bounce);
                    }
                    float depth = i == 2 ? 1 : (i == 1 ? -.55f : .55f)*s.DY*spread;
                    int gx = x + R(travel + s.Drift.x*drift);
                    int gy = y + Mathf.Clamp(R(depth + Mathf.Clamp(s.Drift.y*drift,-1,1) - size*height),-3,1);
                    int a = R(strength*(i == 0 ? 172 : 150)*Mathf.Clamp01(9*u)*(1-u*u));
                    air.Dot(gx,gy,i == 0 ? edge : i == 1 && !pale ? grit : earth,a);
                    // Give the first skip a soft, wider base. It thins back
                    // to one grain as it lands, without rising up the leg.
                    if (i == 0 && height > .7f)
                    {
                        int baseAlpha = R(a*.55f*Mathf.Clamp01((height-.7f)*2));
                        air.Ink(dir < 0 ? gx : gx-1,Mathf.Min(gy+1,floor),2,1,grit,baseAlpha);
                        if(air.openDesert && s.Arrival)
                        {
                            air.Ink(gx-R(dir),gy,1,1,edge,baseAlpha);
                            air.Ink(gx-R(2*dir),Mathf.Min(gy+1,floor),1,1,earth,baseAlpha);
                        }
                    }
                }
            }
        }
    }
}
