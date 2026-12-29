using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Play the entire authored motion at double speed, including the
        // flight of detached flakes and the last embers in the heap.
        const float AshSweepTimeline = 1.85f;
        const float AshSweepDuration = AshSweepTimeline / 2;

        // Snap on contact. The head and shoulders move together, with
        // a still beat before the dip.
        (int x, int y) AshJolt(int x, int y, float up, float seconds)
        {
            if (up <= body.Hip) return (x, y);
            int kick = seconds < .10f ? 2 : 1;
            int drop = seconds < .495f ? 0 : seconds < .565f ? 2 : 1;

            // Take up the dip below the collar to preserve one-pixel eyes.
            int sy = y - R(drop * Ease(body.Hip, body.Shoulder, up));
            float row = (sy + .5f) / Max(1, height - drop);
            return (x + R(kick * Ease(body.Hip, body.Shoulder, row)), sy);
        }

        // Reconstruct each grain from the actor and the clock. RestingPixels
        // can request the last frame before the first frame has even played.
        void AshSweep(float t)
        {
            Span<int> deposits = stackalloc int[RestWidth];
            deposits.Clear();
            int width = body.Right - body.Left + 1;
            int mirror = flip ? width & 1 : 0;
            bool full = SpellFxSettings.Mode == SpellFxMode.Full;
            float seconds = t * AshSweepTimeline;

            // Only the sample is mirrored. The heat always crosses the
            // visible body from screen left to screen right.
            for (int column = 0; column < width; ++column)
            {
                int x = column - width / 2;
                float across = (column + .5f) / width;
                // Light a visible strip immediately, even on narrow sprites.
                float travel = .94f * InverseLerp(.14f, .98f, across);
                bool rim = true;
                for (int y = height - 1; y >= 0; --y)
                {
                    var c = Skin(x - mirror, y);
                    if (c.a < 64) continue;
                    float up = (y + .5f) / height;
                    int seed = (column + 5) * (y + 11) + 31 * y;
                    float grit = Noise(seed);
                    // The shoulder catches ahead of the hem. Fine cracks
                    // divide the crust into pieces along that curling edge.
                    float ignition = column == 0 ? 0 : Max(0, travel + .043f * Sin(6 * up)
                        + .026f * Sin(15 * up + 6 * across) + .032f * (grit - .5f));
                    float age = seconds - ignition;
                    float release = .092f + .04f * Noise(7 * seed);
                    // A flake leaves at the position of the tissue at
                    // release. Later contractions can't pull it along.
                    var (sx, sy) = AshJolt(x, y, up, Min(seconds, ignition + release));

                    if (age < release)
                    {
                        if (age > -.035f)
                            c = Cauterize(c, age, grit);
                        Put(sx, sy, c);
                    }
                    else
                    {
                        DropAsh(sx, sy, age - release, seed, deposits);
                    }

                    // Only the exposed contour licks up into open air.
                    if (rim && full && up > .4f && age > 0 && age < release)
                        Flare(new Vector2(sx, sy), (2 + 3 * grit) * Bell(0, release, age),
                            -1.5f, t, column);
                    rim = false;
                }
            }
            AshHeap(deposits, t);
        }

        static Color32 Cauterize(Color32 source, float age, float grit)
        {
            if (age < 0) return Scorched(source, Ease(-.035f, 0, age));
            if (age < .035f) return Ink(grit < .22f ? BoneWhite : GoldHeat);
            if (age < .068f) return Ink(grit < .35f ? Crimson : Flame);
            if (age < .092f) return Ink(grit < .3f ? 0xd33d19 : Coal);
            return Ink(grit < .65f ? Soot : 0x615157);
        }

        // The glowing crust crumbles where it stood. Heavy flakes drop
        // straight down while the lighter ones fan out and cool in flight.
        void DropAsh(int x, int y, float age, int seed, Span<int> deposits)
        {
            float lift = Noise(seed * 3);
            float flight = Min(.525f, Sqrt(y + .5f) * (.0975f + .075f * lift));
            float u = age / flight;
            float drift = (Noise(seed * 11) - .63f) * (3 + 9 * lift);
            int land = Clamp(x + R(drift), 1 - RestWidth / 2, RestWidth / 2 - 2);
            if (u >= 1)
            {
                ++deposits[land + RestWidth / 2];
                return;
            }

            // The hot face of the burn blows the light ash out ahead
            // of the heavier grains. It drifts back as it loses heat.
            float flutter = lift * Arch(u) * (Sin(6 * u + seed) - 4 * lift);
            float px = Lerp(x, land, u) + flutter;
            float py = y * (1 - u * u);
            int color = lift < .24f ? 0x302632 : lift < .47f ? 0x716669 :
                lift < .79f ? 0xb1a7a0 : 0xebe0c6;
            if (lift < .24f && u < .63f) Dot(px, py + 1, Soot);
            Dot(px, py, age < .0925f && Noise(seed) < .27f ? Flame : color);
        }

        // Compact landed flakes into a low ridge with a dark underside.
        // Nothing is drawn beneath an unburnt foot until ash arrives there.
        void AshHeap(ReadOnlySpan<int> deposits, float t)
        {
            for (int i = 1; i < deposits.Length - 1; ++i)
            {
                int mass = deposits[i];
                if (mass == 0) continue;
                int x = i - RestWidth / 2;
                int load = deposits[i - 1] + 2 * mass + deposits[i + 1];
                float grain = Noise(i * (i + 7));
                if (mass == 1 && load < 9)
                {
                    Dot(x, grain < .5f ? -1 : 0, grain < .33f ? 0xb5aba2 : 0x524851);
                    continue;
                }
                int depth = Min(5, (load + R(12 * grain)) / 16);
                int bottom = grain < .23f ? -2 : grain > .9f ? 0 : -1;
                Dot(x, bottom, Soot);
                for (int y = bottom + 1; y < depth; ++y)
                {
                    float speck = Noise(i * (13 + y + i) + 5 * y);
                    int c = speck < .4f ? 0x352935 : speck < .78f ? 0x63575e : 0x8c8181;
                    if (speck < .17f && t < .79f + .15f * grain)
                        c = t < .66f ? Flame : Crimson;
                    Dot(x, y, c);
                }
                Dot(x, depth, grain < .22f ? 0x817477 : grain < .72f ? 0xb5aba2 : 0xe8dec7);
            }
        }
    }
}
