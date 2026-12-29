using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // Keep water highlights inside their source, even in a one-cell pool.
        void Ring(int x, int y, float t, int tint, int alpha)
        {
            if (t < 0 || t >= 1) return;
            int r = 1 + R(4 * t), h = t < .5f ? 1 : 2;
            int a = R(alpha * (1 - t));
            Dot(x - r, y, tint, a);
            Dot(x + r, y, tint, a);
            Ink(x - r + 1, y - h, r * 2 - 1, 1, tint, a * 3 / 4);
            Ink(x - r + 1, y + h, r * 2 - 1, 1, tint, a / 2);
        }

        // A pair of trapped breaths. The second dome breaks through the
        // first one's spreading ring, then the water goes quiet for a while.
        void Bubbles(int x, int y, uint seed)
        {
            float age = Flight(seed, 9 + (seed >> 28) * .8f, out uint pass);
            if (age > 1.68f) return;
            y += (int)(pass % 8) - 4;
            for (int i = 0; i < 2; ++i)
            {
                float t = age - .40f * i;
                if (t < 0) break;
                int cx = x + (i == 0 ? -2 : 2), cy = y + i * 2;
                if (t < .53f)
                {
                    int r = t < .31f || i == 1 ? 1 : 2;
                    int top = cy - r + R((.53f - t) * 6);
                    int a = Mathf.Min(215, R(t * 1100));
                    Ink(cx - r, top, 2 * r + 1, r + 1, 0x0b2423, a);
                    Ink(cx - r + 1, top - 1, 2 * r - 1, 1, 0x94ba8a, a);
                    Dot(cx - r, top, 0xe2edbd, a);
                    Dot(cx + r, top + 1, 0x749581, a);
                }
                else
                {
                    Ring(cx, cy, (t - .53f) / .74f, 0xafd8b1, 191);
                    if (t < .69f) Dot(cx + 1, cy - 3, 0xf7ffd4, 185);
                }
            }
        }

        void Cascade(int x, int y, uint seed)
        {
            float t = Flight(seed, 1.65f + (seed >> 29) * .43f, out uint pass);
            if (t >= .98f) return;
            x += (int)(pass % 5) - 2;
            y += (int)((pass >> 4) % 10) - 4;
            if (t < .29f)
            {
                int lift = R(23 * (1 - t * t / (.29f * .29f)));
                int a = R(190 * t / .29f);
                Ink(x + 1, y - lift - 5, 1, 5, 0xc0f5fd, a / 2);
                Ink(x, y - lift - 2, 1, 3, 0xf4ffff, a);
                return;
            }
            float u = (t - .29f) / .69f;
            Ring(x, y, u, 0xdaf9ff, 216);
            for (int i = -1; i <= 1; ++i)
            {
                float arc = 4 * u * (1 - u);
                int height = i == 0 ? 7 : i < 0 ? 4 : 3;
                int px = x + R((i * 5 + breeze.x * 2) * u);
                int py = y - R(height * arc);
                Ink(px, py, 1, u < .25f ? 2 : 1, 0xebffff, R(224 * (1 - u)));
            }
        }

        void Drip(int x, int y, uint seed)
        {
            float t = Flight(seed, 2.4f + (seed >> 29) * .34f, out uint pass);
            if (t > 1.38f) return;
            x += (pass & 1) == 0 ? 3 : -3;
            y += 7;
            if (t < .75f)
            {
                float fall = Mathf.Clamp01((t - .37f) / .38f);
                int py = y - R(31 * (1 - fall * fall));
                Ink(x, py - 2, 1, 3, 0x5994be, R(174 * Mathf.Clamp01(t * 3)));
                Dot(x, py, 0xdcf7ff, R(227 * Mathf.Clamp01(t * 3)));
            }
            else Ring(x, y, (t - .75f) / .63f, 0x92c6dd, 174);
        }

        // A brief pinpoint lifts from a luminous reed head. Keep the soft
        // green skirt on the plant and break the reflection across the water.
        void ReedGlow(int x, int y, uint seed)
        {
            if (reedLight <= 0) return;
            float t = Flight(seed, 5.4f + (seed >> 29) * .6f, out uint pass) / 3.1f;
            if (t >= 1) return;
            float phase = t * 7 + (pass & 31);
            int a = R(223 * reedLight * Mathf.Sin(Mathf.PI * t) * (.8f + .2f * Mathf.Cos(phase * 2)));
            int cx = x + R(5 * Mathf.Sin(phase) + 9 * breeze.x * t);
            int cy = y - 5 - R(17 * t + 2 * Mathf.Cos(phase));
            Ink(cx - 3, cy - 2, 7, 5, 0x32edc5, a / 19);
            Ink(cx - 1, cy - 1, 3, 3, 0x8dffce, a / 5);
            Dot(cx, cy, 0xe5ffd6, a);
            int below = y + 12 + R(5 * t);
            if ((uint)cx >= Width || below >= Height) return;
            if (exposure[(Zone.Height - 1 - below / H) * Zone.Width + cx / W].r == 0) return;
            cx = Mathf.Clamp(cx, cx / W * W + 1, cx / W * W + W - 2);
            Ink(cx - 1, below, 3, 1, 0x63eab6, a / 3);
            Dot(cx + R(Mathf.Sin(phase)), below + 2, 0x63eab6, a / 5);
        }

        void Sparks(int x, int y, uint seed)
        {
            for (int i = 0; i < 4; ++i)
            {
                float t = Flight(Mix(seed + (uint)i), 1.7f + i * .26f, out uint pass) / 1.5f;
                if (t >= 1) continue;
                int px = x + R(2 * Mathf.Sin((pass & 15) + t * 11) + 8 * breeze.x * t);
                int py = y - R(t * (19 + (pass & 7)));
                Dot(px, py, t < .32f ? 0xffed90 : 0xff8334, R(244 * FlightFade(t)));
                if (t < .45f) Dot(px, py + 1, 0xf24d1b, 110);
            }
        }

        void Hearth(int x, int y, uint seed)
        {
            float wave = Mathf.Sin((float)(seconds * 1.75 + (seed & 7)));
            int a = R(12 + 8 * wave);
            for (int j = -6; j <= 6; ++j)
            {
                int w = 10 - j * j / 4;
                Ink(x - w, y + j, w * 2, 1, 0x74ff90, a);
            }
            RisingDust(x, y, seed, true);
            RisingDust(x, y + 2, Mix(seed), true);
        }
    }
}
