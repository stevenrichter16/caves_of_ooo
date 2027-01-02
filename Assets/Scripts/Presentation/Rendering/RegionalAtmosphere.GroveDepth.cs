using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.WeatherPixels;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // R canopy, G directional trunk shadow, B mist, A wood and foliage.
        // This second 80x25 map leaves visibility and the lamp phases intact.
        Texture2D groveDepth;
        Color32[] grovePixels;
        GroveSurface[] groveNext, groveLast;
        byte[] lastCanopy;

        void ClearGroveDepth()
        {
            groveNext ??= new GroveSurface[Count];
            System.Array.Clear(groveNext, 0, Count);
        }

        void ObserveGroveDepth(int key, int slot)
        {
            groveNext[slot] = vegetation.GroveAt(current, key, slot);
        }

        void ResolveGroveDepth()
        {
            byte[] canopy = vegetation ? vegetation.GroveCanopy : null;
            if (groveDepth && ReferenceEquals(canopy,lastCanopy))
            {
                int i = 0;
                while (i < Count && groveNext[i] == groveLast[i]) ++i;
                if (i == Count) return;
            }
            if (!groveDepth)
            {
                groveDepth = new Texture2D(Zone.Width, Zone.Height, TextureFormat.RGBA32, false, true)
                {
                    name = "Grove depth", hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
                };
                groveLast = new GroveSurface[Count];
                grovePixels = new Color32[Count];
            }

            // A single removed root can uncover a weaker overlapping shadow.
            // Rebuild only when the disclosed surface map has actually changed.
            lastCanopy = canopy;
            System.Array.Clear(grovePixels, 0, Count);
            for (int i = 0; i < Count; ++i)
            {
                var surface = groveNext[i];
                if (surface == GroveSurface.Closed) continue;
                ref var pixel = ref grovePixels[i];
                // R at the cell centre is an explicit disclosure bit for
                // roofed town floors. Closed cells stay zero, including
                // after losing sight or removing a wall.
                if(surface is GroveSurface.Interior or GroveSurface.InteriorPost)
                {
                    pixel.r=255;
                    if(surface==GroveSurface.InteriorPost)BuildingShadow(i%Zone.Width,i/Zone.Width);
                    continue;
                }
                if (canopy != null) Raise(ref pixel.r, canopy[i]);
                Raise(ref pixel.b, surface == GroveSurface.Grass ? 48 : 18);
                switch (surface)
                {
                    case GroveSurface.Building:
                        BuildingShadow(i % Zone.Width, i / Zone.Width);
                        break;
                    case GroveSurface.Foliage:
                        Raise(ref pixel.a, 144);
                        break;
                    case GroveSurface.Water:
                        BankMist(i % Zone.Width, i / Zone.Width);
                        break;
                    case GroveSurface.Tree:
                    case GroveSurface.Crown:
                    case GroveSurface.Elder:
                        TreeDepth(i % Zone.Width, i / Zone.Width, surface);
                        break;
                }
            }
            (groveLast, groveNext) = (groveNext, groveLast);
            groveDepth.SetPixels32(grovePixels);
            groveDepth.Apply(false, false);
        }

        static void Raise(ref byte channel, int value)
        {
            if (value > channel) channel = (byte)value;
        }

        void BuildingShadow(int x, int y)
        {
            int i=y*Zone.Width+x;
            Raise(ref grovePixels[i].a,224);
            // Tilemap Y grows north. Daylight comes from upper left.
            // The caster and closed cells receive no neighbour's umbra.
            for(int dy=0;dy<=1;dy++)
            for(int dx=0;dx<=1;dx++)
            {
                if(x+dx>=Zone.Width || y<dy) continue;
                int k=i-dy*Zone.Width+dx;
                if(groveNext[k] is GroveSurface.Closed or GroveSurface.Building or GroveSurface.InteriorPost) continue;
                Raise(ref grovePixels[k].g,dy==0 ? 84 : dx==0 ? 168 : 96);
            }
        }

        void BankMist(int x, int y)
        {
            for (int dy = -1; dy <= 1; ++dy)
            for (int dx = -1; dx <= 1; ++dx)
            {
                if ((uint)(x + dx) >= Zone.Width || (uint)(y + dy) >= Zone.Height) continue;
                int index = (y + dy) * Zone.Width + x + dx;
                if (groveNext[index] != GroveSurface.Closed)
                    Raise(ref grovePixels[index].b, 255 - 64 * (dx * dx + dy * dy));
            }
        }

        void TreeDepth(int x, int y, GroveSurface tree)
        {
            bool elder = tree == GroveSurface.Elder;
            bool crown = tree == GroveSurface.Crown;
            int radius = elder ? 6 : crown ? 4 : 3;
            float density = elder ? 255 : crown ? 206 : 156;
            float width = elder ? 2.25f : 1.28f;
            int reach = elder ? 6 : crown ? 3 : 2;
            // Positive dy points down the screen. Match the shafts' 0.43
            // horizontal pixels per vertical pixel on the 16x24 grid.
            for (int dy = -radius; dy <= reach; ++dy)
            {
                if ((uint)(y - dy) >= Zone.Height) continue;
                float shadowX = .43f * H / W * dy;
                float taper = 1 - dy / (reach + 1f);
                float spread = width * (.56f + .44f * taper);
                for (int dx = -radius; dx <= radius; ++dx)
                {
                    if ((uint)(x + dx) >= Zone.Width) continue;
                    int index = (y - dy) * Zone.Width + x + dx;
                    if (groveNext[index] == GroveSurface.Closed) continue;
                    ref var p = ref grovePixels[index];
                    float distance2 = dx * dx + (dy + .6f) * (dy + .6f) * 1.65f;
                    float canopy = 1 - distance2 / (radius * radius);
                    if (canopy > 0) Raise(ref p.r, R(density * canopy * canopy));
                    Raise(ref p.b, 210 - (dx * dx + dy * dy * 2) * (elder ? 21 : 48));
                    if (dy < 0) continue;
                    float band = 1 - Mathf.Abs(dx - shadowX) / spread;
                    if (band > 0) Raise(ref p.g, R(255 * band * (.26f + .74f * taper)));
                }
            }
            // Only the foot interrupts ground mist. Upper wood is now drawn
            // in silhouette, so the ground beside a leaning trunk stays lit.
            grovePixels[y * Zone.Width + x].a = 255;
            if (!elder) return;
            for (int dx = -1; dx <= 1; dx += 2)
            {
                if ((uint)(x + dx) >= Zone.Width) continue;
                int index = y * Zone.Width + x + dx;
                if (groveNext[index] != GroveSurface.Closed) Raise(ref grovePixels[index].a, 128);
            }
        }

        void ReleaseGroveDepth()
        {
            if (groveDepth) Release(groveDepth);
        }
    }
}
