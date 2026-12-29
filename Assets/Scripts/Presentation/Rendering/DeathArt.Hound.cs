using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // Chin first. The rear legs keep driving as the muzzle scrapes the
        // ground. A single travelling ridge tears open from rump to neck.
        private void HoundSecond(float t)
        {
            int facing = flip ? -1 : 1;
            float size = Mathf.Clamp(height / 11f, .65f, 1.25f);
            float slide = Ease(.055f, .42f, t);
            float kick = Bell(.06f, .37f, t);
            float center = side * size * (4 * slide + 2 * kick);
            float widen = 1 + .2f * slide;
            float width = radius * widen;
            int dark = (blood & 0xfefefe) >> 1;

            if (blood != 0)
            {
                int reach = R((radius + 3) * slide);
                for (int i = 0; i < reach; i++)
                {
                    Dot(center - side * i, 0, dark);
                    if (i % 3 != 1) Dot(center - side * i, 1, blood);
                }
            }

            // Inverse sample each column so the body stays continuous where
            // the shoulder buckles and where the wave lifts the skin.
            float Back(float u)
            {
                float drop = Ease(.12f - u * .1f, .32f - u * .1f, t);
                float ripple = Bell(.17f + .53f * u, .46f + .53f * u, t);
                return height * (1 - .53f * drop) + size * 3 * ripple;
            }

            for (int x = -R(width) - 1; x <= R(width) + 1; x++)
            {
                float u = Mathf.Clamp01(.5f + .5f * facing * x / width);
                float top = Back(u);
                for (int y = 0; y < top; y++)
                {
                    float v = y * height / top;
                    float leg = 1 - Mathf.InverseLerp(0, hip + 1, v);
                    var c = Skin(R(x / widen + side * leg * kick * 3), R(v));
                    if (c.a < 64) continue;
                    Put(x + R(center), y, Tone(c, 0x3c1a31, slide * (.22f + .34f * leg)));
                }
            }
            Dust(t - .22f, side);

            // Five teeth bow toward the tail one after another. The spent
            // stalks lie combed flat along the split.
            for (int i = 0; i < 5; i++)
            {
                float u = .13f + .155f * i;
                float age = t - (.17f + .53f * u);
                if (age <= 0) continue;
                float split = Ease(0, .12f, age);
                float crest = Bell(.03f, .34f, age);
                float rake = Ease(.08f, .42f, age);
                float x = center + facing * width * (2 * u - 1);
                float y = Back(u) * .65f;
                float length = size * (split * (3 + i % 2) + 9 * crest - 1.6f * rake);
                float lean = -facing * size * (5 * rake + 2 * crest);
                int steps = Mathf.CeilToInt(length + Mathf.Abs(lean));
                for (int k = 0; k <= steps; k++)
                {
                    float a = k / (float)Mathf.Max(1, steps);
                    float px = x + lean * a * a, py = y + length * a;
                    Dot(px, py - 1, blood != 0 && a < .3f ? dark : 0x531f41);
                    Dot(px, py, blood != 0 && a < .3f ? blood : a < .64f ? 0xc76872 : 0xffdebb);
                }
                Cap(x + lean, y + length, split, crest * .5f);
                BloomBurst(x - facing * 3 * size, height * .31f + 14 * size, age - .17f, i);
            }
        }

        // The hound pitches all the way over its shoulder. Its feet keep
        // running in the air until the two rows pry apart under its weight.
        private void HoundThird(float t)
        {
            const float land = .50f;
            float size = Mathf.Clamp(height / 11f, .65f, 1.25f);
            float spring = Mathf.InverseLerp(.05f, land, t);
            float arc = 4 * spring * (1 - spring);
            float tuck = Bell(0, .39f, t);
            float impact = Bell(.46f, .61f, t);
            float settle = Ease(.79f, 1.20f, t);
            float turn = side * (180 * Ease(.025f, land, t) + 12 * impact - 5 * Bell(.61f, .77f, t));
            float sin = Mathf.Sin(turn * Mathf.Deg2Rad), cos = Mathf.Cos(turn * Mathf.Deg2Rad);
            float center = side * (spring * 2 + 3 * arc) * size;
            float scale = 1 - .29f * impact - .36f * settle;
            float mid = (height - 1) * .5f;
            float lift = mid * scale + arc * (radius + 1) + 2 * size * Bell(.53f, .71f, t);
            float breadth = 1 - .25f * tuck + .14f * impact;
            float scissor = Bell(.42f, .64f, t) - Bell(.64f, .86f, t) + .42f * Bell(.86f, 1.03f, t);
            int reach = R(radius + mid + 4);
            for (int y = 0; y <= R(lift) + reach; y++)
            for (int x = -reach; x <= reach; x++)
            {
                float u = (x * cos - (y - lift) * sin) / breadth;
                float v = (x * sin + (y - lift) * cos) / scale + mid;
                if (v < hip)
                {
                    float leg = 1 - Mathf.InverseLerp(0, hip, v);
                    float stroke = scissor * (u < 0 ? -1 : 1);
                    v = hip + (v - hip) / (1 - .54f * tuck + .41f * stroke - .35f * settle);
                    u += leg * (stroke * 2 + Mathf.Sign(u) * (2 * tuck - 2 * settle));
                }
                var c = Skin(R(u), R(v));
                if (c.a < 64) continue;
                Put(x + R(center), y, Tone(c, 0x371c32, .14f * spring + .24f * settle));
            }

            Dust(t - land, side);
            if (blood != 0) Spray(new Vector2(side * 2 * size, 1), t - land, true, true);

            // The ribs form a cradle as the stalks grow out along the
            // ground, hook upwards and curl back towards the exposed paws.
            for (int i = 0; i < 4; i++)
            {
                int dir = (i % 2 == 0 ? -1 : 1) * side;
                bool outer = i < 2;
                float age = t - (.51f + i * .063f);
                if (age <= 0) continue;
                float open = Ease(0, .27f, age);
                float snap = Bell(.12f, .39f, age);
                float sag = Ease(.37f, .76f, age);
                float span = Mathf.Min(radius * (outer ? 1.48f : .86f), 18 - Mathf.Abs(center) - radius * .25f);
                float rise = size * ((outer ? 12 : 7) + 2 * snap - sag * 5);
                float root = center + dir * radius * .25f;
                float tx = root, ty = 1;
                int steps = Mathf.CeilToInt(open * (span + rise) * 2);
                for (int k = 0; k <= steps; k++)
                {
                    float a = open * k / Mathf.Max(1, steps);
                    tx = root + dir * (span * Mathf.Sin(a * 1.97f) + sag * a * 2);
                    ty = 1 + rise * a * a;
                    Dot(tx + dir, ty, 0x4a192f);
                    Dot(tx, ty - 1, 0x61263a);
                    Dot(tx, ty, a < .56f ? 0xcd6371 : 0xffdfb9);
                }
                Cap(tx, ty, open, snap);
                BloomBurst(root + dir * span, 1 + size * (outer ? 14 : 9), age - .25f, i + 8);
            }
        }
    }
}
