using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // Paths start outside the zone too. A gust can enter on any edge,
        // while the visibility mask clips the actual pixels at draw time.
        void Air()
        {
            if (raining && region != BiomeType.Sodden) return;
            int lanes = region switch
            {
                BiomeType.Beating => 112,
                BiomeType.Sodden => 80,
                BiomeType.Grovelands => 175,
                _ when mountain == StumpBand.Summit => 86,
                _ => 110
            };
            for (int i = 0; i < lanes; i++)
            {
                uint seed = Mix((uint)i + 173u ^ salt);
                float period = 4.2f + (seed >> 29) * .47f;
                float u = Flight(seed, period, out uint pass) / period;
                int x = (int)(pass % (Width + 160)) - 80;
                int y = (int)((pass >> 16) % (Height + 96)) - 48;
                float arc = Mathf.Sin(Mathf.PI * u);
                float phase = u * 8 + (seed & 31);
                float distance = (u - .5f) * (region == BiomeType.Beating ? 324 : 78);
                x += R(distance * breeze.x + 4 * Mathf.Cos(phase));
                y += R(distance * breeze.y + 3 * Mathf.Sin(phase));
                if (x < -44 || y < -20 || x > Width + 44 || y > Height + 32) continue;
                if (region == BiomeType.Beating)
                {
                    Sand(x, y, pass, arc, phase);
                    continue;
                }
                bool summit = mountain == StumpBand.Summit;
                if (region == BiomeType.Sodden || summit)
                {
                    int color = summit ? 0xe8f5ff : 0xa4d4c5;
                    int a = R(arc * (summit ? 55 : raining ? 25 : 39));
                    // Long horizontal wisps tear away from a bank. The two
                    // tails separate as they thin out.
                    int w = 2 + R(arc * (13 + (seed & 15)));
                    int dy = R(2 * Mathf.Sin(phase));
                    Ink(x - w, y, w + w / 2, 1, color, a);
                    Ink(x - w / 2, y + 1, w + 3, 2, color, a / 2);
                    Ink(x - 3, y - 1, w, 1, color, a * 2 / 3);
                    Ink(x + dy * 3, y - 2 + dy, w / 2, 1, color, a / 2);
                    continue;
                }
                bool grove = region == BiomeType.Grovelands;
                if (!grove && band == DayBand.Dark) continue;
                // Wind-borne chaff, or pinpricks hanging between columns.
                // The pale spores climb and blink like the grove's veins.
                int alpha = R(arc * (105 + 87 * Mathf.Sin(2 * phase)));
                if (grove)
                {
                    y -= R(24 * u);
                    Ink(x - 1, y - 1, 3, 3, 0xc2ff9e, alpha / 6);
                    Dot(x, y, 0xfaffca, alpha);
                }
                else
                {
                    Dot(x, y, 0xffea9b, alpha);
                    if ((seed & 3) == 0 && arc > .5f)
                    {
                        Dot(x + 1, y + R(Mathf.Cos(phase)), 0xfff6c8, alpha);
                        Dot(x - 1, y + 1, 0xaa752a, alpha);
                    }
                }
            }
        }

        void Sand(int x, int y, uint pass, float arc, float phase)
        {
            if(openDesert)
            {
                Grains(x,y,pass,arc,phase);
                return;
            }
            // One skipping grain kicks up several smaller ones. Alternating
            // long and short hops form low streams along the flats.
            int a = R(arc * (band == DayBand.Dark ? 65 : 166));
            for (int i = 0; i < 5; i++)
            {
                float hop = Mathf.Abs(Mathf.Sin(4 * phase + 2 * i));
                int px = x - R(breeze.x * i * 4), py = y - R(breeze.y * i * 4 + hop * (5 - i));
                Ink(px, py, i == 1 ? 3 : 1, 1, i < 2 ? 0xffecaf : 0xae5726, a);
                a = a * 4 / 5;
            }
            if ((pass & 1) != 0) return;
            int w = 3 + R(arc * 14);
            Ink(x - w, y, w * 2, 1, 0xffd890, a);
            Ink(x - w / 2, y - 1, w, 2, 0xe88632, a);
            if (band == DayBand.Height)
            {
                int gleam = R(245 * Mathf.Pow(Mathf.Max(0, Mathf.Cos(phase * 2)), 6) * arc);
                Ink(x - 1, y - 4, 4, 1, 0xfff8de, gleam);
                Ink(x, y - 5, 1, 3, 0xfff8de, gleam);
            }
        }
    }
}
