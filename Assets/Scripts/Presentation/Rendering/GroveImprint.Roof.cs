using System;
using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // A drawing of the canopy far overhead. No query of the occupants or
        // terrain below. It can move in the wind without moving the soil print.
        // R8: zero is air, 1..127 holes, 128..255 leaf. One upload on entry.
        Texture2D roof;
        byte[] branches;
        internal Texture2D Roof => Clearing.z!=0 ? roof : null;
        internal Vector4 Clearing { get; private set; }

        // Positive across the eastern opening in the morning. The light
        // climbs clear of both rows, then enters from the opposite end.
        // Use the calendar for this slow movement and wind for the leaves.
        internal static float LowSun(int tick)
        {
            float t=WorldClock.TickOfDay(tick)/(float)WorldClock.BandLengthTicks;
            if (t>3f) t-=4f;
            static float Reach(float time) =>
                Mathf.SmoothStep(0,1,(time+.27f)*3) * Mathf.SmoothStep(0,1,(.86f-time)*1.62f);
            return Reach(t)-Reach(2f-t);
        }

        void DrawRoof(GrovelandsCompositionPlan p, bool fold=false)
        {
            if (p.Formation is not (Formation.Grove or Formation.TendrilFen) && Clearing.z == 0) return;
            uint previous = seed;
            seed ^= 0x5481b6f1u;
            if (!roof)
            {
                roof = new Texture2D(Width, Height, TextureFormat.R8, false, true)
                {
                    name = "Grove roof", hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                branches = new byte[Width * Height];
            }
            else Array.Clear(branches, 0, branches.Length);

            if (fold) FoldRoof();
            else if (p.Formation == Formation.Grove) SpringRoof(p);
            else if (p.Formation == Formation.TendrilFen) DrawPools(p);
            else if (p.Formation == Formation.FruitingWall) PleatedRoof(p);
            else Windrows(p);
            roof.SetPixelData(branches, 0);
            roof.Apply(false, false);
            seed = previous;
        }

        void SpringRoof(GrovelandsCompositionPlan p)
        {
            int x = p.FocalX * W + W / 2, y = p.FocalY * H + H / 2;
            int side = p.LongSide;
            bool nave = p.Site.Layout == GroveLayout.Cathedral;
            bool still = p.Site.Prominence == GroveProminence.Quiet;
            Clearing = new Vector4(x, y, 1, side * (nave ? 1 : still ? 2 : 3));
            if (nave)
            {
                // One hand, almost the length of the aisle. A second, more
                // distant finger cuts into the far rank. Leave the spring open.
                Frond(x + side * 552, y + 244, x + side * 61, y + 37, -102, 128, 15, 252);
                Frond(x + side * 496, y - 203, x + side * 134, y - 73, 41, 91, 12, 218);
                Frond(x - side * 555, y + 144, x - side * 213, y + 79, 26, 97, 10, 227);
                Sunbreak(x - side * 98, y-18, 168, 7);
                Sunbreak(x - side * 153, y + 153, 49, 2);
            }
            else if (still)
            {
                // Look down the length of the shade. The opening itself carries
                // this quieter route and the farther bank stays in plain moss.
                Frond(x - side * 374, -63, x - side * 22, y - 37, 63, 153, 11, 233);
                Frond(x + side * 365, 612, x + side * 146, y + 44, -22, 86, 8, 205);
            }
            else
            {
                int dir = p.Facing, k = 35 + N(62);
                Frond(x + side * (505 - N(72)), y - dir * 210,
                    x + side * k, y + dir * N(72), -39 * dir, 72 + N(53), 10, 224);
                if (p.Emphasis > 1)
                    Frond(x - side * 402, y + dir * 287, x - side * 99,
                        y + dir * 94, -47 * dir, 103, 9, 208);
                Sunbreak(x - side * 85, y - dir * 37, 44 + p.Emphasis * 12, 4);
            }
        }

        // Native north-down coordinates. Paired, torn leaflets rise from the
        // same arched stem. Break the pairing and shorten the leaves at its tip.
        void Frond(int x, int y, int u, int v, int bow, int size, int count, byte value)
        {
            var start = new Vector2(x, y);
            var span = new Vector2(u - x, v - y);
            var along = span.normalized;
            var across = new Vector2(-along.y, along.x);
            Vector2 Stem(float t) => start + span * t + Vector2.up * (4 * t * (1 - t) * bow);
            for (int i = 0; i < count; i++)
            {
                float t = (i + .2f) / count;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float f = t + (sign > 0 ? 0 : .39f / count) + N(15) * .001f;
                    var root = Stem(f);
                    var dir = (Stem(f + .05f) - root).normalized;
                    var normal = new Vector2(-dir.y, dir.x) * sign;
                    float h = size * (1 - .87f * f * f) * (.67f + N(39) * .01f);
                    if (N(13) == 0) h *= .46f;
                    float width = size * (.115f + .001f * N(53)) * (1 - f * .54f);
                    var end = root + dir * (h * (.26f + f * .57f + N(19)*.01f)) + normal * h;
                    var bend = dir * (-.054f * h) + normal * (.09f * h);
                    byte leaf = (byte)(value - N(22));
                    Blade(root, end, bend, 4, width, .25f, leaf);
                    if (h > 42)
                    {
                        // Side teeth and missing bites. The overlapping
                        // secondary cuts keep a long frond out of fishbone
                        // symmetry even at the far edge of the camera.
                        for (int k = 1; k <= 4; ++k)
                        {
                            float t0 = k * .145f;
                            var from = Vector2.Lerp(root, end, t0) + bend * (4 * t0 * (1 - t0));
                            var acrossLeaf = dir * (k % 2 == 0 ? 1 : -1);
                            var to = from + acrossLeaf * (width * (1.06f + N(80)*.01f)) + normal * (h * .23f);
                            Blade(from, to, -normal * 2, width * .44f, width * .49f, 0, leaf);
                        }
                    }
                    if (h > 30 && N(4) != 0)
                    {
                        float q = .45f + .01f * N(31);
                        var mid = Vector2.Lerp(root, end, q) + bend * (4 * q * (1 - q));
                        Blade(mid + dir * (width + 3), mid + normal * 5 - dir * (width * .21f),
                            normal * 2, 3, 1, 0, 0);
                    }
                }
            }
            Blade(start, start + span, new Vector2(0, bow), size * .135f, size * .038f, 0, value);
            Blade(Stem(.89f), Stem(1.05f), across * 3, 2, size * .068f, .3f, value);
        }

        void Sunbreak(int x, int y, int span, int count)
        {
            // The light comes through a few big holes. Old damage at an
            // edge admits little splinters of the same light. Avoid drawing
            // a regiment of equally sized shafts across the reading surface.
            for (int i=0; i<count; ++i)
            {
                int dy = (2*i+1)*span/count-span + N(21)-10;
                int dx = N(29)-N(29);
                int len = 28+N(36), w = 9+N(14);
                var a = new Vector2(x + dx + .28f*dy, y + dy - len/2);
                var b = a + new Vector2(10+N(15), len);
                var bend = new Vector2(N(14)-7, -N(10));
                // Wide penumbra, a blade of light and torn slits. Preserve
                // the older bough in front wherever the masks meet.
                Blade(a-Vector2.up*7, b+Vector2.up*11, bend, 1, w+9, 3, 15);
                Blade(a, b, bend, 0, w, 3, (byte)(52+N(26)));
                for (int k=-1; k<=1; k+=2)
                {
                    var start = Vector2.Lerp(a,b,.13f+N(24)*.01f)+Vector2.right*(k*(w-3+N(9)));
                    var end = start+new Vector2(5+N(12),11+N(20));
                    Blade(start, end, Vector2.right*(k*3), 0, 3+N(5), 1, (byte)(36+N(64)));
                    if (N(4)==0) continue;
                    var nick = new Vector2(k*(11+N(10)),4+N(15));
                    Blade(start+nick,end+nick,Vector2.zero,1,2,0,(byte)(41+N(36)));
                }
            }
        }

        // Scan only the width of a quadratic ribbon. Linear widths before
        // and after the shoulder give flat facets and a fine, pointed end.
        void Blade(Vector2 a, Vector2 b, Vector2 bend, float root, float shoulder, float tip, byte mark)
        {
            const int n = 8;
            Span<Vector2> poly = stackalloc Vector2[2 * (n + 1)];
            float top = Height, bottom = 0;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector2 d = b - a + bend * (4 - 8 * t);
                Vector2 p = Vector2.Lerp(a, b, t) + bend * (4 * t * (1 - t));
                float w = t < .375f ? Mathf.Lerp(root, shoulder, t / .375f)
                    : Mathf.Lerp(shoulder, tip, (t - .375f) / .625f);
                Vector2 edge = new Vector2(-d.y, d.x).normalized * w;
                poly[i] = p - edge;
                poly[poly.Length - 1 - i] = p + edge;
                top = Min(top, p.y - Abs(edge.y));
                bottom = Max(bottom, p.y + Abs(edge.y));
            }
            for (int j = Max(0, Mathf.CeilToInt(top)); j <= Min(Height - 1, bottom); ++j)
            {
                float left = Width, right = -1;
                Vector2 prev = poly[poly.Length - 1];
                for (int i = 0; i < poly.Length; ++i)
                {
                    Vector2 p = poly[i];
                    if ((prev.y > j) != (p.y > j))
                    {
                        float x = prev.x + (p.x - prev.x) * (j - prev.y) / (p.y - prev.y);
                        left = Min(left, x);
                        right = Max(right, x);
                    }
                    prev = p;
                }
                int l = Max(0, Mathf.CeilToInt(left)), r = Min(Width - 1, Mathf.FloorToInt(right));
                if (l > r) continue;
                // In a fen keep the return of the sky *under* the wood. A
                // boot can split the image and show that same water again.
                if (Clearing.z == 2)
                {
                    for (int x = l; x <= r; ++x) branches[j * Width + x] |= 128;
                }
                else if (mark is >0 and <128)
                {
                    for (int x=l; x<=r; ++x)
                    {
                        int k=j*Width+x;
                        if (branches[k]<mark) branches[k]=mark;
                    }
                }
                else Array.Fill(branches, mark, j * Width + l, r - l + 1);
            }
        }
    }
}
