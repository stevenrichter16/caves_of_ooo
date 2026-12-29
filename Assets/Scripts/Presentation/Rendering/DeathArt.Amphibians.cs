using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // The skin is a window. A slow contraction follows the first
        // double beat, long after the feet or the skin have given way.
        void GlassHeart(float t)
        {
            float beat = Bell(.09f, .28f, t) + .8f * Bell(.31f, .46f, t)
                + .67f * Bell(.74f, 1.06f, t) + .3f * Bell(1.18f, 1.31f, t);
            float clear = Ease(.03f, .26f, t);
            float fade = Ease(.96f, 1.53f, t);
            Stance p;
            if (Variant == 0)
            {
                // The belly expands around the beat then caves inward.
                float swell = Ease(.04f, .39f, t) - Ease(.84f, 1.22f, t);
                // A short body can distend upwards. A tall wearer expands
                // across the ribs instead, clear of the damage readout.
                float room = Mathf.Clamp01((26 - height) / (.82f * height));
                float pulse = .62f * swell + .2f * beat;
                p = Ground(0, 0, -side * 9 * fade, 1 + .43f * swell + .14f * beat + .12f * pulse * (1 - room),
                    1 + room * pulse - .51f * fade);
                BodyPixels(p, fade * .4f, opacity: 1 - .4f * clear * (1 - fade));
            }
            else if (Variant == 1)
            {
                // A last bound. Pale limbs extend behind the still-beating
                // heart. The frame goes limp at the top of the trajectory.
                float leap = Phase(.17f, .92f, t);
                float turn = Ease(.37f, .96f, t);
                float crush = Ease(.84f, 1.08f, t);
                float crouch = Bell(.01f, .27f, t);
                p = Ground(side * (8 * leap - 3 * crouch), 16 * Arch(leap) + 2 * Bell(.93f, 1.13f, t),
                    side * (23 * Arch(leap) + 174 * turn), 1 - .37f * Arch(leap),
                    1 + .21f * Arch(leap) - .48f * crouch - .56f * crush);
                BodyPixels(p, .46f * crush, opacity: 1 - .57f * clear * (1 - fade));
                for (int d = -1; d <= 1; d += 2)
                {
                    var hipJoint = p.At(.3f * d, .29f);
                    var knee = hipJoint + new Vector2(d * 5, -3) * Arch(leap);
                    var toe = knee + new Vector2(-side * 4 + d * 3, -7) * Arch(leap);
                    if (toe.y < 0) toe.y = 0;
                    if (knee.y < 0) knee.y = 0;
                    Stroke(hipJoint, knee, 0xb7ef99);
                    Stroke(knee, toe, 0x80c69f);
                    if (leap > .15f && leap < .96f) Mark(toe + Vector2.right * d, 0xe6ffd3);
                }
                Dust(t - .92f, side);
                if (blood != 0) Spray(new Vector2(7 * side, 2), t - .91f, true, true);
            }
            else
            {
                // The resinous skin peels away on both sides. The ribs stay
                // upright a beat longer, suspended by a fine wet membrane.
                float peel = Ease(.15f, .67f, t);
                float fall = Ease(.32f, .83f, t);
                float drain = Ease(.77f, 1.36f, t);
                p = Ground(0, 6 * peel * (1 - drain), side * 68 * drain,
                    1 - .52f * drain, 1 + .27f * peel - .72f * drain);
                for (int d = -1; d <= 1; d += 2)
                {
                    var half = Ground(d * 6 * peel, 0, d * 53 * peel,
                        1 - .48f * fall, 1 - .48f * fall);
                    BodyPixels(half, .34f * drain, d < 0 ? -1 : 0, d < 0 ? 0 : 1,
                        opacity: 1 - .38f * clear * (1 - fade));
                    if (peel < .1f || drain > .88f) continue;
                    var edge = half.At(d * .22f, .65f);
                    var root = p.At(0, .51f);
                    for (int j = 0; j <= 19; ++j)
                    {
                        var strand = Vector2.Lerp(edge, root, j / 19f);
                        strand.y -= Arch(j / 19f) * (2 + 3 * drain);
                        if (strand.y >= 0) Mark(strand, j % 3 == 0 ? 0xc3fdd7 : 0x4ca092);
                    }
                }
            }
            if (clear <= 0) return;
            Stroke(p.At(0, .12f), p.At(0, .85f), 0x80b988);
            for (int i = 0; i < 4; ++i)
            for (int d = -1; d <= 1; d += 2)
            {
                var root = p.At(0, .31f + .12f * i);
                var tip = p.At(d * (.36f + .15f * Mathf.Sin(i)) * clear, .25f + .12f * i);
                Stroke(root, tip, i % 2 == 1 ? 0xbcf39f : 0x7ecf9d);
                Mark(tip + p.Up, 0xd4ffb1);
            }
            var heart = p.At(0, .53f);
            float r = Size * (1.6f + 1.34f * beat - .66f * fade) * clear;
            Oval(heart, r, r, 0x532039, fade > .67f ? 0x8b3443 : 0xe92c49, 0xff967a);
            if (beat > .3f) Mark(heart + Vector2.up, 0xffede1);
        }

        // The maw and the jaw separate across a cut in the live silhouette.
        // The opening can swallow a throat, release stolen lights, or admit a
        // last lash of the tongue. None of the lights are spawned entities.
        void GreatMaw(float t)
        {
            float gape, fold, x, pitch;
            if (Variant == 0)
            {
                float gulp = Ease(.07f, .5f, t);
                float clap = Ease(.59f, .7f, t);
                gape = gulp - clap + .21f * Bell(.72f, .87f, t);
                fold = Ease(.5f, .73f, t);
                pitch = 0;
                x = 0;
                Dust(t - .68f, side);
                if (blood != 0) Spray(new Vector2(0, height * .3f), t - .64f, true);
            }
            else if (Variant == 1)
            {
                float cough = Bell(.03f, .5f, t) + .8f * Bell(.51f, .92f, t);
                gape = .37f * cough + .28f * Bell(.16f, 1.16f, t);
                fold = Ease(.76f, 1.24f, t);
                pitch = -side * (24 * cough + 63 * fold);
                x = side * (3 * cough + 4 * fold);
            }
            else
            {
                float pull = Ease(.55f, .87f, t);
                gape = .45f * (Ease(.05f, .21f, t) - Ease(.74f, .93f, t));
                fold = Ease(.71f, 1.11f, t);
                pitch = side * (-21 * gape + 17 * pull);
                x = side * (-3 * gape + 6 * pull);
            }
            float w = 1 + .31f * gape + (Variant == 1 ? -.55f : .09f) * fold;
            float h = 1 - (Variant == 1 ? .17f : .59f) * fold;
            var jaw = Ground(x, 0, pitch, w, h);
            var upper = new Stance(jaw.Center + jaw.Up * (14 * Size * gape), pitch, jaw.Width, jaw.Length);
            if (gape > .02f)
            {
                int span = R(jaw.Width * .8f);
                for (int j = -span; j <= span; ++j)
                {
                    float u = j / (float)Mathf.Max(1, span);
                    var a = jaw.At(u * .8f, .46f);
                    var b = upper.At(u * .8f, .51f);
                    Stroke(a, b, Mathf.Abs(u) < .68f ? 0x301222 : 0x872331);
                    if (Mathf.Abs(u) < .58f) Stroke(a, Vector2.Lerp(a, b, .21f), 0xd24550);
                    if (j % 3 == 0 && gape > .22f)
                        Stroke(b, b - jaw.Up * (1 + Mathf.Abs(j % 2)), 0xffe4ae);
                }
            }
            BodyPixels(jaw, .36f * fold, top: .5f);
            BodyPixels(upper, .31f * fold, bottom: .5f);
            if (Variant == 0 && gape > .11f)
            {
                var throat = jaw.At(0, .47f) + jaw.Up * (3 * gape);
                Oval(throat, gape * 5, gape * 3, 0x741e39, 0xc0405c, 0xf98275);
                for (int d = -1; d <= 1; d += 2)
                    Stroke(jaw.At(.58f * d, .48f), upper.At(.5f * d, .45f), 0xe3d891);
            }
            if (Variant == 1)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = Phase(.22f + .071f * i, .99f + .079f * i, t);
                    if (a <= 0 || a >= 1) continue;
                    float heading = i % 2 == 0 ? -1 : 1;
                    var bug = Vector2.Lerp(jaw.At(0, .65f), new Vector2(
                        heading * (5 + Noise(i) * 13) + Mathf.Sin(a * 12 + i) * 3, 28 + 8 * Noise(i + 4)), a);
                    bug.y += 6 * Arch(a);
                    Mark(bug, 0x181b20);
                    Mark(bug + Vector2.down, a < .78f ? 0xfffa68 : 0x95873a);
                    if (Mathf.Sin(72 * a) > 0 && a < .78f)
                    {
                        Mark(bug + Vector2.right, 0xffefbb);
                        Mark(bug + Vector2.left, 0xffefbb);
                    }
                }
            }
            if (Variant == 2 && t > .08f)
            {
                float snap = Ease(.08f, .29f, t);
                float wrap = Ease(.34f, .91f, t);
                var root = jaw.At(0, .53f);
                var end = root + new Vector2(side * (16 - 14 * wrap), 2 - 4 * wrap) * snap;
                end.y = Mathf.Max(1, end.y);
                var bend = root + new Vector2(side * (10 + 13 * wrap), 30 - 33 * fold) * snap;
                for (int i = 0; i <= 52; i++)
                {
                    var a = Curve(root, bend, end, i / 52f);
                    Dot(a.x, a.y - 1, 0x582037);
                    Mark(a, 0xc03f50);
                    if (i < 43) Dot(a.x, a.y + 1, 0xff9076);
                }
                Oval(end, 2 * snap, snap, 0x67233a, 0xbf4554, 0xff9882);
            }
        }
    }
}
