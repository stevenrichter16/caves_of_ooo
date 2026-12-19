using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Fit lasting charm-flowers around the real grove, waysite and
    /// rolled stock. Runs once on a new graph before the forage encounter.</summary>
    public sealed class SpreadMeadowBuilder : IZoneBuilder
    {
        public string Name=>"SpreadMeadow";
        public int Priority=>4290;
        internal const string BankKey="Spread.BellBank", PathKey="Spread.MeadowPath";
        readonly OverworldZoneManager manager;
        readonly SpreadExplorationPlan manifest;
        readonly SpreadCompositionBuilder terrain;
        SpreadCompositionPlan completed;

        internal SpreadMeadowBuilder(OverworldZoneManager manager,SpreadCompositionBuilder terrain)
        {this.manager=manager;manifest=manager.Exploration;this.terrain=terrain;}

        internal static bool Eligible(SpreadExplorationEntry e)
            => e.Topology!=SpreadExplorationTopology.Legacy
                && e.Family is SpreadExplorationFamily.None or SpreadExplorationFamily.SnakeForage
                && e.ZoneID is not ("Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0")
                && e.ZoneID!=ReferenceGladePlan.ZoneID && SpreadCompositionPlan.IsWildernessZone(e.ZoneID)
                && FormationSelector.For(BiomeType.Spread,e.ZoneID)==Formation.FlowerMeadow;

        public bool BuildZone(Zone zone,EntityFactory factory,Random rng)
        {
            var p=terrain.Plan;
            if(p==null||p==completed||zone==null||terrain.SourceZone!=zone||manager.Factory!=factory
                ||p.ZoneID!=zone.ZoneID||p.Seed!=manager.WorldSeed||p.Formation!=Formation.FlowerMeadow
                ||manifest!=manager.Exploration||!manifest.TryGetGenerationEntry(manager,zone,out var entry)
                ||!Eligible(entry)||entry.Topology!=p.Topology)return true;
            completed=p;
            return new Banks(zone,p).Arrange(factory);
        }

        sealed class Banks : SpreadWorkingPaths
        {
            readonly Zone zone;
            readonly SpreadCompositionPlan plan;
            readonly bool ring;
            readonly Entity[] flowers=new Entity[W*H];
            readonly List<int> beds=new List<int>();
            readonly SpreadWildernessSituationBuilder.Geometry geometry;
            int rise=32;
            int grove;

            internal Banks(Zone zone,SpreadCompositionPlan plan)
            {
                this.zone=zone;this.plan=plan;ring=plan.Landscape=="crescent hollow";
                geometry=new SpreadWildernessSituationBuilder.Geometry(zone,new HashSet<Entity>());
                int trees=0,total=0;
                for(int y=2;y<H-2;y++)for(int x=2;x<W-2;x++)
                {
                    int k=y*W+x;
                    var c=zone.GetCell(x,y);
                    bool turf=false,free=!c.IsInterior&&geometry.Walk(x,y,null)&&geometry.BorderReach[x,y];
                    foreach(var e in c.Occupants)
                    {
                        if(e.BlueprintName=="Grass")turf=true;
                        else if(e.BlueprintName=="CharmFlowers")flowers[k]=e;
                        else
                        {
                            if(e.BlueprintName=="Tree"){trees++;total+=x;}
                            free=false;
                        }
                    }
                    if(!free||!turf||plan.IsLawn(x,y))continue;
                    // An approach can carry a footprint, never a plant or new obstacle.
                    if(!plan.IsApproach(x,y)&&!zone.GenReservedCells.Contains((x,y)))beds.Add(k);
                    else if(flowers[k]!=null)continue;
                    grass[k]=true;
                }
                grove=trees>0?total/trees:plan.FocalX;
            }

            bool Trails()
            {
                FindStops(zone,plan,ring?19:5,8);
                if(ring)
                {
                    // From a supply on the sheltered, southern side of the
                    // trees, go up to the east stop or around the north side.
                    int store=Stop(grove+8,17,grove-1,grove+19,12,21,"Sack");
                    int left=Near(grove-10,14),right=Near(grove+10,12);
                    if(!Trace(left,Near(grove-3,11),right,Near(grove+5,19),Near(grove-6,20),left))return false;
                    FinishWalk(false);
                    if(Array.IndexOf(path,true)<0&&!Trace(West,East))return false;
                    Branch(West);
                    Branch(East);
                    Branch(store);
                }
                else
                {
                    // Walk past the dish and the flowering tree. Leave the
                    // southern flower beds and scattered forage undisturbed.
                    int sign=Stop(rise-2,9,rise-10,rise+5,4,10,"TokenDish");
                    if(!Trace(West,sign>=0?sign:Near(rise-2,8),Near(rise+6,12),East))return false;
                }
                FinishWalk();
                return true;
            }

            // Lower scores fill first. Broad drifts taper at the ends and
            // break at the path. Fine differences stay fixed within a world.
            double Score(int k)
            {
                int x=k%W,y=k/W;
                double jitter=((x*73+y*151+x*y*13+plan.Seed)&63)/64.0;
                double patch=Math.Sin(x*.36+y*.71)*.28+Math.Cos(x*.27-y*.43)*.21;
                if(ring)
                {
                    double u=(x-grove)/20.0,v=(y-13)/8.7;
                    double bend=Math.Sin(y*.52+x*.12)*.105+Math.Cos(.26*x)*.075;
                    double arc=Math.Abs(Math.Sqrt(u*u+v*v)-1-bend)*6;
                    if(u>.28&&Math.Abs(v)<.64)arc+=5;
                    double echo=Math.Pow((x-grove-19)/7.0,2)+Math.Pow((y-18)/2.7,2);
                    double fringe=Math.Pow((x-grove+6)/6.5,2)+Math.Pow((y-15)/3.2,2);
                    return Math.Min(arc,Math.Min(fringe+.16,echo+.12))+patch+jitter*.74;
                }
                double wave=Math.Sin((x+plan.NorthX)*.129)*1.55;
                double north=Math.Abs(y-6.3-wave),south=Math.Abs(y-17.7+wave);
                double gap=Math.Abs(x-rise);
                double sweep=Math.Min(north,south)+(gap<5?5-gap:0)+Math.Max(0,Math.Abs(x-40)-28)*.37
                    +Math.Sin(x*.19+(y>12?2:0))*1.14;
                double curl=Math.Pow((x-rise+4)/4.5,2)+Math.Pow((y-14)/2.7,2);
                return Math.Min(sweep,curl+.7)+patch+jitter*1.52;
            }

            public bool Arrange(EntityFactory factory)
            {
                // A lone tree at the split. Leave a complete walkable collar
                // and all existing routes, trees, accessible goods and stairs.
                int tree=-1;
                if(!ring&&factory.Blueprints.ContainsKey("Tree"))
                {
                    int aim=plan.NorthX<30?46:32;
                    foreach(int k in beds.OrderBy(i=>Math.Abs(i%W-aim)+2*Math.Abs(i/W-10)))
                    {
                        int x=k%W,y=k/W;
                        if(x<26||x>48||y<7||y>10||!geometry.Place(x,y))continue;
                        bool clear=true;
                        for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++)if(!grass[k+u+v*W])clear=false;
                        if(!clear||!geometry.PreservesRoutes(new[]{(x,y)}))continue;
                        rise=x;tree=k;grass[k]=false;break;
                    }
                }
                if(!Trails())return true;
                var source=beds.Where(k=>flowers[k]!=null).ToList();
                var dest=beds.Where(k=>!path[k]&&k!=tree).OrderBy(Score).Take(source.Count).ToList();
                if(dest.Count!=source.Count||dest.Count==0)return true;
                var wanted=new HashSet<int>(dest);
                var move=source.Where(k=>!wanted.Contains(k)).GetEnumerator();
                foreach(int k in dest)
                {
                    if(flowers[k]!=null)continue;
                    if(!move.MoveNext()||!zone.MoveEntity(flowers[move.Current],k%W,k/W))return false;
                }
                if(tree>=0)
                {
                    var e=BuilderSpawn.TryPlace(zone,factory,"Tree",tree%W,tree/W);
                    if(e==null)return false;
                    e.SetIntProperty(BankKey,3);
                }
                foreach(var e in zone.GetReadOnlyEntities())
                {
                    if(e.BlueprintName=="CharmFlowers")e.SetIntProperty(BankKey,ring?2:1);
                    if(e.BlueprintName is "Tree" or "Bush" && e.GetIntProperty(BankKey)==0)e.SetIntProperty(BankKey,4);
                }
                Mark(zone,PathKey,true,1);
                zone.PendingBellflower=plan;
                return true;
            }
        }
    }
}
