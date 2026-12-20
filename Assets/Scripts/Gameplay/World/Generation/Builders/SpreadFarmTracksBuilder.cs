using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>After stock and hazards, before the encounter. A field plan
    /// reserves space to work. Only the part that connects to the next farm
    /// or to a real load gets permanent wear. No occupants or reserves move.</summary>
    internal sealed class SpreadFarmTracksBuilder : IZoneBuilder
    {
        public string Name=>"SpreadFarmTracks";
        public int Priority=>4290;
        internal const string Tread="Spread.FarmTread";
        readonly OverworldZoneManager manager;
        readonly SpreadExplorationPlan manifest;
        readonly SpreadCompositionBuilder terrain;
        SpreadCompositionPlan completed;

        internal SpreadFarmTracksBuilder(OverworldZoneManager manager,SpreadCompositionBuilder terrain)
        {
            this.manager=manager;
            manifest=manager.Exploration;
            this.terrain=terrain;
        }

        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            var p=terrain.Plan;
            if(p?.Working==null||completed==p||!terrain.ArrangeWorkingField||zone==null
                ||terrain.SourceZone!=zone||manager.Factory!=factory||p.ZoneID!=zone.ZoneID
                ||p.Seed!=manager.WorldSeed||manifest!=manager.Exploration
                ||!manifest.TryGetGenerationEntry(manager,zone,out var e)||e.Topology!=p.Topology)return true;
            completed=p;
            new Yard(zone,p).Finish(zone);
            if(p.Hedges!=null) zone.PendingHeadgate=p;
            else if(p.Formation==Formation.FieldStrips &&
                    e.Family is SpreadExplorationFamily.LastGleanings or SpreadExplorationFamily.CoolingWorkPatch)
                zone.PendingGleanbank=p;
            return true;
        }

        internal static void Stamp(Entity grass,int wear)
        {
            grass.SetIntProperty(SpreadFieldLayout.WearKey,wear);
            grass.SetIntProperty(Tread,1);
        }

        sealed class Yard
        {
            const int W=Zone.Width,H=Zone.Height,Size=W*H;
            const byte Cart=1,Foot=2,Turn=4;
            const int LoadingReach=6;
            static readonly int[] Steps={-W,1,W,-1};
            readonly SpreadCompositionPlan plan;
            readonly Entity[] grass=new Entity[Size];
            readonly byte[] reserved=new byte[Size],lane=new byte[Size];
            readonly List<int> supplies=new List<int>();
            readonly int[] parent=new int[Size],cost=new int[Size];
            readonly int west,east,north,south;

            internal Yard(Zone z,SpreadCompositionPlan p)
            {
                plan=p;
                west=p.WestY*W+1;east=p.EastY*W+W-2;
                north=W+p.NorthX;south=(H-2)*W+p.SouthX;
                for(int y=1;y<H-1;y++)
                for(int x=1;x<W-1;x++)
                {
                    int k=y*W+x;
                    bool blocked=false;
                    foreach(var e in z.GetCell(x,y).Occupants)
                    {
                        if(e.BlueprintName=="Grass"){grass[k]=e;continue;}
                        if(e.BlueprintName is "Sack" or "Crate")supplies.Add(k);
                        // A stair is a walkable threshold. Both sides of
                        // the holding can meet it. Free cart hauls can swing
                        // around it. A passing creature cannot cut the lane.
                        if(p.Hedges!=null&&e.BlueprintName=="StairsDown"&&e.HasPart<StairsDownPart>())continue;
                        if(!e.HasTag("Creature")&&!e.HasPart<BrainPart>())blocked=true;
                    }
                    if(blocked||z.TileState.Get(x,y) is { IsEmpty:false })grass[k]=null;
                    int wear=p.Working.Wear(x,y);
                    if(wear!=0)reserved[k]=(byte)(wear/16+1);
                }
            }

            // A crossing carries on to the shared edge. The stored mask
            // points out of this zone without looking at another zone.
            void Edge(Zone zone,int from,int step)
            {
                if(lane[from]==0)return;
                int k=from+step;
                foreach(var e in zone.GetCell(k%W,k/W).Occupants)
                {
                    if(e.BlueprintName!="Grass")continue;
                    grass[k]=e;
                    lane[k]=lane[from];
                    return;
                }
            }

            internal void Finish(Zone zone)
            {
                if(plan.Hedges!=null)Enclosure();
                else Haul();
                foreach(int stop in supplies)LoadingPath(stop);
                Edge(zone,west,-1);Edge(zone,east,1);
                if(plan.Hedges!=null){Edge(zone,north,-W);Edge(zone,south,W);}
                for(int k=0;k<Size;k++)
                {
                    if(lane[k]==0)continue;
                    int mask=k%W==0||k%W==W-1?10:k<W||k>=Size-W?5:0;
                    if(mask==0)
                        for(int i=0;i<4;i++)if(lane[k+Steps[i]]!=0)mask|=1<<i;
                    if(mask!=0)Stamp(grass[k],mask+16*(lane[k]-1));
                }
            }

            // Follow the reserved wheel line as far as possible. A copse or a
            // surviving ripe row can split it into pieces. Fit one continuous
            // route between the ports, charging more to cut across open turf.
            void Haul()
            {
                if(grass[west]==null||grass[east]==null)return;
                var open=new SortedSet<(int distance,int cell)>();
                Array.Fill(cost,int.MaxValue);
                cost[west]=0;
                open.Add((0,west));
                while(open.Count>0)
                {
                    var next=open.Min;
                    open.Remove(next);
                    int k=next.cell;
                    if(cost[k]!=next.distance)continue;
                    if(k==east)
                    {
                        for(;;k=parent[k])
                        {
                            lane[k]=reserved[k]>=3?Turn:Cart;
                            if(k==west)return;
                        }
                    }
                    foreach(int step in Steps)
                    {
                        int n=k+step;
                        if(grass[n]==null)continue;
                        // An extra two steps cost more than dipping into
                        // a three-cell remnant of the old wheel line saves.
                        int distance=cost[k]+(reserved[n] switch {Cart or Turn=>4,3=>5,Foot=>7,_=>8});
                        if(distance>=cost[n])continue;
                        parent[n]=k;
                        cost[n]=distance;
                        open.Add((distance,n));
                    }
                }
            }

            int Arms(int k)
            {
                int count=0;
                foreach(int step in Steps)if(lane[k+step]!=0)count++;
                return count;
            }

            // The gate and the outside of the tall screen serve different
            // crossings. Keep both. Strip the proposed loading spurs first.
            void Enclosure()
            {
                for(int k=0;k<Size;k++)if(grass[k]!=null)lane[k]=reserved[k];
                bool trimmed;
                do
                {
                    trimmed=false;
                    for(int k=0;k<Size;k++)
                    {
                        if(lane[k]==0||k==west||k==east||k==north||k==south||Arms(k)>1)continue;
                        lane[k]=0;
                        trimmed=true;
                    }
                }
                while(trimmed);
            }

            // Work backwards from the actual sack or crate to the nearest
            // lane. Stop one step short of the owner. A concave corner with
            // two ways in is already accessible without drawing a square.
            void LoadingPath(int stop)
            {
                if(Arms(stop)!=0)return;
                Array.Clear(parent,0,Size);
                var open=new Queue<int>();
                open.Enqueue(stop);
                for(int depth=0;depth<LoadingReach&&open.Count>0;depth++)
                {
                    for(int count=open.Count;count>0;count--)
                    {
                        int k=open.Dequeue();
                        foreach(int step in Steps)
                        {
                            int n=k+step;
                            if(grass[n]==null||parent[n]!=0)continue;
                            parent[n]=k;
                            int arms=Arms(n);
                            if(arms>1)return;
                            if(arms==1)
                            {
                                for(int j=n;j!=stop;j=parent[j])lane[j]=Foot;
                                return;
                            }
                            open.Enqueue(n);
                        }
                    }
                }
            }
        }
    }
}
