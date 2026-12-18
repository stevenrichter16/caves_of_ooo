using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // Transient geometry shared by harvested fields and enclosed holdings.
    // The only surviving path data is a mask on each worn grass tile.
    internal abstract class SpreadWorkingLayout
    {
        protected const int W = Zone.Width, H = Zone.Height;
        protected readonly SpreadCompositionPlan plan;
        protected readonly string[,] land = new string[W,H];
        protected readonly byte[,] path = new byte[W,H];

        protected SpreadWorkingLayout(SpreadCompositionPlan plan) { this.plan=plan; }
        internal abstract int SupplyScore(string bp,Cell cell);

        internal string ObjectAt(int x,int y) => Inside(x,y) ? land[x,y] : null;
        protected static bool Inside(int x,int y) => (uint)x<W && (uint)y<H;
        protected bool Open(int x,int y) => x>=2 && y>=2 && x<W-2 && y<H-2
            && land[x,y]==null && path[x,y]==0 && !plan.IsApproach(x,y) && !plan.IsLawn(x,y);

        protected void Track(byte kind,params (int x,int y)[] turns)
        {
            for(int i=1;i<turns.Length;i++)
            {
                var from=turns[i-1];
                var to=turns[i];
                for(int y=Math.Min(from.y,to.y);y<=Math.Max(from.y,to.y);y++)
                for(int x=Math.Min(from.x,to.x);x<=Math.Max(from.x,to.x);x++)
                    if(land[x,y]==null && path[x,y]==0)path[x,y]=kind;
            }
        }

        // Save only the direction of wear in this cell. It describes a
        // physical scuff, independent of any future neighbor or occupant.
        internal int Wear(int x,int y)
        {
            if(path[x,y]==0)return 0;
            // The turning apron joins all wear. Wheel tracks crossing it
            // follow the original haul rather than leaking into its shoulders.
            bool Join(byte kind)=>kind!=0 && (path[x,y]==3 || kind!=3);
            int mask=(Join(path[x,y-1])?1:0)|(Join(path[x+1,y])?2:0)
                |(Join(path[x,y+1])?4:0)|(Join(path[x-1,y])?8:0);
            return mask==0 ? 0 : mask+(path[x,y]-1)*16;
        }

        protected bool Connected()
        {
            var seen=new bool[W,H];
            var queue=new Queue<int>();
            bool Pass(int x,int y)=>land[x,y] is not ("Tree" or "Hedge");
            void Reach(int x,int y)
            {
                if(!Inside(x,y)||seen[x,y]||!Pass(x,y))return;
                seen[x,y]=true;
                queue.Enqueue(y*W+x);
            }
            Reach(0,0);
            while(queue.Count>0)
            {
                int key=queue.Dequeue(),x=key%W,y=key/W;
                Reach(x-1,y);Reach(x+1,y);Reach(x,y-1);Reach(x,y+1);
            }
            for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                if(!seen[x,y] && Pass(x,y))return false;
            return true;
        }
    }

    /// <summary>
    /// Composition for a new working field. The original geography, its
    /// crossings, woods and finite gleanings have first claim. Only the
    /// placement of the remaining drills and stock is negotiated here.
    /// The camera never reconstructs a plan from a saved zone.
    /// </summary>
    internal sealed class SpreadFieldLayout : SpreadWorkingLayout
    {
        internal const string WearKey = "Spread.FieldWear";
        internal enum Shape { LoadingLane, TwoYards, SplitLane }
        internal readonly Shape Pattern;
        internal static bool Eligible(string id, SpreadExplorationTopology topology)
            => topology!=SpreadExplorationTopology.Legacy && id!="Overworld.11.8.0"
                && id!=ReferenceGladePlan.ZoneID && SpreadCompositionPlan.IsWildernessZone(id)
                && FormationSelector.For(BiomeType.Spread,id)==Formation.FieldStrips;

        internal SpreadFieldLayout(SpreadCompositionPlan plan, HashSet<int> ripe) : base(plan)
        {
            int oldBeds=0;
            for(int y=0;y<H;y++) for(int x=0;x<W;x++)
            {
                var item=plan.ObjectAt(x,y);
                if(item=="CropRow" && !ripe.Contains(y*W+x)) oldBeds++;
                else land[x,y]=item;
            }

            // A straight haul where the edges agree. A larger change in
            // offset between exits gives two yards. Lesser offsets split the
            // traffic around a stand of grain. Nothing here is a speed road.
            int gap=Math.Abs(plan.WestY-plan.EastY);
            Pattern=gap<=1 ? Shape.LoadingLane : gap>=4 ? Shape.TwoYards : Shape.SplitLane;
            int a=18+plan.Roll(7,3,881)%6;
            int b=55+plan.Roll(4,7,887)%7;
            switch(Pattern)
            {
                case Shape.LoadingLane:
                    Track(1,(2,plan.WestY),(2,12),(77,12),(77,plan.EastY));
                    Track(2,(a,12),(a,5));
                    Track(2,(b,12),(b,20));
                    Turn(a,11,2); Turn(b,13,2);
                    Hedge(6,3,1,0,10); Hedge(a+3,5,0,1,5);
                    Hedge(30,15,0,1,6); Hedge(30,20,1,0,6);
                    Hedge(b-3,15,0,1,5); Hedge(b+3,20,1,0,10);
                    break;
                case Shape.TwoYards:
                    int west=plan.WestY>plan.EastY ? 16 : 8;
                    int east=24-west;
                    Track(1,(2,plan.WestY),(2,west),(a,west),(a,12),(b,12),(b,east),(77,east),(77,plan.EastY));
                    Track(2,(a,west),(a,east));
                    Track(2,(b,east),(b,west));
                    Turn(a,west,3); Turn(b,east,3);
                    Hedge(a-3,west,0,west>12?-1:1,3);
                    Hedge(a+3,west,1,0,9); Hedge(a+3,west,0,west>12?1:-1,5);
                    Hedge(b-12,east,1,0,10); Hedge(b-3,east,0,east>12?1:-1,6);
                    Hedge(b+4,24-east,1,0,9);
                    break;
                default:
                    Track(1,(2,plan.WestY),(2,12),(a,12),(a,8),(b,8),(b,12),(77,12),(77,plan.EastY));
                    Track(2,(a,12),(a,16),(b,16),(b,12));
                    Turn(a,9,1);Turn(b,15,1);
                    Hedge(a+5,10,1,0,8);Hedge(b-12,14,1,0,8);
                    Hedge(a+2,6,1,0,10); Hedge(b-11,18,1,0,9);
                    Hedge(a-3,14,0,1,6); Hedge(b+4,4,0,1,6);
                    break;
            }
            // Side screens never get to enclose a stray pocket or an
            // existing resource. Omit a screen if needed, never open a
            // previously solid tree or rewrite a neighboring approach.
            if(!Connected())
            {
                foreach(int k in screens)land[k%W,k/W]=null;
            }
            Replant(oldBeds,ripe,a,b);
        }

        // A scuffed patch large enough to turn around at either end
        // of the work. Leave the same native grass, no extra station.
        void Turn(int cx,int cy,int radius)
        {
            for(int x=cx-radius;x<=cx+radius;x++)
            for(int y=cy-1;y<=cy+1;y++)
                if(land[x,y]==null && (Math.Abs(x-cx)<radius || y==cy || plan.Roll(x,y,993)<45))
                    path[x,y]=(byte)(path[x,y]==0?3:4);
        }

        readonly List<int> screens=new List<int>();
        void Hedge(int x,int y,int dx,int dy,int length)
        {
            for(int i=0;i<length;i++,x+=dx,y+=dy)
            {
                if(!Open(x,y))continue;
                if(land[x+1,y]=="CropRow" || land[x-1,y]=="CropRow"
                    || land[x,y+1]=="CropRow" || land[x,y-1]=="CropRow")continue;
                land[x,y]="Hedge";
                screens.Add(y*W+x);
            }
        }

        void Replant(int count,HashSet<int> ripe,int a,int b)
        {
            // Double drills, with a walking gap every third file. Rank
            // whole drills together so the last few form a short end row.
            var rank=new int[W,H];
            void Beds(int cx,int cy,int radius=6,int run=3)
            {
                for(int x=cx-radius;x<=cx+radius;x++)
                for(int y=cy-run;y<=cy+run;y++)
                {
                    if(!Inside(x,y))continue;
                    int offset=x-cx+radius;
                    if(offset%3==2)continue;
                    int row=offset/3*3+1-radius;
                    int weight=1000-55*Math.Abs(row)-7*Math.Abs(cy-y)+plan.Roll(cx+row,cy,839)%42;
                    rank[x,y]=Math.Max(weight,rank[x,y]);
                }
            }
            switch(Pattern)
            {
                case Shape.LoadingLane:
                    Beds(a-8,7);Beds(a+10,7);Beds(b,6,9);
                    Beds(a,17,9);Beds(b-10,18);Beds(b+9,16);
                    break;
                case Shape.TwoYards:
                    int west=plan.WestY>plan.EastY?17:7;
                    Beds(a-8,24-west);Beds(a+9,24-west,6,2);Beds(40,west);
                    Beds(b-3,west);Beds(b+10,24-west,6,2);
                    break;
                default:
                    Beds(a-8,6);Beds(a+10,18);Beds((a+b)/2,6,9,2);
                    Beds(b-4,12,9,3);Beds(b+10,18);Beds(b+10,6,6,2);
                    break;
            }
            // In a fork the fields themselves justify the two routes. Keep
            // the established three-cell crossing through their middle free.
            if(Pattern==Shape.SplitLane)
                for(int x=a+6;x<=b-6;x++)
                {
                    if((x-a)%3==2)continue;
                    for(int y=9;y<=15;y++)if(y<11 || y>13)rank[x,y]=1500;
                }
            // Original harvest locations always keep their exact owner.
            foreach(int k in ripe)
                for(int x=k%W;x<=k%W+1;x++)for(int y=k/W-2;y<=k/W+2;y++)
                    if(Inside(x,y))rank[x,y]=2000;
            var candidates=new List<int>();
            for(int y=2;y<H-2;y++)for(int x=2;x<W-2;x++)
                if(Open(x,y))candidates.Add(y*W+x);
            candidates.Sort((u,v)=>{
                int diff=rank[v%W,v/W]-rank[u%W,u/W];
                return diff!=0?diff:u.CompareTo(v);
            });
            for(int i=0;i<count;i++)
            {
                int k=candidates[i];
                land[k%W,k/W]="CropRow";
            }
        }

        // Prefer a clear loading spot near both a drill and an actual
        // track. The stock builder still decides legality, spacing and loot.
        internal override int SupplyScore(string bp,Cell cell)
        {
            if(bp!="Sack" && bp!="Crate")return 0;
            int x=cell.X,y=cell.Y;
            if(!Open(x,y) || cell.Occupants.Count!=1 || cell.Occupants[0].BlueprintName!="Grass")return -1;
            int bed=7,lane=7,yard=7;
            for(int i=Math.Max(0,x-6);i<=Math.Min(W-1,x+6);i++)
            for(int j=Math.Max(0,y-6);j<=Math.Min(H-1,y+6);j++)
            {
                int distance=Math.Abs(x-i)+Math.Abs(y-j);
                if(land[i,j]=="CropRow")bed=Math.Min(bed,distance);
                if(path[i,j]>=3)yard=Math.Min(yard,distance);
                if(path[i,j]!=0)lane=Math.Min(lane,distance);
            }
            return 100-9*bed-5*lane-2*yard;
        }
    }
}
