using System;

namespace CavesOfOoo.Core
{
    public sealed partial class SoddenCompositionPlan
    {
        // The crossing is unmarked high ground. Hold it out of later placement
        // before the native pool, waysite and population builders get a turn.
        private void ComposeOpenMire()
        {
            bool fork=Math.Abs(WestY+EastY-24)>=6;
            int side=fork ? (WestY+EastY<24 ? -1 : 1) : (mirrored ? -1 : 1);
            int left=15+Hash(worldX,worldY,101)%8, right=57+Hash(worldX,worldY,103)%8;
            int west, east;
            if (fork)
            {
                // Both gates favor one shore. Split at the two capes, with a
                // broad outer bank on the near side and one exposed inside arm.
                int rim=12+side*9;
                west=FocalY-side*2;
                east=FocalY+side;
                Route(0,WestY,9,WestY);
                Route(9,WestY,left,rim);
                Route(left,rim,right,rim);
                Route(right,rim,70,EastY);
                Route(70,EastY,79,EastY);
                Route(9,WestY,left,west);
                Route(70,EastY,right,east);
            }
            else
            {
                // A chain of unequal grassy rises, with dry necks between.
                west=9+Hash(worldX,worldY,107)%7;
                east=24-west;
                Route(0,WestY,left,west);
                Route(right,east,79,EastY);
                Rise(left,west,5,3);
                Rise(right,east,6,2);
            }
            Route(left,west,FocalX,FocalY);
            Route(right,east,FocalX,FocalY);
            Route(40,12,FocalX,FocalY);
            Rise(FocalX,FocalY,7,3);
            JoinShore(NorthX,-1);
            JoinShore(SouthX,1);

            void JoinShore(int x,int sign)
            {
                int edge=12+12*sign;
                if (fork && sign==side)
                {
                    Route(x,edge,Math.Clamp(x,left,right),12+sign*9);
                    return;
                }
                // Approach from beside the raised face, never through it.
                bool middle=sign!=side && x>=30 && x<=50;
                bool before=x<FocalX;
                Route(x,edge,middle ? FocalX : before ? left : right,
                    middle ? FocalY : before ? west : east);
            }

            // The peat cutters left a short vertical face, a sheltered apron
            // on the dry side and a different length of exposed bank each time.
            int cut=FocalY+side*3;
            int start=FocalX-2-Hash(worldX,worldY,109)%3;
            int end=FocalX+2+Hash(worldX,worldY,113)%3;
            // A displaced arrival pad can extend past the lip of the rise.
            for (int x=start; x<=end; x++)
                if (approach[x,cut]) { cut+=side; break; }
            for (int x=start; x<=end; x++)
            {
                objects[x,cut]="PeatBank";
                for (int y=FocalY; y!=cut; y+=side) approach[x,y]=true;
            }

            // Leave unreserved grass off the crossing for the later work
            // sites. A tilted shoulder widens each landing on a different side.
            bool Landing(int x,int y)
            {
                if (Lobe(x-FocalX+3,y-FocalY+side,9,4)) return true;
                if (fork)
                    return Lobe(x-left-2,y-west+side,7,3) || Lobe(x-right-3,y-east-side,6,3);
                return Lobe(x-left-1,y-west-2,6,4) || Lobe(x-right+1,y-east+2,8,4);
            }

            // One floodplain with independently scalloped shores. Keep only
            // 2x2 patches of water, so a diagonal pinch cannot leave a trickle
            // one tile wide between two reserved approaches.
            double level=Condition=="high water" ? 1 : Condition=="receding water" ? -1 : 0;
            int center=38+Hash(worldX,worldY,127)%5;
            for (int x=2; x<Zone.Width-2; x++)
            {
                double u=(x-center)/35.0;
                if (Math.Abs(u)>=1) continue;
                double reach=(9.6+level)*Math.Sqrt(1-u*u*u*u);
                double top=12-reach+1.3*Math.Sin(x*.21+phase)+.65*Math.Cos(x*.41);
                double bottom=12+reach+1.1*Math.Cos(x*.24+phase)+.8*Math.Sin(x*.4);
                if (fork && side<0) top=Math.Max(top,5.5+1.4*Math.Cos(x*.16+phase));
                if (fork && side>0) bottom=Math.Min(bottom,18.5+1.4*Math.Cos(x*.16+phase));
                for (int y=2; y<Zone.Height-2; y++)
                {
                    if (y<top || y>bottom || approach[x,y] || objects[x,y]!=null || Landing(x,y)) continue;
                    wet[x,y]=true;
                    if (wet[x-1,y] && wet[x,y-1] && wet[x-1,y-1])
                        objects[x,y]=objects[x-1,y]=objects[x,y-1]=objects[x-1,y-1]="MirePool";
                }
            }
            for (int y=2; y<Zone.Height-2; y++)
            for (int x=2; x<Zone.Width-2; x++)
                wet[x,y]=objects[x,y]=="MirePool";

            // Group stems in the slack water margins. Don't shade the crossing
            // or layer vegetation over a real mire source.
            int stems=0;
            PlantReeds(22,76);
            if (stems<12) PlantReeds(100,12);

            void PlantReeds(int chance,int target)
            {
                for (int y=2; y<Zone.Height-2; y++)
                for (int x=2; x<Zone.Width-2; x++)
                {
                    if (stems>=target) return;
                    if (!Shore(x,y) || Roll(x,y,131)>=chance) continue;
                    int dx=Shore(x+1,y) ? 1 : 0, dy=1-dx;
                    if (!Shore(x+dx,y+dy)) continue;
                    int size=2+Roll(x,y,137)%4;
                    for (int i=0; i<size && Shore(x+i*dx,y+i*dy); i++)
                    {
                        objects[x+i*dx,y+i*dy]="Reeds";
                        stems++;
                    }
                }
            }

            bool Shore(int x,int y) => x>=2 && x<=77 && y>=2 && y<=22
                && !approach[x,y] && objects[x,y]==null
                && (wet[x-1,y] || wet[x+1,y] || wet[x,y-1] || wet[x,y+1]);
        }

        private static bool Lobe(int dx,int dy,int width,int height)
        {
            double u=dx/(double)width, v=dy/(double)height;
            return u*u+v*v<1;
        }

        private void Rise(int cx,int cy,int width,int height)
        {
            for (int y=cy-height; y<=cy+height; y++)
            for (int x=cx-width; x<=cx+width; x++)
                if (Lobe(x-cx,y-cy,width,height)) approach[x,y]=true;
        }
    }
}
