using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        void BloomWarden(float t)
        {
            switch (Variant)
            {
                case 1: WardenSecond(t); break;
                case 2: WardenThird(t); break;
                default: DrivenStep(t, false); break;
            }
        }

        void BloomHound(float t)
        {
            switch (Variant)
            {
                case 1: HoundSecond(t); break;
                case 2: HoundThird(t); break;
                default: DrivenStep(t, true); break;
            }
        }

        // The first take on both hosts shares one compulsion. An unfinished
        // step pulls the body forward while the head goes slack. Nothing moves
        // in the simulation. The stalk roots follow the buckling silhouette.
        void DrivenStep(float t, bool hound)
        {
            float stride = Ease(.09f, .44f, t);
            float buckle = Ease(.38f, .81f, t);
            float wilt = Ease(1.06f, 1.47f, t);
            float jerk = Bell(.055f, .29f, t);
            float arch = Bell(.48f, .92f, t);
            float step = Bell(.095f, .44f, t);
            float forward = side * (stride * 4 - 2 * buckle);
            float neck = 0;
            for (int y = 0; y < height; y++)
            for (int x = -R(radius) - 1; x <= R(radius) + 1; x++)
            {
                var c = Skin(x, y);
                if (c.a < 64) continue;
                float h = y / (float)height;
                float leg = 1 - Mathf.InverseLerp(.12f, .54f, h);
                bool leading = x * side > 0;
                float sag = Ease(0, .19f, t) * Mathf.Max(0, h - .42f);
                float dx = forward * (1 - leg) + side * (leading ? 7 * stride : -1.6f * step) * leg;
                dx += side * (jerk * 2 * h - sag * 8 + 2.5f * arch * h);
                float py = y * (1 - buckle * (hound ? .52f : .58f) - wilt * .17f)
                    + leg * step * (leading ? 5 : 0) - sag * 7 * (1 - buckle) + 3 * arch * h;
                if (hound) py += (1 - Mathf.Abs(x) / Mathf.Max(1, radius)) * 2 * arch;
                if (y == height - 1) neck = Mathf.Max(neck, py);
                Put(R(x + dx), R(py), Tone(c, 0x3a1521, .39f * buckle));
            }

            // Hound: three pairs along the back. Warden: three neck seams
            // followed by the two wrists. Each bud swells before it opens.
            int count = hound ? 6 : 5;
            for (int j = 0; j < count; j++)
            {
                int k = j % 2 == 0 ? 1 : -1;
                float pos = hound ? (j / 2 - 1) * .54f + k * .13f : j < 3 ? (j - 1) * .35f : k * .8f;
                float x = forward + radius * pos;
                float y = Mathf.Max(2, neck * (hound || j < 3 ? .68f : .40f));
                float bud = .18f + .048f * j;
                float tear = .51f + .053f * j;
                float open = Ease(tear, tear + .14f, t);
                float swell = Ease(bud, tear, t);
                float spring = Bell(tear, tear + .21f, t);
                float bend = hound ? pos * 6 + k * .8f : pos * 7;
                float stalk = hound ? (k > 0 ? 10 : 5) : (j == 1 ? 11 : 7);
                float length = swell * (2 + open * stalk + 2 * spring - 3 * wilt);
                if (length < .3f) continue;
                float tx = x, ty = y;
                for (int i = 0; i <= R(length); i++)
                {
                    float q = i / Mathf.Max(1, length);
                    tx = x + bend * open * q + k * Mathf.Sin(q * 3.14f) * open * 1.2f;
                    ty = y + i - wilt * q * q * 2;
                    Dot(tx - 1, ty, 0x4a192f);
                    Dot(tx, ty, q < .45f ? 0xab1c32 : 0xeabda1);
                    if (q < .6f) Dot(tx + 1, ty, q < .26f ? 0x821c31 : 0xf77f79);
                }
                Cap(tx, ty, open, spring);
                BloomBurst(x + bend, y + 10, t - tear - .07f, j);
            }
        }

        // Short-lived debris from the opening caps. The separate persistent
        // cloud is rendered by BloomSporeArt only while real gas is present.
        void BloomBurst(float x, float y, float age, int seed)
        {
            if (age <= 0 || age > .66f) return;
            for (int i = 0; i < 8; i++)
            {
                float v = Noise(i * 13 + seed * 7);
                if (age > .35f + .30f * v) continue;
                float px = x + (v - .5f) * 49 * age;
                float py = y + (16 + 23 * Noise(i * 8 + seed)) * age - 44 * age * age;
                Dot(px, py, i % 4 == 0 ? 0xf1bb90 : i % 3 == 1 ? 0xfbf2be : 0xcd80b4);
                if (i % 3 == 0 && age < .22f) Dot(px, py - 1, 0xe0837c);
            }
        }

        void Cap(float x, float y, float open, float pulse)
        {
            int w = R(1 + open + pulse);
            for (int i = -w; i <= w; i++)
            {
                bool rim = Mathf.Abs(i) == w;
                float h = y + (rim ? 0 : 1);
                Dot(x + i, h + 1, 0x4a253e);
                Dot(x + i, h, rim ? 0xec9999 : 0xfff4bd);
                Dot(x + i, h - 1, rim ? 0x773543 : 0xc5646b);
                if (!rim && i % 2 == 0) Dot(x + i, h - 2, 0x652936);
            }
        }
    }
}
