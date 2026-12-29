using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class CriticalStrikeArt
    {
        // A narrow line goes all the way through before the exit breaks up.
        void ThroughCut(Hit h, float t)
        {
            var end = h.Center + h.Forward * 21;
            var tip = Vector2.Lerp(h.Entry, end, Out(t / .18f));
            var tail = Vector2.Lerp(h.Entry, end, InverseLerp(.055f, .30f, t));
            float a = 1 - InverseLerp(.15f, .31f, t);
            Line(tail, tip, t < .105f ? Ivory : h.Light, a, h.Dark);
            if (!reduced)
                for (int i = -1; i <= 1; i += 2)
                {
                    var root = h.Exit + h.Normal * (2 * i);
                    var point = root + h.Forward * 9 + h.Normal * (2 * i);
                    Line(Vector2.Lerp(root, point, t / .26f), Vector2.Lerp(root, point, Out(t / .15f)),
                        t < .09f ? Honey : h.Body, a);
                }
            for (int i = -1; i <= 1; ++i)
                if (!reduced || i == 0) Fling(h, h.Exit, h.Forward * (53 - 12 * Abs(i)) +
                    h.Normal * (18 * i) - Down * 26, t - .065f, i != -1);
        }

        // Two broken compression fronts, struck a fraction of a beat apart.
        void BellStroke(Hit h, float t)
        {
            for (int ring = 0; ring < (reduced ? 1 : 2); ++ring)
            {
                float age = t - ring * .092f;
                if (age < 0 || age > .33f) continue;
                float u = Out(age / .33f);
                float a = (1 - InverseLerp(.08f, .33f, age)) * (ring == 0 ? 1 : .72f);
                Vector2 origin = h.Entry + h.Forward * (4 + u * 9);
                for (int side = -1; side <= 1; side += 2)
                for (int j = 0; j < 19; ++j)
                {
                    float angle = j * .092f + u * .25f;
                    var p = origin + h.Normal * (side * (2 + 10 * u) * Sin(angle))
                        + h.Forward * ((3 + 5 * u) * (Cos(angle) - .7f));
                    if (j > 14 && (j + ring) % 3 == 0) continue;
                    Dot(p, j < 10 && ring == 0 ? Ivory : Honey, a);
                }
            }
            if (!reduced)
                for (int i = -1; i <= 1; ++i)
                    Fling(h, h.Exit, h.Forward * 31 + h.Normal * (26 * i) - Down * 22, t - .08f, i == 0);
        }

        // Ribs of light open like a hand. Each breaks into its own falling splint.
        void SplinterFan(Hit h, float t)
        {
            for (int i = 0; i < 5; i += reduced ? 2 : 1)
            {
                float age = t - .021f * i;
                if (age < 0) continue;
                Vector2 start = h.Center + h.Out(2, 0);
                float angle = .22f + .37f * i;
                Vector2 d = h.Out(Sin(angle), -Cos(angle));
                float length = i == 2 ? 19 : i % 2 == 1 ? 15 : 11;
                var tip = start + d * (length * Out(age / .15f));
                var tail = start + d * (length * InverseLerp(.055f, .26f, age));
                Line(tail, tip, age < .12f ? Ivory : Honey, 1 - InverseLerp(.12f, .26f, age), h.Body);
                Fling(h, start + d * (length * .7f), d * 19 - Down * 14, age - .11f, i % 2 == 1);
            }
        }

        void Crosscut(Hit h, float t)
        {
            // Stagger the second, shorter tear so the crossing stays legible.
            for (int i = 0; i < 2; ++i)
            {
                float age = t - .066f * i;
                if (age < 0) continue;
                var axis = i == 0 ? h.Out(10, -10) : h.Out(8, 7);
                var p = h.Center + h.Out(2, 0);
                var start = p - axis * .76f;
                var tip = Vector2.Lerp(start, p + axis, Out(age / .126f));
                var tail = Vector2.Lerp(start, p + axis, InverseLerp(.115f, .316f, age));
                float a = 1 - InverseLerp(.18f, .32f, age);
                Line(tail, tip, age < .112f ? Ivory : h.Light, a, age < .112f ? Honey : h.Dark);
                Fling(h, p + axis * .6f, axis * 2 - Down * 23, age - .086f, true);
                if (!reduced) Fling(h, p - axis * .5f, -axis * 1.4f - Down * 22, age - .076f, false);
            }
        }

        void GroundBreak(Hit h, float t)
        {
            var foot = h.Center + Down * 10;
            var top = h.Center + h.Out(-3, -7);
            var tip = Vector2.Lerp(top, foot, Clamp01(t / .105f));
            Line(Vector2.Lerp(top, foot, InverseLerp(.04f, .18f, t)), tip, Ivory, 1 - InverseLerp(.115f, .18f, t), Honey);
            float age = t - .095f;
            if (age < 0) return;
            for (int i = -1; i <= 1; i += 2)
            {
                var p = foot;
                for (int j = 0; j < 4; ++j)
                {
                    float u = Out((age - j * .033f) / .056f);
                    if (u <= 0) break;
                    var q = p + h.Out(i * (4 - j % 2), (j % 2 == 0 ? -2 : 2) + i * .45f);
                    var edge = Vector2.Lerp(p, q, u);
                    float a = 1 - InverseLerp(.17f, .42f, age);
                    Line(p, edge, age < .12f + .033f * j ? Ivory : Honey, a, 0x482026);
                    if (j == 1 && !reduced)
                        Line(edge, edge + h.Out(4 * i, 3) * u, Honey, a, Umber);
                    p = q;
                }
                for (int j = 0; j < (reduced ? 1 : 3); ++j)
                {
                    float s = age - j * .033f;
                    if (s < 0) continue;
                    var chip = foot + h.Out(i * (2 + j * 3 + s * 26), s * (166 * s - 72 + j * 10));
                    if (chip.y > foot.y) continue;
                    if (s < .12f && !reduced)
                        Line(chip + h.Out(-i, 3), chip, Honey, 1 - s / .12f);
                    Dot(chip + Down, 0x4e2c28, 1);
                    if (j == 1) Dot(chip + Vector2.right, 0xab662e, 1);
                    Dot(chip, j == 1 ? Ivory : 0xe7a654, 1);
                }
            }
        }
    }
}
