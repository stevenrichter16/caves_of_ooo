using System;
using System.Collections.Generic;
using static System.Math;

namespace CavesOfOoo.Core
{
    // Only the first five designs persist. Alarm is a live state of Bells.
    internal enum GroveLandmark
    {
        None = 0, Hollow = 1, Yoke = 2, Bells = 3, Gleaner = 4, HighWater = 5, Alarm = 6
    }

    /// <summary>
    /// Last pass on fresh wilderness. Ask what is still missing on the walk
    /// in, after scenery, encounters and stairs have all claimed their space.
    /// Never create an obstacle, move a reward or consume the world's RNG.
    /// </summary>
    internal sealed class GrovelandsLandmarks
    {
        internal const string Key = "GrovelandsLandmark1";
        const int W = Zone.Width, H = Zone.Height, Area = W * H;
        // Keep ten steps on both real routes. The wider field reaches three
        // columns farther, so let a subject enter it up to two steps earlier.
        const int MinGap = 10, MinWideGap = 8, MinGain = 5, MinContact = 4;

        internal static GroveLandmark Read(Entity tree)
        {
            if (tree?.BlueprintName != "Tree") return GroveLandmark.None;
            int mark = tree.GetIntProperty(Key);
            return mark > 0 && mark <= (int)GroveLandmark.HighWater ? (GroveLandmark)mark : GroveLandmark.None;
        }

        // A pressure signal through the roots. A hulk can be out of sight,
        // but only the state of a disclosed tree is ever communicated.
        internal static bool Alarmed(Zone zone, Cell root, Entity viewer)
        {
            if (zone == null || root == null || !root.IsVisible || !root.Explored || viewer == null ||
                root.ParentZone != zone || zone.GetEntityCell(viewer) == null) return false;
            var bodies = zone.GetReadOnlyEntitiesWithPart<BrainPart>();
            for (int i = 0; i < bodies.Count; i++)
            {
                var beast = bodies[i];
                if (beast.BlueprintName != "Mosshulk" || beast == viewer) continue;
                var at = zone.GetEntityCell(beast);
                if (at == null || at.Level != root.Level || Max(Abs(at.X - root.X), Abs(at.Y - root.Y)) > 10) continue;
                if (beast.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(beast) &&
                    FactionManager.IsHostile(beast, viewer)) return true;
            }
            return false;
        }

        internal static GroveLandmark Motif(Formation formation, GroveSite site)
        {
            if (site.Prominence == GroveProminence.Quiet) return GroveLandmark.None;
            // Start with five arrangements. Monuments, cathedrals and older
            // floors already have their own composition.
            return (formation, site.Layout) switch
            {
                (Formation.Grove, GroveLayout.Wilderness) => GroveLandmark.Hollow,
                (Formation.CompostingField, GroveLayout.Overgrowth) => GroveLandmark.Yoke,
                (Formation.Grove, GroveLayout.Procession) => GroveLandmark.Bells,
                (Formation.CompostingField, GroveLayout.Basin) => GroveLandmark.Gleaner,
                (Formation.TendrilFen, GroveLayout.Threshold) => GroveLandmark.HighWater,
                _ => GroveLandmark.None
            };
        }

        internal static void Finish(Zone zone, GrovelandsCompositionPlan plan)
        {
            var motif = Motif(plan.Formation, plan.Site);
            if (motif == GroveLandmark.None || zone.ZoneID != plan.ZoneID || !GroveSite.Read(zone).Current) return;
            var pass = new GrovelandsLandmarks(zone, plan);
            pass.Choose()?.SetIntProperty(Key, (int)motif);
        }

        readonly Zone zone;
        readonly GrovelandsCompositionPlan plan;
        readonly List<(int at, Entity tree, int crowd)> candidates = new();
        readonly List<(int at, Cue cues)> landmarks = new();
        readonly List<int> growth = new();
        Entity best;
        (int gain, int contact, int total, int space) bestScore;

        GrovelandsLandmarks(Zone zone, GrovelandsCompositionPlan plan)
        {
            this.zone = zone;
            this.plan = plan;
        }

