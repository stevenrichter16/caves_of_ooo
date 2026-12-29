using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // These ten motions share the same shuffle for a dose, a blade and a
        // cloud. Only intact humanoids add the small articulated hand gestures.
        bool poisonHands;
        const int Dregs = 0x291629, Bile = 0x9eab35, BileLight = 0xe2df70, BileDark = 0x535223;
        const int Clot = 0x59112b, Wine = 0x9b2037, Milk = 0xf2e8c7, Spume = 0xacb899;

        float PoisonDuration => Variant switch
        {
            0 => 1.76f, 1 => 1.28f, 2 => 1.62f, 3 => 1.94f, 4 => 1.83f,
            5 => 1.56f, 6 => 1.74f, 7 => 2.04f, 8 => 1.64f, _ => 2.16f
        };

        void DrawPoison(float t)
        {
            switch (Variant)
            {
                case 0: BitterDraught(t); break;
                case 1: Lockjaw(t); break;
                case 2: BlackVein(t); break;
                case 3: MilkLung(t); break;
                case 4: RedWeeping(t); break;
                case 5: AddersKnot(t); break;
                case 6: GallBlisters(t); break;
                case 7: DeadWeight(t); break;
                case 8: MarshBreath(t); break;
                default: Nightshade(t); break;
            }
        }

        // Each angle is absolute, so a rigid head and a collapsing spine can
        // be timed independently. Keep the heel planted until a slide is keyed.
        readonly struct SickPose
        {
            internal readonly Stance Feet, Trunk, Face;
            internal readonly Vector2 Mouth;
            internal SickPose(Stance feet, Stance trunk, Stance face, Vector2 mouth)
            { Feet = feet; Trunk = trunk; Face = face; Mouth = mouth; }
        }

        SickPose Sick(float heel, float legs, float spine, float skull, float down,
            float crouch = 0, float swell = 0, float lift = 0)
        {
            float width = Lerp(radius, Min(4.6f, radius * .69f), down);
            float span = Lerp(height, Min(21, height * .91f), down);
            float joint = body.Hip, collar = Min(.96f, body.Shoulder + .035f);
            // Broad creatures go belly down. Keep the back continuous and
            // put the exhalation on the leading edge instead of over the tail.
            if (!poisonHands && radius * 2 > height * 1.16f)
            {
                float press = 1 - .24f * crouch - .47f * down;
                var animal = Ground(side * (heel * .26f + spine * .026f), lift,
                    side * Clamp(spine * .42f, -28, 28) * (1 - down),
                    1 + .06f * down + swell, Max(.28f, press + swell));
                BodyPixels(animal, .32f * down);
                return new SickPose(animal, animal, animal, animal.At(side * .76f, .69f));
            }
            float slant = Abs(Axis(legs).x);
            var foot = new Vector2(side * heel, slant * width - .5f + lift);
            var boot = BurnPivot(foot, 0, side * legs, width, span * (1 - .72f * crouch));
            var waist = boot.At(0, joint);
            var trunk = BurnPivot(waist, joint, side * spine, width * (1 + swell), span * (1 - .20f * crouch));
            var neck = trunk.At(0, collar);
            var face = BurnPivot(neck, collar, side * skull, width, span);
            BodyPixels(boot, .4f * down, top: joint + .034f);
            BodyPixels(trunk, .32f * down, bottom: joint - .028f, top: collar + .035f);
            BodyPixels(face, .21f * down, bottom: collar - .028f);
            return new SickPose(boot, trunk, face, face.At(side * .48f, .76f));
        }

        // Build a bent sleeve on top of the sampled cloth. Keep the grip
        // legible at native scale with a dark cuff and one light knuckle.
        void WeakArm(SickPose p, int d, Vector2 hand, Vector2 elbow, float reach, float spread = 0)
        {
            if (!poisonHands || reach <= 0) return;
            var root = p.Trunk.At(d * .42f, body.Shoulder - .025f);
            hand = Vector2.Lerp(p.Trunk.At(d * .73f, .37f), hand, reach);
            elbow = Vector2.Lerp(p.Trunk.At(d * .72f, .48f), elbow, reach);
            hand.y = Max(.55f, hand.y);
            elbow.y = Max(.6f, elbow.y);
            var axis = (hand - elbow).normalized;
            var edge = new Vector2(axis.y, -axis.x);
            var upper = (elbow - root).normalized;
            var seam = new Vector2(upper.y, -upper.x);
            var cloth = Skin(0, R(height * .53f));
            var palm = Skin(0, R(height * .81f));
            int ColorOf(Color32 c, int fallback) => c.a < 128 ? fallback : c.r << 16 | c.g << 8 | c.b;
            int skin = ColorOf(palm, 0xd6b581);
            Stroke(root - seam, elbow - seam, Dregs);
            Stroke(root + seam, elbow + seam, 0x45303b);
            Stroke(elbow - edge, hand - edge, Dregs);
            Stroke(elbow + edge, hand + edge, 0x50343b);
            Stroke(root, elbow, ColorOf(cloth, 0x584549));
            Stroke(elbow, hand, skin);
            Mark(hand - axis, Dregs);
            Mark(hand, skin);
            Mark(hand + edge, 0xdab68c);
            Mark(hand + axis, 0x8b6050);
            if (spread > .2f)
                for (int i = -1; i <= 1; i++)
                {
                    var tip = hand + (axis * (i == 0 ? 3 : 2) + edge * (2 * i)) * spread;
                    tip.y = Max(0, tip.y);
                    Stroke(hand, tip, i == 0 ? 0xe1bf98 : skin);
                }
        }

        // Bruises and constriction marks stop at the painted outline.
        void UnderSkin(Vector2 point, int ink)
        {
            int x = R(point.x) + Side / 2, y = R(point.y) + Base;
            if ((uint)x < Side && (uint)y < Side && pixels[y * Side + x].a >= 128)
                pixels[y * Side + x] = Ink(ink);
        }

        void Slick(float x, float growth, int width, int dark, int mid, int light)
        {
            if (growth <= 0) return;
            int w = R(width * growth);
            for (int i = -w; i <= w; i++)
            {
                float n = Noise(13 * i + width * 19);
                int y = Abs(i) < w * .64f && n < .66f ? 1 : 0;
                Dot(x + i, -1, dark);
                Dot(x + i, 0, mid);
                if (y > 0 || n > .84f) Dot(x + i, y, n < .29f || n > .87f ? light : mid);
            }
            if (w > 3) Dot(x + side * (w + 2), 0, mid);
        }
    }
}
