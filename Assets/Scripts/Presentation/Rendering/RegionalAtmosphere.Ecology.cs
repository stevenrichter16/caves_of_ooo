using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        enum Flora : byte { None, Tree, Hedge, Hive, Flowers, Column, Shelf }

        // Only living, disclosed sources can lend motion to the air. The
        // dangerous Bloom has its own gas particles and never gets these.
        static Flora Plant(Entity owner)
        {
            switch (owner?.BlueprintName)
            {
                case "Tree":
                case "Hedge":
                    if (owner.GetPart<ThermalPart>() is { IsAflame: true }) break;
                    return owner.BlueprintName == "Tree" ? Flora.Tree : Flora.Hedge;
                case "Beehive":
                    if (owner.GetPart<HarvestablePart>() is { Harvested: false, YieldBlueprint: "Honeycomb" })
                        return Flora.Hive;
                    break;
                case "CharmFlowers":
                case "FlowerField" when owner.GetPart<LifespanPart>() is { TurnsRemaining: > 0 }:
                    return Flora.Flowers;
                case "MycelialColumn":
                    if (owner.GetPart<LightSourcePart>() is { Enabled: true, Radius: > 0, Intensity: > 0 } light
                        && float.IsFinite(light.Intensity) && owner.GetPart<DestructiblePart>() is { } stem
                        && stem.HP > stem.MaxHP / 3 && owner.GetPart<ThermalPart>() is not { IsAflame: true })
                        return Flora.Column;
                    break;
                case "FruitingBody" when owner.GetPart<ThermalPart>() is not { IsAflame: true }:
                case "MushroomRing" when owner.GetPart<HarvestablePart>() is { Harvested: false }:
                    return Flora.Shelf;
            }
            return Flora.None;
        }

        // Each source keeps its own phase across redraws and camera moves.
        // Derive a different flight on every pass without keeping a particle list.
        float Flight(uint seed, float period, out uint pass)
        {
            double time = seconds + (seed & 65535) * (period / 65536d);
            pass = Mix(seed ^ (uint)(time / period));
            return (float)(time % period);
        }

        static float FlightFade(float u) => Mathf.Clamp01(7 * Mathf.Min(u, 1 - u));

        void AnimatePlant(Flora kind, int x, int y, uint seed)
        {
            switch (kind)
            {
                case Flora.Flowers:
                case Flora.Tree:
                case Flora.Hedge:
                    Tumble(kind, x, y, seed);
                    if (kind == Flora.Flowers && (seed & 7) == 0)
                        Bee(x, y + 2, Mix(seed), false);
                    break;
                case Flora.Hive:
                    Bee(x, y + 4, seed, true);
                    Bee(x, y + 4, Mix(seed + 7), true);
                    break;
                case Flora.Column:
                    ColumnLight(x, y, seed);
                    RisingDust(x, y - 6, seed, true);
                    if (!raining) GlowMoth(x, y, Mix(seed + 21));
                    break;
                case Flora.Shelf:
                    RisingDust(x, y, seed, false);
                    break;
            }
        }

        // A petal lifts out of its bell in a spiral. A leaf starts high,
        // stalls as it rolls edge-on, then falls stem first.
        void Tumble(Flora kind, int x, int y, uint seed)
        {
            bool flower = kind == Flora.Flowers;
            float period = (kind == Flora.Tree ? 7 : kind == Flora.Hedge ? 15 : 10) + (seed >> 28) * .33f;
            float u = Flight(seed, period, out uint pass) / (raining ? 1.35f : 2.5f);
            if (u >= 1) return;
            float roll = u * (10 + (pass & 3)) + (pass >> 26) * .1f;
            float arc = Mathf.Sin(u * Mathf.PI);
            float glide = u * (21 + ((pass >> 8) & 15));
            x += R(glide * breeze.x + 6 * Mathf.Sin(roll) * arc);
            y += R((kind == Flora.Tree ? -8 : -3) + glide * breeze.y * .4f
                + 4 * arc * Mathf.Cos(roll) + (flower ? 8 * u - 15 * arc : 24 * u * u));
            int a = R((band == DayBand.Dark ? 132 : 229) * FlightFade(u));
            int tilt = R(Mathf.Cos(roll * 1.4f));
            int light = flower ? 0xffefd4 : (pass & 8) == 0 ? 0xffda79 : 0xc8dc76;
            int shade = flower ? 0xf68e9d : (pass & 8) == 0 ? 0xb57834 : 0x688334;
            Dot(x, y + 1, flower ? 0x993f65 : 0x384020, a * 3 / 4);
            Ink(x - 1, y, 2, 1, shade, a);
            Dot(x + 1, y - tilt, light, a);
            if (tilt == 0) return;
            Dot(x, y - tilt, light, a);
            if (!flower) Dot(x - 2, y + tilt, 0x704320, a);
        }

        void Bee(int x, int y, uint seed, bool hive)
        {
            if (raining || band is DayBand.Dusk or DayBand.Dark) return;
            float u = Flight(seed, (hive ? 4.3f : 11f) + (seed >> 29) * .27f, out uint pass) / 3.65f;
            if (u >= 1) return;
            // Two looping excursions from the hive, or one low visit to a bell.
            float t = u * 2 * Mathf.PI;
            float wing = Mathf.Sin(t * 26);
            int side = (pass & 1) == 0 ? 1 : -1;
            int a = R(255 * FlightFade(u));
            float home = 1 - Mathf.Cos(t);
            float reach = 12 + ((pass >> 8) & 7);
            x += R(side * (hive ? reach * Mathf.Sin(t) : reach * Mathf.Cos(t * .5f)));
            y += R(hive ? -6 * home + 5 * Mathf.Sin(2 * t) : 6 * home - 12);
            y += R(1.5f * Mathf.Sin(4 * t));
            int head = hive && Mathf.Cos(t) > 0 ? side : -side;
            DrawBee(x, y, head, wing, a);
        }

        void DrawBee(int x, int y, int head, float wing, int a)
        {
            Ink(x - 1, y, 3, 1, 0x271825, a);
            Ink(x - 1, y + 1, 3, 1, 0x3c2028, a);
            Dot(x, y, 0xffc037, a);
            Dot(x - head, y + 1, 0xe58915, a);
            Dot(x - 2 * head, y, 0xf19a26, a);
            Ink(x + (head == 1 ? -1 : 0), y - 1, 2, 1, 0xffefa5, a);
            if (wing > -.3f)
                Ink(x + (head == 1 ? -2 : 1), y - 2, 2, 1, 0xe2ffff, a * 4 / 5);
        }

        // The pillar art already carries an upward pulse over eight poses
        // at 3 Hz. Let a moving pool of green-white light spill past its rim.
        void ColumnLight(int x, int y, uint seed)
        {
            float u = (float)((seconds * .375 + (seed & 3) * .25) % 1);
            y += R(7 - u * 16);
            int a = R((band is DayBand.Dark or DayBand.Dusk ? 78 : 60) * Mathf.Sin(u * Mathf.PI));
            if (a < 6) return;
            // A travelling bead with a round falloff. Keep a few points
            // of light on the vein even at the narrowest part of a fork.
            for (int dy = -4; dy <= 4; ++dy)
            {
                int d = Mathf.Abs(dy);
                int w = 6 - d * d / 3;
                Ink(x - w, y + dy, 2 * w + 1, 1, 0x78f2bc, a * (5 - d) / 22);
                if (d < 3) Ink(x - 3 + d, y + dy, 7 - 2 * d, 1, 0x96ffda, a * (3 - d) / 6);
            }
            Dot(x, y, 0xf4ffcc, a * 2);
            Dot(x - 1, y + 1, 0xc0ffd2, a);
            Dot(x + 1, y - 1, 0xc0ffd2, a);
        }

        // Honey-coloured tips hang on two fine threads inside the solid
        // face. Their light swells very slowly while the player is still.
        void Gill(int x, int y, uint seed)
        {
            float phase = (float)(seconds*.86+(seed & 63)*.09817);
            int light = R((band is DayBand.Dark or DayBand.Dusk ? 169 : 115) + 14*Mathf.Sin(phase));
            // Turn the shorter thread back into the pleat. It should
            // never hang over the neighbouring walkable mat or curtain.
            int side = x%W < W/2 ? 1 : -1;
            for(int dy=-5; dy<=5; dy++)
            {
                int w = 6-Mathf.Abs(dy);
                Ink(x-w,y+dy,2*w+1,1,0xff871b,w*light/25);
                if (w>3) Ink(x-w+3,y+dy,2*w-5,1,0xffbc36,(w-3)*light/15);
            }
            Ink(x-1,y-6,1,6,0x693128,215);
            Ink(x,y-5,1,4,0xed8a34,197);
            Ink(x-2,y-1,5,3,0x6b2b19,209);
            Ink(x-1,y-2,3,5,0xe58424,236);
            Ink(x-1,y-1,2,3,0xffdf78,246);
            Dot(x,y,0xfff9cd,230);
            x += side*4;
            Ink(x,y-4,1,5,0x804027,205);
            Ink(x,y+1,2,2,0xff9e37,223);
            Dot(x,y+2,0xffdc80,213);
        }

        // Short, broken thread of water, followed by one widening ring.
        // Keep the complete arc inside the visible, stocked source cell.
        void Rill(int x, int y)
        {
            int t = (int)(seconds*18)%23;
            if (t < 9)
            {
                int v = y-8+t*t/8;
                Ink(x-1,v,1,2,0xa9edec,201);
                Dot(x+1,v-1,0x88c9d9,143);
            }
            else if (t < 20)
            {
                int w = 1+(t-9)/2, a = 191-13*(t-9);
                Ink(x-w,y+3,2,1,0x98e8ec,a);
                Ink(x-1+w,y+2,2,1,0xbafbea,a);
                if (w>2) Ink(x-2,y+4,4,1,0x7ac9dc,a);
            }
        }

        void RisingDust(int x, int y, uint seed, bool column)
        {
            float u = Flight(seed, (column ? 3.2f : 9f) + (seed >> 29) * .34f, out uint pass) / 3.2f;
            if (u >= 1) return;
            int sign = (pass & 1) == 0 ? 1 : -1;
            float swing = u * 7 + (pass >> 29);
            x += R(sign * (4 + 4 * Mathf.Sin(swing)) + 9 * breeze.x * u);
            y -= R(u * (21 + ((pass >> 8) & 7)) + 2 * Mathf.Cos(swing));
            int a = R(244 * FlightFade(u));
            Ink(x - 1, y, 3, 1, 0x87ffb0, a / 5);
            Dot(x, y - 1, 0x87ffb0, a / 6);
            Dot(x, y + 1, 0x7cda98, a * 3 / 4);
            Dot(x, y, 0xfffed1, a);
            Dot(x + 2 * sign, y + 4, 0xcbffb6, a / 2);
        }

        // A tiny, translucent silhouette, much smaller than the creature
        // sprite. The wings fold together above the back on the upstroke.
        void GlowMoth(int x, int y, uint seed)
        {
            float period = (band is DayBand.Dusk or DayBand.Dark ? 19 : 28) + (seed >> 28) * .55f;
            float u = Flight(seed, period, out uint pass) / 4.6f;
            if (u >= 1) return;
            float angle = u * Mathf.PI * 2;
            float flap = .5f + .5f * Mathf.Sin(17 * angle + Mathf.Sin(3 * angle));
            int span = 1 + R(2 * flap);
            int a = R(238 * FlightFade(u));
            x += R(((pass & 1) == 0 ? 1 : -1) * (19 * Mathf.Sin(angle) + 5 * Mathf.Sin(angle * 3)));
            y += R(7 * Mathf.Cos(angle) - 10 + 5 * Mathf.Sin(angle * 3) - 2 * flap);
            Ink(x - span - 1, y, span * 2 + 3, 1, 0x9ae39a, a / 7);
            Ink(x - 1, y - 1, 3, 3, 0x9ae39a, a / 9);
            for (int side = -1; side <= 1; side += 2)
            {
                int edge = x + side * span;
                Ink(side < 0 ? edge : x + 1, y - 1, span, 2, 0x89dcac, a * 3 / 4);
                if (span < 3) Ink(edge, y + span - 4, 1, 3 - span, 0x9bf4bd, a * 3 / 4);
                Dot(edge, y + span - 5, 0xfaffcb, a);
                Dot(x + side, y + 1, 0xffeda2, a);
                if (span > 1) Dot(edge - side, y, 0xf5ffdd, a);
            }
            Ink(x, y - 1, 1, 3, 0x34594b, a);
            Dot(x, y + 1, 0xffeb94, a);
        }
    }
}
