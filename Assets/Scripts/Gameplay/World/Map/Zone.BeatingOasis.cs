using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    // Three pockets of fresh water in the Barrens. The address selects an
    // entirely different basin, before the seed chooses a free hollow. No
    // new biome, encounter table, permanent source or hospitality service.
    internal static class BeatingOasis
    {
        internal const string Mark="Beating.Oasis", Bank="Beating.Bank";
        internal const string Blueprint="WaterPuddle";
        internal static int Site(string id)=>id switch
        {
            "Overworld.1.16.0"=>1,
            "Overworld.9.16.0"=>2,
            "Overworld.14.19.0"=>3,
            _=>0
        };

        // Mark only a real pool on its original square. A carried or poured
        // liquid, an old unmarked save and the salt pans cannot opt in.
        internal static int Key(int site,int x,int y)=>site*Zone.Height*Zone.Width+y*Zone.Width+x;
        internal static bool At(Entity owner,Cell cell)=>Holds(owner,cell) && owner.GetPart<LiquidPoolPart>().Volume>0;
        internal static bool Holds(Entity owner,Cell cell)
        {
            if (owner?.BlueprintName!=Blueprint || cell==null || cell.Level!=WalkLevel.Ground ||
                cell.ParentZone is not Zone zone || owner.SpatialZone!=zone || zone.GetEntityCell(owner)!=cell) return false;
            int site=Site(zone.ZoneID);
            return site>0 && owner.GetIntProperty(Mark)==Key(site,cell.X,cell.Y)
                && owner.GetPart<LiquidPoolPart>() is { LiquidId:"water",Volume:>=0 } pool && pool.ParentEntity==owner;
        }

        // Treat the open ends and the dry part inside the bend as part of
        // the silhouette. A small hollow gets a smaller, intact outline.
        // A hand cut of the long southern hollow for its smallest size.
        // Downsampling the wide fork here can leave a needle of dry sand.
        internal static readonly string[] Shallows=
        {
            ".###........",
            "#####..####.",
            "..##########",
            "......####.."
        };
        internal static readonly string[] Narrow={".####...", "########","....###."};
        internal static readonly string[][] Basins=
        {
            null,
            new[] {
                ".....#########...",
                "...##############",
                ".###########.....",
                "#######..........",
                "######...........",
                ".#########.......",
                "...#############.",
                ".......#######..."
            },
            new[] {
                ".........###..",
                "......########",
                ".....#########",
                ".....########.",
                "......######..",
                "..###..###....",
                ".########.....",
                "########......",
                "#######.......",
                "..###........."
            },
            new[] {
                "..###...............",
                ".######......####...",
                "########....#######.",
                ".###################",
                "...#################",
                ".........########...",
                "...........###......"
            }
        };
    }

    public partial class Zone
    {
        internal BeatingCompositionPlan PendingOasis;

        // Run once, after all residents, seasonal finds, cave approaches,
        // stairs and upper supports. Never move or clear an existing owner.
        internal void FinishOasis(OverworldZoneManager world)
        {
            var plan=PendingOasis;
            PendingOasis=null;
            int site=BeatingOasis.Site(ZoneID);
            if(site==0 || plan==null || plan.ZoneID!=ZoneID || plan.Seed!=world.WorldSeed ||
                plan.Formation!=Formation.WindBarrens || !BeatingCompositionPlan.IsWildernessZone(ZoneID) ||
                LairStacks.HasSavedColumn(world,ZoneID) ||
                world.Factory?.Blueprints?.ContainsKey(BeatingOasis.Blueprint)!=true) return;
            var p=WorldMap.FromZoneID(ZoneID);
            if(world.WorldMap.GetBiome(p.x,p.y)!=BiomeType.Beating || world.WorldMap.GetPOI(p.x,p.y)!=null) return;
            var hollow=OasisHollow(plan,site);
            if(hollow==null) return;

            // Divide one ordinary puddle's stock between its squares rather
            // than granting its full volume to every square of a lake.
            var factory=world.Factory;
            var water=new Entity[hollow.Count];
            int stock=0;
            for (int i=0;i<water.Length;i++)
            {
                var cell=hollow[i];
                var e=factory.CreateEntity(BeatingOasis.Blueprint);
                if(e?.GetPart<PhysicsPart>() is not { Solid:false,Takeable:false } || e.HasTag("Solid")
                    || e.GetPart<LiquidPoolPart>() is not { LiquidId:"water" } pool ||
                    e.GetPart<RenderPart>() is not { RenderString:"~" } || !e.HasPart<ThermalPart>()) return;
                if(i==0) stock=pool.Volume;
                if(stock<water.Length || pool.Volume!=stock) return;
                pool.Volume=stock/water.Length + (i<stock%water.Length ? 1 : 0);
                e.SetIntProperty(BeatingOasis.Mark,BeatingOasis.Key(site,cell.X,cell.Y));
                water[i]=e;
            }
            DressBank(hollow,water,site);
            for(int i=0;i<water.Length;i++)
            {
                if(AddEntity(water[i],hollow[i].X,hollow[i].Y)) continue;
                for(int j=i-1;j>=0;j--) RemoveEntity(water[j]);
                return;
            }
        }

        // The marked water square is the pivot of a fan, never a separate
        // source of cover or fruit. Reserve its two rows visually at birth.
        // Keep the open beach on the other side of the water.
        void DressBank(List<Cell> bed,Entity[] water,int site)
        {
            var used=new HashSet<Cell>();
            var wet=new HashSet<Cell>(bed);
            bool Has(int x,int y)=>wet.Contains(GetCell(x,y));
            int lo=Width,hi=0,top=Height,bottom=0;
            foreach(var c in bed)
            {
                lo=Math.Min(c.X,lo);hi=Math.Max(c.X,hi);
                top=Math.Min(c.Y,top);bottom=Math.Max(c.Y,bottom);
            }
            bool Free(Cell c)
            {
                if(used.Contains(c))return false;
                if(wet.Contains(c))return true;
                if(c.IsFoundation || c.IsInterior || c.Objects.Count!=1 || GetCell(c.X,c.Y,WalkLevel.Upper)!=null
                    || TileState.Get(c.X,c.Y) is {IsEmpty:false} || GenReservedCells.Contains((c.X,c.Y)))return false;
                return c.Objects[0].GetIntProperty(BeatingPassageBuilder.Trace)==0 && BeatingWildGround.Bed(c)!=null;
            }
            int count=bed.Count>=55 ? 4 : bed.Count>=29 ? 3 : 2;
            for(int slot=0;slot<count;slot++)
            {
                var (u,v)=(site,slot) switch
                {
                    (1,0)=>(lo+3,top+1), (1,1)=>(lo+1,(top+bottom)/2),
                    (1,2)=>(lo+6,top), (1,3)=>(lo+2,bottom-2),
                    (2,0)=>(hi-2,top+1), (2,1)=>(lo+1,bottom-2),
                    (2,2)=>(hi-1,top+2), (2,3)=>(hi-5,top),
                    (3,0)=>(lo+2,top+1), (3,1)=>(hi-2,top+2),
                    _=>(lo+4,top+3)
                };
                int best=-1,cost=int.MaxValue;
                for(int i=0;i<bed.Count;i++)
                {
                    int x=bed[i].X,y=bed[i].Y;
                    if(!Has(x-1,y) || !Has(x+1,y))continue;
                    int price=(x-u)*(x-u)+2*(y-v)*(y-v)+(Has(x,y-1)?(Has(x-2,y)&&Has(x+2,y)?14:6):0)+(y==bottom?16:0);
                    if(price>=cost || price>22)continue;
                    bool clear=true;
                    for(int j=y-1;j<=y;j++)
                    for(int k=x-1;k<=x+1;k++)
                        if(!Free(GetCell(k,j)))clear=false;
                    if(clear){cost=price;best=i;}
                }
                if(best<0)continue;
                var foot=bed[best];
                for(int j=foot.Y-1;j<=foot.Y;j++)
                for(int k=foot.X-1;k<=foot.X+1;k++) used.Add(GetCell(k,j));
                water[best].SetIntProperty(BeatingOasis.Bank,slot switch
                {
                    0=>1, 1=>site==2?3:2, 2=>site==2?2:3, _=>3
                });
            }
            for(int i=0;i<bed.Count;i++)
            {
                int x=bed[i].X,y=bed[i].Y;
                if(used.Contains(bed[i]) || y==bottom)continue;
                bool left=!Has(x-1,y),right=!Has(x+1,y);
                if(left && right || !left && !right && Has(x,y-1))continue;
                if(site==1 && x>lo+(hi-lo)/2 || site==2 && x<hi-(hi-lo)/2 && y<bottom-2) continue;
                int n=(x*149+y*73+site*67+x*y*23)%13;
                if(n<7)water[i].SetIntProperty(BeatingOasis.Bank,4+(left?0:right?2:4)+(x+y)%2);
            }
        }

        List<Cell> OasisHollow(BeatingCompositionPlan plan,int site)
        {
            bool[,] usable=new bool[Width,Height];
            var reference=GetCell(0,plan.WestY);
            var before=SurfaceReach(reference,dry:true,groundOnly:true);
            for(int y=2;y<Height-2;y++)
            for(int x=3;x<Width-3;x++)
            {
                if(plan.IsApproach(x,y) || GenReservedCells.Contains((x,y)) || x==40 && y==12 ||
                    Math.Abs(x-plan.FocalX)+Math.Abs(y-plan.FocalY)<=4 ||
                    GetCell(x,y,WalkLevel.Upper)!=null || TileState.Get(x,y) is {IsEmpty:false}) continue;
                var c=GetCell(x,y);
                if(c.IsInterior || c.IsFoundation || c.Objects.Count!=1 || !before.Contains(c)) continue;
                var sand=c.Objects[0];
                usable[x,y]=sand.BlueprintName=="Sand" && !sand.HasTag("Solid") &&
                    sand.GetIntProperty(BeatingPassageBuilder.Surface)!=(int)BeatingSurface.Track &&
                    sand.GetIntProperty(BeatingPassageBuilder.Trace)==0 &&
                    sand.GetIntProperty(Ironstone)==0 && BeatingWildGround.Bed(c)==sand;
            }
            var template=BeatingOasis.Basins[site];
            int tw=template[0].Length,th=template.Length;
            var (cx,cy)=site switch { 1=>(14,11),2=>(65,7),_=>(43,18) };
            var (minX,maxX)=site switch { 1=>(9,23),2=>(57,70),_=>(29,56) };
            var random=new Random(unchecked(plan.Seed*137 ^ site*1277 ^ 0x2d9f71));
            cx+=random.Next(-3,4);
            cy+=random.Next(-1,2);
            // Score complete silhouettes first. Favor a wide approach, then
            // vary the centering within the site's reserved third. A dry
            // proof vetoes even a beautiful hollow that cuts off a landing.
            var options=new List<(int score,int x,int y,int w,int h)>();
            bool Wet(int u,int v,int w,int h)=>(site,w,h) switch
            {
                (3,8,3)=>BeatingOasis.Narrow[v][u]=='#',
                (3,12,4)=>BeatingOasis.Shallows[v][u]=='#',
                _=>template[(2*v+1)*th/(2*h)][(2*u+1)*tw/(2*w)]=='#'
            };
            for(int scale=10;scale>=4;scale--)
            {
                int w=(tw*scale+5)/10,h=(th*scale+5)/10;
                for(int y=2;y+h<=Height-2;y++)
                for(int x=minX-w/2;x<=maxX-w/2;x++)
                {
                    if(x<3 || x+w>Width-3) continue;
                    int m=x+w/2,n=y+h/2;
                    if(site==2 && n>13 || site==3 && n<13)continue;
                    int dx=m-cx,dy=n-cy;
                    int score=scale*55-dx*dx-3*dy*dy;
                    bool ok=true;
                    for(int v=0;v<h && ok;v++)
                    for(int u=0;u<w;u++)
                    {
                        if(!Wet(u,v,w,h))continue;
                        if(!usable[x+u,y+v]){ok=false;break;}
                        if(u==0 || v==0 || u==w-1 || v==h-1)
                        {
                            if(!usable[x+u,y+v-1] || !usable[x+u,y+v+1])score-=2;
                        }
                    }
                    if(ok) options.Add((score,x,y,w,h));
                }
            }
            options.Sort((a,b)=>a.score!=b.score ? b.score.CompareTo(a.score) :
                a.w!=b.w ? b.w.CompareTo(a.w) : (a.y*Width+a.x).CompareTo(b.y*Width+b.x));
            foreach(var loc in options)
            {
                var bed=new List<Cell>();
                for(int v=0;v<loc.h;v++)
                for(int u=0;u<loc.w;u++)
                    if(Wet(u,v,loc.w,loc.h))bed.Add(GetCell(loc.x+u,loc.y+v));
                if(bed.Count>=12 && ClearBanks(reference,before,bed)) return bed;
            }
            return null;
        }

        // The proof is private. Never reserve, paint or temporarily obstruct
        // an existing square. Preserve every previously reachable dry cell
        // outside the basin, using the same four-way ground steps.
        bool ClearBanks(Cell start,HashSet<Cell> before,List<Cell> bed)
        {
            var blocked=new HashSet<Cell>(bed);
            var reached=new HashSet<Cell>{start};
            var pending=new Queue<Cell>();
            pending.Enqueue(start);
            while(pending.Count!=0)
            {
                var c=pending.Dequeue();
                void Visit(int x,int y)
                {
                    var next=StepDestination(c,x,y);
                    if(next!=null && before.Contains(next) && !blocked.Contains(next) && reached.Add(next))
                        pending.Enqueue(next);
                }
                Visit(c.X-1,c.Y);Visit(c.X+1,c.Y);Visit(c.X,c.Y-1);Visit(c.X,c.Y+1);
            }
            return reached.Count+bed.Count==before.Count;
        }
    }
}
