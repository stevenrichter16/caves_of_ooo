using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // A generation-only plan for the three arms of an old watercourse.
    // Plans have no entity references. Composed fens only. Cached zones,
    // including earlier braids, always use their own terrain and occupants.
    internal sealed class TendrilFenPlan
    {
        const int W=Zone.Width, H=Zone.Height;
        readonly GrovelandsCompositionPlan land;
        readonly bool[,] water=new bool[W,H], path=new bool[W,H], growth=new bool[W,H];
        readonly int[,] distance=new int[W,H];
        bool[,] campTrails;
        readonly List<(int x,int y)> shores=new List<(int,int)>();
        internal readonly List<(int x,int y)> Shelves=new List<(int,int)>();
        internal readonly List<(int x,int y)> Harvest=new List<(int,int)>();
        internal readonly List<(int x,int y)> Seats=new List<(int,int)>();
        static readonly (int x,int y)[] Directions={(0,-1),(1,0),(0,1),(-1,0)};

        internal TendrilFenPlan(GrovelandsCompositionPlan plan)
        {
            land=plan;
            // Keep the far branches on one side where possible. The middle
            // branch faces the opposite way, drawing the eye across the track.
            int side=Roll(0,71)<60 ? 1 : -1;
            int spread=Roll(0,71)/10-4;
            Basin(0,19,side,112+spread*3);
            Basin(1,60,side,78-spread);
            Basin(2,30,-side,82+spread*2);
            MeasureBanks();
            foreach(var seat in shores)
            {
                if (!Land(seat.x,seat.y)) continue;
                Seats.Add(seat);
            }
            // The world has one to three speakers. Leave the last bank for
            // the vent beds even in years when it has no resident.
            int wanted=Roll(0,75) < 20 ? 1 : Roll(0,75)<80 ? 2 : 3;
            if (Seats.Count>wanted) Seats.RemoveRange(wanted,Seats.Count-wanted);
            // Reserve each return before shelves grow, but let two plants
            // share one trail. A dry island encircled by water is not a bank.
            var trails=land.Site.Current ? new bool[W,H] : null;
            foreach(var shore in shores) Forage(shore,trails);
            if (trails!=null)
                for(int y=0;y<H;y++)for(int x=0;x<W;x++) path[x,y]|=trails[x,y];
            Stands();
        }

        int Roll(int i,int salt) => land.Roll(i,0,salt);
        static bool Inside(int x,int y) => x>=2 && y>=2 && x<W-2 && y<H-2;
        internal bool Wet(int x,int y) => water[x,y];
        internal bool Protect(int x,int y) => path[x,y] || Wet(x,y) || land.IsApproach(x,y);
        internal bool Reserved(int x,int y) => path[x,y] || growth[x,y] || distance[x,y]<=1;
        internal int Distance(int x,int y) => distance[x,y];
        bool Vacant(int x,int y) => Inside(x,y) && !growth[x,y] && !Protect(x,y);

        // Grow an orthogonally connected pool from a wet lip. A two-cell
        // tongue of dry ground reaches into it. Rank both forks together,
        // leaving a low island where they separate. Never wet a through road.
        void Basin(int i,int targetX,int side,int area)
        {
            int preferredX=targetX+Roll(i,72)/15-3;
            // A diagonal exit can cut off an apparent lip. Label the dry
            // components first, excluding a one-cell gap around prior pools.
            // Never start in a pocket that cannot hold the basin.
            bool Free(int x,int y) => Vacant(x,y) && !water[x-1,y] && !water[x+1,y]
                && !water[x,y-1] && !water[x,y+1];
            var capacity=new int[W,H];
            var component=new List<(int x,int y)>();
            for(int ax=2;ax<W-2;ax++)for(int ay=2;ay<H-2;ay++)
            {
                if(capacity[ax,ay]!=0 || !Free(ax,ay))continue;
                component.Clear();
                component.Add((ax,ay)); capacity[ax,ay]=-1;
                for(int k=0;k<component.Count;k++)
                {
                    var p=component[k];
                    foreach(var d in Directions)
                    {
                        int u=p.x+d.x,v=p.y+d.y;
                        if(capacity[u,v]!=0 || !Free(u,v))continue;
                        component.Add((u,v));capacity[u,v]=-1;
                    }
                }
                foreach(var p in component)capacity[p.x,p.y]=component.Count;
            }
            int best=int.MinValue,cx=0,cy=0,dir=side;
            for(int facing=0;facing<2;facing++)
            for(int x=6;x<W-6;x++)
            for(int depth=7;depth<=9;depth++)
            {
                int shift=x-preferredX,dy=facing==0?side:-side;
                int y=dy==1?depth:H-1-depth;
                if(capacity[x,y]<48 || capacity[x,y-dy]==0 || water[x,y+dy] || water[x,y+2*dy])continue;
                if(228-6*Math.Abs(shift)-facing*42<=best)continue;
                int score=0;
                for(int u=x-9;u<=x+9;u++)
                for(int v=-4;v<=1;v++)
                    if(Inside(u,y+v*dy) && capacity[u,y+v*dy]>0) score++;
                score=score*2-6*Math.Abs(shift)-facing*42-6*Math.Abs(depth-8)+Math.Min(0,capacity[x,y]-area);
                if(score<=best)continue;
                // Cutting a landing through a thin neck can halve a pool.
                // Count the cells still available on the water side.
                component.Clear();component.Add((x,y));
                capacity[x,y]*=-1;
                for(int k=0;k<component.Count && component.Count<area;k++)
                {
                    var p=component[k];
                    foreach(var d in Directions)
                    {
                        int u=p.x+d.x,v=p.y+d.y;
                        if(capacity[u,v]<=0 || (Math.Abs(u-x)<=1 && (v-y)*dy is >=1 and <=3))continue;
                        capacity[u,v]*=-1;
                        component.Add((u,v));
                    }
                }
                foreach(var p in component)capacity[p.x,p.y]*=-1;
                score-=Math.Max(0,area-component.Count)*4;
                if(score<=best || component.Count<32)continue;
                best=score;cx=x;cy=y;dir=dy;
            }
            if(best==int.MinValue) return;
            int bend=Roll(i,73)<50 ? -1 : 1;
            var frontier=new List<(int x,int y,int rank)>();
            var queued=new bool[W,H];
            for(int dx=-1;dx<=1;dx++)
            for(int dy=1;dy<=3;dy++)path[cx+dx,cy+dy*dir]=true;

            void Offer(int x,int y)
            {
                if(capacity[x,y]==0||queued[x,y]||path[x,y])return;
                queued[x,y]=true;
                int u=(x-cx)*bend, v=(y-cy)*dir;
                // The western fork folds back around the landing. The far
                // bank opens out into a long tail. The third is a broken bow.
                int fork=i==0 && u>0 ? Math.Min(5,u) : 0;
                int slope=i switch
                {
                    0 => Math.Clamp((1-u)/3,0,4),
                    1 => Math.Clamp((u+3)/3,-1,4),
                    _ => Math.Min(4,Math.Abs(u+3)/3)
                };
                int a=v+2-slope, b=a-fork;
                int rank=u*u+(i==1?36:27)*Math.Min(a*a,b*b)+land.Roll(x,y,76)/9;
                frontier.Add((x,y,rank));
            }
            Offer(cx,cy);
            for(int count=0;count<area && frontier.Count>0;count++)
            {
                int pick=0;
                for(int j=1;j<frontier.Count;j++)if(frontier[j].rank<frontier[pick].rank)pick=j;
                var p=frontier[pick];
                frontier[pick]=frontier[frontier.Count-1]; frontier.RemoveAt(frontier.Count-1);
                water[p.x,p.y]=true;
                foreach(var d in Directions)Offer(p.x+d.x,p.y+d.y);
            }
            if(water[cx,cy])shores.Add((cx,cy));
        }

        void MeasureBanks()
        {
            var queue=new Queue<(int x,int y)>();
            for(int x=0;x<W;x++)for(int y=0;y<H;y++)
                if(water[x,y])queue.Enqueue((x,y));else distance[x,y]=int.MaxValue;
            while(queue.Count>0)
            {
                var p=queue.Dequeue();
                foreach(var d in Directions)
                {
                    int x=p.x+d.x,y=p.y+d.y;
                    if((uint)x>=W || (uint)y>=H || distance[x,y]!=int.MaxValue)continue;
                    distance[x,y]=distance[p.x,p.y]+1;
                    queue.Enqueue((x,y));
                }
            }
        }

        // Trace dry footing all the way to a through road before placing
        // trees, shelves or locals. Widen around corners for retreat.
        bool Land(int sx,int sy,bool[,] reserve=null,Zone floor=null)
        {
            reserve??=path;
            var parent=new int[W*H];
            var queue=new Queue<int>();
            int root=sy*W+sx;
            queue.Enqueue(root);
            parent[root]=root+1;
            while(queue.Count>0)
            {
                int current=queue.Dequeue(),x=current%W,y=current/W;
                if(land.IsApproach(x,y))
                {
                    for(int at=current;at!=root;at=parent[at]-1)
                    {
                        reserve[at%W,at/W]=true;
                        foreach(var d in Directions)
                        {
                            int u=at%W+d.x,v=at/W+d.y;
                            if((uint)u<W && (uint)v<H && !water[u,v])reserve[u,v]=true;
                        }
                    }
                    return true;
                }
                foreach(var d in Directions)
                {
                    int u=x+d.x,v=y+d.y,at=v*W+u;
                    if((uint)u<W && (uint)v<H && !water[u,v] && parent[at]==0 &&
                        (floor==null || !floor.GetCell(u,v).BlocksMovement()))
                    { parent[at]=current+1;queue.Enqueue(at); }
                }
            }
            return false;
        }

        void Forage((int x,int y) bank,bool[,] trails)
        {
            bool Plant(int x,int y)
            {
                if(!Vacant(x,y) || trails!=null && !Land(x,y,trails)) return false;
                growth[x,y]=true;
                Harvest.Add((x,y));
                return true;
            }
            int before=Harvest.Count;
            int inward=bank.y<H/2 ? 1 : -1;
            int first=land.Roll(bank.x,bank.y,118)<50 ? -1 : 1;
            for(int i=0;i<2;i++)
            {
                int sign=i==0 ? first : -first;
                for(int k=0;k<24;k++)
                {
                    int x=bank.x+sign*(2+k/4),y=bank.y+inward*(2-k%4);
                    if(!Inside(x,y) || distance[x,y]>3 || !Plant(x,y))continue;
                    if(i==0) Plant(x+sign,y);
                    break;
                }
            }
            if(Harvest.Count!=before)return;
            for(int radius=2;radius<=14;radius++)
            for(int x=bank.x-radius;x<=bank.x+radius;x++)
            for(int y=bank.y-radius;y<=bank.y+radius;y++)
                if(Inside(x,y) && distance[x,y]<=2 && Plant(x,y))return;
        }

        // The ambient population table can add visitors beyond the one
        // to three rooted speakers. Offer dry bank cells, never the path
        // itself. Keep a free square next to the visitor for conversation.
        internal bool Habitat(string name,Cell cell)
        {
            if(name!="ChoirTendril")return StumpFaunaHabitat.Allows(name,cell);
            int x=cell.X,y=cell.Y;
            if(!Vacant(x,y) || distance[x,y]>2 || cell.Objects.Count!=1)return false;
            foreach(var d in Directions)
                if(path[x+d.x,y+d.y] || land.IsApproach(x+d.x,y+d.y))return true;
            return false;
        }

        internal string SignatureHazard => Roll(0,77)<45 ? "SteamVent" : null;

        // The camp and cave go in after the pools. Trace their actual
        // exits before the first hazard, then keep the same lanes clear
        // of wildlife and solid logs through the last population pass.
        internal bool CampAccess(Cell cell)
        {
            if (!land.Site.Current) return false;
            if (campTrails==null)
            {
                campTrails=new bool[W,H];
                var zone=cell.ParentZone;
                foreach(var e in zone.GetReadOnlyEntities())
                {
                    if(e.BlueprintName!="Bedroll" && !e.HasPart<StairsDownPart>())continue;
                    var c=zone.GetEntityCell(e);
                    Land(c.X,c.Y,campTrails,zone);
                }
            }
            return campTrails[cell.X,cell.Y];
        }

        // Rank legal owners from the later passes, never move stocked
        // containers or edit a waysite. Use a different bank for hot work.
        internal int Preference(string name,Cell cell)
        {
            int x=cell.X,y=cell.Y;
            if(!Inside(x,y)||Protect(x,y)||growth[x,y]||cell.Objects.Count!=1
                ||cell.Objects[0].BlueprintName!="Grass")return int.MinValue;
            if(name is not ("WovenBasket" or "Sack") && CampAccess(cell)) return int.MinValue;
            int nearest=int.MaxValue;
            foreach(var tuft in Harvest)
                nearest=Math.Min(nearest,Math.Abs(x-tuft.x)+Math.Abs(y-tuft.y));
            if(name=="WovenBasket" || name=="Sack")
                return -8*Math.Min(nearest,100)+land.Roll(x,y,106)%7;
            if(name=="HollowLog")
                return -6*Math.Abs(distance[x,y]-2)+land.Roll(x,y,107)%11;
            if(nearest<3)return int.MinValue;
            if(shores.Count==0)return 0;
            var hot=shores[shores.Count-1];
            int offset=Math.Abs(x-hot.x-9)+Math.Abs(y-hot.y);
            return -5*Math.Abs(distance[x,y]-2) + land.Roll(x,y,108)%8
                - (name=="SteamVent"? 5*offset : Math.Max(0,12-offset));
        }

        // Short, asymmetric elbows. The turn gives cover on two axes.
        // Separate stands cannot merge into a rack across the whole bank.
        void Stands()
        {
            for(int i=0;shores.Count>0 && i<9;i++)
            {
                var focus=shores[i%shores.Count];
                int length=3+Roll(i,80)%3, height=2+Roll(i,81)%2;
                // Offset the end of some runs or fold the far tip in. The
                // outermost growth can be a short spur without a second arm.
                int form=(i+Roll(0,82))%4;
                if(form==3 && i>=3)height=0;
                (int x,int y) Offset(int j)
                {
                    if(j<length)
                    {
                        if(form==1 && j>=length-2)return (j-1,-1);
                        if(form==2 && j==length-1)return (j-1,1);
                        return (j,0);
                    }
                    return (0,j-length+1);
                }
                int best=int.MinValue,px=0,py=0,dx=0,dy=0;
                for(int x=3;x<W-3;x++)for(int y=3;y<H-3;y++)
                {
                    if(!Vacant(x,y)||distance[x,y]>6)continue;
                    int cost=Math.Abs(x-focus.x)+2*Math.Abs(y-focus.y);
                    int baseScore=land.Roll(x,y,90+i)/6-cost;
                    if(baseScore+4*(length+height)<=best)continue;
                    for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)
                    {
                        int score=baseScore;
                        bool ok=true;
                        for(int j=0;j<length+height;j++)
                        {
                            var delta=Offset(j);
                            int u=x+delta.x*a,v=y+delta.y*b;
                            if(!Vacant(u,v) || growth[u-1,v] || growth[u+1,v] || growth[u,v-1] || growth[u,v+1])
                            {ok=false;break;}
                            score+=distance[u,v] is 2 or 3 ? 4 : distance[u,v]==1 ? 1 : -2;
                        }
                        if(ok && score>best) {best=score;px=x;py=y;dx=a;dy=b;}
                    }
                }
                if(best==int.MinValue)break;
                for(int j=0;j<length+height;j++)
                {
                    var delta=Offset(j);
                    int x=px+delta.x*dx,y=py+delta.y*dy;
                    growth[x,y]=true;
                    Shelves.Add((x,y));
                }
            }
        }
    }
}
