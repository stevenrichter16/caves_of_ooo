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

        sealed class Crofts : SpreadFootpaths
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

            // Bring the walk to the dry side of a real supply stop when
            // there is one near the return leg. Never run through the owner.
            int ReturnStop(int x,int y)
            {
                int closest=12,stop=Near(x,y);
                foreach(var e in zone.GetReadOnlyEntities())
                {
                    if(e.BlueprintName is not ("Sack" or "Crate" or "StrongBox"))continue;
                    var (u,v)=zone.GetEntityPosition(e);
                    int distance=Math.Abs(x-u)+Math.Abs(y-v);
                    if(distance>closest)continue;
                    int end=Near(u,v);
                    if(end<0||Math.Abs(end%W-u)+Math.Abs(end/W-v)!=1)continue;
                    if(distance==closest&&stop<=end)continue;
                    closest=distance;stop=end;
                }
                return stop;
            }

            bool Paths()
            {
                MainClearing();
                var p=plan.GetParcel(home);
                if(island)
                {
                    int top=Math.Max(2,p.Y-1),bottom=Math.Min(H-3,p.Y+p.Height+1);
                    int left=Near(stand-8,standY),right=Near(stand+8,standY);
                    int turn=Near(stand-8,bottom);
                    return Trace(turn,left,Near(stand-7,top),Near(stand+6,top),right,
                        Near(stand+8,bottom),Near(stand,bottom),turn)
                        && Trace(turn,Near(stand-11,12),ReturnStop(stand-11,18));
                }
                // The long approach passes the open side of the supply stop.
                // Use real gaps to enter the plot instead of cutting a hedge.
                int step=stand>p.X+p.Width/2?-1:1;
                int gate=Near(stand+step*7,12);
                int west=Near(16,9),east=Near(64,10);
                return Trace(west,Near(29,9),Near(34,12),gate,Near(49,12),Near(54,10),east)
                    && Trace(gate,Near(stand+step*7,standY),Near(stand+step*12,standY));
            }

            public void Arrange(bool hunt)
            {
                if(stand==0||!Paths())return;
                Mark(zone,PathKey,false);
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
