using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Read the surviving crofts once, after the hunt and before
    /// a work party records the exact state and sightlines of its post.
    /// No owner moves, extra harvest, spawn roll or loaded graph repair.</summary>
    internal sealed class SpreadFallowBuilder : IZoneBuilder
    {
        public string Name=>"SpreadFallow";
        public int Priority=>4290;
        internal const string PathKey="Spread.CroftPath", SoilKey="Spread.CroftSoil", PlantKey="Spread.CroftPlant";
        readonly OverworldZoneManager manager;
        readonly SpreadExplorationPlan manifest;
        readonly SpreadCompositionBuilder terrain;
        SpreadCompositionPlan completed;

        internal SpreadFallowBuilder(OverworldZoneManager manager,SpreadCompositionBuilder terrain)
        {this.manager=manager;manifest=manager.Exploration;this.terrain=terrain;}

        internal static bool Eligible(SpreadExplorationEntry e)
            => e.Topology!=SpreadExplorationTopology.Legacy
                && e.Family is SpreadExplorationFamily.None or SpreadExplorationFamily.WorkGang or SpreadExplorationFamily.HuntThroughCover
                && e.ZoneID is not ("Overworld.11.9.0" or "Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0")
                && e.ZoneID!=ReferenceGladePlan.ZoneID && SpreadCompositionPlan.IsWildernessZone(e.ZoneID)
                && FormationSelector.For(BiomeType.Spread,e.ZoneID)==Formation.Fallow;

        // A hedge can pass the tag-only IsPassable check yet stop an actor.
        // Choose an open neighboring verge before the link is registered.
        // Preserve the terrain, the original roll and the next population draw.
        internal static Cell ResolveCroftLanding(Zone zone,Cell rolled)
        {
            if(!rolled.BlocksMovement())return rolled;
            bool Clear(Cell c)=>c!=null && c.X>=3 && c.X<Zone.Width-3 && c.Y>=3 && c.Y<Zone.Height-3 &&
                c.Objects.Count==1 && c.Occupants.Count==1 && c.Objects[0].BlueprintName=="Grass" &&
                !c.IsInterior && !zone.GenReservedCells.Contains((c.X,c.Y)) && !c.BlocksMovement();
            for(int radius=1;radius<=3;radius++)
            for(int dx=-radius;dx<=radius;dx++)
            for(int dy=-radius;dy<=radius;dy++)
            {
                if(Math.Abs(dx)+Math.Abs(dy)!=radius)continue;
                int x=rolled.X+dx,y=rolled.Y+dy;
                var c=zone.GetCell(x,y);
                if(Clear(c) && (Clear(zone.GetCell(x+1,y)) || Clear(zone.GetCell(x-1,y)) ||
                    Clear(zone.GetCell(x,y+1)) || Clear(zone.GetCell(x,y-1))))return c;
            }
            return null;
        }

        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            var p=terrain.Plan;
            if(p==null||p==completed||zone==null||terrain.SourceZone!=zone||manager.Factory!=factory
                ||p.ZoneID!=zone.ZoneID||p.Seed!=manager.WorldSeed||p.Formation!=Formation.Fallow
                ||manifest!=manager.Exploration||!manifest.TryGetGenerationEntry(manager,zone,out var entry)
                ||!Eligible(entry)||entry.Topology!=p.Topology)return true;
            completed=p;
            new Crofts(zone,p).Arrange(entry.Family==SpreadExplorationFamily.HuntThroughCover);
            return true;
        }

        sealed class Crofts : SpreadWorkingPaths
        {
            readonly Zone zone;
            readonly SpreadCompositionPlan plan;
            readonly Entity[] turf=new Entity[W*H],growth=new Entity[W*H];
            readonly bool island;
            int stand,standY,home;
            readonly int[] center;

            internal Crofts(Zone zone,SpreadCompositionPlan plan)
            {
                this.zone=zone;this.plan=plan;
                island=plan.Topology==SpreadExplorationTopology.BankCrossing;
                var land=new SpreadWildernessSituationBuilder.Geometry(zone,new HashSet<Entity>());
                for(int y=2;y<H-2;y++)for(int x=2;x<W-2;x++)
                {
                    int k=y*W+x;
                    var c=zone.GetCell(x,y);
                    if(c.IsInterior||plan.IsLawn(x,y)||zone.TileState.Get(x,y) is {IsEmpty:false})continue;
                    bool empty=true;
                    foreach(var e in c.Occupants)
                    {
                        if(e.BlueprintName=="Grass"){turf[k]=e;continue;}
                        if(e.BlueprintName is "Bush" or "Tree" or "Hedge")growth[k]=e;
                        empty=false;
                    }
                    grass[k]=empty&&turf[k]!=null&&land.BorderReach[x,y]&&land.Walk(x,y,null);
                    if(!empty&&growth[k]==null)turf[k]=null;
                }

                // The cleared end can face either way. Fit the route to the
                // stand nearest the middle, including partially lost belts.
                center=new int[plan.ParcelCount];
                int best=int.MaxValue;
                for(int i=0;i<center.Length;i++)
                {
                    var p=plan.GetParcel(i);
                    int n=0,tx=0,ty=0;
                    for(int y=p.Y;y<p.Y+p.Height;y++)for(int x=p.X;x<p.X+p.Width;x++)
                        if(growth[y*W+x]?.BlueprintName=="Tree"){n++;tx+=x;ty+=y;}
                    center[i]=n==0?p.X+p.Width/2:tx/n;
                    if(n==0)continue;
                    int distance=Math.Abs(center[i]-40)+2*Math.Abs(ty/n-7);
                    if(distance>=best)continue;
                    best=distance;stand=center[i];standY=ty/n;home=i;
                }
            }

            // If a ruin has closed the far side of the nearest stand,
            // follow the next surviving belt. Prune before adding approach
            // tracks so a blind spur cannot stand in for a second way round.
            bool Circuit(int parcel)
            {
                var p=plan.GetParcel(parcel);
                int x=center[parcel],y=p.Y+p.Height/2;
                int top=Math.Max(2,p.Y-1),bottom=Math.Min(H-3,p.Y+p.Height+1);
                int left=Near(x-8,y);
                if(!Trace(left,Near(x-7,top),Near(x+6,top),Near(x+8,y),
                    Near(x+8,bottom),Near(x-8,bottom),left))
                {
                    Array.Clear(path,0,path.Length);
                    return false;
                }
                FinishWalk(false);
                // An unbranched walk with no surviving ends is a circuit.
                return Array.IndexOf(path,true)>=0;
            }

            // A compulsory waypoint inside a stand can send an otherwise
            // open lane into and back out of the same break in the hedge.
            bool ReentersGate()
            {
                for(int y=2;y<H-2;y++)
                {
                    int left=-1,crossings=0;
                    for(int x=2;x<W-2;x++)
                    {
                        int k=y*W+x;
                        if(growth[k]?.BlueprintName=="Hedge")
                        {
                            if(left>=0 && x-left<=8 && crossings>1)return true;
                            left=x;
                            crossings=0;
                        }
                        else if(path[k] && path[k-W] && path[k+W])crossings++;
                    }
                }
                return false;
            }

            bool Paths()
            {
                FindStops(zone,plan,island?18:9,island?17:6);
                var p=plan.GetParcel(home);
                if(island)
                {
                    int turn=home;
                    while(!Circuit(turn))
                    {
                        turn=(turn+1)%center.Length;
                        if(turn==home)return false;
                    }
                    Branch(West);
                    Branch(East);
                    Branch(Stop(stand-11,16,stand-18,stand-3,12,21,"Crate"));
                }
                else
                {
                    // Cross the old gate on the way to the eastern stop.
                    // If the gate has no way out, leave its dead end grassy.
                    int step=stand>p.X+p.Width/2?-1:1;
                    int gate=Near(stand+step*7,12);
                    int store=Stop(34,12,25,42,9,16,"Sack");
                    if(!Trace(West,Near(29,9),store>=0?store:gate,gate,Near(stand+step*7,standY),East))return false;
                }
                FinishWalk();
                if(!island && ReentersGate())
                {
                    // Rejoin the two working destinations directly. Retain
                    // a store as a real branch instead of a second gate leg.
                    Array.Clear(path,0,path.Length);
                    if(!Trace(West,East))return false;
                    Branch(Stop(34,12,25,42,9,16,"Sack"));
                    FinishWalk();
                }
                return true;
            }

            public void Arrange(bool hunt)
            {
                if(stand==0||!Paths())return;
                Mark(zone,PathKey,false,2);
                if(!hunt) zone.PendingStubble=plan;
                for(int i=0;i<center.Length;i++)
                {
                    var p=plan.GetParcel(i);
                    int near=standY<12?p.Y+p.Height-1:p.Y;
                    for(int y=p.Y;y<p.Y+p.Height;y++)for(int x=p.X;x<p.X+p.Width;x++)
                    {
                        int k=y*W+x;
                        if(turf[k]==null||path[k]||plan.IsApproach(x,y))continue;
                        int dx=Math.Abs(x-center[i]);
                        if(!hunt&&growth[k] is Entity e)
                        {
                            if(e.BlueprintName=="Hedge")
                            {
                                bool tall=i==home&&y==near&&dx<=(island?6:5);
                                e.SetIntProperty(SpreadHedgerowLayout.WovenKey,tall?2:1);
                            }
                            else e.SetIntProperty(PlantKey,1);
                        }
                        if(p.Boundary(x,y))continue;
                        // Ghost furrows, broken straw and a collar of nettles.
                        // The old working lanes run between paired seed rows.
                        int age=(x*19+y*11+plan.WorldX)%7;
                        bool row=(x-p.X)%3!=1;
                        int kind=dx<4+age%3?3:row&&dx>5+age/2?1:2;
                        // The last complete beds survive behind the gate.
                        // At the other ends only short lengths remain.
                        if(kind==1&&i!=home&&(x-p.X+2*i+plan.WorldY)%5<2)kind=2;
                        turf[k].SetIntProperty(SoilKey,kind);
                    }
                }
            }
        }
    }
}
