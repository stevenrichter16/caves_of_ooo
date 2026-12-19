using System;

namespace CavesOfOoo.Core
{
    public sealed partial class SoddenCompositionPlan
    {
        internal UpperLevelLayout PeatRim { get; private set; }
        internal (int x,int y) DryingPlace { get; private set; }

        // Two cuts into the higher, drier north bank. On the long rim the
        // steps follow the cut. On a return cut they face into the recess.
        private void ComposeBogFace()
        {
            bool longCut = (Hash(worldX,worldY,241)&1)!=0;
            int shift = Hash(worldX,worldY,241)%12-6;
            int stair = 40+shift;
            int reach = 14+Hash(worldX,worldY,257)%8;
            int left = stair-(longCut ? reach : 8), right = stair+(longCut ? 6 : reach);
            int elbow=7+Hash(worldX,worldY,253)%4;
            var plan = new UpperLevelLayout();
            for (int x=left;x<=right;x++)
            {
                int k=x-stair, end=Math.Min(x-left,right-x);
                int rim = longCut ? (k < -elbow ? 8 : 9)
                    : (k < -3 ? 9 : k <= 3 ? 7 : k <= elbow || x<=46 ? 9 : 11);
                int back = longCut ? (k < -elbow-5 ? 5 : k < -elbow ? 4 : k<0 ? 3 : 4)
                    : (k >= elbow ? 5 : k>2 ? 4 : 3);
                if (longCut && k < -elbow-2 && k > -reach+3) rim++;
                if (!longCut && end>=3 && k>=elbow+4) back++;
                if (end<2) { rim--; back++; }
                for (int y=back;y<=rim;y++)
                {
                    if (!plan.TryAddSurface(x,y,UpperSupport.Solid)) return;
                    approach[x,y]=true;
                }
            }
            int front=longCut ? 9 : 7;
            int side=longCut ? left : right;
            int flank=longCut ? 6 : 8;
            int sign=longCut ? -1 : 1;
            if (!plan.TryAddStair(stair,front+1,stair,front) ||
                !plan.TryAddStair(side+sign,flank,side,flank)) return;
            PeatRim=plan;
            DryingPlace=longCut ? (stair-5,7) : (stair+5,6);

            // The entire working lane, the two ends and their dry bypass
            // are reservations, never a painted trail across the marsh.
            for (int x=0;x<Zone.Width;x++)
            for (int y=0;y<Zone.Height;y++)
            {
                if (x<2 || y<2 || x>77 || y>22 ||
                    (x>=left-3 && x<=right+3 && y>=2 && y<=12)
                    || (y>=11 && y<=13) || IsIsland(x,y) ||
                    !longCut && Math.Abs(x-40)<=1 && y>=12) approach[x,y]=true;
            }

            // Low working ends are actual cuttable peat. Leave room on the
            // inside for a worker and on the outside for an exposed find.
            for (int x=5;x<=74;x++)
            {
                bool west=x<left-3;
                if (!west && x<=right+3) continue;
                int lip=west ? (longCut ? 7 : 9) : (longCut ? 9 : 8);
                int distance=west ? left-3-x : x-right-3;
                if (distance>9) lip--;
                if (distance>17) lip--;
                int deep=distance<=2 ? 1 : 2+Hash(x/6,worldY,262)%2;
                for(int y=lip-deep+1;y<=lip;y++)
                    if (!approach[x,y]) objects[x,y]="PeatBank";
                if (distance%7==2) approach[x,lip+1]=true;
            }

            // One wide reach against the long face, or two unequal arms
            // around a tongue of land below the recessed stair.
            for (int x=2;x<=77;x++)
            for (int y=2;y<=22;y++)
            {
                if (approach[x,y] || objects[x,y]!=null) continue;
                double dx=x-shift*.6, dy=y-18.2-Math.Sin(x*.16+phase);
                double Pool(double cx,double rx,double ry)
                    => (dx-cx)*(dx-cx)/(rx*rx)+dy*dy/(ry*ry);
                double d=longCut ? Pool(36,31,4.15) :
                    Math.Min(Pool(19,15,3.6),Pool(60,14,4.8));
                if (d < 1+.09*Math.Sin(.6*x+y+phase))
                {
                    wet[x,y]=true;
                    objects[x,y]="MirePool";
                }
                else if (d<1.55 && Roll(x/2,y,271)<38 || y<=5 && Roll(x/3,y,273)<22)
                    objects[x,y]="Reeds";
            }
        }
    }
}
