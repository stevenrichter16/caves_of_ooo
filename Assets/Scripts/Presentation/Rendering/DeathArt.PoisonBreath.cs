using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class DeathArt
    {
        // The first retch is dry. A much smaller second contraction brings
        // up a heavy rope of bile, followed by the last few drops.
        void BitterDraught(float t)
        {
            float heave = Bell(0, .235f, t), brace = Ease(.13f, .34f, t);
            float jerk = Bell(.25f, .36f, t) + .36f * Bell(.415f, .50f, t);
            float kneel = Ease(.46f, .61f, t), drop = Ease(.63f, .795f, t);
            float chin = Bell(.795f, .89f, t);
            float fold = 6 + 23 * heave + 38 * brace + 11 * jerk + 13 * kneel;
            var p = Sick(-4 * kneel - 2 * drop, -9 * heave + 85 * kneel + 5 * drop,
                Lerp(fold, 86, drop), Lerp(fold + 17 * brace, 96, drop) - 11 * chin,
                drop, .35f * brace * (1 - drop), -.08f * jerk);
            WeakArm(p, -side, p.Trunk.At(0, .41f), p.Trunk.At(-side, .38f),
                Ease(0, .11f, t) * (1 - drop));
            var lip = p.Mouth;
            float landing = side * (Min(13, .49f * height + .35f * radius) + 3);
            Slick(landing, Ease(.37f, .69f, t), 6, Dregs, BileDark, BileLight);
            if (t >= .245f && t < .65f)
            {
                Mark(lip, Dregs);
                for (int i = 0; i < 24; i++)
                {
                    float age = t - .247f - i * .009f;
                    float u = age / .14f;
                    if (u < 0 || u > 1) continue;
                    float thin = i > 14 ? .53f : 1;
                    float x = Lerp(lip.x, landing + side * (Noise(i) * 3 - 2), u * thin);
                    float y = Lerp(lip.y, .3f, u * u) + 1.25f * Arch(u);
                    Dot(x - side, y, Dregs);
                    Dot(x, y, i % 4 == 0 ? BileLight : i > 13 ? BileDark : Bile);
                }
            }
            for (int i = 0; i < 7 && SpellFxSettings.Mode == SpellFxMode.Full; i++)
            {
                float u = Phase(.38f + .012f * i, .51f + .013f * i, t);
                if (u > 0 && u < 1) Dot(landing + side * (i - 2) * 1.9f * u,
                    (1 + i % 3) * Arch(u), i % 2 == 0 ? BileLight : BileDark);
            }
        }

        // Foam collects in the throat. The weight settles vertically first,
        // then the cheek rolls onto the spilled foam. The last bubbles burst.
        void MilkLung(float t)
        {
            float gulp = Bell(0, .19f, t) + .64f * Bell(.22f, .36f, t);
            float choke = Ease(.05f, .21f, t), sit = Ease(.25f, .48f, t);
            float sink = Ease(.48f, .71f, t), roll = Ease(.65f, .82f, t);
            var p = Sick(2 * sit + 3 * roll, -74 * sit - 16 * roll,
                -7 - 13 * gulp - 31 * sink - 49 * roll,
                -12 - 31 * choke - 17 * gulp - 47 * roll, roll,
                .7f * sit * (1 - roll), .22f * gulp);
            var throat = p.Trunk.At(0, .665f);
            WeakArm(p, side, throat, p.Trunk.At(side * 1.17f, .4f),
                Ease(.01f, .16f, t) * (1 - sink));
            if (t < .105f) return;
            var lip = p.Mouth;
            var start = lip + new Vector2(side, 0);
            float froth = Ease(.11f, .28f, t);
            Slick(-side * 8, Ease(.59f, .9f, t), 6, 0x292035, 0x666953, Milk);
            float leak = Ease(.28f, .49f, t);
            if (leak > 0 && t < .79f)
            {
                float tip = Lerp(start.y, .6f, leak);
                for (int i = 0; i < 2; i++)
                {
                    var a = start + Vector2.right * (side * (i * 2 - 1));
                    var b = new Vector2(a.x + i * side, Max(.7f, tip + i * 1.9f));
                    Stroke(a, b + Vector2.down, 0x3a4143);
                    Stroke(a, b, i == 0 ? Milk : 0x99564d);
                }
            }
            for (int i = 0; i < 11; i++)
            {
                float v = i * 2.4f;
                float size = (.36f + Noise(i) * 1.09f) * froth;
                float pop = .684f + .027f * i;
                if (t >= pop) continue;
                var a = lip + new Vector2(Cos(v), Sin(v) - .72f) * (2.4f * Noise(5 * i) * froth);
                a.y = Max(1, a.y);
                if (t < pop - .042f)
                {
                    Mark(a - Vector2.up, i % 4 == 1 ? Wine : 0x4a4341);
                    Mark(a, i % 3 == 1 ? Spume : Milk);
                    if (size > .86f) Mark(a + Vector2.right, Spume);
                }
                else
                {
                    float u = Phase(pop - .042f, pop, t);
                    Mark(a + Vector2.up * (2 + 3 * u), Milk);
                    Mark(a + Vector2.right * (1 + 2 * u), Spume);
                }
            }
        }

        // A Rotling's last breath leaves the mouth in one curled stream.
        // The ribs cave in sharply as the vapour tears away and thins out.
        void MarshBreath(float t)
        {
            float breath = Ease(0, .21f, t), empty = Ease(.24f, .39f, t);
            float bend = Ease(.36f, .56f, t), fold = Ease(.55f, .71f, t);
            float roll = Ease(.68f, .81f, t);
            var p = Sick(-5 * fold, 79 * fold + 11 * roll,
                -6 - 15 * breath + 51 * bend + 62 * roll,
                -16 - 42 * breath + 107 * bend + 40 * roll,
                roll, .74f * bend * (1 - roll), .28f * breath - .52f * empty);
            float outflow = Ease(.16f, .42f, t);
            if (outflow <= 0 || t > .89f) return;
            float drift = Phase(.35f, .89f, t);
            var nose = p.Mouth;
            var origin = Vector2.Lerp(nose, new Vector2(-side * 3, height * .84f), Ease(.35f, .48f, t));
            float end = Ease(.316f, .78f, t);
            for (int i = 0; i < 4; i++)
            {
                float w = i == 0 ? 1 : .76f + .22f * Noise(i);
                if (i != 0 && SpellFxSettings.Mode != SpellFxMode.Full) break;
                for (int j = 0; j <= 24; j++)
                {
                    float u = j / 24f;
                    if (u > outflow || u < end || t + .16f * Noise(i * 19 + j) > .89f) continue;
                    float a = (4.85f + .55f * i) * u;
                    float x = side * (u * (14 + i) + 6 * (1 - Cos(a)) + 4 * drift);
                    float y = (11 * u + 4 * Sin(a)) * w + 6 * drift;
                    var dot = origin + new Vector2(x, y) * Size;
                    var c = Ink(i == 0 ? 0xe4e6a3 : i == 1 ? 0xadc96d : 0x375e52);
                    c.a = (byte)R((1 - drift) * (i == 0 ? 246 : 187));
                    Put(R(dot.x), R(dot.y), c);
                    if (u < .67f) Put(R(dot.x + side), R(dot.y), c);
                }
            }
        }
    }
}
