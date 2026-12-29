using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // The split travels vertically. One side loses support first, pulling
        // three remaining attachments taut before it tips the other side over.
        void OpenSeam(float t)
        {
            float open = Ease(.08f, .41f, t);
            var left = Half(-1);
            var right = Half(1);
            Stance Half(int d)
            {
                float u = d == side ? t : t - .105f;
                float tip = Ease(.36f, .68f, u), land = Ease(.63f, .83f, u);
                float angle = d * (8 * open + 85 * tip - 9 * Bell(.68f, .78f, u));
                float w = Lerp(radius * (1 + open * .22f), Min(5.5f, radius * .94f), tip);
                float length = Lerp(height, Min(17, height * .8f), tip);
                var foot = new Vector2(d * (open + tip * 1.6f), w * tip + Bell(.68f, .78f, u));
                var half = BurnPivot(foot, 0, angle, w, length);
                BodyPixels(half, land * .31f, left: d < 0 ? -1 : 0, right: d < 0 ? 0 : 1,
                    cut: AcidCut.Seam, depth: .48f + .44f * open + .38f * land);
                return half;
            }

            // Keep the outline of both halves legible against grass. Paint
            // the shadow behind the scan so it never grows a second pixel.
            if (open > 0)
            {
                int yMax = Min(Side - Base - 2, height + 3);
                for (int y = 0; y <= yMax; y++)
                for (int x = -22; x <= 22; x++)
                {
                    int k = Side * (y + Base) + Side / 2 + x;
                    if (pixels[k].a == 0) continue;
                    if (pixels[k - Side].a == 0) pixels[k - Side] = Ink(Pitch);
                    if (pixels[k - 1].a == 0) pixels[k - 1] = Ink(Pitch);
                }
            }
            foreach (int d in ArcSides)
            {
                var half = d < 0 ? left : right;
                float u = d == side ? t : t - .105f;
                if (u > .19f) Runoff(half.At(.32f * d, .84f), (u - .19f) * 3, Raw, Vitriol);
                SpatterAcid(new Vector2(d * 10, 1), Phase(.66f, .87f, u), 6);
            }

            if (t <= .1f || t >= .67f) return;
            for (int i = 0; i < 3; ++i)
            {
                float y = .32f + .17f * i;
                float snap = Ease(.5f - i * .047f, .65f - i * .047f, t);
                if (snap >= 1) continue;
                Vector2 a = left.At(-.25f, y), b = right.At(.25f, y);
                b.y += i == 1 ? 1.35f : -.8f;
                var mid = (a + b) / 2 + Vector2.down * (i + 3 * snap);
                Tendon(a, mid, b, .51f * (1 - snap), Meat, i == 1 && blood != 0 ? Enamel : Wet);
                Tendon(b, mid, a, .51f * (1 - snap), Meat, i == 1 && blood != 0 ? Enamel : Raw);
            }
        }

        // The right or left sleeve slips off in one heavy piece. Keep the
        // bare arm held out against empty space until the elbow gives.
        void StrippedArm(float t)
        {
            float recoil = Bell(-.025f, .25f, t), lift = Ease(0, .19f, t);
            float strip = Ease(.19f, .42f, t), tear = Phase(.36f, .56f, t);
            float breakAt = Phase(.54f, .71f, t), land = Ease(.55f, .87f, t);
            var bodyAt = Ground(-side * 3 * land, 0, side * (-8 * recoil - 11 * lift + 53 * land),
                1 - .25f * land, 1 - .58f * land);
            BodyPixels(bodyAt, .32f * land, cut: AcidCut.Arm, depth: .55f + radius * (.27f * lift + .54f * strip + .33f * land));
            Vector2 root = bodyAt.At(.32f * side, body.Shoulder);
            var elbow = root + new Vector2(side * (3 + lift * 2), -3 + lift);
            var wrist = elbow + new Vector2(side * (1 + lift * 3), -3 + 7 * lift - 2 * strip);
            var shed = Vector2.Lerp(wrist, new Vector2(13 * side, 1), tear * tear);
            if (acidHands)
            {
                Vector2 loose = Vector2.Lerp(elbow, new Vector2(5 * side, .75f), breakAt * breakAt);
                Vector2 tip = Vector2.Lerp(wrist, new Vector2(10 * side, 1), breakAt * breakAt);
                if (lift < 1 || strip < .12f)
                    PyreArm(root, elbow, wrist, side, .25f, lift);
                else
                {
                    BareBone(root, Vector2.Lerp(elbow, root + new Vector2(2 * side, -3), land));
                    BareBone(loose, tip);
                    AcidPalm(tip, side * (38 + 49 * breakAt), 1 - breakAt, Enamel);
                    if (tear < .96f)
                        Tendon(wrist, (wrist + shed) * .5f, shed, 1 - tear, Meat, Wet);
                }
            }
            else
            {
                var hinge = bodyAt.At(.35f * side, .55f);
                Tendon(hinge, elbow, shed, 1 - Ease(.4f,.67f,t), Meat, Raw);
            }
            if (strip > 0)
            {
                Oval(shed, 1 + strip, 2 - tear, Meat, Raw, tear < 1 ? Vitriol : Wet);
                Runoff(shed, (t - .23f) / .25f, Raw, Vitriol);
            }
            Runoff(root, (t - .42f) / .33f, Raw, Wet);
            SpatterAcid(new Vector2(side * 12, 1), Phase(.56f,.75f,t), 5);
        }

        // Leave the loops on the ground as the body folds over them. Each
        // follows its own falling arc. The wound remains attached to the hip.
        void GutSpill(float t)
        {
            float swell = Bell(.01f, .3f, t), rip = Ease(.12f, .34f, t);
            float knees = Ease(.5f, .69f, t), slump = Ease(.65f, .87f, t);
            float waist = body.Hip + .06f;
            float width = radius * (1 + .24f * swell - .28f * slump);
            float angle = side * (-9 * swell + 14 * rip + 58 * slump);
            Vector2 hipAt = new Vector2(-3 * side * knees, Lerp(height * waist - .5f, 2.1f, knees));
            var pose = BurnPivot(hipAt, waist, angle, width, height * (1 - .25f * slump));
            float hole = .6f + .6f * swell + 3.2f * rip;
            BodyPixels(Ground(-side * 3 * knees, 0, 0, 1, 1 - .7f * knees),
                .42f * knees, top: waist, cut: AcidCut.Belly, depth: hole);
            BodyPixels(pose, .25f * slump, bottom: waist, cut: AcidCut.Belly, depth: hole);
            if (t < .12f) return;
            var wound = pose.At(side * .42f, waist);
            wound.y = Max(1, wound.y);
            Oval(wound, rip * 3.2f, rip * 2.4f, Raw, Pitch, Vitriol);
            for (int i = 0; i < 3; ++i)
            {
                float u = Phase(.14f + .095f * i, .43f + .099f * i, t);
                if (u <= 0) continue;
                float impact = Bell(.43f + .099f * i, .52f + .099f * i, t);
                Vector2 end = new Vector2(side * (4 + 4 * i), 1.5f + impact);
                Vector2 p = new Vector2(Lerp(wound.x, end.x, u) + side * 3 * Arch(u),
                    Lerp(wound.y, end.y, u * u) + 1.4f * Arch(u));
                var bend = new Vector2(p.x + 2 * side, Max(1, wound.y - 5 - 2 * i));
                Tendon(wound, bend, p, 1, Meat, Raw);
                var outer = p + new Vector2(side * 3, 1.3f);
                Tendon(p, p + new Vector2(-side * 2.1f, 5), outer, 1, Pitch, Wet);
                Tendon(outer, outer + new Vector2(side * 2, -2), p, 1, Meat, Raw);
                if (u > .5f)
                {
                    Mark(p + new Vector2(side, 1), Pitch);
                    Mark(p + new Vector2(side * 2, 1), Meat);
                    Mark(p + new Vector2(side, 2), Wet);
                }
                Runoff(p, u, Raw, Vitriol);
            }
            SpatterAcid(wound, Phase(.16f, .42f, t), 6);
        }

        // Acid cuts a belt across the waist. The upper body slides out of
        // alignment, stretches the cord, then hits before the pelvis folds.
        void SeveredWaist(float t)
        {
            float cut = body.Hip + .06f, eat = Ease(-.025f, .26f, t);
            float slide = Ease(.21f, .51f, t), tip = Ease(.32f, .61f, t);
            float down = Phase(.35f, .61f, t), buckle = Ease(.65f, .85f, t);
            var belt = new Vector2(-side * buckle * 1.6f, height * cut * (1 - buckle * .71f));
            float w = Lerp(radius, Min(4, radius * .68f), tip);
            float y = Lerp(height * cut, w - .5f, down * down) + Bell(.61f, .71f, t);
            var root = new Vector2(side * (6 * slide + tip), y);
            var top = BurnPivot(root, cut, side * (tip * 92 - 7 * Bell(.1f, .29f,t)), w, Lerp(height, Min(height, 21), tip));
            float depth = .8f + 1.9f * eat;
            var legs = BurnPivot(belt, cut, -side * 57 * buckle, radius * (1 - .4f * buckle), height * (1 - .44f * buckle));
            BodyPixels(legs, .32f * buckle, top: cut, cut: AcidCut.Waist, depth: depth);
            BodyPixels(top, .25f * tip, bottom: cut, cut: AcidCut.Waist, depth: depth);
            if (t > .12f)
            {
                var a = belt + Axis(-side * 57 * buckle) * -2;
                var b = top.At(0, cut + .12f);
                float snap = Ease(.41f, .56f, t);
                var mid = (a + b) * .5f - Vector2.up * snap * 5;
                Tendon(a, mid, b, .55f * (1 - snap), Meat, blood == 0 ? Tarnish : Enamel);
                Tendon(b, mid, a, .55f * (1 - snap), Meat, Wet);
                Runoff(b, Phase(.25f, .56f, t), Raw, Wet);
                Runoff(a, Phase(.47f, .83f, t), Raw, Vitriol);
            }
            SpatterAcid(new Vector2(side * 12, 1), Phase(.60f, .79f, t), 7);
        }
    }
}
