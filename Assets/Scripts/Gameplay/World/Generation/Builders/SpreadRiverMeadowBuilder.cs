using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    // Sculpt the bank before spawning the first floor. Spend the original
    // water and reeds exactly once. The native allocator still owns the
    // watering margin, its quantity and the final route and receipt checks.
    internal sealed class SpreadRiverMeadowBuilder : IZoneBuilder
    {
        internal const string Channel="Spread.Reach", PathKey="Spread.ReedPath", Reed="Spread.Rushes", Draw="Spread.DrawStone";
        readonly SpreadCompositionBuilder terrain;
        readonly OverworldZoneManager manager;
        readonly SpreadExplorationPlan manifest;
        SpreadCompositionPlan completed;
        public string Name=>"SpreadRiverMeadow";
        public int Priority=>4310;

        internal SpreadRiverMeadowBuilder(OverworldZoneManager manager,SpreadCompositionBuilder terrain)
        {this.manager=manager;this.terrain=terrain;manifest=manager.Exploration;}

        internal static bool Eligible(SpreadExplorationEntry e)
            => e.Topology!=SpreadExplorationTopology.Legacy
                && e.Family is SpreadExplorationFamily.None or SpreadExplorationFamily.WateringMargin
                && e.ZoneID is not ("Overworld.11.9.0" or "Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0")
                && e.ZoneID!=ReferenceGladePlan.ZoneID && SpreadCompositionPlan.IsWildernessZone(e.ZoneID)
                && FormationSelector.For(BiomeType.Spread,e.ZoneID)==Formation.RiverMeadow;

        // Wear follows the actual destination, after a source has been
        // accepted or declined. Never reserve or change a work cell here.
        public bool BuildZone(Zone z,EntityFactory f,Random rng)
        {
            var p=terrain.Plan;
            if(p?.River==null||p==completed||z==null||terrain.SourceZone!=z||manager.Factory!=f
                ||p.ZoneID!=z.ZoneID||p.Seed!=manager.WorldSeed||manifest!=manager.Exploration
                ||!manifest.TryGetGenerationEntry(manager,z,out var entry)||!Eligible(entry)||entry.Topology!=p.Topology)return true;
            completed=p;
            p.River.Walk(z,p);
            z.PendingWillowbank=p;
            return true;
        }

        internal sealed class Bank : SpreadFootpaths
        {
            internal readonly int Shape;
            internal readonly bool[,] Water=new bool[W,H];
            internal readonly string[,] Plant=new string[W,H];
            readonly int[] shore=new int[W];
            readonly int inward,center;
            readonly bool twin;

            internal Bank(SpreadCompositionPlan p,bool south)
            {
                inward=south?-1:1;
                twin=p.Topology!=SpreadExplorationTopology.BankCrossing;
                Shape=twin?2:1;
                int reeds=0;
                // Measure from the meadow, so either shore can face the sun.
                // A ford or existing clearing always interrupts the profile.
                var shelf=new List<int>();
                var dry=new bool[W,H];
                for(int x=2;x<W-2;x++)
                {
                    for(int i=2;i<H-2;i++)
                    {
                        int y=south?H-1-i:i;
                        Water[x,y]=p.IsWater(x,y);
                        if(Water[x,y])shore[x]=y;
                        string bp=p.ObjectAt(x,y);
                        if(bp=="Reeds")reeds++;
                        else Plant[x,y]=bp;
                        dry[x,y]=!p.IsApproach(x,y)&&!p.IsLawn(x,y)&&Plant[x,y]==null;
                    }
                    int far=shore[x]-2*inward;
                    if(shore[x]!=0&&Water[x,far])shelf.Add(x);
                }

                // Choose an uninterrupted reach with room for one scooped
                // beach or two short inlets separated by an open grass tongue.
                int Depth(int offset)
                {
                    if(twin)return offset switch
                    {
                        -5 or -2 or 5=>1,
                        -4 or 2 or 4=>2,
                        -3=>3,
                        3=>4,
                        _=>0
                    };
                    int d=Math.Abs(offset);
                    return d<3?3:d<5?2:d==5?1:0;
                }
                int best=int.MinValue;
                for(int c=11;c<W-11;c++)
                {
                    int score=-Math.Abs(c-40);
                    for(int x=c-5;x<=c+5;x++)
                    {
                        if(shore[x]==0){score-=80;continue;}
                        for(int n=1;n<=Depth(x-c);n++)
                        {
                            if(!dry[x,shore[x]+n*inward])break;
                            score+=4;
                        }
                    }
                    if(score>best){center=c;best=score;}
                }
                // Borrow only the outside row of a three-deep reach. Keep
                // both remaining rows and never dig through a reserved route.
                shelf.Sort((a,b)=>Math.Abs(a-center)!=Math.Abs(b-center)
                    ? Math.Abs(a-center).CompareTo(Math.Abs(b-center)):a.CompareTo(b));
                int spent=0;
                for(int depth=1;depth<=4;depth++)
                for(int x=center-5;x<=center+5&&spent<shelf.Count;x++)
                {
                    if(shore[x]==0||Depth(x-center)<depth)continue;
                    int y=shore[x]+inward;
                    if(!dry[x,y])continue;
                    int donor=shelf[spent++];
                    // A donor may already have an extended inner shore.
                    int far=shore[donor];
                    while(Water[donor,far-inward])far-=inward;
                    Water[donor,far]=false;
                    Water[x,y]=true;
                    shore[x]=y;
                }

                // Keep a reed wall on the far side, short fans at the bends
                // and open tread at the two tips. Rank ties in tile order.
                var candidates=new List<(int score,int tile)>();
                for(int x=4;x<W-4;x++)
                {
                    if(shore[x]==0)continue;
                    int far=shore[x];
                    while(Water[x,far-inward])far-=inward;
                    for(int y=2;y<H-2;y++)
                    {
                        if(!dry[x,y]||Water[x,y])continue;
                        int d=Math.Abs(x-center);
                        bool near=(y-shore[x])*inward>0;
                        int gap=Math.Abs(y-(near?shore[x]:far));
                        int group=(x+Math.Abs(p.Seed%7)+(near?4:0)+x/11)%9;
                        int score=gap*6+(group<5?0:7)+(near?2:0);
                        if(near && (twin ? d<=2||d==4 : d<=3))score+=40;
                        if(near && d is 6 or 7 or 8)score-=7;
                        candidates.Add((score,y*W+x));
                    }
                }
                candidates.Sort();
                for(int i=0;i<reeds;i++)
                {
                    int k=candidates[i].tile;
                    Plant[k%W,k/W]="Reeds";
                }
            }

            internal void Walk(Zone zone,SpreadCompositionPlan p)
            {
                var land=new SpreadWildernessSituationBuilder.Geometry(zone,new HashSet<Entity>());
                int source=-1;
                var stops=new List<(int cell,int value)>();
                for(int y=2;y<H-2;y++)for(int x=2;x<W-2;x++)
                {
                    int k=y*W+x;
                    var cell=zone.GetCell(x,y);
                    foreach(var e in cell.Occupants)
                    {
                        if(e.BlueprintName=="SpreadDrawPoint")
                        {
                            source=k;
                            // The finite owner is sealed by the bank receipt.
                            // Only its ground can carry the new illustration.
                            foreach(var floor in cell.Occupants)
                                if(floor.BlueprintName=="Grass")floor.SetIntProperty(Draw,1);
                        }
                        if(e.BlueprintName=="RiverShrine")stops.Add((k,80));
                        if(e.BlueprintName is "HollowStump" or "Crate" or "Sack" or "BerryBush" or "StrongBox" or "StairsDown")
                            stops.Add((k,0));
                    }
                    grass[k]=!cell.IsInterior&&!p.IsLawn(x,y)&&!Water[x,y]&&cell.Occupants.Count==1
                        &&cell.Occupants[0].BlueprintName=="Grass"&&zone.TileState.Get(x,y) is not {IsEmpty:false}
                        &&land.BorderReach[x,y];
                }
                MainClearing();

                // One walk between two usable destinations. Never connect a
                // list of scenic waypoints, or trace both sides of a spit.
                // Prefer a cardinal step beside the owner, then a diagonal.
                int Beside(int at)
                {
                    if(at<0)return -1;
                    int chosen=-1,score=int.MaxValue;
                    for(int v=-1;v<=1;v++)for(int u=-1;u<=1;u++)
                    {
                        int k=at+v*W+u;
                        if(!grass[k])continue;
                        int d=4*(Math.Abs(u)+Math.Abs(v))-v*inward;
                        if(d<score){chosen=k;score=d;}
                    }
                    return chosen;
                }
                int Destination(int from)
                {
                    int best=int.MinValue,selected=-1;
                    foreach(var stop in stops)
                    {
                        int k=Beside(stop.cell);
                        if(k<0||k==from)continue;
                        int distance=from<0?0:Math.Abs(k%W-from%W)+Math.Abs(k/W-from/W);
                        if(from>=0&&distance<8)continue;
                        int score=stop.value-Math.Abs(k%W-center)-Math.Abs(k/W-12)
                            +Math.Min(distance,30);
                        if(score>best){selected=k;best=score;}
                    }
                    return selected;
                }
                int west=p.WestY*W+2,east=p.EastY*W+W-3;
                int start=Beside(source);
                if(start<0)start=Destination(-1);
                if(start<0)start=west;
                int end=Destination(start);
                if(end<0)end=start%W<W/2?east:west;
                if(Trace(start,end))Mark(zone,PathKey,false);
            }
        }
    }
}
