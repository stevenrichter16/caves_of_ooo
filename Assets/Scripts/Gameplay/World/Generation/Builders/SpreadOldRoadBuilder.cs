using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    // Survey the actual verge after the population, stairs, stock and hazards
    // have landed. Nothing here is a new source of cargo or a new road tile.
    public sealed class SpreadOldRoadBuilder : IZoneBuilder
    {
        public string Name=>"SpreadOldRoad";
        public int Priority=>4290;
        internal const string PavingKey="Spread.Paving";
        readonly OverworldZoneManager manager;
        readonly SpreadExplorationPlan manifest;
        readonly SpreadCompositionBuilder terrain;
        SpreadCompositionPlan completed;

        internal SpreadOldRoadBuilder(OverworldZoneManager manager,SpreadCompositionBuilder terrain)
        {this.manager=manager;manifest=manager.Exploration;this.terrain=terrain;}

        internal static bool Eligible(SpreadExplorationEntry e)
            => e.Topology!=SpreadExplorationTopology.Legacy
                && e.Family is SpreadExplorationFamily.None or SpreadExplorationFamily.RoadSpill or SpreadExplorationFamily.RoadsideExchange
                && e.ZoneID!="Overworld.12.11.0" && e.ZoneID!="Overworld.1.6.0"
                && e.ZoneID!="Overworld.11.8.0" && e.ZoneID!=ReferenceGladePlan.ZoneID
                && SpreadCompositionPlan.IsWildernessZone(e.ZoneID)
                && FormationSelector.For(BiomeType.Spread,e.ZoneID)==Formation.OldRoad;

        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            var p=terrain.Plan;
            if(p==null||p==completed||zone==null||terrain.SourceZone!=zone||manager.Factory!=factory
                ||p.ZoneID!=zone.ZoneID||p.Seed!=manager.WorldSeed||p.Formation!=Formation.OldRoad
                ||manifest!=manager.Exploration||!manifest.TryGetGenerationEntry(manager,zone,out var entry)
                ||!Eligible(entry)||entry.Topology!=p.Topology)return true;
            completed=p;
            bool Edge(int x,int y)=>x>=0 && x<Zone.Width && y>=0 && y<Zone.Height && p.GroundAt(x,y)!="RoadStone";
            for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
            {
                if(p.GroundAt(x,y)!="RoadStone")continue;
                // Store the exposed shoulders on this stone. No neighbor reads
                // during play, including at the edge of explored terrain.
                int rim=(Edge(x,y-1)?1:0)|(Edge(x+1,y)?2:0)|(Edge(x,y+1)?4:0)|(Edge(x-1,y)?8:0);
                foreach(var e in zone.GetCell(x,y).Occupants)
                    if(e.BlueprintName=="RoadStone")e.SetIntProperty(PavingKey,1+rim);
            }
            new Verge(p,zone).LayOut(factory,entry.Family==SpreadExplorationFamily.RoadSpill);
            if (zone.ZoneID=="Overworld.8.7.0") TryBuildArch(zone,factory);
            else if(entry.Family==SpreadExplorationFamily.RoadSpill) zone.PendingWaypost=p;
            return true;
        }

        // The southern lane must already exist. Preserve both through routes,
        // every native object, and all four outer margins of the old road.
        private static void TryBuildArch(Zone zone,EntityFactory factory)
        {
            if (zone.UpperLayout!=null) return;
            for (int mid=12;mid<=67;mid++)
            {
                bool Clear(int x,int y,string name)
                {
                    var cell=zone.GetCell(x,y);
                    return cell.Occupants.Count==1 && cell.Occupants[0].BlueprintName==name &&
                        !cell.BlocksMovement() && (name=="RoadStone" || !zone.GenReservedCells.Contains((x,y)));
                }

                bool Fits()
                {
                    for (int y=15;y<=20;y++)
                    for (int x=mid-6;x<=mid+6;x++)
                    {
                        bool road=Math.Abs(x-mid)<=1;
                        if (!road && (y==15 || y==20) && Math.Abs(x-mid)!=4) continue;
                        if (!Clear(x,y,road ? "RoadStone" : "Grass")) return false;
                    }
                    return true;
                }
                if (!Fits()) continue;
                var layout=new UpperLevelLayout();
                for (int x=mid-6;x<=mid+6;x++)
                {
                    bool span=Math.Abs(x-mid)<=1;
                    for (int y=span?17:16;y<=(span?18:19);y++)
                        layout.TryAddSurface(x,y,span ? UpperSupport.Span : UpperSupport.Solid);
                }
                if (!layout.TryAddStair(mid-4,20,mid-4,19) || !layout.TryAddStair(mid+4,20,mid+4,19)
                    || !zone.TryInstallUpperLevel(layout)) return;
                // Empty road stores. Keep rolled loot and the field gate where they were.
                zone.AddEntity(factory.CreateEntity("Crate"),mid-5,16,WalkLevel.Upper);
                zone.AddEntity(factory.CreateEntity("Crate"),mid-4,16,WalkLevel.Upper);
                zone.AddEntity(factory.CreateEntity("Crate"),mid+5,18,WalkLevel.Upper);
                return;
            }
        }

        sealed class Verge : SpreadWorkingLayout
        {
            readonly Zone zone;
            readonly SpreadWildernessSituationBuilder.Geometry geometry;
            readonly bool gate;
            readonly int dir;
            readonly List<(int x,int y)> hedge=new List<(int,int)>();
            internal override int SupplyScore(string bp,Cell cell)=>0;
            internal Verge(SpreadCompositionPlan p,Zone zone):base(p)
            {
                this.zone=zone;
                geometry=new SpreadWildernessSituationBuilder.Geometry(zone,new HashSet<Entity>());
                gate=Math.Abs(p.NorthX-p.SouthX)>12;
                dir=gate?-1:1;
                for(int y=2;y<H-2;y++)for(int x=2;x<W-2;x++)
                {
                    var c=zone.GetCell(x,y);
                    if(c.Occupants.Count!=1||c.Occupants[0].BlueprintName!="Grass"
                        ||!geometry.Walk(x,y,null)||plan.ObjectAt(x,y)!=null||plan.IsLawn(x,y))land[x,y]="occupied";
                }
            }

            // A disused north field gate has a wagon entrance and a foot exit.
            // A south pull-off carries both wheel tracks around a short screen.
            internal void LayOut(EntityFactory factory,bool manifestSpill)
            {
                int target=gate?Math.Min(56,plan.NorthX+2):Math.Max(18,plan.SouthX+2);
                foreach(int width in new[]{12,9,6})
                foreach(int left in Enumerable.Range(6,68-width).OrderBy(x=>Math.Abs(x-target)))
                for(int depth=5;depth>=3;depth--)
                {
                    // The eastern carriageway of a broken enclosure runs one row lower.
                    int mouth=gate?10:14;
                    if(plan.Topology==SpreadExplorationTopology.BrokenEnclosures&&left>=40)mouth++;
                    int right=left+width,back=mouth+dir*depth;
                    if(plan.GroundAt(left,mouth-dir)!="RoadStone"||plan.GroundAt(right,mouth-dir)!="RoadStone"
                        ||!geometry.BorderReach[left,mouth]||!geometry.BorderReach[right,mouth])continue;
                    bool clear=true;
                    for(int i=0;i<=depth;i++)
                        if(land[left,mouth+dir*i]!=null||land[right,mouth+dir*i]!=null)clear=false;
                    for(int x=left;x<=right;x++)if(land[x,back]!=null)clear=false;
                    if(!clear)continue;
                    hedge.Clear();
                    void Bank(int x,int y)
                    {
                        if(land[x,y]==null&&geometry.Place(x,y)&&!plan.IsApproach(x,y))hedge.Add((x,y));
                    }
                    int near=mouth+dir*2;
                    for(int x=left+2;x<=right-2;x++)
                        if(!gate||x!=right-4)Bank(x,near);
                    if(gate)
                    {
                        for(int x=left-5;x<=left-2;x++)Bank(x,near);
                        for(int i=3;i<=depth;i++)Bank(left-2,mouth+dir*i);
                        for(int x=right+2;x<=right+5;x++)Bank(x,near+dir);
                    }
                    else
                    {
                        if(depth>3)Bank(right-2,near+dir);
                        for(int x=left+3;x<=right-1;x++)if(x!=left+5)Bank(x,back+dir*2);
                    }
                    if(hedge.Count<5||!geometry.PreservesRoutes(hedge.ToArray()))continue;
                    int elbow=gate?left+width/2:right,exit=right;
                    Track(1,(left,mouth),(left,back),(elbow,back));
                    if(gate)Track(2,(elbow,back),(right,back),(right,mouth));
                    else
                    {
                        // Wagons swing wide on the way out when the verge permits.
                        if(plan.GroundAt(right+2,mouth-dir)=="RoadStone" && land[right+2,mouth]==null
                            && land[right+2,mouth+dir]==null && land[right+1,mouth+dir]==null)
                            exit+=2;
                        Track(1,(right,back),(right,mouth+dir),(exit,mouth+dir),(exit,mouth));
                    }
                    // Bare soil between the two wheel marks is not another
                    // length of track. A wagon park has a much longer stop.
                    int apron=gate?2:width-2;
                    for(int x=left;x<=left+apron;x++)
                    {
                        path[x,back]=4;
                        if(depth>3 && land[x,back-dir]==null && !hedge.Contains((x,back-dir)))
                            path[x,back-dir]=x==left?(byte)4:(byte)3;
                    }
                    // A spill may be a single loose tool. Use either actual
                    // mouth, without a speculative spur into the verge.
                    if(manifestSpill)foreach(int x in new[]{left+1,left-1,right-1,exit+1})
                    {
                        if(land[x,mouth+dir]!=null||!geometry.Place(x,mouth+dir)||path[x,mouth+dir]!=0)continue;
                        plan.LoadingSpot=(x,mouth+dir);
                        break;
                    }
                    foreach(var (x,y) in hedge)
                    {
                        var e=BuilderSpawn.TryPlace(zone,factory,"Hedge",x,y);
                        e?.SetIntProperty(SpreadHedgerowLayout.WovenKey,y==near&&x>=left+3&&x<=left+6?2:1);
                    }
                    for(int y=Math.Min(back,mouth);y<=Math.Max(back,mouth);y++)for(int x=left;x<=exit;x++)
                    {
                        int wear=Wear(x,y);
                        if(wear==0)continue;
                        if(y==mouth)wear|=gate?4:1;
                        // The apron is clear space for a cart, not a second
                        // track. Flare just the wheel marks at a turn.
                        if(wear/16!=2)SpreadFarmTracksBuilder.Stamp(zone.GetCell(x,y).Occupants[0],wear);
                        zone.GenReservedCells.Add((x,y));
                    }
                    return;
                }
            }
        }
    }
}
