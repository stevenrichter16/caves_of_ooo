using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Erode in the victim's own coordinates. The wound travels with the
        // piece, including through a flip or a rotation.
        bool acidHands;
        const int Vitriol = 0xc7ed42, Glint = 0xf5ffb2, Tarnish = 0x697f19,
            Pitch = 0x281622, Sludge = 0x303517, Enamel = 0xffedc5, Marrow = 0xad7052;
        int Raw => blood == 0 ? Tarnish : blood;
        int Meat => blood == 0 ? Sludge : 0x681424;
        int Wet => blood == 0 ? Vitriol : 0xff7661;
        float AcidDuration => Variant switch
        {
            0 => 1.86f, 1 => 1.76f, 2 => 1.60f, 3 => 2.08f, 4 => 1.80f,
            5 => 1.96f, 6 => 2.14f, 7 => 2.20f, 8 => 1.74f, _ => 2.22f
        };

        void Dissolve(float t)
        {
            switch (Variant)
            {
                case 0: FaceSlough(t); break;
                case 1: HollowChest(t); break;
                case 2: SoftKnees(t); break;
                case 3: LooseJaw(t); break;
                case 4: OpenSeam(t); break;
                case 5: StrippedArm(t); break;
                case 6: GutSpill(t); break;
                case 7: BareFrame(t); break;
                case 8: SeveredWaist(t); break;
                default: LastHand(t); break;
            }
            AcidPool(t);
        }

        enum AcidCut { None, Crown, Ribs, Feet, Mouth, Seam, Arm, Belly, Skin, Waist, Bath }

        // Signed distance from the wet edge, in world pixels. One bright
        // pixel of active acid, then exposed tissue, then intact cloth.
        bool Corrode(ref Color32 color, float u, float v, AcidCut cut, float depth)
        {
            float x = u * radius, y = v * height;
            float grain = Noise(R(x) * 3 + 11 * R(y));
            float waist = body.Hip + .06f;
            float chest = (body.Hip + body.Shoulder) * .5f + .03f;
            float edge = cut switch
            {
                AcidCut.Crown => (1 - v) * height + Abs(x) * .23f + 2 * Noise(R(x) * 7),
                AcidCut.Ribs => new Vector2(x, (v - chest) * height * 1.65f).magnitude,
                AcidCut.Feet => y + x * side * .3f,
                AcidCut.Mouth => new Vector2(x - side * radius * .36f, (v - .72f) * height * 2.9f).magnitude,
                AcidCut.Seam => Abs(x + .45f * Sin(7 * v)) * 1.65f + (1 - v) * 2.1f,
                AcidCut.Arm => radius - side * x + Abs(v - .52f) * height * .68f,
                AcidCut.Belly => new Vector2(x - side * radius * .4f, (v - waist) * height).magnitude,
                AcidCut.Skin => (1 - Abs(u)) * radius + 2 * Noise(R(x) * 3) - 3 * v,
                AcidCut.Waist => Abs(v - waist) * height + (u * side + 1) * .9f,
                _ => y + .6f * Sin(u * 5)
            };
            edge += .64f * grain - depth;
            // Keep the eyes above an eroding jaw or an open chest.
            if ((cut == AcidCut.Mouth || cut == AcidCut.Ribs) && v > body.Shoulder + .13f)
                return true;
            if (edge < 0) return false;
            if (edge < .85f) color = Ink(grain < .55f ? Glint : Vitriol);
            else if (edge < 1.7f) color = Ink(grain < .48f ? Tarnish : Raw);
            else if (edge < 2.6f) color = Tone(color, Meat, .6f);
            return true;
        }

        // The breaking bubbles stop before RestingPixels takes the snapshot.
        // The pool lives on the corpse and never changes tile hazards.
        void AcidPool(float t)
        {
            float spread = Ease(Variant == 9 ? -.16f : .13f, .79f, t);
            if (spread <= 0) return;
            int reach = R(spread * (Variant switch
            {
                1 => 9, 2 => 11, 4 => 15, 7 => 13, 9 => 14, _ => 10
            }));
            int center = R(side * spread * (Variant switch { 2 => 5, 3 => -3, 5 => 3, 6 => 4, 8 => 6, _ => 0 }));
            for (int i = -reach; i <= reach; i++)
            {
                int x = i + center;
                float n = Noise(i * 7 + Variant * 23);
                float f = 1 - i * i / (float)Max(1, reach * reach);
                int top = R((1.3f + n * 2) * f);
                int floor = f + n * .3f > 1 ? -2 : -1;
                for (int y = floor; y <= top; y++)
                {
                    int k = (Base + y) * Side + Side / 2 + x;
                    if (pixels[k].a > 0 && (y > 0 || n > .37f)) continue;
                    int ink = y == floor ? Sludge : y == top ? Tarnish :
                        y == floor + 1 && n < .42f ? Vitriol : n > .65f ? 0x55551b : 0x7e8c20;
                    pixels[k] = Ink(ink);
                }
            }
            if (SpellFxSettings.Mode != SpellFxMode.Full) return;
            for (int i = 0; i < 9; i++)
            {
                float age = (t - .32f - Noise(i * 3 + Variant) * .52f) / .15f;
                if (age <= 0 || age >= 1) continue;
                float x = center + (i % 2 == 0 ? -1 : 1) * reach * (.54f + .4f * Noise(i * 11));
                if (age < .52f)
                    Oval(new Vector2(x, 1 + age * 2), 1, 1, Tarnish, 0x829421, Glint);
                else
                {
                    float rise = (age - .52f) * 10;
                    Dot(x - rise * .5f, 3 + rise, Glint);
                    Dot(x + rise * .43f, 2 + rise * .76f, Vitriol);
                }
            }
        }

        // A hanging strand necks down, breaks and beads under gravity.
        void Runoff(Vector2 root, float age, int ink, int highlight)
        {
            if (age < 0 || age >= 1 || root.y < 1) return;
            float end = Max(1, root.y * (1 - age * age) - age * 4);
            float start = Lerp(root.y, end, Ease(.46f, .94f, age));
            Stroke(new Vector2(root.x, start), new Vector2(root.x, end), ink);
            Dot(root.x, end, highlight);
            if (age > .24f && age < .78f) Dot(root.x + 1, end, ink);
        }

        void SpatterAcid(Vector2 from, float u, float radiusX)
        {
            if (u <= 0 || u >= 1 || SpellFxSettings.Mode != SpellFxMode.Full) return;
            for (int i = 1; i <= 9; i++)
            {
                float n = Noise(i * 5);
                float x = from.x + (i % 2 == 0 ? -1 : 1) * radiusX * u * (.45f + n);
                float y = Lerp(from.y, .5f, u * u) + (2 + 5 * Noise(i)) * Arch(u);
                Dot(x, y - 1, i % 3 == 0 ? Raw : Tarnish);
                Dot(x, y, i % 3 == 0 ? Wet : Glint);
            }
        }

        void BareBone(Vector2 a, Vector2 b)
        {
            var normal = (b - a).normalized;
            normal = new Vector2(-normal.y, normal.x);
            Stroke(a + normal, b + normal, Pitch);
            Stroke(a - normal, b - normal, Meat);
            Stroke(a, b, Enamel);
            Mark(a + normal, Marrow);
            Mark(b - normal, Marrow);
        }

        void AcidPalm(Vector2 wrist, float angle, float spread, int ink, float length = 1)
        {
            var axis = Axis(angle);
            var edge = new Vector2(axis.y, -axis.x);
            var palm = wrist + axis;
            Oval(palm, 1.35f, 1.4f, Meat, ink, ink);
            for (int i = -1; i <= 1; i++)
            {
                var end = palm + axis * (i == 0 ? 3 : 2) * length + edge * (i * (1 + spread * length));
                Stroke(palm + edge * i, end + axis, Meat);
                Stroke(palm, end, ink);
                Mark(end, Enamel);
            }
            Stroke(wrist, palm - side * edge * 2.35f, ink);
        }
    }
}
