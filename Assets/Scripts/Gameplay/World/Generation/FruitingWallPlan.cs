using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Unit steps along each living shelf. The first stand is
    /// the bearing. Smaller returns face different ways on the other
    /// approaches. This plan exists only while a fresh wall is built.</summary>
    internal sealed class FruitingWallPlan
    {
        const int W = Zone.Width, H = Zone.Height;
        readonly GrovelandsCompositionPlan land;
        readonly int[,] near = new int[W,H];
        readonly int[,] lane = new int[W,H];
        readonly List<(int x,int y)> hulks = new List<(int,int)>();
        internal readonly List<(int x,int y)> Shelves = new List<(int,int)>();

        public FruitingWallPlan(GrovelandsCompositionPlan plan)
        {
            land = plan;
            for (int y=0; y<H; y++)
            for (int x=0; x<W; x++)
            {
                near[x,y] = 99;
                lane[x,y] = land.IsApproach(x,y) ? 0 : 99;
            }
            // Two sweeps give distance to the nearest route, with no
            // search or random draws when later builders score a cell.
            for (int sign=1; sign>=-1; sign-=2)
            for (int y=sign==1?0:H-1; y>=0 && y<H; y+=sign)
            for (int x=sign==1?0:W-1; x>=0 && x<W; x+=sign)
            {
                if ((uint)(x-sign)<W) lane[x,y] = Math.Min(lane[x,y], lane[x-sign,y]+1);
                if ((uint)(y-sign)<H) lane[x,y] = Math.Min(lane[x,y], lane[x,y-sign]+1);
            }

            // Adjacent walls alternate between a long open crescent and
            // stepped opposing spurs. Mirroring follows the seed and site.
            bool crescent = ((plan.WorldX + plan.WorldY + plan.Seed) & 1) == 0;
            int side = plan.Roll(0,0,152) < 50 ? -1 : 1;
            int turn = plan.Roll(0,0,151) < 50 ? 1 : -1;
            int focus = W/2 + turn*(4 + plan.Roll(2,0,151)%7);
            // R, D and U are one horizontal or vertical tile per step.
            bool young = plan.Character == "young fringe";
            Grow(0, focus, side, crescent
                ? (young ? "DDDRRRRRUU" : "DDDRRDRRRRRUU")
                : (young ? "RRUURRRUUR" : "RRRUURRRUURRR"));
            Grow(1, W-focus, -side, crescent ? "RRRUURRDD" : "RRRRDDDRR");
            Grow(2, 15, -side, plan.Roll(2,0,153)<50 ? "DDRRDRRR" : "RRRDDRR");
            Grow(3, W-15, side, plan.Roll(3,0,153)<50 ? "DRRRDRR" : "DDRRRR");
            Grow(4, 18, side, "RRRDD");
            if (!young) Grow(5, W-21, -side, "DDRRR");
        }

        // Evaluate whole shapes, leaving walking room around their ends.
        // A silhouette can slide along a lane or cross it, never cover it.
        void Grow(int index,int target,int side,string turns)
        {
            var points = new (int x,int y)[turns.Length+1];
            int width=0, low=0, high=0;
            for (int i=0; i<turns.Length; i++)
            {
                var p=points[i];
                switch (turns[i])
                {
                    case 'R': p.x++; break;
                    case 'D': p.y++; break;
                    case 'U': p.y--; break;
                }
                points[i+1]=p;
                width=p.x;
                low=Math.Min(low,p.y);
                high=Math.Max(high,p.y);
            }
            int best=int.MinValue, left=0, top=0;
            bool mirror=land.Roll(index,0,154)<50;
            for (int i=0; i<points.Length; i++)
            {
                var p=points[i];
                points[i]=(mirror ? width-p.x : p.x, side>0 ? p.y-low : high-p.y);
            }
            for (int y=3; y+high-low<H-3; y++)
            for (int x=3; x+width<W-3; x++)
            {
                int offset = Math.Abs(x+width/2-target);
                int score = land.Roll(x,y,160+index)%12 - 3*offset;
                if ((2*y+high-low-H)*side < 0) score -= 16;
                if (score <= best) continue;
                int closest = 99;
                foreach (var p in points)
                {
                    int u=x+p.x,v=y+p.y;
                    if (lane[u,v]==0 || near[u,v]<4) { closest=0; break; }
                    closest=Math.Min(closest,lane[u,v]);
                }
                if (closest==0) continue;
                score -= 5*Math.Abs(closest - (index<2 ? 1 : 2));
                if (score<=best) continue;
                best=score;left=x;top=y;
            }
            if (best==int.MinValue) return;
            foreach (var p in points)
            {
                int x=left+p.x,y=top+p.y;
                Shelves.Add((x,y));
                for (int v=Math.Max(0,y-5); v<=Math.Min(H-1,y+5); v++)
                for (int u=Math.Max(0,x-5); u<=Math.Min(W-1,x+5); u++)
                    near[u,v]=Math.Min(near[u,v],Math.Abs(u-x)+Math.Abs(v-y));
            }
        }

        internal int Distance(int x,int y) => near[x,y];
        internal bool Reserved(int x,int y) => lane[x,y]==0 || near[x,y]<=1;

        internal int Preference(string name, Cell cell)
        {
            int x=cell.X, y=cell.Y, d=near[x,y];
            if (lane[x,y]==0 || d<=1 || cell.Objects.Count!=1 ||
                cell.Objects[0].BlueprintName!="Grass") return int.MinValue;
            int tie=land.Roll(x,y,184)%8;
            if (name=="HollowLog")
            {
                // Logs sit on the sheltered side. Keep an open route
                // around the tip even when the log blocks movement.
                if (d>4 || lane[x,y]<2) return int.MinValue;
                int trunks=0, open=0;
                foreach (var dir in Steps)
                {
                    var next=cell.ParentZone.GetCell(x+dir.x,y+dir.y);
                    if (!next.BlocksMovement()) open++;
                    if (StumpFaunaHabitat.Contains(next,"Tree")) trunks++;
                }
                if (open<3) return int.MinValue;
                return tie + 18*trunks - 11*d + Math.Min(6,lane[x,y]);
            }
            if (name=="WovenBasket" || name=="Sack")
                return tie - 5*Math.Abs(lane[x,y]-1) - 4*Math.Abs(d-3);
            return lane[x,y]<2 ? int.MinValue : tie - 3*Math.Abs(d-4);
        }

        static readonly (int x,int y)[] Steps = {(-1,0),(1,0),(0,-1),(0,1)};

        internal bool Habitat(string name, Cell cell)
        {
            if (name!="Mosshulk") return StumpFaunaHabitat.Allows(name,cell);
            int x=cell.X, y=cell.Y;
            if (x<3 || x>=W-3 || y<3 || y>=H-3 || lane[x,y]==0 ||
                near[x,y]<2 || near[x,y]>4 || cell.Objects.Count!=1) return false;
            if (Math.Abs(x-W/2)+Math.Abs(y-H/2)<8) return false;
            foreach (var p in hulks)
                if (Math.Abs(p.x-x)+Math.Abs(p.y-y)<10) return false;
            return true;
        }

        internal void Record(Zone zone,Entity e,int x,int y)
        {
            if (e.BlueprintName=="Mosshulk") hulks.Add((x,y));
        }
    }
}
