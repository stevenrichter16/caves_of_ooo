using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // Stable values. These two choices are recorded when the floor is grown.
    internal enum GroveLayout
    {
        Legacy = 0, Cathedral = 1, Corridor = 2, Basin = 3, Archipelago = 4,
        Crescent = 5, Divide = 6, Overgrowth = 7, Monument = 8, Threshold = 9,
        Rupture = 10, Procession = 11, Wilderness = 12
    }

    internal enum GroveProminence { Quiet, Natural, Minor, Major, Exceptional }

    // Geographic influences on the understory, independent of the feature
    // that actually owns a chunk. Follow the arms around the authored Stump.
    internal enum GroveReach { Seep, Roots, Choir, Spores, Tilth }

    internal readonly struct GroveSite
    {
        internal readonly GroveLayout Layout;
        internal readonly GroveProminence Prominence;
        internal bool Current => Layout != GroveLayout.Legacy;
        internal GroveSite(GroveLayout layout, GroveProminence prominence)
        {
            Layout = layout;
            Prominence = prominence;
        }

        internal static GroveReach Reach(int x, int y)
        {
            if (y <= 1) return GroveReach.Seep;               // northern fens
            if (y <= 5 && x >= 5) return GroveReach.Choir;   // Cathedral mouth
            if (y <= 4) return GroveReach.Roots;              // western slope
            if (x < 2) return GroveReach.Spores;              // fruiting return
            return GroveReach.Tilth;                          // old plots below Morrowfast
        }

        // The ordinary floor already persists int properties. Two opposite
        // corners survive a local floor replacement. Do not use living trees,
        // a removable reward or a particular arrangement of crops as a key.
        const string Key = "GrovelandsSite1";
        internal void Record(Entity grass)
        {
            if (Current) grass.SetIntProperty(Key, (int)Prominence * 100 + (int)Layout);
        }

        internal static GroveSite Read(Zone zone)
        {
            GroveSite At(int x, int y)
            {
                foreach (var e in zone.GetCell(x,y).Objects)
                {
                    if (e.BlueprintName != "Grass") continue;
                    int n = e.GetIntProperty(Key);
                    if (n > 0 && n / 100 <= (int)GroveProminence.Exceptional &&
                        n % 100 >= 1 && n % 100 <= (int)GroveLayout.Wilderness)
                        return new GroveSite((GroveLayout)(n % 100), (GroveProminence)(n / 100));
                }
                return default;
            }
            var site = At(0,0);
            return site.Current ? site : At(Zone.Width-1,Zone.Height-1);
        }
    }

    /// <summary>One small distribution for the entire wood. Never loads a
    /// neighbor or spends a turn, encounter or population random draw.</summary>
    internal sealed class GrovelandsAtlas
    {
        readonly GroveSite[,] sites = new GroveSite[WorldMap.Width, WorldMap.Height];
        internal GroveSite At(int x, int y) => sites[x, y];

        readonly struct Plot
        {
            internal readonly int X, Y;
            internal readonly Formation Form;
            internal int Distance(Plot other) => Math.Abs(X-other.X) + Math.Abs(Y-other.Y);

            internal Plot(int x, int y, string id)
            {
                X = x;
                Y = y;
                Form = FormationSelector.For(BiomeType.Grovelands, id);
            }
        }

        internal GrovelandsAtlas(WorldMap map)
        {
            var remaining = new List<Plot>();
            for (int y = 0; y < WorldMap.Height; y++)
            for (int x = 0; x < WorldMap.Width; x++)
            {
                if (map.GetBiome(x,y) != BiomeType.Grovelands) continue;
                // Allocate the old ledges in their original order. Both the
                // draws and the spacing of every other plot depend on them.
                if (map.GetPOI(x,y) != null && !(GroveVillage.At(x,y) && GroveVillage.Occupied(map,WorldMap.ToZoneID(x,y,0)))) continue;
                string id = WorldMap.ToZoneID(x,y);
                if (GrovelandsCompositionPlan.IsWildernessZone(id)) remaining.Add(new Plot(x,y,id));
            }

            int count = remaining.Count;
            int exceptional = (count * 5 + 50) / 100;
            int major = exceptional + (count * 10 + 50) / 100;
            int minor = major + (count * 20 + 50) / 100;
            var placed = new List<Plot>(count);
            var random = new Random(unchecked(map.Seed ^ 0x1b3c1479));
            // Select the bigger events first. Keep them apart even across
            // a diagonal corner, and use the quieter sites between them.
            for (int i = 0; i < count; i++)
            {
                var rank = i < exceptional ? GroveProminence.Exceptional
                         : i < major ? GroveProminence.Major
                         : i < minor ? GroveProminence.Minor
                         : i < (count * 65 + 50) / 100 ? GroveProminence.Natural
                         : GroveProminence.Quiet;
                int best = int.MinValue, selected = 0;
                for (int j = 0; j < remaining.Count; j++)
                {
                    var p = remaining[j];
                    int score = random.Next(100);
                    foreach (var other in placed)
                    {
                        int d = p.Distance(other);
                        if (d == 1) score -= 140;
                        else if (d == 2 && rank >= GroveProminence.Major) score -= 120;
                    }
                    // Let a watered stand and a sanctuary carry the two
                    // longest views where available, even in a small wood.
                    if (i == 0 && p.Form == Formation.TendrilFen) score += 100;
                    if (i == 1 && p.Form == Formation.Grove) score += 100;
                    if (score <= best) continue;
                    best = score;
                    selected = j;
                }

                var plot = remaining[selected];
                remaining.RemoveAt(selected);
                GroveLayout layout = GroveLayout.Legacy;
                best = int.MinValue;
                for (var shape = GroveLayout.Cathedral; shape <= GroveLayout.Wilderness; shape++)
                {
                    int score = random.Next(100);
                    foreach (var other in placed)
                    {
                        if (sites[other.X,other.Y].Layout != shape) continue;
                        score -= 75;
                        if (other.Form == plot.Form) score -= 80;
                        if (plot.Distance(other) == 1) score -= 2000;
                    }
                    if (shape == GroveLayout.Monument || shape == GroveLayout.Cathedral)
                    {
                        if (rank < GroveProminence.Major) continue;
                        // One solitary bole and one columned nave in each
                        // of the two large arms. Leave space for other shapes.
                        if ((i == 0 || i == 3) && shape == GroveLayout.Monument ||
                            (i == 1 || i == 4) && shape == GroveLayout.Cathedral) score += 230;
                    }
                    if (rank == GroveProminence.Quiet && shape == GroveLayout.Wilderness) score += 45;
                    if (score <= best) continue;
                    best = score;
                    layout = shape;
                }
                sites[plot.X, plot.Y] = new GroveSite(layout, rank);
                placed.Add(plot);
            }
            var market = GroveVillage.Market;
            var underMarket = sites[market.X,market.Y];
            foreach (var village in GroveVillage.InOrder)
                if (village.Present(map)) sites[village.X,village.Y] = default;
            if (underMarket.Current && market.Present(map)) KeepLastExample(placed,underMarket);
        }

        // If the market displaced the only example of a layout, carry it
        // to one repeated clearing. Never reroll, change prominence, touch
        // a saved floor or move an owner. In particular a cathedral or a
        // monument still requires a major or exceptional plot.
        void KeepLastExample(List<Plot> plots, GroveSite missing)
        {
            foreach (var p in plots)
                if (sites[p.X,p.Y].Layout == missing.Layout) return;

            var market = GroveVillage.Market;
            var origin = new Plot(market.X,market.Y,market.Id);
            var counts = new int[1 + (int)GroveLayout.Wilderness];
            foreach (var p in plots) counts[(int)sites[p.X,p.Y].Layout]++;
            int best = int.MinValue;
            Plot chosen = default;
            foreach (var p in plots)
            {
                var site = sites[p.X,p.Y];
                int n = counts[(int)site.Layout];
                if (!site.Current || n < 2) continue;
                if (missing.Layout is GroveLayout.Cathedral or GroveLayout.Monument &&
                    site.Prominence < GroveProminence.Major) continue;
                int score = Math.Min(6,n) + (p.Form == origin.Form ? 24 : 0)
                    - 32*Math.Abs((int)site.Prominence - (int)missing.Prominence)
                    - (p.Distance(origin) < 3 ? 200 : 0);
                if (score <= best) continue;
                best = score;
                chosen = p;
            }
            if (best != int.MinValue)
                sites[chosen.X,chosen.Y] = new GroveSite(missing.Layout,sites[chosen.X,chosen.Y].Prominence);
        }
    }
}
