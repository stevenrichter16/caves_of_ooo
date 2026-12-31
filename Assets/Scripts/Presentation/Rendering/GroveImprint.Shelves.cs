using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // Original growth stages, never visibility or occupancy. Even when
        // a section is lost the surviving lips retain their individual size.
        byte[] shelves;
        internal (int x, int y, int width) GreatFan { get; private set; }
        internal bool InsideFan(int x, int y) => Clearing.z == 3 && y == GreatFan.y &&
            (uint)(x - GreatFan.x) < GreatFan.width;
        internal int ShelfProfile(int x, int y) => shelves?[x + Zone.Width*y] ?? 0;

        void ShapeWall(GrovelandsCompositionPlan p)
        {
            GreatFan = default;
            var wall = p.Wall;
            var sockets = wall?.Shelves ?? p.Fen?.Shelves;
            if (sockets == null) return;
            shelves ??= new byte[Zone.Width * Zone.Height];
            System.Array.Clear(shelves, 0, shelves.Length);
            if (sockets.Count == 0) return;
            bool wet = wall == null;
            (int x,int y) fan = wet ? (-1,-1) : wall.LeadingFan();
            bool small = wet || p.Site.Layout is GroveLayout.Archipelago or GroveLayout.Wilderness
                or GroveLayout.Rupture or GroveLayout.Overgrowth;
            if (!wet)
                Clearing = new UnityEngine.Vector4(fan.x * W + W / 2, fan.y * H + H / 2, 3, small ? 1 : 2);
            foreach (var pos in sockets)
                shelves[pos.y * Zone.Width + pos.x] = 255;

            // One rare, continuous flush. Use the stable sockets of the
            // original body. Never expand along a newly disclosed edge.
            if (!small && p.Site.Prominence != GroveProminence.Quiet)
            {
                int bestScore = int.MinValue;
                foreach (var pos in sockets)
                {
                    if (pos.y < 1) continue;
                    int room = 0;
                    int start = pos.y*Zone.Width+pos.x;
                    while (room < 6 && pos.x+room < Zone.Width && shelves[start+room]==255
                        && shelves[start+room-Zone.Width]!=255
                        && (pos.y+1>=Zone.Height || shelves[start+room+Zone.Width]!=255)) room++;
                    if (room<4) continue;
                    int width = room == 6 ? 6 : 4;
                    int score = width*14 - Abs(pos.x+width/2-p.FocalX) - Abs(pos.y-p.FocalY);
                    if (score > bestScore || score == bestScore && (pos.y < GreatFan.y ||
                        pos.y==GreatFan.y && pos.x < GreatFan.x))
                    {
                        GreatFan = (pos.x,pos.y,width);
                        bestScore = score;
                    }
                }
            }

            for (int y = 0; y < Zone.Height; ++y)
            for (int x = 0; x < Zone.Width; ++x)
            {
                int row = y * Zone.Width;
                if (shelves[row+x] != 255) continue;
                int start = x;
                while (x + 1 < Zone.Width && shelves[row+x+1] == 255) ++x;
                int count = x - start + 1;
                if (count == 1)
                {
                    shelves[row+start] = (byte)(p.Roll(start,y,352) % 9);
                    continue;
                }
                bool leading = y == fan.y && fan.x >= start && fan.x <= x;
                int peak = Clamp(fan.x - start, 1, Max(1, count-1));
                if (!leading) peak = count / 2 + p.Roll(start,y,348) % 2;
                // The tallest light edge is deliberately a little off axis.
                // Break the minor stands into buds, small fans and late fruit.
                // A narrow strand stays close to the water, with one older
                // spreading ear. Agree on *both* seam heights up front so
                // it cannot turn into a level row of fence teeth in a fen.
                int clutch=p.Roll(start,y,354);
                int high=1+clutch%(count-1);
                int grade = 0;
                for (int j = 0; j < count; ++j)
                {
                    int next = j + 1;
                    int d = Min(next, count-next);
                    int height = d == 0 ? 0 : small && !leading
                        ? p.Roll(start+next,y,349) < 43 ? 1 : 0
                        : Min(d, Abs(next - peak) <= 1 ? 2 : 1);
                    if (wet)
                    {
                        int dh=Abs(next-high);
                        height = d==0 ? 0 : dh==0 ? count>=4 && clutch%3!=0 ? 2 : 1
                            : dh==1 || next%5==clutch%5 ? 1 : 0;
                    }
                    else if (leading && d > 0 && next == peak) height = 2;
                    else if (!leading && count<=4 && d>0)
                    {
                        // A newer arm curves into the hollow. Its opposite
                        // side can be largely spent even over a short distance.
                        int curl=p.Roll(start,y,351);
                        height=curl<35 ? 0 : next==(curl%2==0 ? 1 : count-1)
                            ? small ? 1 : 2 : curl<66 ? 0 : 1;
                    }
                    shelves[row+start+j] = (byte)(grade * 3 + height);
                    grade = height;
                }
            }
        }
    }
}
