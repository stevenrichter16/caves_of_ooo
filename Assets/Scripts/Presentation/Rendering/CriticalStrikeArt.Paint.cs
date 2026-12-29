using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class CriticalStrikeArt
    {
        const int Ivory = 0xfff8d5, Honey = 0xffba41, Umber = 0x733026;
        static readonly Vector2 Down = new(0, 1);

        void Paint(Hit h)
        {
            float t = h.Age;
            switch (h.Take)
            {
                case CriticalTake.ThroughCut: ThroughCut(h, t); break;
                case CriticalTake.BellStroke: BellStroke(h, t); break;
                case CriticalTake.SplinterFan: SplinterFan(h, t); break;
                case CriticalTake.Crosscut: Crosscut(h, t); break;
                case CriticalTake.GroundBreak: GroundBreak(h, t); break;
                case CriticalTake.Heartwood: Heartwood(h, t); break;
                case CriticalTake.ReapingHook: ReapingHook(h, t); break;
                case CriticalTake.HighSpray: HighSpray(h, t); break;
                case CriticalTake.Shatter: Shatter(h, t); break;
                case CriticalTake.SnappedSinew: SnappedSinew(h, t); break;
            }
            // The same short, four-point nick of light identifies a critical
            // at the point of contact, before the individual motion unfolds.
            if (!reduced && t < .17f)
            {
                // A pair of gold barbs shears off perpendicular to the blow.
                // They travel clear of the white center even at game scale.
                float u = Out(t / .17f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2 d = h.Normal * sign;
                    var tip = h.Entry + d * (3 + 6 * u) + h.Forward * (3 * u - 1);
                    float alpha = 1 - InverseLerp(.086f, .17f, t);
                    Line(tip - d * 2 - h.Forward, tip, Honey, alpha, Umber);
                    Dot(tip, Ivory, alpha);
                }
            }
            if (t >= .108f) return;
            float a = 1 - InverseLerp(.036f, .108f, t);
            float size = (reduced ? 2 : 5) * a;
            for (int i = 0; i < 4; ++i)
            {
                Vector2 axis = i % 2 == 0 ? new Vector2(.92f, -.38f) : new Vector2(.38f, .92f);
                var d = i < 2 ? axis : -axis;
                Line(h.Entry, h.Entry + d * size, Honey, a, Umber);
                Line(h.Entry, h.Entry + d * (size * .58f), Ivory, a);
            }
            Dot(h.Entry, Ivory, a);
        }

        void Dot(Vector2 point, int color, float opacity)
        {
            int x = RoundToInt(point.x), y = RoundToInt(point.y);
            if (opacity < .04f || (uint)x >= Zone.Width * 16u || (uint)y >= Zone.Height * 24u ||
                !Seen(zone.GetCell(x / 16, y / 24))) return;
            pixels.Rect(x, y, 1, 1, WeatherPixels.Ink(color, reduced ? opacity * .78f : opacity));
        }

        void Line(Vector2 p, Vector2 q, int color, float opacity, int edge = 0)
        {
            if (opacity < .04f) return;
            Vector2 delta = q - p;
            int n = Max(1, CeilToInt(Max(Abs(delta.x), Abs(delta.y))));
            var off = Abs(delta.x) > Abs(delta.y) ? Down : Vector2.right;
            for (int i = 0; i <= n; ++i)
            {
                Vector2 point = p + delta * ((float)i / n);
                if (!reduced && edge != 0) Dot(point + off, edge, opacity * .85f);
                Dot(point, color, opacity);
            }
        }

        static float Out(float t)
        {
            float left = 1 - Clamp01(t);
            return 1 - left * left;
        }

        void Drop(Hit h, Vector2 p, bool large, float a)
        {
            if (large && !reduced)
            {
                Dot(p + Down, h.Dark, a);
                Dot(p + Vector2.right, h.Body, a);
            }
            Dot(p, large ? h.Light : h.Body, a);
        }

        // Flecks have a fixed launch vector. Gravity is screen-down, even
        // when the weapon points north. Stop them at the victim's feet.
        void Fling(Hit h, Vector2 start, Vector2 velocity, float age, bool large)
        {
            if (age < 0 || age >= .48f) return;
            Vector2 p = start + velocity * age + Down * (145 * age * age);
            float floor = h.Center.y + 10;
            if (p.y > floor + 2) return;
            p.y = Min(p.y, floor);
            float a = 1 - InverseLerp(.29f, .48f, age);
            if (!reduced && large && age < .13f)
                Line(p - (velocity + Down * (290 * age)) * .048f, p, h.Body, a, h.Dark);
            Drop(h, p, large, a);
        }
    }
}