        [Flags]
        enum Cue { Bank = 1, Water = 2, Column = 4, Shelf = 8, Bed = 16, Find = 32 }

        static Cue ObjectCue(string name) => name switch
        {
            "MycelialColumn" => Cue.Column,
            "FruitingBody" or "BloomingFruitingBody" => Cue.Shelf,
            "CompostRow" => Cue.Bed,
            "WovenBasket" or "GroveRedGrowth" or "HollowLog" or "GroveSign" or "GroveSeep" or
            "ChoirTendril" or "Bedroll" or "Chest" or "Sack" or "Campfire" or "SmithAnvil" or
            "StairsDown" or "CompostCache" or "Warhammer" or "HaulBarrel" or "FallenBeam" or
            "ChoirIronVein" or "Signpost" => Cue.Find,
            _ => 0
        };

        void Inventory()
        {
            for (int i = 0; i < Area; i++)
            {
                int x = i % W, y = i / W;
                var cell = zone.GetCell(x, y);
                var upper = zone.GetCell(x, y, WalkLevel.Upper);
                Cue cues = cell.IsFoundation || upper != null ? Cue.Bank : 0;
                if (zone.TileState.Get(x, y) is { IsEmpty: false }) cues |= Cue.Water;
                if (!cell.IsFoundation && zone.UpperLayout?.TryStair(x, y, out _) == true) cues |= Cue.Find;
                foreach (var e in cell.Objects)
                {
                    if (e.BlueprintName == "Grass") continue;
                    cues |= ObjectCue(e.BlueprintName);
                    if (e.BlueprintName is "Tree" or "VineWall" or "MycelialColumn" or "FruitingBody")
                        growth.Add(i);
                }
                if (upper != null) foreach (var e in upper.Objects) cues |= ObjectCue(e.BlueprintName);
                if (cues != 0) landmarks.Add((i, cues));
            }
        }

        // A broad crown needs three unobstructed cells above the root.
        // An apple, a discovery or a stair has first claim on attention.
        bool HasRoom(int x, int y)
        {
            if (x < 3 || x >= W - 3 || y < 3 || y >= H - 3 || plan.IsApproach(x, y)
                || FruitingBoughPart.FruitingSite(plan.Seed, plan.WorldX, plan.WorldY, x, y)
                || zone.TileState.Get(x, y) is { IsEmpty: false }) return false;
            for (int u = x - 1; u <= x + 1; u++)
            {
                var top = zone.GetCell(u, y - 1);
                if (top.Objects.Count != 1 || top.Objects[0].BlueprintName != "Grass" ||
                    zone.TileState.Get(u, y - 1) is { IsEmpty: false }) return false;
            }
            foreach (var (i, cues) in landmarks)
            {
                int distance = Distance(i, x, y);
                if (distance <= 4 && (cues & Cue.Find) != 0 ||
                    distance <= 2 && (cues & Cue.Bank) != 0) return false;
            }
            return true;
        }

        static int Distance(int i, int x, int y) => Max(Abs(i % W - x), Abs(i / W - y));

