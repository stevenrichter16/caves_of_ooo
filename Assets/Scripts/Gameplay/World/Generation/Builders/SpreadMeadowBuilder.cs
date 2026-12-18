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

        sealed class Banks
        {
            const int W=Zone.Width,H=Zone.Height;
            readonly Zone zone;
            readonly SpreadCompositionPlan plan;
            readonly bool ring;
            readonly bool[] grass=new bool[W*H],path=new bool[W*H];
            readonly Entity[] flowers=new Entity[W*H];
            readonly List<int> beds=new List<int>();
            readonly int[] previous=new int[W*H];
            readonly Queue<int> queue=new Queue<int>();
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

            // Pick the nearest clear landing, then walk there through actual
            // turf. Never paint a route through the wall of a waysite.
            int Near(int x,int y)
            {
                for(int d=0;d<=8;d++)
                for(int v=-d;v<=d;v++)for(int u=-d;u<=d;u++)
                {
                    if(Math.Abs(u)+Math.Abs(v)!=d||(uint)(x+u)>=W||(uint)(y+v)>=H)continue;
                    int k=(y+v)*W+x+u;
                    if(grass[k])return k;
                }
                return -1;
            }

            bool Join(int from,int to)
            {
                if(from<0||to<0)return false;
                Array.Clear(previous,0,previous.Length);
                queue.Clear();queue.Enqueue(from);previous[from]=from;
                void Step(int at,int next)
                {
                    if(!grass[next]||previous[next]!=0)return;
                    previous[next]=at;queue.Enqueue(next);
                }
                while(queue.Count>0&&previous[to]==0)
                {
                    int k=queue.Dequeue();
                    int dx=to%W-k%W,dy=to/W-k/W;
                    int h=dx>=0?1:-1,v=dy>=0?W:-W;
                    // Follow the diagonal in short stair steps where space permits.
                    bool horizontal=Math.Abs(dx)*(Math.Abs(to/W-from/W)+1)>=Math.Abs(dy)*(Math.Abs(to%W-from%W)+1);
                    Step(k,k+(horizontal?h:v));Step(k,k+(horizontal?v:h));
                    Step(k,k-h);Step(k,k-v);
                }
                if(previous[to]==0)return false;
                for(int k=to;k!=from;k=previous[k])path[k]=true;
                path[from]=true;
                return true;
            }

            bool Trace(params int[] stops)
            {
                for(int i=1;i<stops.Length;i++)if(!Join(stops[i-1],stops[i]))return false;
                return true;
            }

            int Center(int x,int y,string landmark)
            {
                var item=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName==landmark)
                    .Select(e=>zone.GetEntityPosition(e)).OrderBy(p=>Math.Abs(p.x-x)+Math.Abs(p.y-y))
                    .ThenBy(p=>p.y*W+p.x).FirstOrDefault();
                return Math.Abs(item.x-x)+Math.Abs(item.y-y)<=7?Near(item.x-1,item.y):Near(x,y);
            }

            // The dry border flood admits diagonal travel and non-solid
            // shrubs. A footpath needs shared sides and clear grass all the
            // way through, including beside enclosed ruins.
            void MainClearing()
            {
                int label=0,biggest=0,size=0;
                for(int i=0;i<grass.Length;i++)
                {
                    if(!grass[i]||previous[i]!=0)continue;
                    int count=0;
                    label++;
                    void Visit(int k)
                    {
                        if(!grass[k]||previous[k]!=0)return;
                        previous[k]=label;queue.Enqueue(k);count++;
                    }
                    Visit(i);
                    while(queue.Count>0)
                    {
                        int k=queue.Dequeue();
                        Visit(k-1);Visit(k+1);Visit(k-W);Visit(k+W);
                    }
                    if(count>size){size=count;biggest=label;}
                }
                for(int i=0;i<grass.Length;i++)if(previous[i]!=biggest)grass[i]=false;
            }

            bool Trails()
            {
                MainClearing();
                if(ring)
                {
                    int west=Near(grove-17,12),stop=Center(grove+12,17,"Sack");
                    return Trace(west,Near(grove-11,8),Near(grove-2,7),Near(grove+8,10),stop,
                        Near(grove+4,20),Near(grove-8,20),Near(grove-15,17),west);
                }
                int fork=Near(rise-9,8),join=Near(rise+7,12);
                return Trace(Near(12,5),fork,Near(rise-2,8),join,Near(51,14),Near(68,10))
                    && Trace(fork,Near(rise-6,15),Near(rise,16),join);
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
                for(int k=0;k<path.Length;k++)
                {
                    if(!path[k])continue;
                    int mask=(path[k-W]?1:0)|(path[k+1]?2:0)|(path[k+W]?4:0)|(path[k-1]?8:0);
                    zone.GetCell(k%W,k/W).Occupants[0].SetIntProperty(PathKey,mask);
                    zone.GenReservedCells.Add((k%W,k/W));
                }
                return true;
            }
        }
    }
}
