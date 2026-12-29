using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // The join between two cells shouldn't cut a growth ring in half.
        // Give every connected piece of solid ground one set of coordinates.
        // This plan lives only while we paint the zone's existing tile sheet.
        sealed class GroveSurface
        {
            enum Pattern
            {
                SplitLog, Roots, FallenLeaf, Rings,
                Fiddlehead, ReedMat, Slate, LilyPad,
                Stripes, SporePrint, Fans, Morel,
                Straw, LeafMould, Furrows, PackingMat
            }

            readonly Color32[] plate, reclaimed;
            readonly Pattern pattern;
            readonly int quadrant, left, north, width, height, offset, slope, focusX, focusY;
            readonly bool mirror;
            readonly int workRow = -1;

            internal static Dictionary<(int x,int y), GroveSurface> Map(Zone zone, Bank bank)
            {
                string key = bank switch
                {
                    Bank.Spring => "grove-floor-spring", Bank.Fen => "grove-floor-fen",
                    Bank.Shelf => "grove-floor-shelf", _ => "grove-floor-loam"
                };
                var plate = LoadTilesetPixels(key);
                var reclaimed = LoadTilesetPixels("grove-floor-reclaimed");
                if (plate == null || reclaimed == null) return null;
                var pending = new SortedSet<(int x,int y)>();
                foreach (var pair in zone.UpperLayout.Supports)
                    if (pair.Value == UpperSupport.Solid) pending.Add(pair.Key);

                // Terrain only. Revealing a pocket or harvesting a crop can't
                // change the floor. Adjacent banks always get different cuts.
                var result = new Dictionary<(int,int), GroveSurface>(pending.Count);
                var cells = new List<(int x,int y)>();
                uint seed = WorldRemarks.Hash(zone.ZoneID);
                int variant = (int)((seed ^ (seed >> 7)) & 3);
                while (pending.Count > 0)
                {
                    cells.Clear();
                    Take(pending.Min);
                    for (int i = 0; i < cells.Count; ++i)
                    {
                        var (x,y) = cells[i];
                        Take((x-1,y)); Take((x+1,y)); Take((x,y-1)); Take((x,y+1));
                    }
                    var floor = new GroveSurface(plate, reclaimed, bank, cells, variant, seed, zone.UpperLayout);
                    foreach (var cell in cells) result.Add(cell, floor);
                    variant = (variant+1)%4;
                }
                return result;

                void Take((int x,int y) cell)
                {
                    if (pending.Remove(cell)) cells.Add(cell);
                }
            }

            GroveSurface(Color32[] plate, Color32[] reclaimed, Bank bank,
                List<(int x,int y)> cells, int variant, uint seed, UpperLevelLayout layout)
            {
                this.plate = plate;
                this.reclaimed = reclaimed;
                quadrant = ((int)bank%2)*80 + (SheetHeight-1-(int)bank/2*72)*SheetWidth;
                pattern = (Pattern)((int)bank*4+variant);
                int x0 = Zone.Width, x1 = 0, y0 = Zone.Height, y1 = 0;
                int sumX = 0, sumY = 0, sumXY = 0;
                foreach (var (x,y) in cells)
                {
                    x0 = Math.Min(x0,x); x1 = Math.Max(x1,x);
                    y0 = Math.Min(y0,y); y1 = Math.Max(y1,y);
                    sumX += x; sumY += y; sumXY += x*y;
                    // Loamyard lays its worked strip one cell north of
                    // the side stairs. Keep their approach quiet even after
                    // the pocket is searched. No contents are inspected.
                    if (bank==Bank.Loam && layout.TryStair(x,y,out var foot) && foot.y==y)
                        workRow = (y-1)*24 + 11;
                }
                left = x0*W; north = y0*24;
                width = (x1-x0+1)*W; height = (y1-y0+1)*24-2;
                focusX = W*sumX/cells.Count + W/2 - left;
                focusY = 24*sumY/cells.Count + 11 - north;
                int grain = (int)((seed >> 6) & 255) ^ x0*31 ^ y0*19;
                mirror = (grain & 1) != 0;
                offset = grain%13 - 6;
                // Follow the bank's long diagonal. Under a straight bed keep
                // the furrows parallel with the compost row.
                slope = bank == Bank.Loam ? 0 : Math.Sign((long)sumXY*cells.Count - (long)sumX*sumY);
            }

            // Sheet layout in Tools/Live16x24/Grovelands/pack-floors.cjs.
            // Work in screen coordinates. Reflect the square materials at the
            // far ends of long banks to avoid a hard seam in the narrow arms.
            Color32 At(int x, int y) => plate[(SheetHeight-1-y)*SheetWidth+x];

            static int Fold(int p, int size=80)
            {
                p = Math.Abs(p)%(2*size);
                return p < size ? p : 2*size-1-p;
            }

            internal bool WorkStrip(int row) => workRow>=0 && Math.Abs(row-workRow)<8;

            internal Color32 Sample(int x, int y)
            {
                // Orient the broad shapes with the main length of the island.
                // On a narrow arm let the material underneath come back through
                // rather than stretching the motif all the way down the limb.
                int u = x-left-focusX, v = y-north-focusY;
                int w = width, h = height;
                if (h*4 > w*5)
                {
                    (u,v) = (v,-u);
                    (w,h) = (h,w);
                }
                v -= slope*u*h/(4*w);
                if (mirror) u = -u;
                int s = 80 + u*160/w, t = 32 + v*64/Math.Min(h,w*4/5);
                int a = 40 + u*80/Math.Min(w+4,140) + offset;
                int b = 40 + v*80/Math.Min(h+4,104);
                var ground = At(Fold(a),64+Fold(b));
                switch (pattern)
                {
                    case Pattern.Roots:
                    case Pattern.LilyPad:
                    case Pattern.SporePrint:
                        return ground;
                    case Pattern.FallenLeaf:
                        // Art has a transparent border, including the spaces
                        // between veins. Do not cut a rectangle into the bark.
                        int leafX = (s+offset)/2, leafY = t*5/4;
                        if ((uint)leafX>=80 || (uint)leafY>=80) return ground;
                        var leaf = At(80+leafX,64+leafY);
                        return leaf.a==255 ? leaf : ground;
                    case Pattern.SplitLog:
                    case Pattern.Fiddlehead:
                    case Pattern.Morel:
                    case Pattern.LeafMould:
                        // Preserve the round pores on very long, narrow caps.
                        // A skeleton leaf should register as one whole leaf.
                        if (pattern==Pattern.Morel)
                            a=40+u*80/Math.Min(w+4,h*3/2)+offset;
                        if (pattern==Pattern.LeafMould)
                            a=40+u*78/w;
                        int px=Fold(a), py=Fold(b*9/10,72);
                        return reclaimed[quadrant+px-py*SheetWidth];
                    case Pattern.Stripes:
                        return At(80+Fold(a),64+Fold(b));
                }

                // The broad motifs have ragged, transparent edges. Project
                // them across their supporting material, keeping a fan wide
                // enough to read on a stubby shelf.
                int i = pattern==Pattern.Fans && w < 2*h ? 80+u*80/h+offset : s+offset;
                var top = (uint)i<160 && (uint)t<64 ? At(i,t) : default;
                if (pattern==Pattern.ReedMat || pattern==Pattern.PackingMat)
                {
                    int border = pattern==Pattern.ReedMat ? s+t/4-48 : y-workRow;
                    if (border>0 || top.a==0 && pattern==Pattern.ReedMat)
                        return At(80+Fold(a),64+Fold(b));
                }
                if (pattern==Pattern.Straw && s>50-t/2 && s<140-t/2) return ground;
                return top.a==255 ? top : ground;
            }
        }
    }
}
