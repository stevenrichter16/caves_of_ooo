using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Two wet tracks run out of the eyes. Hands come away bloody, then
        // fall independently while the head sinks between them.
        void RedWeeping(float t)
        {
            float recoil = Bell(0, .14f, t), panic = Ease(.1f, .26f, t);
            float buckle = Ease(.36f, .59f, t), release = Ease(.51f, .77f, t);
            float fall = Ease(.73f, .89f, t);
            var p = Sick(-3 * buckle - 3 * fall, 72 * buckle + 18 * fall,
                6 + 7 * recoil + 16 * release + 62 * fall,
                11 - 24 * panic + 54 * release + 59 * fall,
                .24f * buckle + .76f * fall, .84f * buckle * (1 - fall));
            int red = blood == 0 ? 0x685427 : blood;
            for (int d = -1; d <= 1; d += 2)
            {
                float delay = d == side ? 0 : .038f;
                float trail = Ease(delay, .225f + delay, t);
                float letGo = Ease(.32f + delay, .56f + delay, t);
                var eye = p.Face.At(.29f * d, .841f);
                var palm = eye + new Vector2(d * (1 + 3 * letGo), -1 - 4 * letGo);
                var joint = p.Trunk.At(d * 1.11f, .46f);
                palm = Vector2.Lerp(palm, new Vector2(side * 5 + d * 5, 1), release);
                joint = Vector2.Lerp(joint, new Vector2(side * 3 + d * 4, 1), fall);
                WeakArm(p, d, palm, joint, Ease(.06f + delay, .21f + delay, t), letGo * (1 - release));
                if (poisonHands && t > .32f + delay)
                {
                    Mark(palm, red);
                    Mark(palm + Vector2.right * d, Clot);
                }
                for (int i = 0; i <= R(5 * trail); i++)
                    UnderSkin(eye - p.Face.Up * i, i == 0 ? Dregs : i == 1 ? 0xe25543 : red);
                for (int i = 0; i < 4; i++)
                {
                    float age = Phase(0, .136f, t - .215f - delay - .096f * i);
                    if (age <= 0 || age >= 1) continue;
                    var a = eye - p.Face.Up * 3 + Vector2.right * d;
                    a.y *= 1 - age * age;
                    Mark(a, red);
                    Mark(a + Vector2.up, Clot);
                }
                Slick(d * 3 + side * 2, Ease(.34f + delay, .83f, t), 3, Dregs, Clot, red);
            }
        }

        // Dark, tense swellings break through the skin in succession. The
        // last blisters split against the ground, leaving torn yellow skins.
        void GallBlisters(float t)
        {
            float fever = Bell(0, .18f, t) - .53f * Bell(.18f, .26f, t);
            float swell = Ease(.07f, .39f, t), burst = Ease(.395f, .48f, t);
            float list = Ease(.37f, .61f, t), drop = Ease(.59f, .75f, t);
            var p = Sick(4 * drop, -36 * list - 54 * drop, 7 + 12 * fever - 38 * list - 59 * drop,
                12 + 15 * swell - 47 * burst - 71 * drop, drop,
                .43f * list * (1 - drop), .34f * swell - .46f * burst);
            for (int i = 0; i < 8; i++)
            {
                float start = .053f * i;
                if (t < start) break;
                float rip = .365f + .068f * i, open = Ease(rip, rip + .055f, t);
                float growth = Ease(start, start + .19f, t);
                int d = (i % 2 == 0 ? -1 : 1) * side;
                var layer = i < 4 ? p.Trunk : i < 6 ? p.Face : p.Feet;
                var a = layer.At(d * (.44f + Noise(i * 4) * .32f),
                    i < 4 ? .435f + .061f * i : i < 6 ? .78f + .035f * (i - 4) : .23f);
                float r = (.68f + 1.26f * Noise(5 * i + 1)) * growth;
                a.y = Max(.8f, a.y);
                if (open < 1)
                {
                    Oval(a, r, .8f * r * (1 - .72f * open), Clot, 0x9c4829, 0xc48536);
                    if (growth > .61f)
                    {
                        Mark(a, 0xce873b);
                        Mark(a + Vector2.up, 0xffde8d);
                        Mark(a + layer.Right * d, Wine);
                    }
                }
                else
                {
                    Mark(a, Wine);
                    Mark(a + layer.Right * d, BileDark);
                }
                if (SpellFxSettings.Mode != SpellFxMode.Full) continue;
                float u = Phase(rip, rip + .14f, t);
                if (u > 0 && u < 1)
                {
                    var b = a + new Vector2(d * (5 + i % 3) * u, 4 * Arch(u) - a.y * u * u);
                    Mark(b, BileLight);
                    Mark(b - Vector2.right * d, Bile);
                    Mark(b + Vector2.up * (3 * u), Wine);
                }
            }
            Slick(-side * 6, Ease(.59f, .94f, t), 8, Dregs, 0x795324, 0xd9b446);
        }

        // The host falls before the seed breaks. A stem takes the last
        // pulse from the back and bows as the berries put weight on it.
        void Nightshade(float t)
        {
            float shock = Bell(0, .109f, t), fall = Ease(.075f, .29f, t);
            float recoil = Bell(.29f, .39f, t), beat = Bell(.44f, .51f, t);
            var p = Sick(-7 * fall, 90 * fall, 9 + 19 * shock + 81 * fall - 12 * recoil - 6 * beat,
                12 + 13 * shock + 78 * fall - 13 * recoil, fall);
            var seam = p.Trunk.At(-side * .53f, .53f);
            if (t < .25f) return;
            Slick(seam.x, Ease(.25f, .52f, t), 5, Dregs, Clot, 0x86253a);
            var root = seam - Vector2.up;
            Stroke(root - Vector2.right * 2, root + Vector2.right * 2, Clot);
            float stem = Ease(.34f, .72f, t), bend = Ease(.72f, .94f, t);
            if (stem <= 0) return;
            for (int d = -1; d <= 1; d += 2)
            {
                float progress = d == side ? stem : Ease(.486f, .828f, t);
                float tall = d == side ? 11 : 8;
                var elbow = root + new Vector2(-d * 2, tall + 3);
                var end = root + new Vector2(d * (6 + 2 * bend), tall - 4 * bend);
                end.y = Min(14, end.y);
                var tip = Tendon(root, elbow, end, progress, 0x29232a, 0x7e8f3f);
                for (int i = 0; i < 3; i++)
                {
                    float joint = .25f + .215f * i;
                    if (progress < joint) break;
                    var a = Curve(root, elbow, end, joint);
                    float open = Ease(joint, joint + .235f, progress);
                    var leaf = a + new Vector2((i % 2 == 0 ? d : -d) * 4, 2 - bend) * open;
                    Stroke(a + Vector2.down, leaf, 0x24352b);
                    Stroke(a, leaf, 0x809835);
                    Mark(Vector2.Lerp(a, leaf, .65f) + Vector2.up, 0xc6bf4d);
                }
                if (progress < .75f) continue;
                float fruit = Ease(.75f, 1, progress);
                for (int i = 0; i < 2; i++)
                {
                    var at = tip + new Vector2(d * i * 2, -2 - 2 * i) * fruit;
                    Stroke(tip, at, 0x364431);
                    Oval(at, 1.32f * fruit, 1.52f * fruit, 0x230f27, 0x6f2052, 0xc85067);
                    Mark(at, 0x98305b);
                }
            }
        }
    }
}
