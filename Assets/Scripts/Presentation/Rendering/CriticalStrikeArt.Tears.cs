using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class CriticalStrikeArt
    {
        // A branching split opens along the grain, then closes from the root.
        void Heartwood(Hit h, float t)
        {
            for (int i = -1; i <= 1; ++i)
            {
                var p = h.Entry;
                for (int j = 0; j < 5; ++j)
                {
                    float s = t - j * .031f - Abs(i) * .022f;
                    if (s < 0) break;
                    float a = 1 - InverseLerp(.16f, .32f, s);
                    float bend = ((i + j) & 1) == 0 ? 1 : -1;
                    var q = p + h.Out(4 - Abs(i), i * 2.2f + bend * 1.4f);
                    var tip = Vector2.Lerp(p, q, Out(s / .048f));
                    Line(p, tip, s < .048f ? Honey : h.Light, a, h.Dark);
                    if (!reduced && j is 1 or 3)
                    {
                        var spur = Vector2.Lerp(q, q + h.Out(2, bend * 4), Out((s - .043f) / .08f));
                        Line(q, spur, h.Body, a);
                        Dot(spur, s < .116f ? Ivory : h.Light, a);
                    }
                    if (j == 4) Fling(h, q, h.Out(9, -15), s - .04f, true);
                    p = q;
                }
            }
        }

        // A narrow crescent catches below the ribs and whips up the far side.
        void ReapingHook(Hit h, float t)
        {
            Vector2 Hook(float u)
            {
                float angle = 2.18f - 3.8f * u;
                return h.Center + h.Out(2 + 11 * Cos(angle), -2 + 10 * Sin(angle));
            }
            float head = Out(t / .29f);
            float tail = Out((t - .112f) / .33f);
            var prev = Hook(0);
            for (int j = 0; j <= 44; ++j)
            {
                float u = j / 44f;
                if (u > head) break;
                var next = Hook(u);
                if (u >= tail && j > 0)
                {
                    var a = 1 - InverseLerp(.255f, .444f, t);
                    Line(prev, next, head - u < .22f ? Ivory : h.Light, a, head - u < .22f ? Honey : h.Dark);
                }
                prev = next;
            }
            for (int j = 0; j < (reduced ? 1 : 4); ++j)
                Fling(h, Hook(.46f + .14f * j), h.Out(23 - 12 * j, -23 + 3 * j), t - .1f - j * .044f, j % 2 == 0);
        }

        // Two pulses from the same wound. The first jet parts into drops
        // over the apex. The second is shorter and heavier.
        void HighSpray(Hit h, float t)
        {
            Vector2 wound = h.Center + h.Out(3, -3);
            for (int k = 0; k < (reduced ? 1 : 2); ++k)
            {
                float age = t - .125f * k;
                if (age < 0) continue;
                float life = k == 0 ? .54f : .41f;
                Vector2 prev = wound;
                for (int i = 0; i <= 12; ++i)
                {
                    float s = age - i * .014f;
                    if (s < 0 || s > life) continue;
                    float u = s / life;
                    var p = wound + h.Out((23 - k * 10 - i * .3f) * u,
                        13 * u - (72 - 22 * k - i * .6f) * u * (1 - u));
                    float a = 1 - InverseLerp(.84f, 1, u);
                    if (i > 0 && u < .43f)
                        Line(prev, p, s < .046f && i < 4 ? Honey : h.Light, a, h.Dark);
                    else if (i % 3 == 0)
                        Drop(h, p, i % 2 == 0, a);
                    prev = p;
                }
            }
        }

        // Angular chips tumble end over end rather than stretching the body.
        void Shatter(Hit h, float t)
        {
            for (int i = 0; i < 7; i += reduced ? 2 : 1)
            {
                float s = t - i % 3 * .027f;
                if (s < 0) continue;
                float a = 1 - InverseLerp(.32f, .505f, s);
                float angle = i * .83f - 1.42f;
                Vector2 launch = h.Out(29 + 40 * Cos(angle), -36 + 40 * Sin(angle));
                var p = h.Center + launch * s + Down * (161 * s * s);
                if (p.y > h.Center.y + 10) continue;
                float spin = i + s * (i % 2 == 0 ? 16 : -19);
                var d = new Vector2(Cos(spin), Sin(spin));
                var n = new Vector2(-d.y, d.x);
                int light = s < .16f ? Ivory : h.Light;
                if (!reduced && i % 2 == 0)
                {
                    Line(p - d * 2, p + d * 2, h.Body, a, h.Dark);
                    Line(p + n, p + d * 2, light, a);
                    Dot(p - n, h.Dark, a);
                }
                else Line(p, p + d, light, a, h.Body);
            }
        }

        void SnappedSinew(Hit h, float t)
        {
            // Tension builds across a single wound. The cords separate at
            // different times and the two ends recoil in opposite directions.
            for (int i = -1; i <= 1; ++i)
            {
                if (reduced && i == 0) continue;
                float spread = Out(t / .175f);
                var left = h.Entry - h.Forward * (4 * spread) + h.Normal * (i * 4 * spread);
                var right = Vector2.Lerp(h.Entry, h.Exit + h.Forward * 8 + h.Normal * (i * 5), spread);
                var knot = Vector2.Lerp(left, right, .56f + .08f * i) + Down * (2 * (1 - spread));
                float age = t - .18f - .046f * i;
                float snap = Out(age / .19f);
                for (int j = -1; j <= 1; j += 2)
                {
                    var end = j < 0 ? left : right;
                    var split = Vector2.Lerp(knot, end, snap) + h.Normal * (j * 5 * Sin(snap * PI));
                    float a = 1 - InverseLerp(.095f, .202f, age);
                    Line(end, split, age > -.035f && age < .058f ? Ivory : h.Light, a, h.Dark);
                    Dot(split, Honey, a);
                    if (!reduced || j > 0)
                        Fling(h, end, h.Forward * (j * 17) - Down * (20 + i * 8), age - .09f, i != 0);
                }
            }
        }
    }
}
