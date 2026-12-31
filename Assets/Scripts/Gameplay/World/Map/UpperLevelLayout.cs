using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // The level is local to one zone. The depth in an Overworld ID continues
    // to mean cave depth, even when an upper floor exists inside the zone.
    public enum WalkLevel : byte { Ground, Upper }
    public enum UpperSupport : byte { Solid, Span }

    /// <summary>
    /// Surface connectivity for a single map. A terrace displaces the ground
    /// beneath its paving. A span leaves that ground intact, including any
    /// water, hazards, doors or traffic. Only the explicitly drawn stair edge
    /// changes level. No new grid is allocated for ordinary flat zones.
    ///
    /// This answers a geometry question only. The destination still needs
    /// ordinary occupant, footprint, terrain and BeforeMove checks.
    /// </summary>
    public sealed class UpperLevelLayout
    {
        private readonly Dictionary<(int x,int y),UpperSupport> supports = new();
        private readonly Dictionary<(int x,int y),(int x,int y)> stairEnds = new();

        internal IEnumerable<KeyValuePair<(int x,int y),UpperSupport>> Supports => supports;
        internal int Count => supports.Count;
        internal int StairCount => stairEnds.Count/2;
        // Once installed, the shape is immutable. During a pursuit the
        // eight exits of every visited square repeat the same dictionary
        // queries for this floor, its neighbours and their corners. Keep
        // one byte per column on installed layouts only.
        private const byte Solid = 1, Span = 2, Stair = 4;
        private byte[] floors;
        internal bool Frozen => floors != null;
        internal void Freeze()
        {
            floors = new byte[Zone.Width * Zone.Height];
            foreach (var support in supports)
                floors[Key(support.Key.Item1,support.Key.Item2)] =
                    support.Value == UpperSupport.Solid ? Solid : Span;
            foreach (var end in stairEnds.Keys)
                floors[Key(end.Item1,end.Item2)] |= Stair;
        }

        private static int Key(int x,int y) => y*Zone.Width+x;

        public bool TrySupport(int x,int y,out UpperSupport support)
            => supports.TryGetValue((x,y),out support);

        public bool TryStair(int x,int y,out (int x,int y) other)
            => stairEnds.TryGetValue((x,y),out other);

        private static bool Inside(int x,int y)
            => (uint)x < Zone.Width && (uint)y < Zone.Height;

        public bool TryAddSurface(int x,int y,UpperSupport support)
        {
            if (Frozen || !Inside(x,y) || stairEnds.ContainsKey((x,y)) ||
                (support != UpperSupport.Solid && support != UpperSupport.Span)) return false;
            return supports.TryAdd((x,y),support);
        }

        public bool TryAddStair(int footX,int footY,int topX,int topY)
        {
            if (Frozen || !Inside(footX,footY) || !Inside(topX,topY) ||
                System.Math.Abs(footX-topX)+System.Math.Abs(footY-topY)!=1) return false;
            var foot=(footX,footY);
            var top=(topX,topY);
            // Both endpoints are unambiguous. A bridge needs a landing,
            // so a traveler going under it never engages the stair by mistake.
            if (supports.ContainsKey(foot) || !supports.TryGetValue(top,out var support)
                || support!=UpperSupport.Solid || stairEnds.ContainsKey(foot)
                || stairEnds.ContainsKey(top)) return false;
            stairEnds.Add(foot,top);
            stairEnds.Add(top,foot);
            return true;
        }

        public bool Exists(int x,int y,WalkLevel level)
        {
            if (!Inside(x,y)) return false;
            if (floors != null)
            {
                int supportBits = floors[Key(x,y)] & (Solid | Span);
                return level == WalkLevel.Ground ? supportBits != Solid
                    : level == WalkLevel.Upper && supportBits != 0;
            }
            bool above=supports.TryGetValue((x,y),out var support);
            if (level==WalkLevel.Upper) return above;
            return level==WalkLevel.Ground && (!above || support==UpperSupport.Span);
        }

        public bool TryStep((int x,int y,WalkLevel level) from,int dx,int dy,
            out (int x,int y,WalkLevel level) to)
        {
            to=from;
            if (dx < -1 || dx > 1 || dy < -1 || dy > 1 || (dx==0 && dy==0) ||
                !Exists(from.x,from.y,from.level)) return false;
            int x=from.x+dx, y=from.y+dy;
            var level=from.level;
            if ((floors == null || (floors[Key(from.x,from.y)] & Stair) != 0) &&
                stairEnds.TryGetValue((from.x,from.y),out var end) && end==(x,y))
                level=level==WalkLevel.Ground ? WalkLevel.Upper : WalkLevel.Ground;
            // A corner contact between two decks cannot support a crossing.
            if (dx!=0 && dy!=0 && (!Exists(from.x,y,level) || !Exists(x,from.y,level))) return false;
            if (!Exists(x,y,level)) return false;
            to=(x,y,level);
            return true;
        }
    }
}
