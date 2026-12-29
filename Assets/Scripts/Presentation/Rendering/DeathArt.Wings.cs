using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Each primary lags behind the wrist. Fold the last feathers back
        // over the seeds as the steward loses its grip.
        void Pinions(Vector2 root, int d, float lift, float reach, float fold)
        {
            if (reach < .08f) return;
            float span = Size * reach;
            var wrist = root + new Vector2(d * (7 - 5 * fold), 7 * lift) * span;
            for (int i = 0; i < 5; ++i)
            {
                var tip = wrist + new Vector2(d * (8 - i - fold * 9), 6 * lift - i * 1.6f) * span;
                tip.y = Mathf.Max(0, tip.y);
                for (int j = 0; j <= 22; ++j)
                {
                    var p = Curve(root, wrist, tip, j / 22f);
                    p.y = Mathf.Max(0, p.y);
                    Dot(p.x, p.y, 0x271b23);
                    Dot(p.x, p.y + 1, i % 2 == 0 ? 0x975132 : 0x673227);
                    if (i == 0 || j == 20) Dot(p.x, p.y + 2, 0xebb97a);
                }
            }
        }

        void SeedFlight(float t)
        {
            int count;
            Vector2 bill;
            float start;
            if (Variant == 0)
            {
                float click = Bell(.02f, .21f, t) + Bell(.24f, .46f, t);
                float bow = Ease(.08f, .41f, t), rest = Ease(.42f, .93f, t);
                var p = Ground(side * 3 * bow, 0, -side * (37 * bow + 54 * rest - 14 * click),
                    1 - .52f * rest, 1 - .24f * rest);
                BodyPixels(p, .36f * rest);
                bill = p.At(-side * .43f, .8f);
                if (t < .57f)
                {
                    var tip = bill + Vector2.left * (3 * side);
                    Stroke(bill, tip, 0xf6b755);
                    Stroke(bill + Vector2.down, tip + Vector2.down * (2 * click), 0xb97b41);
                }
                Pinions(p.At(0, .57f), -side, Bell(.32f, .8f, t) - .36f * rest,
                    Ease(.32f, .59f, t), .46f * Ease(.65f, 1.3f, t));
                start = .17f;
                count = 4;
            }
            else if (Variant == 1)
            {
                float flight = Phase(.06f, .92f, t);
                float fold = Ease(.69f, 1.05f, t);
                float flap = Mathf.Cos(20 * t) * (1 - fold);
                float lift = 14 * Arch(flight) + 2 * Bell(.92f, 1.1f, t);
                var p = Ground(3 * side * flight, lift, side * (flap * 12 + 17 * fold),
                    1 - .23f * Arch(flight) + .4f * fold, 1 - .68f * fold);
                float reach = Ease(.05f, .19f, t);
                for (int d = -1; d <= 1; d += 2)
                    Pinions(p.At(.33f * d, .52f), d, .38f + .73f * flap - .39f * fold, reach, .14f * fold);
                BodyPixels(p, .42f * fold);
                bill = new Vector2(0, 16 + Mathf.Min(9, height * .5f));
                start = .32f;
                count = 12;
                Dust(t - .92f, side);
            }
            else
            {
                float listen = Bell(.02f, .56f, t);
                float turn = Ease(.35f, 1.07f, t);
                float land = Ease(.62f, 1.16f, t);
                var p = Ground(side * (6 * turn - 3 * listen), 0,
                    side * (121 * turn - 15 * listen), 1 - .52f * land, 1 + .18f * listen - .42f * land);
                BodyPixels(p, land * .48f);
                bill = p.At(-side * .44f, .76f);
                // Two incomplete clicks travel out from the hooked bill.
                for (int k = 0; k < 2; k++)
                {
                    float a = Phase(.04f + k * .19f, .49f + k * .11f, t);
                    if (a <= 0 || a == 1) continue;
                    for (int j = -5; j <= 5; j++)
                    {
                        if (Noise(j + 2) < a * .6f) continue;
                        float r = 3 + a * 10;
                        Mark(bill + r * new Vector2(-side * Mathf.Cos(j * .14f), Mathf.Sin(j * .14f)), 0xf5dbab);
                    }
                }
                float trail = Phase(.27f, 1.48f, t);
                if (trail > 0)
                {
                    var feather = new Vector2(-side * (3 + 7 * trail + 3 * Mathf.Sin(16 * trail)),
                        1 + 9 * (1 - trail) + 13 * Arch(trail));
                    var axis = Axis(90 + 55 * Mathf.Sin(12 * trail) * (1 - trail));
                    Stroke(feather - 4 * axis, feather + 4 * axis, 0x3e2325);
                    Stroke(feather - axis + Vector2.up, feather + 3 * axis + Vector2.up, 0xde9e61);
                }
                Pinions(p.At(.13f, .4f), side, .93f - .98f * land, turn, .7f * land);
                count = 2;
                start = .7f;
            }
            // One seed escapes the wing, with a small bounce and a roll.
            for (int i = 0; i < count; ++i)
            {
                float age = t - start - i * (count == 4 ? .075f : .027f);
                if (age < 0) continue;
                float u = Phase(0, .38f + .14f * Noise(i), age);
                int d = Variant == 0 || i % 2 == 0 ? -side : side;
                float x = d * (i == 0 ? 11 : 3 + 9 * Noise(i + 8));
                if (Variant == 0 && i == 0) x = side * 10;
                var seed = Vector2.Lerp(bill, new Vector2(x, 1), u);
                seed.y += 5 * Arch(u) + 2 * Bell(.48f, .69f, age);
                if (i == 0) seed.x += Mathf.Sign(x) * 4 * Ease(.47f, .94f, age);
                if (i == 0 || Variant == 1 && i % 4 == 2)
                {
                    Mark(seed + Vector2.left, 0x764421);
                    Mark(seed + Vector2.up, 0xffecae);
                    Mark(seed + new Vector2(1, -1), 0x603417);
                }
                Mark(seed + Vector2.down, 0x45251b);
                Mark(seed, i % 2 == 0 ? 0xffdf64 : 0xfdb851);
                Mark(seed + Vector2.right, 0x98512e);
            }
        }

        // Each lantern wing is a separate slice of the actual sprite.
        // Its three dusty bars are the last thing to keep giving light.
        void LanternDust(float t)
        {
            float release = Ease(.04f, .24f, t);
            float settle = Ease(.83f, 1.41f, t);
            float dim = Ease(.43f, 1.44f, t);
            float climb = Bell(.03f, .93f, t);
            float whirl = Ease(.03f, 1.1f, t);
            float open = Ease(.03f, .42f, t);
            float drop = Ease(.29f, .58f, t);
            float flutter = Mathf.Sin(t * 28) * climb;
            float drift = Phase(.3f, 1.38f, t);
            for (int d = -1; d <= 1; d += 2)
            {
                Stance p;
                if (Variant == 0)
                {
                    // A vertical flare sheds its bars in three falling curtains.
                    float shut = .49f * climb + .32f * flutter;
                    p = Ground(d * settle, 15 * climb, d * (-12 * flutter + 9 * settle),
                        1 - shut, 1 + .34f * climb - .68f * settle);
                }
                else if (Variant == 1)
                {
                    // The broken pair wheels around a common point.
                    float spin = 545 * whirl * side;
                    p = Ground(side * (6 * whirl + 3 * Mathf.Sin(whirl * 6.28f)), 6 * climb,
                        spin, 1 + .3f * climb - .26f * settle, 1 - .57f * settle);
                }
                else
                {
                    // The center drops first. Two halves slip down like leaves.
                    float sway = Mathf.Sin(13 * drift + d) * Arch(drift);
                    float y = (1 - drift) * open * 8 + 10 * Arch(drift);
                    p = Ground(d * (7 * open + 4 * sway), y, d * (32 * open + 44 * sway - 49 * drift),
                        1 + .33f * open, 1 - .67f * drift);
                }
                BodyPixels(p, .73f * dim, d < 0 ? -1 : .11f, d < 0 ? -.11f : 1);
                for (int j = 0; j < 3; j++)
                {
                    float u = .32f + .24f * j;
                    var a = p.At(d * u, .27f);
                    var b = p.At(d * (u + .09f), .8f - .06f * j);
                    if (release > 0 && t < .49f + .12f * j)
                        Stroke(a, Vector2.Lerp(a, b, release), j == 1 ? 0xffffe1 : 0xf4d871);
                    else if (t > 1.1f) Mark(a, 0x907846);
                }
            }
            if (Variant != 1)
            {
                var core = Variant == 2 ? Ground(0, 0, side * 84 * drop, 1, 1 - .47f * drop)
                    : Ground(0, 15 * climb, 0, 1, 1 + .34f * climb - .68f * settle);
                BodyPixels(core, .65f * dim, -.17f, .17f);
            }
            else BodyPixels(Ground(side * (6 * whirl + 3 * Mathf.Sin(whirl * 6.28f)), 6 * climb,
                    545 * whirl * side, 1 + .3f * climb - .26f * settle, 1 - .57f * settle), dim * .7f, -.16f, .16f);

            for (int i = 0; i < 48; ++i)
            {
                float born = .12f + i * .016f;
                float a = (t - born) / (.39f + .35f * Noise(i));
                if (a < 0 || a >= 1) continue;
                float n = Noise(i + 4) - .5f;
                float x, y;
                if (Variant == 1)
                {
                    float spin = Ease(.03f, 1.1f, born) * 9.51f * side + i % 2 * Mathf.PI;
                    x = 3 * side + (7 + a * 12) * Mathf.Cos(spin);
                    y = 11 - (7 + a * 11) * Mathf.Sin(spin) - a * a * 8;
                }
                else
                {
                    x = Variant == 0 ? n * 14 : (i % 2 == 0 ? 1 : -1) * (9 + n * 12);
                    x += 3 * Mathf.Sin(a * 5 + i) * a;
                    y = (Variant == 0 ? 17 : 11) * Bell(.03f, 1.12f, born) + 4 + 7 * n - 15 * a * a;
                }
                if (y < 0) continue;
                Dot(x, y, a < .37f ? 0xffffc9 : a < .72f ? 0xffcc4e : 0x9e663d);
                if (i % 7 == 1 && a < .27f) Dot(x, y + 1, 0xffcf48);
            }
        }
    }
}
