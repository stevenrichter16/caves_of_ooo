using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // Loads editable 160x144 (10 cols x 3 rows of 16x48 tiles) hand-pixelled
        // PNG tilesets from Resources/Sprites/Live16x24/UpperPlatforms/.
        // Editing any tile in a pixel editor updates raised chunk platforms directly.
        // Falls back cleanly to procedural painting if a sheet is absent (e.g., headless tests).
        const int SheetCols = 10, SheetRows = 3, SheetWidth = SheetCols * W, SheetHeight = SheetRows * H;

        enum PlatformTile
        {
            // Row 0: 9-slice + deck variation
            NW = 0, N = 1, NE = 2,
            W = 3, CenterA = 4, CenterB = 5, E = 6,
            SW = 7, S_A = 8, SE = 9,
            // Row 1: Front B, inner north corners, front stairs + cheeks, side stairs + joins
            S_B = 10, InnerNW = 11, InnerNE = 12,
            FrontStair = 13, FrontStairL = 14, FrontStairR = 15,
            WestStair = 16, EastStair = 17, WestStairJoin = 18, EastStairJoin = 19,
            // Row 2: Creative shapes — 1x1 pillar, 1-deep ridges, 1-wide spines, inner south bays & bridge span
            Pillar = 20, RidgeH = 21, RidgeW = 22, RidgeE = 23,
            SpineV = 24, SpineN = 25, SpineS = 26,
            InnerSW = 27, InnerSE = 28, BridgeSpan = 29,
        }

        readonly struct CachedTileset
        {
            public readonly Texture2D Texture;
            public readonly uint UpdateCount;
            public readonly Color32[] Pixels;

            public CachedTileset(Texture2D texture, uint updateCount, Color32[] pixels)
            {
                Texture = texture;
                UpdateCount = updateCount;
                Pixels = pixels;
            }
        }

        static readonly Dictionary<string, CachedTileset> loadedTilesets = new();

        internal static string TilesetKey(Zone zone, int x, int y, UpperSupport support)
        {
            if (zone == null) return null;
            if (support == UpperSupport.Span && zone.HasMossreach) return null;
            if (zone.HasMeadowBank || zone.HasFallowBank || zone.HasGrainBank || zone.HasGleanbank) return "upper-spread-meadow";
            if (zone.HasLoamyard || zone.HasSpringwell || zone.HasSporewalk || zone.HasMossreach) return "upper-grovelands-moss";
            if (zone.HasPeatRim || (zone.HasCopseWalk && support == UpperSupport.Solid && zone.IsCopseKnoll(x, y))) return "upper-sodden-peat";
            if (zone.HasSaltShelf || zone.HasDunePass || zone.HasFirebreak) return "upper-beating-sandstone";
            return null;
        }

        internal static Color32[] LoadTilesetPixels(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            var tex = Resources.Load<Texture2D>("Sprites/Live16x24/UpperPlatforms/" + key);
            if (tex == null || !tex.isReadable || tex.width != SheetWidth || tex.height != SheetHeight)
                return null;
            uint updateCount = tex.updateCount;
            if (loadedTilesets.TryGetValue(key, out var cached)
                && ReferenceEquals(cached.Texture, tex)
                && cached.UpdateCount == updateCount)
            {
                return cached.Pixels;
            }
            var px = tex.GetPixels32();
            loadedTilesets[key] = new CachedTileset(tex, updateCount, px);
            return px;
        }

        readonly partial struct Painter
        {
            // Unity GetPixels32 is bottom-up: sheet row 0 sits at y = 2*H..3*H-1,
            // row 1 at y = H..2*H-1, and row 2 at y = 0..H-1.
            void BlitAtlas(Color32[] atlas, PlatformTile tile, int x0 = 0, int x1 = W, int y0 = 0, int y1 = H, bool alphaBlend = false)
            {
                int idx = (int)tile;
                int col = idx % SheetCols;
                int row = idx / SheetCols;
                int srcBaseX = col * W;
                int srcBaseY = (SheetRows - 1 - row) * H;
                int maxY = Math.Min(y1, height);
                for (int j = Math.Max(0, y0); j < maxY; j++)
                {
                    int srcRow = (srcBaseY + j) * SheetWidth + srcBaseX;
                    int dstRow = start + j * Stride;
                    for (int i = Math.Max(0, x0); i < Math.Min(x1, W); i++)
                    {
                        var s = atlas[srcRow + i];
                        if (!alphaBlend)
                        {
                            pixels[dstRow + i] = s;
                            continue;
                        }
                        if (s.a == 0) continue;
                        if (s.a == 255 || pixels[dstRow + i].a == 0) { pixels[dstRow + i] = s; continue; }
                        var d = pixels[dstRow + i];
                        int sa = s.a, inv = 255 - sa;
                        int oa = sa + (d.a * inv) / 255;
                        if (oa <= 0) continue;
                        pixels[dstRow + i] = new Color32(
                            (byte)((s.r * sa + d.r * (d.a * inv / 255)) / oa),
                            (byte)((s.g * sa + d.g * (d.a * inv / 255)) / oa),
                            (byte)((s.b * sa + d.b * (d.a * inv / 255)) / oa),
                            (byte)Math.Min(255, oa));
                    }
                }
            }

            internal bool TryPaintSupportFromTileset(Color32[] atlas, UpperLevelLayout plan, int x, int y)
            {
                if (atlas == null) return false;
                if (plan.TrySupport(x, y, out var selfSupport) && selfSupport == UpperSupport.Span)
                {
                    BlitAtlas(atlas, PlatformTile.BridgeSpan);
                    return true;
                }

                bool hasWest = plan.TrySupport(x - 1, y, out var westKind);
                bool hasEast = plan.TrySupport(x + 1, y, out var eastKind);
                bool west = !hasWest;
                bool east = !hasEast;
                bool north = !plan.TrySupport(x, y - 1, out _);
                bool south = !plan.TrySupport(x, y + 1, out _);
                bool westSpan = hasWest && westKind == UpperSupport.Span;
                bool eastSpan = hasEast && eastKind == UpperSupport.Span;

                bool stair = plan.TryStair(x, y, out var foot);
                bool frontStair = stair && foot.y > y;
                bool westStair = stair && foot.y == y && foot.x < x;
                bool eastStair = stair && foot.y == y && foot.x > x;

                bool nwInner = !west && !north && !plan.TrySupport(x - 1, y - 1, out _);
                bool neInner = !east && !north && !plan.TrySupport(x + 1, y - 1, out _);
                bool swInner = !west && !south && !plan.TrySupport(x - 1, y + 1, out _);
                bool seInner = !east && !south && !plan.TrySupport(x + 1, y + 1, out _);
                bool alt = ((((x * 73 + y * 151) ^ (x * 19 - y * 37)) & 3) == 1) || ((((x * 31 + y * 59) >> 2) & 3) == 2);

                if (frontStair)
                {
                    BlitAtlas(atlas, PlatformTile.FrontStair);
                    if (north)
                    {
                        int split = Lift + 14;
                        if (west && east) BlitAtlas(atlas, PlatformTile.SpineN, 0, W, split, H);
                        else if (west) BlitAtlas(atlas, PlatformTile.NW, 0, W, split, H);
                        else if (east) BlitAtlas(atlas, PlatformTile.NE, 0, W, split, H);
                        else BlitAtlas(atlas, PlatformTile.N, 0, W, split, H);
                    }
                }
                else if (north && south)
                {
                    if (west && east) BlitAtlas(atlas, PlatformTile.Pillar);
                    else if (west) BlitAtlas(atlas, PlatformTile.RidgeW);
                    else if (east) BlitAtlas(atlas, PlatformTile.RidgeE);
                    else BlitAtlas(atlas, PlatformTile.RidgeH);
                }
                else if (west && east)
                {
                    if (north) BlitAtlas(atlas, PlatformTile.SpineN);
                    else if (south) BlitAtlas(atlas, PlatformTile.SpineS);
                    else BlitAtlas(atlas, PlatformTile.SpineV);
                }
                else if (south)
                {
                    if (west) BlitAtlas(atlas, PlatformTile.SW);
                    else if (east) BlitAtlas(atlas, PlatformTile.SE);
                    else BlitAtlas(atlas, alt ? PlatformTile.S_B : PlatformTile.S_A);
                }
                else if (north)
                {
                    if (west) BlitAtlas(atlas, PlatformTile.NW);
                    else if (east) BlitAtlas(atlas, PlatformTile.NE);
                    else BlitAtlas(atlas, PlatformTile.N);
                }
                else
                {
                    if (west) BlitAtlas(atlas, westStair ? PlatformTile.WestStairJoin : PlatformTile.W);
                    else if (east) BlitAtlas(atlas, eastStair ? PlatformTile.EastStairJoin : PlatformTile.E);
                    else BlitAtlas(atlas, alt ? PlatformTile.CenterB : PlatformTile.CenterA);
                }

                // Side stair worn landings on narrow/corner tiles, and bridge abutment landings on every span entry
                if (westSpan || (westStair && (north || south || (west && east))))
                    BlitAtlas(atlas, PlatformTile.WestStairJoin, 0, 7, Lift + 2, Lift + 19, alphaBlend: false);
                if (eastSpan || (eastStair && (north || south || (west && east))))
                    BlitAtlas(atlas, PlatformTile.EastStairJoin, W - 7, W, Lift + 2, Lift + 19, alphaBlend: false);

                // Concave inner corners (north & south bays)
                if (nwInner) BlitAtlas(atlas, PlatformTile.InnerNW, 0, 7, Lift + 16, Lift + 24);
                if (neInner) BlitAtlas(atlas, PlatformTile.InnerNE, 9, W, Lift + 16, Lift + 24);
                if (swInner) BlitAtlas(atlas, PlatformTile.InnerSW, 0, 6, Lift, Lift + 7);
                if (seInner) BlitAtlas(atlas, PlatformTile.InnerSE, 10, W, Lift, Lift + 7);

                return true;
            }

            internal bool TryPaintCutCheekFromTileset(Color32[] atlas, int side)
            {
                if (atlas == null) return false;
                if (side > 0)
                    BlitAtlas(atlas, PlatformTile.FrontStairR, 0, 4, 0, Lift + 4, alphaBlend: false);
                else
                    BlitAtlas(atlas, PlatformTile.FrontStairL, W - 4, W, 0, Lift + 4, alphaBlend: false);
                return true;
            }

            internal bool TryPaintSideStairFromTileset(Color32[] atlas, bool ascendsRight)
            {
                if (atlas == null) return false;
                BlitAtlas(atlas, ascendsRight ? PlatformTile.WestStair : PlatformTile.EastStair);
                return true;
            }
        }
    }
}
