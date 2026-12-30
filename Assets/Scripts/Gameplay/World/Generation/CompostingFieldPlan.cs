using System;
using System.Collections.Generic;
using Bed = CavesOfOoo.Core.GrovelandsCompositionPlan.Bed;

namespace CavesOfOoo.Core
{
    /// <summary>Only the first build uses this plan. The rows, trees and finds
    /// are ordinary objects. Nothing projects a vanished bed back into a save.</summary>
    internal sealed class CompostingFieldPlan
    {
        readonly GrovelandsCompositionPlan land;
        readonly int cx, cy;
        readonly bool square;
        readonly bool[,] planted = new bool[Zone.Width,Zone.Height];
        readonly string[,] margin = new string[Zone.Width,Zone.Height];
        readonly List<(int x,int y)> heads = new List<(int,int)>();
        internal readonly List<(int x,int y)> Rows = new List<(int,int)>();
        internal readonly List<(int x,int y)> Breaks = new List<(int,int)>();

        // Retain an older plot on the far side of the clearing. The working
        // plots either face across a passage or stop short of an open square.
        internal static bool HasYard(GrovelandsCompositionPlan p) => p.Roll(2,1,323) >= 50;

        internal static Bed[] Beds(GrovelandsCompositionPlan p)
        {
            int x = p.FocalX, y = Math.Max(10, Math.Min(14,p.FocalY));
            bool yard = HasYard(p);
            int gap = yard ? 8 : 3;
            int left = (yard ? 12 : 13) + p.Roll(1,2,324)%3;
            int right = (yard ? 11 : 12) + p.Roll(3,1,325)%4;
            bool west = x >= Zone.Width/2;
            int edge = west ? 5 : Zone.Width-19;
            // Try both corners on the long side. An oblique exit can
            // otherwise cut straight through the entire abandoned plot.
            int loss(int top)
            {
                int count = 0;
                for (int i=edge;i<edge+14;i++)
                    if (p.IsApproach(i,top) || p.IsApproach(i,top+3)) count++;
                return count;
            }
            int oldY = west ? 16 : 4;
            if (loss(oldY)>loss(20-oldY)) oldY=20-oldY;
            return new[]
            {
                new Bed(x-gap-left+1, y-(yard?6:5), left, yard?10:11, 0),
                new Bed(x+gap, y-(yard?3:5), right, yard?10:11, 1),
                new Bed(edge, oldY, 14, 5, 2)
            };
        }

        internal CompostingFieldPlan(GrovelandsCompositionPlan p)
        {
            land = p;
            cx = land.FocalX;
            cy = Math.Max(10,Math.Min(14,land.FocalY));
            square = land.GetBed(1).X-cx == 8;
            for (int i=0;i<land.BedCount;i++) Sow(land.GetBed(i));
            // Gaps behind the windbreak let a traveler circle a pursuer.
            // No random obstruction on an edge or any cross-zone approach.
            for (int side=0;side<2;side++)
            {
                var b = land.GetBed(side);
                for (int k=0;k<12;k++)
                {
                    if (k==4 || k==5 || k==9) continue;
                    int x = square ? b.X+1+k : side==0 ? b.X-3 : b.X+b.Width+2;
                    int y = square ? (side==0 ? b.Y-2 : b.Y+b.Height+1) : b.Y+k;
                    Edge(x,y,k%3==0 || k==8);
                    if(k%3==0) Edge(x+(square ? 0 : side==0?-1:1),y+(square ? side==0?-1:1:0),false);
                }
            }
            var old = land.GetBed(2);
            for (int k=0;k<6;k++)
                Edge(old.X+old.Width-1-k,old.Y+((k+1)%3),k%4==0);
            if (land.Site.Layout == GroveLayout.Threshold)
            {
                // A broken screen across the end of one working plot.
                // Follow the aisle with a shorter, offset row of saplings.
                int side=land.LongSide;
                var plot=land.GetBed(side<0 ? 0 : 1);
                int x=(side<0 ? plot.X : plot.X+plot.Width-1)+side*2;
                for (int i=0;i<7;i++)
                {
                    Edge(x,cy-3-i,i%3==0);
                    if (i<5) Edge(x-side*3,cy+3+i,i%3==0);
                    if (i>=2) Edge(x+side*(i-1),cy-5,i==4);
                }
            }
        }

