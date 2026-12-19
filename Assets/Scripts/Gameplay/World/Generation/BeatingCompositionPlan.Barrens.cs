using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public sealed partial class BeatingCompositionPlan
    {
        // Local columns run with the wind. The long hook cradles a pocket of
        // fuel. On split spurs, the shelter is at the end of each rock line.
        internal sealed class Spur
        {
            internal int Start, Row, Wind, Length;
            internal bool Hook, Blade;
            internal int X(int i) => Start+i*Wind;
            internal int Cut => Blade ? Length/2 : Length-3;
            internal int Spine(int i) => Row + (Hook
                ? (i<2 || i>=Length-3 ? 1 : i>=4 && i<Length-5 ? -1 : 0)
                : Blade ? (i<3 ? 1 : i>=Length-4 ? -1 : 0) : (i>=Length*2/3 ? -1 : 0));
            internal int Back(int i) => Spine(i)-(i>0 && i<Length-1 && (!Blade || i<Length-3) ? 1 : 0);
            internal int Front(int i) => Spine(i)+(i>1 && i<Length-1 && (!Blade || i>Length/2-2) ? 1 : 0);
        }

        internal List<Spur> Spurs { get; private set; }
        HashSet<(int,int)> scoured;
        internal bool WindGap(int x,int y) => scoured!=null && scoured.Contains((x,y));

        void PlaceWindShelves()
        {
            Spurs=new List<Spur>(2);
            scoured=new HashSet<(int,int)>();
            bool split=Hash(worldX,worldY,271)%5<2;
            int size=Hash(worldX,worldY,295)%3;
            // Try the inner outcrops first. Never pinch a gate or the dry
            // crossing. If the split cannot fit, leave the second flank low.
            int first=Hash(worldX,worldY,291)%2==0 ? 5 : 18;
            Find(first,split ? 12+size : 12+size,!split);
            if(split || Spurs.Count==0) Find(23-first,split ? 9+size : 12+size,!split);

            void Find(int row,int length,bool hook)
            {
                var trial=new Spur{Wind=wind,Length=length,Hook=hook,Blade=!hook && row==first};
                int target=Spurs.Count==0 ? (row==5 ? 46 : 32) : Spurs[0].X(Spurs[0].Length/2)+wind*4;
                int best=int.MaxValue,bx=0,by=0;
                for(int y=row-1;y<=row+2;y++)
                for(int center=13;center<=66;center++)
                {
                    int cost=Math.Abs(center-target)*3+Math.Abs(row-y)*7;
                    if(cost>=best) continue;
                    trial.Row=y;
                    trial.Start=center-wind*(length/2);
                    bool fits=true;
                    for(int i=-2;i<=length+2 && fits;i++)
                    {
                        int k=Math.Max(0,Math.Min(i,length-1)),x=trial.X(i);
                        for(int j=trial.Back(k)-1;j<=trial.Front(k)+2;j++)
                            if(x<2 || x>77 || j<2 || j>22 || IsApproach(x,j))
                            { fits=false;break; }
                    }
                    if(!fits) continue;
                    bx=trial.Start;by=y;best=cost;
                }
                if(best==int.MaxValue) return;
                trial.Row=by;trial.Start=bx;
                Spurs.Add(trial);
                for(int i=-3;i<=length+3;i++)
                {
                    int k=Math.Max(0,Math.Min(i,length-1));
                    int x=trial.X(i);
                    for(int y=trial.Back(k)-1;y<=trial.Front(k)+3;y++)
                    {
                        if(x<2 || x>77 || y<2 || y>22 || IsApproach(x,y)) continue;
                        scoured.Add((x,y));
                        int d=y-trial.Spine(k);
                        bool pocket=hook && i>=length/3 && i<=length-5 && d>=2 && d<=3;
                        bool lee=i>=length && i<length+3 && Math.Abs(d)<=1;
                        // Preserve two clear cells below the main cut and
                        // the bare run out to windward. No track is painted.
                        bool tuft=trial.Blade && i>=length-3 && d==2;
                        objects[x,y]=(pocket || lee || tuft) && (d==0 || d==2 && i!=length-5 || Roll(x,y,379)<62)
                            ? "DryBrush" : null;
                    }
                }
            }
        }
    }
}