        Entity Choose()
        {
            Inventory();
            foreach (int i in growth)
            {
                int x = i % W, y = i / W;
                foreach (var e in zone.GetCell(x, y).Objects)
                {
                    if (e.BlueprintName != "Tree" || e.HasPart<FruitingBoughPart>() || !HasRoom(x, y)) continue;
                    int crowd = 0;
                    foreach (int j in growth) if (Distance(j, x, y) <= 3) crowd++;
                    candidates.Add((i, e, crowd));
                }
            }
            if (candidates.Count == 0) return null;
            var dry = zone.DryGroveGround(plan);
            int target = -1, nearest = int.MaxValue;
            for (int i = 0; i < Area; i++)
            {
                if (!dry[i % W, i / W]) continue;
                int d = Abs(plan.FocalX - i % W) + Abs(plan.FocalY - i / W);
                if (d < nearest) { target = i; nearest = d; }
            }
            if (target < 0) return null;
            var sight = new FieldOfView.Survey(zone);
            var planned = Routes(dry, target, false);
            int[] direct = null;
            if (plan.WorldX > 0) Try(plan.West);
            if (plan.WorldX < WorldMap.Width - 1) Try(plan.East);
            if (plan.WorldY > 0) Try(plan.North);
            if (plan.WorldY < WorldMap.Height - 1) Try(plan.South);
            return best;

            void Try(GrovelandsCompositionPlan.Landing gate)
            {
                int origin = gate.Y * W + gate.X;
                var route = Observe(sight, origin, planned);
                if (route == null || !route.NeedsHelp() || Framed(sight, route)) return;
                direct ??= Routes(dry, target, true);
                var other = Observe(sight, origin, direct);
                if (other == null || other.Normal.length < MinGap) return;
                for (int k = 0; k < candidates.Count; k++)
                {
                    var a = route.Benefit(k, false);
                    var b = route.Benefit(k, true);
                    var c = other.Benefit(k, false);
                    int gain = Min(a.gain, Min(b.gain, c.gain));
                    int contact = Min(a.contact, Min(b.contact, c.contact));
                    if (gain < MinGain || contact < MinContact) continue;
                    var score = (gain, contact, a.gain + b.gain + c.gain, -candidates[k].crowd);
                    if (score.CompareTo(bestScore) <= 0) continue;
                    bestScore = score;
                    best = candidates[k].tree;
                }
            }
        }

        // Reverse search from the nearest dry point. One walk favors known
        // approaches, the other minimizes steps and reverses tied priorities.
        int[] Routes(bool[,] dry, int target, bool straight)
        {
            int[] next = new int[Area], cost = new int[Area];
            Array.Fill(next, -1);
            var open = new PathMinHeap(Area);
            next[target] = target;
            open.Push(target, 0);
            while (open.Count != 0)
            {
                int i = open.Pop();
                var c = zone.GetCell(i % W, i / W);
                Visit(c.X + 1, c.Y);
                Visit(c.X - 1, c.Y);
                Visit(c.X, c.Y + 1);
                Visit(c.X, c.Y - 1);
                void Visit(int x, int y)
                {
                    int j = y * W + x;
                    if ((uint)x >= W || (uint)y >= H || !dry[x, y] || next[j] != -1) return;
                    var n = zone.StepDestination(c, x, y);
                    if (n == null || n.Level != WalkLevel.Ground || zone.StepDestination(n, c.X, c.Y) != c) return;
                    // Entry cost depends only on j. Its first settled neighbor
                    // is cheapest, so each cell enters this heap just once.
                    next[j] = i;
                    cost[j] = cost[i] + (straight || plan.IsApproach(x, y) ? 5 : 8);
                    open.Push(j, cost[j] * Area + (straight ? Area - 1 - j : j));
                }
            }
            return next;
        }

        struct Groups
        {
            int banks, water, columns, caps, rows, finds;
            public void Count(Cue cues)
            {
                if ((cues & Cue.Bank) != 0) banks++;
                if ((cues & Cue.Water) != 0) water++;
                if ((cues & Cue.Column) != 0) columns++;
                if ((cues & Cue.Shelf) != 0) caps++;
                if ((cues & Cue.Bed) != 0) rows++;
                if ((cues & Cue.Find) != 0) finds++;
            }
            public bool Guides => finds > 0 || banks >= 4 || water >= 6 || columns >= 3 || caps >= 4 || rows >= 5;
            public bool Frames => banks >= 8 || water >= 20 || columns >= 6 || caps >= 10;
        }

        [Flags]
        enum View : byte { Near = 1, Wide = 2 }

