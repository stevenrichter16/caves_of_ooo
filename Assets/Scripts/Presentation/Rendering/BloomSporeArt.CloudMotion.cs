using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BloomSporeArt
    {
        // Draw in native pixels, from the ground up. Each extra density band
        // adds a pair of independent wisps without restarting the old ones.
        static void PaintCloud(Color32[] pixels, int origin, int frame, int band, string kind)
        {
            const float turn = 2 * Mathf.PI;
            void Dot(int x, int y, int rgb, float opacity)
            {
                if ((uint)x >= Width || (uint)y >= Height || opacity <= 0) return;
                int p = origin + x + y * Stride;
                byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(opacity));
                if (alpha > pixels[p].a)
                    pixels[p] = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha);
            }

            int loops = kind switch
            {
                "stun-vapor" => 5,
                "plasma-gas" => 4,
                "poison-vapor" or "marsh-gas" or "cryo-mist" => 2,
                _ => 1
            };
            for (int i = 0; i < 4 + 2 * band; ++i)
            {
                int side = i % 2 == 0 ? 1 : -1;
                float t = Mathf.Repeat(frame * loops / (float)Frames + i * .618034f, 1);
                float fade = Mathf.Clamp01(Mathf.Min(t, 1-t) * 6);
                float angle = turn * (t + i * .31f);
                int lane = 2 + (i * 7 + 2) % 12;
                int x = lane + Mathf.RoundToInt(1.4f * Mathf.Sin(angle));
                int rise = 2 + Mathf.RoundToInt((17 + i % 4) * t);

                switch (kind)
                {
                    case "poison-vapor":
                        // Green hooks roll up from a band of heavier ground fog.
                        int low = 2 + Mathf.RoundToInt((7 + i % 4) * t);
                        for (int j = 0; j < 6; ++j)
                        {
                            float a = angle + j * .57f;
                            int cx = lane + side * Mathf.RoundToInt(2.5f * Mathf.Cos(a));
                            int cy = low + Mathf.RoundToInt(1.7f * Mathf.Sin(a)) - j / 3;
                            float w = fade * (1 - j * .13f);
                            Dot(cx, cy - 1, 0x203e2b, .75f * w);
                            Dot(cx, cy, j == 0 ? 0xd0fc72 : 0x70d952, .92f * w);
                            Dot(cx + side, cy + 1, 0x9ad75d, .36f * w);
                        }
                        break;
                    case "marsh-gas":
                        // Gas beads bulge, rise and break into two flecks.
                        int bubble = 2 + Mathf.RoundToInt((10 + i % 5) * t);
                        if (t < .76f)
                        {
                            int r = t > .36f && i % 3 != 1 ? 2 : 1;
                            Dot(x, bubble + r, 0xe2ffa4, fade);
                            Dot(x, bubble - r, 0x335c46, fade);
                            for (int d = -r + 1; d < r; ++d)
                            {
                                int w = r - Mathf.Abs(d);
                                Dot(x - w, bubble + d, 0x93c865, fade);
                                Dot(x + w, bubble + d, 0x6eac73, fade);
                            }
                            Dot(x, bubble, 0xb4e579, .35f * fade);
                        }
                        else
                        {
                            int spread = 1 + Mathf.RoundToInt(8 * (t - .76f));
                            Dot(x - spread, bubble, 0xd7ed77, fade);
                            Dot(x + spread, bubble + 1, 0x99d078, fade);
                        }
                        break;
                    case "cryo-mist":
                        // Six-point glints shed their arms as the ice falls.
                        int frost = 23 - rise;
                        Dot(x, frost, 0xe0ffff, fade);
                        Dot(x, frost - 1, 0x2879ac, fade);
                        Dot(x, frost + 1, 0x80efef, fade);
                        if (Mathf.Cos(angle * 2) > -.38f)
                            for (int d = -1; d <= 1; d += 2)
                            {
                                Dot(x + d, frost, 0x8cf3ff, .84f * fade);
                                Dot(x + 2*d, frost + 1, 0x67cfe8, .48f * fade);
                            }
                        break;
                    case "sleep-vapor":
                        // Drooping blue folds travel across the cell in long breaths.
                        int row = 4 + i * 5 % 16 + Mathf.RoundToInt(1.6f * Mathf.Cos(angle));
                        int left = Mathf.RoundToInt(18 * t) - 4;
                        for (int j = 0; j < 6; ++j)
                        {
                            int h = row - Mathf.RoundToInt(1.5f * Mathf.Sin(j * .63f));
                            float veil = fade * (.24f + j * .13f);
                            Dot(left+j, h, j == 5 ? 0xc3cdff : 0x8b9cfa, veil);
                            Dot(left+j, h-1, 0x4645aa, veil * .82f);
                        }
                        break;
                    case "confusion-vapor":
                        // Opposed pink curls orbit a common off-centre eye.
                        for (int j = 0; j < 5; ++j)
                        {
                            float a = angle * 2 - j * .31f;
                            int u = 8 + side * Mathf.RoundToInt((3 + i % 4) * Mathf.Cos(a));
                            int v = 11 + Mathf.RoundToInt((5 + i % 5) * Mathf.Sin(a) + 2 * Mathf.Cos(a));
                            Dot(u, v, j == 0 ? 0xffcaef : 0xfa5ac4, fade * (1 - j * .16f));
                            Dot(u, v-1, 0x6d277c, fade * (1 - j * .19f));
                        }
                        break;
                    case "stun-vapor":
                        // A brief angular kick, then a hold and a soft decay.
                        int spark = 4 + i * 7 % 16 + (t > .36f ? side : 0);
                        int kink = t > .36f ? -side : side;
                        Dot(x, spark, 0xfffbd0, fade);
                        Dot(x + kink, spark, 0xffe054, fade);
                        Dot(x, spark - 1, 0x9b592a, fade);
                        Dot(x - kink, spark + 1, 0xffe56a, fade);
                        Dot(x + 2*kink, spark - 1, 0xe99728, fade);
                        if (t > .36f && t < .68f) Dot(x - 2*kink, spark + 2, 0xfff9a0, fade);
                        break;
                    case "plasma-gas":
                        // Incandescent filaments surge upward with a broken red wake.
                        Dot(x, rise + 1, 0xffe6ac, fade);
                        Dot(x, rise, 0xff5349, fade);
                        for (int j = 1; j < 6; ++j)
                        {
                            int u = x + Mathf.RoundToInt(1.5f * Mathf.Sin(angle * 2 - j * .75f));
                            Dot(u, rise-j, 0xff3d45, fade * (1 - j * .14f));
                            Dot(u + side, rise-j, 0xae1842, fade * (1 - j * .14f) * .54f);
                        }
                        break;
                    case "fungal-spores":
                        // Paired wings unfurl beneath a golden cap. The heavier
                        // seeds rock slowly back down through the canopy.
                        int y = 23 - rise;
                        int wing = Mathf.RoundToInt(Mathf.Sin(3 * angle));
                        Dot(x, y+1, 0xffdb76, fade);
                        Dot(x, y, 0x93ee62, fade);
                        Dot(x, y-1, 0x325527, fade);
                        Dot(x-1, y+wing, 0x64b14b, fade);
                        Dot(x+1, y-wing, 0xb0f274, fade);
                        Dot(x-side, y+2, 0xe0f88e, fade * .56f);
                        break;
                }
            }
        }
    }
}
