using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // A single fold, unraveling across three original portions of a row.
        // This records a material only. Nothing appears without a visible bed.
        (int x, int y)? seam;

        void ShapeField(GrovelandsCompositionPlan p)
        {
            if (p.Formation != Formation.CompostingField) return;
            bool worked = p.Site.Layout is GroveLayout.Corridor or GroveLayout.Procession
                or GroveLayout.Threshold;
            Clearing = new Vector4(p.FocalX * W + W/2, p.FocalY * H + H/2, 4, worked ? 1 : 2);
            var rows = p.Field.Rows;
            seam = null;
            int best = int.MaxValue;
            foreach (var (x, y) in rows)
            {
                if (!p.GetBed(0).Contains(x, y)) continue;
                int score = Abs(x - p.FocalX + 13) + Abs(y - p.FocalY + 3) * 4;
                if (score >= best || !rows.Contains((x-1, y)) || !rows.Contains((x+1, y))) continue;
                seam = (x, y);
                best = score;
            }
        }

        internal int Tilth(int x, int y, int stage, int old)
        {
            if (seam is { } strip && strip.y == y && Abs(x - strip.x) <= 1)
                return 9 + x - strip.x;
            if (Clearing.w == 2 && stage >= 0 && (stage != 0 || seam?.y != y))
            {
                if (stage == 2 || (x+2*y)%7 < 3) return old == 7 ? 7 : 11;
                if (stage == 1) return old is 3 or 6 ? 6 : 5;
            }
            return old;
        }
    }
}
