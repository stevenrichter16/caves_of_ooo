using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Bank burrower. The rakes keep trying to wall off the wound,
        // the shale slips off in a landslide, or a fault opens down the back.
        void Shale(float t)
        {
            if (Variant == 0)
            {
                float rake = Bell(.05f, .52f, t) + .62f * Bell(.55f, .94f, t);
                float rest = Ease(.71f, 1.26f, t);
                var p = Ground(side * rake, 0, side * (17 * rake - 9 * rest),
                    1 + .28f * rest, 1 - .6f * rest - .13f * rake);
                BodyPixels(p, .36f * rest);
                for (int d = -1; d <= 1; d += 2)
                {
                    var elbow = p.At(d * .58f, .46f);
                    var claw = new Vector2(d * Size * (6 + 8 * rake + 2 * rest),
                        1 + 4 * Bell(.04f, .31f, t) + 2 * Bell(.55f, .71f, t));
                    if (t > .04f)
                    {
                        Stroke(elbow + Vector2.down, claw + Vector2.down, 0x251720);
                        Stroke(elbow, claw, 0xa37142);
                        for (int j = 0; j < 3; ++j)
                            Dot(claw.x + d * j, claw.y + j % 2, 0xffda90);
                    }
                    for (int j = 0; j < 7; ++j)
                    {
                        float u = Phase((j < 4 ? .27f : .65f) + .025f * j, .55f + j * .11f, t);
                        if (u == 0) continue;
                        var clod = new Vector2(d * (Size * (15 - 7 * u) + j % 3 * 2),
                            1 + j / 3 * 2 * u + (3 + j % 3) * Arch(u));
                        Oval(clod, 1 + j % 2, 1, 0x34242a, 0x785135, 0xc0904b);
                    }
                }
                Dust(t - .49f, side);
            }
            else if (Variant == 1)
            {
                float tip = Ease(.12f, .59f, t), crash = Ease(.59f, .89f, t);
                var p = Ground(side * (3 * tip + 2 * crash), 3 * Bell(.2f, .76f, t),
                    side * (68 * tip + 25 * crash), 1 - .53f * crash, 1 - .16f * crash);
                BodyPixels(p, .38f * tip);
                for (int j = 0; j < 6; ++j)
                {
                    float age = t - .09f - .078f * j;
                    if (age < 0) continue;
                    float u = Phase(0, .61f, age);
                    int d = j % 3 == 1 ? side : -side;
                    var start = new Vector2(side * (j - 2), Mathf.Min(height * .69f, 18));
                    var plate = Vector2.Lerp(start, new Vector2(d * (6 + 2 * j), 1 + j % 2), u);
                    plate.y += (7 + j % 3 * 3) * Arch(u) + Bell(.61f, .84f, age) * 2;
                    Flake(plate, d * (4.7f * u + 1.6f), 3 + j % 2);
                }
                if (blood != 0) Spray(p.At(0, .58f), t - .37f, true);
                Dust(t - .85f, side);
            }
            else
            {
                float rear = Ease(.04f, .34f, t), split = Ease(.33f, .55f, t);
                float cave = Ease(.65f, 1.08f, t);
                float seam = Size * (5 * split - 3 * cave);
                for (int d = -1; d <= 1; d += 2)
                {
                    var p = Ground(d * seam, 0, d * (21 * split - 17 * cave),
                        1 - .14f * cave, 1 + .26f * rear - .92f * cave);
                    BodyPixels(p, .4f * cave, d < 0 ? -1 : 0, d < 0 ? 0 : 1);
                    for (int j = 0; j < 4; ++j)
                    {
                        float u = Ease(.07f + j * .068f, .32f + j * .071f, t);
                        if (u == 0) continue;
                        var baseRock = p.At(.36f * d, .38f + j * .15f);
                        baseRock.y -= 2 * cave;
                        Flake(baseRock, d * (1.23f * u - 1.1f * cave), u * (5 - j * .45f));
                    }
                }
                if (split > 0)
                    for (int j = 0; j < 12; ++j)
                    {
                        float a = Phase(.34f + j * .022f, .86f + .041f * j, t);
                        var q = new Vector2((Noise(j) - .5f) * 10 * a, (15 + j % 4 * 3) * Arch(a));
                        Dot(q.x, q.y + 1, j % 3 == 1 && blood != 0 ? blood : 0x5d3930);
                        Dot(q.x, q.y, 0x34241c);
                    }
                Dust(t - .98f, -side);
            }
        }

        void Flake(Vector2 p, float a, float reach)
        {
            var arm = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * reach;
            Stroke(p - arm + Vector2.down, p + arm + Vector2.down, 0x192024);
            Stroke(p - arm, p + arm, 0x415847);
            Stroke(p - arm * .8f + Vector2.up, p + arm * .67f + Vector2.up, 0x9aa477);
        }

        // The colony alarm dies in the throat. In the second pose the
        // brow spines briefly bear the entire weight of the inverted body.
        void Spines(float t)
        {
            float barb, crumple;
            Stance p;
            if (Variant == 0)
            {
                float warn = Ease(.03f, .36f, t);
                crumple = Ease(.64f, 1.09f, t);
                float pulse = Bell(.18f, .38f, t) + Bell(.41f, .61f, t);
                float call = warn * (1 - Ease(.58f, .75f, t)) * (.78f + .22f * pulse);
                barb = warn * (1 - .76f * crumple);
                p = Ground(0, 0, -side * 11 * call, 1 - .24f * call + .32f * crumple,
                    1 + .55f * call - .6f * crumple);
                BodyPixels(p, crumple * .36f);
                var sac = p.At(.14f * side, .53f);
                if (call > 0)
                {
                    // A double contraction catches the light on the folds.
                    float w = 4.3f * call, h = 5.1f * call;
                    Oval(sac, w, h, 0x612434, 0xc5611e, 0xffc647);
                    Oval(sac + new Vector2(-side, 1) * call, w * .72f, h * .61f,
                        0xe88b22, 0xffb431, 0xffeb9d);
                    for (int d = -1; d <= 1; d += 2)
                    {
                        var cheek = sac + new Vector2(w * .78f * d, h * .35f);
                        Stroke(cheek, cheek + new Vector2(-d, -2) * call, 0xac4725);
                        Mark(sac + new Vector2(d * w * .46f, -h * .67f), 0xfc9431);
                    }
                    if (pulse > .66f) Mark(sac + new Vector2(-side, 2), 0xfff5c9);
                }
                if (blood != 0) Spray(new Vector2(0, height * .71f), t - .62f, true);
            }
            else if (Variant == 1)
            {
                float somersault = Phase(.06f, .63f, t);
                crumple = Ease(.82f, 1.26f, t);
                barb = Ease(.09f, .29f, t) * (1 - .7f * crumple);
                float stab = Bell(.59f, .78f, t);
                p = Ground(side * 2 * somersault, 10 * Arch(somersault) + Size * 6 * somersault * (1 - crumple) - stab,
                    side * (180 * Ease(0, .98f, somersault) + 9 * stab + 62 * crumple),
                    1 - .5f * crumple, 1 - .28f * stab - .32f * crumple);
                BodyPixels(p, .28f * crumple);
                Dust(t - .63f, side);
            }
            else
            {
                float crawl = Ease(.14f, .64f, t);
                float step = Bell(.12f, .34f, t) + Bell(.35f, .62f, t);
                crumple = Ease(.44f, .83f, t);
                barb = step * .61f;
                p = Ground(8 * side * crawl, step * 2, -side * (12 * step + 8 * crumple),
                    1 + .18f * step, 1 - .65f * crumple);
                BodyPixels(p, crumple * .33f);
                // The discarded tail keeps moving long after the elbows stop.
                float shed = Ease(.17f, .53f, t);
                if (t < .04f) return;
                var root = Vector2.Lerp(p.At(-side * .72f, .34f), new Vector2(-side * 3, 1), shed);
                float lash = 1 - Ease(.8f, 1.5f, t);
                for (int j = 0; j < 34; ++j)
                {
                    float u = j / 33f;
                    float a = t * 18 - u * 6;
                    float x = root.x - side * u * (5 + 10 * shed + 4 * lash * Mathf.Cos(a));
                    float y = root.y + u * (2 + 8 * lash * (1 + Mathf.Sin(a)));
                    Dot(x, y - 1, 0x151125);
                    Dot(x, y, j % 7 == 2 ? 0xf19b45 : 0x7368a5);
                    if (j < 21) Dot(x, y + 1, 0x373052);
                }
                if (blood != 0) Mark(root, blood);
            }
            if (barb <= 0) return;
            for (int d = -1; d <= 1; d += 2)
            {
                var eye = p.At(d * .29f, .84f);
                float spread = Variant == 1 ? .34f : .91f + .2f * Mathf.Sin(36 * t) * (1 - crumple);
                var tip = eye + (p.Up + d * spread * p.Right) * (8 * barb * Size);
                tip.y = Mathf.Max(0, tip.y);
                Stroke(eye + Vector2.left, tip, 0x241831);
                Stroke(eye, tip, 0xb8afe6);
                Mark(eye, 0xffb330);
            }
        }
    }
}