        // Pay for the wider camera check only inside an otherwise eligible
        // gap. Include the camera stopping at the edge, using a fixed play
        // window so the generated world never depends on the user's screen.
        bool Framed(FieldOfView.Survey sight, Walk walk)
        {
            int framed = 0;
            var gap = walk.Normal;
            for (int k = gap.start; k < gap.start + gap.length; k++)
            {
                int at = walk.Path[k], x = at % W, y = at / W;
                double cx = Max(22.3, Min(x, W - 1 - 22.3));
                int cy = Max(9, Min(y, H - 10));
                var seen = sight.From(x, y, 48);
                Groups frame = default;
                foreach (var (i, cues) in landmarks)
                    if (seen[i] && Abs(i % W - cx) < 22 && Abs(i / W - cy) < 9)
                        frame.Count(cues);
                if (frame.Frames && ++framed * 2 >= gap.length) return true;
            }
            return false;
        }

        Walk Observe(FieldOfView.Survey sight, int origin, int[] next)
        {
            if (next[origin] < 0) return null;
            var path = new List<int>();
            for (int i = origin; ; i = next[i])
            {
                path.Add(i);
                if (i == next[i]) break;
            }
            if (path.Count < MinGap) return null;
            var walk = new Walk(path, candidates.Count);
            for (int k = 0; k < path.Count; k++)
            {
                int x = path[k] % W, y = path[k] / W;
                int a = path[Max(k - 1, 0)], b = path[Min(k + 5, path.Count - 1)];
                int hx = b % W - a % W, hy = b / W - a / W;
                // A cell is 16 by 24. Measure the forward half in screen
                // space with a one-cell allowance on the trailing side.
                double back = -Sqrt(hx * hx + 2.25 * hy * hy);
                View Ahead(int dx, int dy)
                {
                    if (Abs(dx) > 15 || Abs(dy) > 7 || hx * dx + 2.25 * hy * dy < back) return 0;
                    return Abs(dx) <= 12 && Abs(dy) <= 6 ? View.Near | View.Wide : View.Wide;
                }

                // 17 cells include the corners of the 15 by 7 reach.
                var seen = sight.From(x, y, 17);
                Groups near = default, wide = default;
                foreach (var (i, cues) in landmarks)
                {
                    if (!seen[i]) continue;
                    int u = i % W, v = i / W;
                    var view = Ahead(u - x, v - y);
                    if ((view & View.Near) != 0) near.Count(cues);
                    if ((view & View.Wide) != 0) wide.Count(cues);
                }
                walk.Existing[k] = (near.Guides ? View.Near : 0) | (wide.Guides ? View.Wide : 0);
                for (int j = 0; j < candidates.Count; j++)
                {
                    int i = candidates[j].at;
                    if (seen[i] && seen[i - W]) walk.Trees[j, k] = Ahead(i % W - x, i / W - y);
                }
            }
            walk.Measure();
            return walk;
        }

        sealed class Walk
        {
            public readonly List<int> Path;
            public readonly View[] Existing;
            public readonly View[,] Trees;
            public (int start, int length) Normal, Wider;

            public Walk(List<int> path, int trees)
            {
                Path = path;
                Existing = new View[path.Count];
                Trees = new View[trees, path.Count];
            }

            public void Measure()
            {
                Normal = Gap(View.Near);
                Wider = Gap(View.Wide);
            }

            public bool NeedsHelp() => Normal.length >= MinGap && Wider.length >= MinWideGap;

            // Recompute the longest empty stretch on the whole walk. Moving
            // the worst gap elsewhere does not count as an improvement.
            (int start, int length) Gap(View view, int tree = -1)
            {
                int start = 0, longest = 0, run = 0;
                for (int k = 0; k < Existing.Length; k++)
                {
                    if ((Existing[k] & view) != 0 || tree >= 0 && (Trees[tree, k] & view) != 0) run = 0;
                    else if (++run >= longest) { longest = run; start = k + 1 - run; }
                }
                return (start, longest);
            }

            public (int gain, int contact) Benefit(int tree, bool wide)
            {
                var view = wide ? View.Wide : View.Near;
                var gap = wide ? Wider : Normal;
                int run = 0, contact = 0;
                for (int k = gap.start; k < gap.start + gap.length; k++)
                {
                    run = (Trees[tree, k] & view) != 0 ? run + 1 : 0;
                    contact = Max(run, contact);
                }
                return (gap.length - Gap(view, tree).length, contact);
            }
        }
    }
}