        void Edge(int x,int y,bool tree)
        {
            if (x<2 || y<2 || x>=Zone.Width-2 || y>=Zone.Height-2 ||
                Protect(x,y) || PackingHead(x,y)) return;
            margin[x,y] = tree ? "Tree" : "Bush";
        }

        // The loading end needs two clear steps behind the first plant.
        // Leave a notch in the windbreak for an actual basket to occupy.
        bool PackingHead(int x,int y)
        {
            if (!land.Site.Current) return false;
            foreach (var end in heads)
                if (Math.Abs(end.x-x)<=1 && y<end.y && y>=end.y-2) return true;
            return false;
        }

        void Sow(Bed bed)
        {
            for (int y=bed.Y;y<bed.Y+bed.Height;y+=3)
            {
                // In the cross layout the southern courses step back one
                // tile, enough for a clear east-west passage between them.
                int row = !square && bed.Stage!=2 && y>=cy ? y+1 : y;
                if (row==cy) continue;
                int start = bed.X + land.Roll(bed.X,row,326) % (bed.Stage+2);
                int end = bed.X+bed.Width-1 - land.Roll(bed.X,row,327) % (bed.Stage+2);
                int cut = bed.Stage==2 ? (square?1:3) : 0;
                end -= cut;
                // Split on a real approach, never leave stray one-cell scraps.
                int run = start;
                for(int x=start;x<=end+1;x++)
                {
                    if(x<=end && !land.IsApproach(x,row)) continue;
                    if(x-run>=3)
                    {
                        for(int i=run;i<x;i++)
                        {
                            planted[i,row] = true;
                            Rows.Add((i,row));
                        }
                        if (bed.Stage==2) Breaks.Add((x,row));
                        else heads.Add((bed.Stage==0 ? x-1 : run,row));
                    }
                    run = x+1;
                }
            }
        }

        internal bool Quiet(int x,int y) => Math.Abs(x-cx) <= (square?7:1) && Math.Abs(y-cy)<=5
            || !square && Math.Abs(y-cy)<=1 && Math.Abs(x-cx)<=18;
        internal (int x,int y)? PropSite(string name,int attempt)
        {
            if (name!="FallenBeam" || attempt>=Breaks.Count*2) return null;
            var site=Breaks[attempt/2];
            return (site.x + attempt%2,site.y);
        }

        internal string Margin(int x,int y) => margin[x,y];
        internal bool Reserve(int x,int y) => Quiet(x,y) || PackingHead(x,y) ||
            Math.Abs(y-cy)<=7 && Math.Abs(x-cx)<=(square?23:19);
        internal bool Protect(int x,int y) => planted[x,y] || land.IsApproach(x,y) || Quiet(x,y) || Delivery(x,y);

        // A narrow working lane needs one complete course for the harvest.
        // The open square can take a packing bed here, unless its opposite
        // side is already occupied by the repair allotment.
        bool Delivery(int x,int y)
        {
            if(!land.Site.Current || square && land.ZoneID!=RepairCultivationSite.ZoneID) return false;
            var row=land.GetBed(0);
            return x>=row.X-2 && x<=row.X+row.Width+1 && Math.Abs(y-row.Y)<=1;
        }

        internal bool Habitat(string name,Cell c) =>
            !Protect(c.X,c.Y) && StumpFaunaHabitat.Allows(name,c);

        internal int Preference(string name,Cell cell)
        {
            int x=cell.X, y=cell.Y;
            if (Protect(x,y) || cell.Objects.Count!=1) return int.MinValue;
            int tie=land.Roll(x,y,328)%5;
            if (name=="WovenBasket" || name=="Sack" || name=="HollowLog")
            {
                int best=100;
                var points = name=="HollowLog" ? Breaks : heads;
                foreach (var point in points)
                {
                    if (name=="WovenBasket" && land.Site.Current && point.y==y+1 &&
                        point.x==x && y>=3 && point.y<Zone.Height-4 &&
                        PackingRun(x,point.y) && !land.IsApproach(x,y-1))
                        return tie+24;
                    best=Math.Min(best,Math.Abs(point.x-x)+Math.Abs(point.y-y));
                }
                return tie-6*Math.Abs(2-best);
            }
            return Reserve(x,y) ? int.MinValue : tie;
        }

        bool PackingRun(int x,int y)
        {
            int direction=x<cx ? -1 : 1;
            for(int i=1;i<=4;i++)
            {
                int column=x+i*direction;
                if((uint)column>=Zone.Width || !planted[column,y]) return false;
            }
            return true;
        }
    }
}
