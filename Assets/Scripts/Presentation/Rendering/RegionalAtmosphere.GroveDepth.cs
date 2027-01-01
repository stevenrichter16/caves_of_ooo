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
        bool newTreeProfile;

        void ClearGroveDepth()
        {
            groveNext ??= new GroveSurface[Count];
            newTreeProfile = false;
            System.Array.Clear(groveNext, 0, Count);
        }

        void ObserveGroveDepth(int key, int slot)
        {
            var surface = groveNext[slot] = vegetation.GroveAt(current, key, slot);
            if (surface is GroveSurface.Tree or GroveSurface.Crown && grovePixels != null)
                newTreeProfile |= grovePixels[slot].a != RootCode(surface,slot);
        }

        byte RootCode(GroveSurface tree, int slot)
        {
            if (tree == GroveSurface.Elder) return 255;
            byte profile = vegetation.GroveTreeProfile(slot);
            return profile != 0 ? profile : tree == GroveSurface.Crown ? (byte)240 : (byte)224;
        }

        void ResolveGroveDepth()
        {
            byte[] canopy = vegetation ? vegetation.GroveCanopy : null;
            if (groveDepth && !newTreeProfile && ReferenceEquals(canopy,lastCanopy))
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
                if (canopy != null) Raise(ref pixel.r, canopy[i]);
                Raise(ref pixel.b, surface == GroveSurface.Grass ? 48 : 18);
                switch (surface)
                {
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
            float width = elder ? 2.25f : crown ? 1.6f : 1.28f;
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
            // Reserve 224..255 for root profiles. Foliage and the sides of
            // an elder use at most 144. Only a disclosed root writes a code.
            int slot = y * Zone.Width + x;
            grovePixels[slot].a = RootCode(tree,slot);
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
