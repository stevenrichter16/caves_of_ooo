using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>Short-lived ground plan shared by the spring, wild growth
    /// and later arrivals. Uses the existing seep location and all four paths.</summary>
    internal sealed partial class SpringGrovePlan
    {
        readonly GrovelandsCompositionPlan land;
        readonly int cx, cy, rx, ry;
        readonly bool[,] trees = new bool[Zone.Width,Zone.Height];
        readonly bool[,] posts = new bool[Zone.Width,Zone.Height];
        readonly bool[,] seats = new bool[Zone.Width,Zone.Height];
        internal readonly List<(int x,int y)> Columns = new List<(int,int)>();
        internal readonly List<(int x,int y)> Harvest = new List<(int,int)>();
        internal readonly List<(int x,int y)> Gate = new List<(int,int)>();
        static readonly (int x,int y)[] Steps = { (0,1),(0,-1),(1,0),(-1,0) };

        internal SpringGrovePlan(GrovelandsCompositionPlan plan)
        {
            land=plan;
            cx=land.FocalX; cy=land.FocalY; rx=land.RadiusX; ry=land.RadiusY;
            // The young colony sends two banks down the watercourse.
            // Older growth turns back on itself. Interrupt both for traffic.
            bool aisle=land.Character=="young fringe";
            if (land.Site.Current) RaiseColumns();
            else
            for(int side=-1;side<=1;side+=2)
            {
                if(aisle)
                {
                    for(int i=2;i<=rx;i++)
                    {
                        if(i%4!=0) Post(side*i,-ry+(i>=rx-1 && side>0 ? 0:1));
                        if(i==3 || i==4 || i==7 || i>=rx-1)
                            Post(side*i,ry-(side<0?1:0)-(i>rx-2?1:0));
                    }
                    Post(side*(rx+1),-ry);
                    Post(side*(rx+1),ry-1);
                }
                else
                {
                    for(int row=-1;row<=1;row+=2)
                    {
                        int r=rx-(row>0 && side>0 ? 2 : 0);
                        int high=ry+(row<0 && ry==4?1:0);
                        Post(side*2,row*high);
                        Post(side*3,row*high);
                        Post(side*5,row*(high-1));
                        Post(side*(r-3),row*(high-1));
                        Post(side*(r-2),row*(high-2));
                        Post(side*(r-1),row*(high-2));
                        Post(side*r,row);
                        Post(side*r,0);
                    }
                }
            }

            // A few outer lights point back from the flanks. They stay
            // with the same curve even if a marked path cuts it short.
            if (!land.Site.Current)
            for (int side=-1;side<=1;side+=2)
            {
                int row = land.Roll(side,0,201)<50 ? -1 : 1;
                Post(side*(rx+5),row*(ry+1));
                Post(side*(rx+6),row*ry);
            }
            FindGate();
            RedPatch(2+land.Roll(0,0,202)%3);
            ChooseSeats();
            if (land.Site.Layout==GroveLayout.Overgrowth)
            {
                Tree(0,-ry-1);
                Tree(-1,-ry);
            }
            // Return the trees around the ends rather than filling the
            // center. A break in the aisle opens into a small side yard.
            for (int side=-1;side<=1;side+=2)
            for (int row=-1;row<=1;row+=2)
            {
                int reach=rx+(aisle?1:0);
                if (land.Site.Current && !WoodedShoulder(side,row)) continue;
                Tree(side*reach,row*ry);
                Tree(side*(reach-1),row*(ry+1));
                if(land.Roll(side,row,208)<55) Tree(side*(reach+1),row*(ry-1));
            }
        }

        void Tree(int dx,int dy)
        {
            int x=cx+dx,y=cy+dy;
            if(posts[x,y] || land.IsApproach(x,y) || BesidePath(x,y) || seats[x,y] ||
               Harvest.Contains((x,y)) || Gate.Contains((x,y)))return;
            foreach(var d in Steps)
                if(Harvest.Contains((x+d.x,y+d.y)) || seats[x+d.x,y+d.y])return;
            trees[x,y]=true;
        }

        void Post(int dx,int dy)
        {
            int x=cx+dx,y=cy+dy;
            if(land.IsApproach(x,y) || posts[x,y])return;
            posts[x,y]=true;
            Columns.Add((x,y));
        }

        bool BesidePath(int x,int y)
        {
            foreach(var d in Steps)
                if(land.IsApproach(x+d.x,y+d.y))return true;
            return false;
        }

        // Approach the sign from the east road, even when the road
        // crosses the curve above or below the water.
        void FindGate()
        {
            for(int i=0;i<=ry+3;i++)
            for(int side=1;side>=-1;side-=2)
            for(int dx=rx+1;dx<=rx+4;dx++)
            {
                if(i==0 && side<0)continue;
                int x=cx+dx,y=cy+i*side;
                if(!land.IsApproach(x,y) && BesidePath(x,y))
                    Gate.Add((x,y));
            }
        }

        // A fork can leave a sliver of grass between its arms. Check that
        // a three-by-three shoulder could carry the crop and a pair of
        // landings plus the low road behind them.
        bool HasShoulder(int x,int y)
        {
            for(int u=x-2;u<=x;u++)
            for(int v=y-2;v<=y;v++)
            {
                bool free=true;
                for(int i=u;i<=u+2 && free;i++)
                for(int j=v-1;j<=v+2;j++)
                    if(land.IsApproach(i,j) || posts[i,j]) { free=false; break; }
                if(free) return true;
            }
            return false;
        }

        void RedPatch(int count)
        {
            // Score a whole patch, with an open shoulder to stand on.
            int best=int.MinValue;
            int margin=land.Site.Current ? 3 : 0;
            for(int x=Math.Max(4,cx-rx-5-margin);x<=cx-rx-2;x++)
            for(int y=Math.Max(3,cy-ry-margin);y<=Math.Min(Zone.Height-4,cy+ry+margin);y++)
            {
                if(land.IsApproach(x,y) || posts[x,y])continue;
                int score=land.Roll(x,y,203)%8 + (BesidePath(x,y)?10:0) - Math.Abs(y-cy);
                if(x<cx-rx-5 || Math.Abs(y-cy)>ry) score-=32;
                if(land.Site.Current && !HasShoulder(x,y)) score-=64;
                if(score<=best)continue;
                var patch=new List<(int,int)>(4){(x,y)};
                for(int i=0;i<Steps.Length && patch.Count<count;i++)
                {
                    var d=Steps[(i+land.Roll(x,y,204))%Steps.Length];
                    int u=x+d.x,v=y+d.y;
                    if(!posts[u,v] && !land.IsApproach(u,v))patch.Add((u,v));
                }
                if(patch.Count!=count)continue;
                best=score;
                Harvest.Clear();
                Harvest.AddRange(patch);
            }
        }

        // Keep dry seats by the opening. Only a normal population roll
        // can place a resident. Do not add a resident to an empty grove.
        void ChooseSeats()
        {
            for(int i=0;i<4;i++)
            {
                int best=int.MinValue, bx=0, by=0;
                for(int x=cx-7;x<=cx+7;x++)
                for(int y=cy-4;y<=cy+4;y++)
                {
                    if(land.IsApproach(x,y) || !BesidePath(x,y) ||
                       Math.Abs(x-cx)+Math.Abs(y-cy)<3)continue;
                    if(posts[x,y])continue;
                    bool clear=true, nearPost=false;
                    for(int dx=-1;dx<=1;dx++)
                    for(int dy=-1;dy<=1;dy++)
                    {
                        if(seats[x+dx,y+dy])clear=false;
                        if(posts[x+dx,y+dy])nearPost=true;
                    }
                    if(!clear)continue;
                    int score=land.Roll(x,y,205)%4 - Math.Abs(cx-x) - 2*Math.Abs(cy+3-y) - (nearPost?30:0);
                    if(score>best){best=score; bx=x; by=y;}
                }
                if(best==int.MinValue)break;
                seats[bx,by]=true;
            }
        }

        internal bool Clearing(int x,int y) => Math.Abs(x-cx)<=rx+2 && Math.Abs(y-cy)<=ry+1;

        internal bool ReserveTerrain(int x,int y)
        {
            if(Clearing(x,y) || posts[x,y])return true;
            // When a crossing pushes the patch beyond the old shoulder,
            // take its clear ground with it. Otherwise canopy placement
            // can claim an outer plant before the fruit has been sown.
            if(land.Site.Current && Harvest.Count>0 && Math.Abs(x-Harvest[0].x)<=3 &&
                Math.Abs(y-Harvest[0].y)<=3) return true;
            if(Math.Abs(y-cy)>ry+4)return false;
            return (x>=cx-rx-7 && x<cx-rx && Math.Abs(y-cy)<=ry+2)
                || (x>cx+rx && x<=cx+rx+5 && Math.Abs(y-cy)<=ry+3);
        }

        internal bool TreeAt(int x,int y) => trees[x,y];

        internal bool Fringe(int x,int y)
        {
            int dx=Math.Abs(x-cx),dy=Math.Abs(y-cy);
            // Separate clumps outside the two arcs. The gaps between them
            // continue the clear lanes and leave an outer route.
            return dx<=rx+4 && dy>=ry+2 && dy<=ry+4 &&
                Math.Abs(dx-(dy==ry+2 ? rx-2:rx-4))<=4;
        }

        internal bool Protect(int x,int y)
        {
            if (seats[x,y]) return false;
            if (land.IsApproach(x,y) || Clearing(x,y) || posts[x,y]) return true;
            // Leave a picking spot and a stair runout. A trapper's wall
            // two cells behind the crop would hide the rear landing.
            if (land.Site.Current)
                foreach (var tuft in Harvest)
                    if (Math.Abs(x-tuft.x)+Math.Abs(y-tuft.y)<=1 ||
                        x==tuft.x && y==tuft.y-2) return true;
            return false;
        }

        internal bool Habitat(string name,Cell cell)
        {
            int x=cell.X,y=cell.Y;
            if(name=="ChoirTendril")return seats[x,y] && cell.Objects.Count==1;
            return !Clearing(x,y) && StumpFaunaHabitat.Allows(name,cell);
        }

        internal int Preference(string name,Cell cell)
        {
            int x=cell.X,y=cell.Y;
            if(Clearing(x,y) || cell.Objects.Count!=1 || land.IsApproach(x,y))return int.MinValue;
            int tie=land.Roll(x,y,206)%6;
            if((name=="WovenBasket" || name=="Sack") && Harvest.Count>0)
            {
                var patch=Harvest[0];
                int d=Math.Abs(x-patch.x)+Math.Abs(y-patch.y);
                return d<2 ? int.MinValue : tie-3*Math.Abs(d-3);
            }
            if(name=="HollowLog")return tie-2*Math.Abs(Math.Abs(x-cx)-rx-9)-Math.Abs(y-cy);
            return ReserveTerrain(x,y)?int.MinValue:tie;
        }
    }
}
