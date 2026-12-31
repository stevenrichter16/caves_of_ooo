using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // Original growth stages, never visibility or occupancy. Even when
        // a section is lost the surviving lips retain their individual size.
        byte[] shelves;
        internal int ShelfProfile(int x, int y) => shelves?[x + Zone.Width*y] ?? 0;

        void ShapeWall(GrovelandsCompositionPlan p)
        {
            var wall = p.Wall;
            if (wall == null || wall.Shelves.Count == 0) return;
            var fan = wall.LeadingFan();
            bool small = p.Site.Layout is GroveLayout.Archipelago or GroveLayout.Wilderness
                or GroveLayout.Rupture or GroveLayout.Overgrowth;
            Clearing = new UnityEngine.Vector4(fan.x * W + W / 2, fan.y * H + H / 2, 3, small ? 1 : 2);
            shelves ??= new byte[Zone.Width * Zone.Height];
            System.Array.Clear(shelves, 0, shelves.Length);
            foreach (var pos in wall.Shelves)
                shelves[pos.y * Zone.Width + pos.x] = 255;

            for (int y = 0; y < Zone.Height; ++y)
            for (int x = 0; x < Zone.Width; ++x)
            {
                int row = y * Zone.Width;
                if (shelves[row+x] != 255) continue;
                int start = x;
                while (x + 1 < Zone.Width && shelves[row+x+1] == 255) ++x;
                int count = x - start + 1;
                bool leading = y == fan.y && fan.x >= start && fan.x <= x;
                int peak = Clamp(fan.x - start, 1, Max(1, count-1));
                if (!leading) peak = count / 2 + p.Roll(start,y,348) % 2;
                // The tallest light edge is deliberately a little off axis.
                // Break the minor stands into buds, small fans and late fruit.
                int grade = 0;
                for (int j = 0; j < count; ++j)
                {
                    int next = j + 1;
                    int d = Min(next, count-next);
                    int height = d == 0 ? 0 : small && !leading
                        ? p.Roll(start+next,y,349) < 43 ? 1 : 0
                        : Min(d, Abs(next - peak) <= 1 ? 2 : 1);
                    if (leading && d > 0 && next == peak) height = 2;
                    shelves[row+start+j] = (byte)(grade * 3 + height);
                    grade = height;
                }
            }
        }
    }
}
