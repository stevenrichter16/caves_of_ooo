using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // A bank shares a material, independent of its size and silhouette.
        // All measurements below are native pixels on the 16 x 24 ground.
        sealed class GroveSurface
        {
            internal readonly int Variant, WorkRow, Ground, Fringe;
            internal readonly bool Regional;

            GroveSurface(Bank bank, int variant, int workRow, bool regional)
            {
                Regional = regional;
                Variant = variant;
                WorkRow = workRow;
                Ground = Mark(bank, variant).Ground;
                Fringe = bank switch
                {
                    Bank.Fen => 0x496d28, Bank.Shelf => 0x984423,
                    Bank.Loam => 0x725433, _ => 0x768631,
                };
            }

            // Cross only shared solid edges. A span separates its two banks.
            // Take them in a stable order, ignoring fog, occupants and loot.
            internal static Dictionary<(int x,int y), GroveSurface> Map(Zone zone, Bank bank)
            {
                var layout = zone.UpperLayout;
                bool regional = GrovelandsCompositionPlan.IsWildernessZone(zone.ZoneID) && GroveSite.Read(zone).Current;
                var pending = new SortedSet<(int x,int y)>();
                foreach (var pair in layout.Supports)
                    if (pair.Value == UpperSupport.Solid) pending.Add(pair.Key);

                var result = new Dictionary<(int,int), GroveSurface>(pending.Count);
                var cells = new List<(int x,int y)>();
                uint seed = WorldRemarks.Hash(zone.ZoneID);
                int variant = (int)((seed ^ (seed >> 7)) & 3);
                while (pending.Count > 0)
                {
                    cells.Clear();
                    Take(pending.Min);
                    int workRow = -1;
                    for (int i = 0; i < cells.Count; ++i)
                    {
                        var (x,y) = cells[i];
                        Take((x-1,y)); Take((x+1,y)); Take((x,y-1)); Take((x,y+1));
                        // The compost row sits one cell behind the side flight.
                        if (bank == Bank.Loam && layout.TryStair(x,y,out var foot) && foot.y==y)
                            workRow = y-1;
                    }
                    var floor = new GroveSurface(bank, variant, workRow, regional);
                    foreach (var cell in cells) result.Add(cell, floor);
                    variant = (variant+1)%4;
                }
                return result;

                void Take((int x,int y) cell)
                {
                    if (pending.Remove(cell)) cells.Add(cell);
                }
            }

            internal static Detail Mark(Bank bank, int variation) =>
                FieldMarks[(int)bank*4+variation];

            // Small ink drawings sit flush with the moss. One character is
            // one native pixel, even on the widest or narrowest of the banks.
            internal readonly struct Detail
            {
                internal readonly int Ground, Shade, Body, Light;
                internal readonly string[] Rows;
                internal Detail(int ground, int shade, int body, int light, params string[] rows)
                {
                    Ground=ground; Shade=shade; Body=body; Light=light; Rows=rows;
                }
            }

            static readonly Detail[] FieldMarks =
            {
                // Spring. Leaf litter, bark breaking through, sorrel, buttercups.
                new(0x62622b, 0x192f17,0x906422,0xc49137,
                    "     +.    ", " .  ++o   +", " +o oo  .+o", " oo .   oo ", " .      .  "),
                new(0x25461d, 0x182914,0x745225,0xb38748,
                    " .  +o     ", "  +oo.+o   ", " ooo  .oo+ ", " . .   .o  ", "      o.   "),
                new(0x246431, 0x182e1b,0x55821f,0x9bb638,
                    "     +o    ", " +o +oo.   ", " oo.o.  +o ", "  .o.+oo.  ", " ++ .oo  + ", " oo  .  oo ", " .      .  "),
                new(0x476328, 0x1d3812,0x659022,0xe5c45e,
                    "     +     ", "  +  o    +", "  o o.  o o", "o o .  +o. ", " oo.+   . o", " . o.   o. "),

                // Fen. Sedge, cut reeds, flat slate and pennywort.
                new(0x254e34, 0x0c2a23,0x517633,0x89a93f,
                    "   +     ", "   o  +  ", "+  o o   ", " o oo  +o", "  oo. o  ", " ..o.o.  ", "  ...    "),
                new(0x3e5b36, 0x152e20,0x72702b,0xaa9c41,
                    "  +   .    ", "  o  +   +o", " +ooooooo. ", "  ..o..    ", "oo+o.  +o  ", " ..    .   "),
                new(0x26574b, 0x112e29,0x466251,0x91a686,
                    "   +++++o  ", "   oooooo. ", " +.oo... . ", "ooo.  ++++o", " ..  ooooo.", "      ...  "),
                new(0x205541, 0x112e22,0x47762e,0x95ac38,
                    "  +o    +oo", " +ooo   oo.", " oo.. ++. .", " .   oooo  ", " +o  oo.. +", " .    .    "),

                // Fruiting wall. Rust, spores, small shelves and young pins.
                new(0x81512a, 0x382618,0x814323,0xbc7941,
                    " .+++   .  ", "oooooo ++o ", " .oo  oooo ", "  .   ...  "),
                new(0x5d5829, 0x3c321c,0x815129,0xc9975d,
                    "    o   .  ", "  +o  .  o ", " . o. ++  .", "    + . o  ", "   .  o    "),
                new(0x704424, 0x302117,0x873e20,0xd38a48,
                    "    oooo   ", "  +ooooo+  ", "  .+++++.  ", " ooo... +oo", " +++o  oo+.", "  ..   ..  "),
                new(0x663533, 0x36231d,0x833a29,0xcc8055,
                    "  ++      ", "  oo.  +  ", "  .    o. ", " o  +o    ", " .  oo. oo", "    .   . "),

                // Loam. Stubble, leaf mould, fine mycelium and cuttings.
                new(0x81522a, 0x34230f,0x906526,0xc69947,
                    "     +    +", " +  o    o ", "  oo+o.oo. ", " oo . oo   ", " .    .    "),
                new(0x573a24, 0x402919,0x83532c,0xb07b3c,
                    "  oo o   ", " oo+o   o", "  o.+. oo", "   ..  . "),
                new(0x754327, 0x302211,0x986d35,0xbfa367,
                    "+     oo   ", " o  +o    o", "  +o .  oo ", " . o+o+o.  ", "   .   o   "),
                new(0x6c5022, 0x3c2416,0x916331,0xb99250,
                    " .     .   ", "  +oo   +o ", "   ..  oo. ", "oo+ooo.   o", ".  ..   oo "),
            };
        }

        readonly partial struct Painter
        {
            void BankDetail(Bank form, GroveSurface floor, int x, int y,
                bool west, bool east, bool north, bool south)
            {
                if ((north && west && east && south) || y==floor.WorkRow) return;
                int roll = Fleck(x+31*floor.Variant, y+17*(int)form);
                bool corner=(!north || !south) && (!east || !west);
                if (corner ? roll%7==1 : roll%5!=0) return;
                // Favor the local plant at the corners. Vary the occasional
                // clump on the intervening tiles so the marks do not tile.
                int variation = floor.Variant;
                if (!corner || (roll&3)==0) variation=(variation+1+roll%3)%4;
                var mark=GroveSurface.Mark(form,variation);
                bool flip=(roll&8)!=0;
                int space=W-mark.Rows[0].Length;
                int i0=!west ? 2 : !east ? space-2 : 1+roll%(space-1);
                // The front eight pixels of a south tile belong to the lip.
                int j0=!north ? Lift+20-(roll>>3)%4 :
                    !south ? Lift+8+mark.Rows.Length+roll%3 : Lift+10+roll%10;
                for (int row=0; row<mark.Rows.Length; row++)
                {
                    string brush=mark.Rows[row];
                    for (int i=0; i<brush.Length; i++)
                    {
                        char ink=brush[flip ? brush.Length-1-i : i];
                        if (ink==' ') continue;
                        int k=start+Stride*(j0-row)+i0+i;
                        if (pixels[k].a==255)
                            Glaze(ref pixels[k],ink=='.' ? mark.Shade : ink=='+' ? mark.Light : mark.Body,7);
                    }
                }
            }

            // Broken edges in the turf and a little wear beside an actual
            // landing. No painted treads, holes or diagonals across the path.
            static Color32 GroundCover(Color32 p, GroveSurface floor, Bank form, int edge,
                int entrance, int u, int v, int patch)
            {
                int variety = floor.Variant;
                int scatter = Fleck(u/3,v/2);
                int clump = Fleck((u+scatter%5)/8+7*variety,(v+scatter%3)/5);
                int shift = (clump+patch)%3;
                int tone = 2+shift + (form==Bank.Fen || form==Bank.Loam ? 1 : 0);
                Glaze(ref p, floor.Ground, tone);
                int width = 4 + (clump%6) + scatter%3;
                if (edge < width && entrance<=0)
                {
                    Glaze(ref p, floor.Fringe, Math.Min(4,width-edge));
                    if (scatter%8==0)
                        Glaze(ref p, 0x172a16, 2);
                }
                // A few low patches reach in from the exposed turf. Their
                // scale stays constant as the bank gets longer.
                if (form != Bank.Loam && edge>3 && patch%5==variety && clump%4!=0)
                    Glaze(ref p, floor.Fringe, 1);

                if (form==Bank.Loam)
                {
                    // The working row is the darkest, with short tilled ridges
                    // either side. Break up their ends in the leaf mould.
                    int furrow = (v+variety+scatter%2)%(7+variety);
                    if (floor.WorkRow==v/24 && Math.Abs(v%24-11)<6+scatter%3)
                        Glaze(ref p,0x49311d,3);
                    else if (clump%4!=0 && furrow<3)
                        Glaze(ref p,furrow==0 ? 0x9a6c38 : 0x49321d,1+scatter%2);
                    else if (patch%5==3 && scatter%4!=2)
                        Glaze(ref p,0x6a7919,2);
                }
                if (entrance>0)
                    Glaze(ref p,0x9c7a42,Math.Min(5,(entrance+scatter%7)/4));
                return p;
            }
        }
    }
}
