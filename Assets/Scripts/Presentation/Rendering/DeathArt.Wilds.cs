using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // The hanging muscle still grips a branch, constricts its own host,
        // or pays out in a travelling loop. The final loop never holds a tile.
        void Constrict(float t)
        {
            float reach, relax;
            Stance p;
            if (Variant == 0)
            {
                float hang = Ease(.05f, .4f, t);
                float slip = Ease(.6f, .94f, t);
                float swing = Bell(.16f, .82f, t);
                float bounce = Bell(.94f, 1.11f, t);
                reach = hang;
                relax = Ease(.75f, 1.31f, t);
                p = Ground(side * (4 * swing - 2 * slip), 8 * (hang - slip) + 2 * bounce,
                    -side * (26 * swing + 74 * slip), 1 - .46f * hang, 1 + .13f * swing - .32f * slip);
                Dust(t - .94f, side);
            }
            else if (Variant == 1)
            {
                float crush = Ease(.37f, .72f, t);
                float pulse = Bell(.47f, .73f, t) + .65f * Bell(.76f, .98f, t);
                reach = Ease(.035f, .64f, t);
                relax = Ease(.9f, 1.35f, t);
                p = Ground(0, 0, 0, 1 - .48f * crush + .12f * relax,
                    1 + .46f * crush - .88f * relax + .18f * pulse);
                if (blood != 0) Spray(p.At(0, .84f), t - .69f, true);
            }
            else
            {
                reach = Ease(.025f, .49f, t);
                relax = Ease(.65f, 1.46f, t);
                float jerk = Bell(.13f, .43f, t);
                p = Ground(-side * 8 * reach, 4 * jerk, -side * (32 * jerk + 14 * relax),
                    1 - .32f * reach, 1 - .39f * reach - .24f * relax);
            }

            Vector2 Tendril(float u)
            {
                var root = p.At(0, .39f);
                if (Variant == 0)
                {
                    float swing = Bell(.16f, .82f, t);
                    var tip = new Vector2(side * (7 - 17 * relax), Mathf.Lerp(29 * Size, 1, relax));
                    var hook = new Vector2(-side * (9 + swing * 4), Mathf.Lerp(36 * Size, 2, relax));
                    return Curve(root, hook, tip, u);
                }
                if (Variant == 1)
                {
                    float a = u * 16.4f + 4 * reach;
                    float w = (12 - 6 * reach + 2 * relax) * Size * (.72f + .38f * Mathf.Sin(u * 4));
                    float rise = p.Length * (.11f + .94f * u);
                    float sag = Mathf.Sin(a * .5f) * (1.2f + 1.1f * relax);
                    return new Vector2(side * (w * Mathf.Sin(a) + 3 * (u - .5f)),
                        rise + Mathf.Cos(a) * 1.54f + sag);
                }
                float wave = 12 * u - 13 * t;
                float loop = Mathf.Sin(wave) * (1 - relax);
                float x = root.x + side * (u * 25 + loop * 3);
                float y = 1 + (root.y - 1) * (1 - u) + (1 + Mathf.Cos(wave)) * (1 - relax) * (3 + 6 * u)
                    + relax * Arch(u) * (1.5f + 1.4f * Mathf.Sin(u * 10));
                return new Vector2(x, y);
            }

            // Draw the back half of each turn before the body, then
            // wrap the lit belly of the vine across the chest.
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) BodyPixels(p, .37f * relax);
                int count = R(108 * reach);
                for (int i = 0; i <= count && count > 0; ++i)
                {
                    float u = i / 108f;
                    bool behind = Variant == 1 && Mathf.Cos(u * 16.4f + 4 * reach) < 0;
                    if (behind != (pass == 0)) continue;
                    var point = Tendril(u);
                    point.y = Mathf.Max(1, point.y);
                    Mark(point + Vector2.down, 0x101e18);
                    Mark(point + Vector2.left, 0x142c24);
                    Mark(point, behind ? 0x213f26 : 0x387633);
                    if (u < .89f) Mark(point + Vector2.up, i % 9 < 3 ? 0x638d39 : 0xaac956);
                    if (i == count) Mark(point, 0xf09057);
                }
            }
        }

        // Grain follows the last pressure wave. It either draws inward,
        // follows the ambush up, or strips the back away from one edge.
        void Burrow(float t)
        {
            float loose, quiet;
            Stance p;
            if (Variant == 0)
            {
                float sink = Ease(.09f, .87f, t);
                float tug = Bell(.44f, .81f, t);
                loose = Ease(.015f, .42f, t);
                quiet = Ease(.77f, 1.29f, t);
                p = Ground(side * tug, -height * .48f * sink, side * 28 * tug,
                    1 - .44f * tug, 1 + .4f * tug - .26f * sink);
                // A ring of crust cracks away around the descending back.
                float crater = loose * (1 - quiet);
                if (crater > 0)
                {
                    var hollow = new Vector2(0, 3);
                    Oval(hollow, 15 * crater, 5 * crater, 0x52352c, 0x321f24, 0xe5b45f);
                    Oval(hollow, 10 * crater, 3 * crater, 0x211421, 0x1d171a, 0x75452b);
                }
                BodyPixels(p, .31f * sink);
                // Two raised eyes remain level while the crust goes under.
                if (sink > .19f)
                    for (int d = -1; d <= 1; d += 2)
                    {
                        var eye = new Vector2(d * 3, Mathf.Max(2, p.At(0, .82f).y) + 2 * tug);
                        Oval(eye, 2, 1, 0x3f3024, 0xb88238, 0xe5b865);
                        if (quiet < .69f) Mark(eye, 0xffe6a3);
                    }
            }
            else if (Variant == 1)
            {
                float crouch = Bell(0, .35f, t);
                float launch = Phase(.21f, .94f, t);
                float apex = Arch(launch);
                loose = Ease(.16f, .36f, t);
                quiet = Ease(.86f, 1.24f, t);
                p = Ground(side * (6 * launch - 2 * crouch), apex * 16 - .39f * height * crouch,
                    side * (-26 * apex + 122 * Ease(.5f, .95f, t)),
                    1 - .16f * apex - .6f * quiet, 1 + .61f * apex - .18f * quiet);
                BodyPixels(p, .29f * quiet);
                Dust(t - .22f, -side);
                Dust(t - .94f, side);
            }
            else
            {
                loose = Ease(.04f, .93f, t);
                quiet = Ease(.68f, 1.42f, t);
                p = Ground(-4 * side * loose, 0, side * 9 * loose, 1, 1 - .54f * quiet);
                // The edge dwindles by strips. Grain gets a head start at the crest.
                for (int i = 0; i < 5; ++i)
                {
                    float strip = Ease(.04f + .11f * (4 - i), .86f + .09f * (4 - i), t);
                    float edge = (1 - strip * (1.03f + i * .2f)) * side;
                    BodyPixels(p, .38f * quiet, side > 0 ? -1 : edge, side > 0 ? edge : 1,
                        i * .2f, (i + 1) * .2f);
                }
            }
            for (int i = 0; i < 86; ++i)
            {
                float seed = Noise(13 * i);
                float grain = Noise(i * 21 + 3);
                int d = (i % 2 == 0 ? 1 : -1) * side;
                float x, y;
                if (Variant == 0)
                {
                    float a = Phase(.04f + seed * .71f, .58f + seed * .72f, t);
                    if (a == 0 || i % 2 == 0) continue;
                    float r = 16 - (15 - grain * 7) * a;
                    x = r * Mathf.Cos(i + a * 5);
                    y = 3 + r * .28f * Mathf.Sin(i + a * 5) + (1 + 3 * grain) * Arch(a);
                }
                else if (Variant == 1)
                {
                    float a = Phase(.18f + seed * .27f, .79f + seed * .56f, t);
                    if (a == 0) continue;
                    x = d * (3 + (2 + 12 * grain) * a);
                    y = (6 + 17 * seed) * Arch(a) + grain * 2;
                }
                else
                {
                    float a = Phase(.035f + seed * .86f, .64f + seed * .91f, t);
                    if (a == 0) continue;
                    x = side * Mathf.Lerp(radius - 16 * seed, 6 + 14 * grain, a);
                    y = Mathf.Lerp(height * grain, 1, a) + (6 + i % 5) * Arch(a);
                    if (i % 6 == 0 && a < .91f)
                    {
                        var leading = new Vector2(x, y);
                        var tail = leading - new Vector2(side * 8, 2 * Mathf.Sin(6 * a)) * Arch(a);
                        Stroke(tail, leading, i % 4 == 0 ? 0xf7c972 : 0xa87034);
                    }
                }
                int ink = i % 3 == 0 ? 0x6e452d : i % 3 == 1 ? 0xc38740 : 0xffda82;
                if (y >= 0) Dot(x, y, ink);
            }
            if (loose == 0) return;
            for (int i = -16; i <= 16; i++)
            {
                float gap = Variant == 0 ? 12 * (1 - quiet) : 6;
                float ridge = Variant == 2
                    ? Mathf.Max(0, 1 - Mathf.Abs(i - side * 11) / 11f) * (1 + quiet * .5f)
                    : Mathf.Max(0, 1 - Mathf.Abs(Mathf.Abs(i) - gap) / 8);
                int n = R(loose * ridge * (2 + Noise(i) * 3));
                for (int j = 0; j < n; j++)
                    Dot(i, j, j == n - 1 ? 0xe6b960 : (i + j) % 3 == 0 ? 0x735432 : 0x986534);
            }
        }
    }
}
