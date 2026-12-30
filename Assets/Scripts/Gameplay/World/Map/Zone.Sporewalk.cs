using System;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string SporeMarker="Grovelands.Sporewalk";
        internal GrovelandsCompositionPlan PendingWall;
        public bool HasSporewalk { get; private set; }

        internal void FinishSporewalk(ZoneManager world)
        {
            var site=PendingWall;
            PendingWall=null;
            if(site?.ZoneID!=ZoneID || UpperLayout!=null || site.Wall==null ||
                !GrovelandsCompositionPlan.IsWildernessZone(ZoneID)) return;
            new WallShelves(this,site).Fit(world);
        }

        // Fresh population only. Follow the living shelves from the dry side.
        // Keep the mushrooms, a strip alongside them and the breaches below.
        sealed class WallShelves
        {
            readonly Zone z;
            readonly GrovelandsCompositionPlan site;
            readonly FruitingWallPlan wall;
            readonly Cell start;
            readonly List<Cell> required=new(), camp=new(), visits=new();
            readonly List<Entity> stores=new();
            readonly List<Shelf> offers=new();
            readonly HashSet<Cell> dry;
            static readonly (int x,int y)[] Steps={(1,0),(-1,0),(0,1),(0,-1)};

            sealed class Shelf
            {
                internal Entity Store;
                internal Cell Home,Seat;
                internal List<Cell> Turf=new();
                internal (Cell top,Cell foot) A,B;
                internal int Score;
            }

            internal WallShelves(Zone zone,GrovelandsCompositionPlan plan)
            {
                z=zone;
                site=plan;
                wall=plan.Wall;
                start=z.GetCell(0,site.WestY);
                dry=z.SurfaceReach(start,dry:true,groundOnly:true);
            }

            static int Distance(Cell a,Cell b)=>Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);
            bool Plain(Cell c)=>c!=null && !c.IsInterior && c.Objects[0].BlueprintName=="Grass" &&
                z.TileState.Get(c.X,c.Y) is not { IsEmpty:false };
            bool Open(Cell c)=>c!=null && dry.Contains(c) && c.Objects.Count==1 && c.Occupants.Count==1 && Plain(c);
            bool Edge(Cell c)=>c!=null && c.X>=3 && c.Y>=2 && c.X<Width-3 && c.Y<Height-2 &&
                !wall.Reserved(c.X,c.Y) && (c.X!=Width/2 || c.Y!=Height/2);

            bool BehindFace(Cell c)
            {
                bool Face(int x,int y)=>z.GetCell(x,y)?.Objects.Exists(e=>e.BlueprintName=="FruitingBody")==true;
                foreach(var d in Steps)
                {
                    int x=c.X+2*d.x,y=c.Y+2*d.y;
                    if(Face(x,y) && Face(x+d.y,y+d.x) && Face(x-d.y,y-d.x)) return true;
                }
                return false;
            }

            // Population can cut off a rolled mouth or stand right on it.
            // Only adjust a fresh, matched connector before its cave exists.
            // Both registry lists hold the same edge. Keep both ends aligned.
            Cell Descent(Entity stairs,ZoneManager world)
            {
                var c=z.GetEntityCell(stairs);
                if(dry.Contains(c) || world==null) return c;
                var below=WorldMap.GetZoneBelow(z.ZoneID);
                if(below==null || world.CachedZones.ContainsKey(below)) return c;
                var link=world.GetConnections(z.ZoneID).Find(e=>e.Type=="StairsDown" &&
                    e.SourceZoneID==z.ZoneID && e.TargetZoneID==below &&
                    e.SourceX==c.X && e.SourceY==c.Y && e.TargetX==c.X && e.TargetY==c.Y);
                if(link==null) return c;
                for(int r=1;r<=4;r++)
                for(int y=c.Y-r;y<=c.Y+r;y++)
                for(int x=c.X-r;x<=c.X+r;x++)
                {
                    if(x<3 || y<3 || x>=Width-3 || y>=Height-3 || z.GenReservedCells.Contains((x,y))) continue;
                    var next=z.GetCell(x,y);
                    if(Distance(c,next)!=r || !Open(next) || !z.PlaceEntity(stairs,next)) continue;
                    link.SourceX=link.TargetX=x;
                    link.SourceY=link.TargetY=y;
                    return next;
                }
                return c;
            }

            internal void Fit(ZoneManager world)
            {
                if(start.BlocksMovement() || z.TileState.Get(start.X,start.Y) is { IsEmpty:false }) return;
                required.Add(z.GetCell(Width-1,site.EastY));
                required.Add(z.GetCell(site.NorthX,0));
                required.Add(z.GetCell(site.SouthX,Height-1));
                var descents=new List<Entity>();
                foreach(var e in z.GetReadOnlyEntities())
                {
                    if(e.HasPart<StairsDownPart>()) descents.Add(e);
                    if(e.BlueprintName=="Bedroll") camp.Add(z.GetEntityCell(e));
                    if(e.BlueprintName is "ChoirTendril" or "SmithAnvil" or "Warhammer" or "Bedroll")
                        visits.Add(z.GetEntityCell(e));
                    if(e.BlueprintName is "HollowLog" or "WovenBasket" or "Sack") stores.Add(e);
                }
                foreach(var stairs in descents) required.Add(Descent(stairs,world));
                if(required.Exists(c=>!dry.Contains(c))) return;
                if(TryOffers(false)) return;
                // Only try short turns in a crowded thicket.
                // Leave at least one log behind a cuttable mushroom face.
                TryOffers(true);
            }

            bool TryOffers(bool tight)
            {
                offers.Clear();
                bool guarded=false;
                foreach(var item in stores)
                {
                    var c=z.GetEntityCell(item);
                    if(item.GetPart<ContainerPart>()?.Contents.Count is not >0 ||
                        c.Objects.Count!=2 || c.Occupants.Count!=2 || !Plain(c) ||
                        camp.Exists(b=>Distance(c,b)<=2)) continue;
                    if(item.BlueprintName=="HollowLog" && BehindFace(c))
                    {
                        if(!tight || !guarded)
                        {
                            guarded=true;
                            continue;
                        }
                    }
                    FindSeats(item,c,tight);
                }
                offers.Sort((a,b)=>b.Score.CompareTo(a.Score));
                foreach(var a in offers)
                {
                    // A second work site belongs to a different bend and
                    // leaves a third cache available in the low country.
                    if(stores.Count>=3 && a.Turf.Count>=12)
                    foreach(var b in offers)
                    {
                        if(b.Store==a.Store || b.Turf.Count<10 || Distance(a.Seat,b.Seat)<17) continue;
                        if(Install(a,b)) return true;
                    }
                    if(Install(a,null)) return true;
                }
                return false;
            }

            // Search along actual dry steps. A stash can move around
            // a tree but never teleport through a wall to another pocket.
            void FindSeats(Entity item,Cell home,bool tight)
            {
                var visit=new List<(Cell cell,int distance)>{(home,0)};
                var seen=new HashSet<Cell>{home};
                int first=offers.Count;
                // Twin forks can force a long detour around a bend. Search
                // one short map dimension at most, only on the rescue pass.
                int limit=!tight ? 4 : site.Site.Current ? Height : 7;
                for(int i=0;i<visit.Count;i++)
                {
                    var (seat,distance)=visit[i];
                    if(Edge(seat) && wall.Distance(seat.X,seat.Y)<=(item.BlueprintName=="HollowLog"?4:5) &&
                        (item.BlueprintName!="HollowLog" || !BehindFace(seat)) &&
                        (seat==home || Open(seat)))
                    {
                        for(int shape=0;shape<(tight?13:5);shape++)
                        for(int sign=-1;sign<=1;sign+=2)
                            Offer(item,home,seat,distance,shape,sign);
                        if(offers.Count-first>=(tight?48:12)) return;
                    }
                    if(distance==limit) continue;
                    foreach(var d in Steps)
                    {
                        var n=z.GetCell(seat.X+d.x,seat.Y+d.y);
                        if(dry.Contains(n) && seen.Add(n)) visit.Add((n,distance+1));
                    }
                }
            }

            void Offer(Entity item,Cell home,Cell seat,int distance,int shape,int sign)
            {
                // Flatten along the tangent to the nearest mushroom run.
                // Crescents get a concave inside edge. Staggered runs
                // carry the upper aisle diagonally from one turn to the next.
                int x=seat.X,y=seat.Y;
                bool vertical=wall.Distance(x-1,y)!=wall.Distance(x+1,y) &&
                    wall.Distance(x,y-1)==wall.Distance(x,y+1);
                bool arc=((site.WorldX+site.WorldY+site.Seed)&1)==0;
                int reach=site.Character=="young fringe"?5:7;
                int skew=site.Roll(x,y,213)%5-2;
                bool Fits(Cell c)
                {
                    int u=vertical?c.Y-y:c.X-x, v=sign*(vertical?c.X-x:c.Y-y);
                    if(shape>=5)
                    {
                        if(shape>=9) (u,v)=(v,u);
                        int alongEdge=u+(shape-5)%4;
                        return alongEdge>=0 && alongEdge<5 && v>=0 && v<=1;
                    }
                    if(shape>=3)
                    {
                        int end=(shape==3?u:-u);
                        return end>=0 && end<=6 && v>=-1 && v<=2 && end+Math.Abs(v)<=7;
                    }
                    if(shape==2) return Math.Abs(u)<=3 && v>=0 && v<=2 && Math.Abs(u)+v<=4;
                    if(shape==1) return u>=-2 && u<=6 && v>=-2 && v<=2 && Math.Abs(u-2)+Math.Abs(v)<=5;
                    int along=u-skew;
                    int bend=arc?along*along/12:along/3;
                    return Math.Abs(along)<=reach && v>=bend-2 && v<=bend+2 &&
                        Math.Abs(along)+Math.Abs(v-bend)<=reach+1;
                }
                var s=new Shelf{Store=item,Home=home,Seat=seat};
                var cells=new HashSet<Cell>{seat};
                s.Turf.Add(seat);
                for(int i=0;i<s.Turf.Count;i++)
                {
                    var c=s.Turf[i];
                    foreach(var d in Steps)
                    {
                        var n=z.GetCell(c.X+d.x,c.Y+d.y);
                        if(cells.Contains(n) || !Edge(n) || !Fits(n) || n!=home && !Open(n)) continue;
                        cells.Add(n);
                        s.Turf.Add(n);
                    }
                }
                // The drawn cap extends north by one tile. Keep actual
                // ground objects visible and trim straggling single squares.
                for(int i=s.Turf.Count-1;i>=0;i--)
                {
                    var c=s.Turf[i];
                    var behind=z.GetCell(c.X,c.Y-1);
                    if(cells.Contains(behind) || behind==home || Open(behind)) continue;
                    if(c==seat) return;
                    s.Turf.RemoveAt(i); cells.Remove(c);
                }
                for(int i=s.Turf.Count-1;i>0;i--)
                {
                    var c=s.Turf[i];
                    int joins=0;
                    foreach(var d in Steps) if(cells.Contains(z.GetCell(c.X+d.x,c.Y+d.y))) joins++;
                    if(joins>=2) continue;
                    s.Turf.RemoveAt(i); cells.Remove(c);
                }
                if(cells.Count<7) return;
                var exits=new List<(Cell top,Cell foot)>();
                foreach(var c in s.Turf)
                {
                    if(c==seat) continue;
                    foreach(var d in Steps)
                    {
                        if(d.y<0) continue;
                        var inner=z.GetCell(c.X-d.x,c.Y-d.y);
                        var foot=z.GetCell(c.X+d.x,c.Y+d.y);
                        var beyond=z.GetCell(c.X+2*d.x,c.Y+2*d.y);
                        if(!cells.Contains(inner) || inner==seat || !Open(foot) || cells.Contains(foot) ||
                            !Open(beyond) || cells.Contains(beyond)) continue;
                        exits.Add((c,foot));
                    }
                }
                int best=0;
                for(int i=0;i<exits.Count;i++)
                for(int j=0;j<i;j++)
                {
                    var a=exits[i]; var b=exits[j];
                    if(Distance(a.foot,b.foot)<2 || Distance(a.top,b.top)<2) continue;
                    int score=Distance(a.foot,b.foot)+Distance(a.top,b.top);
                    if(a.top.X-a.foot.X!=b.top.X-b.foot.X) score+=4;
                    if(a.top.Y!=a.foot.Y || b.top.Y!=b.foot.Y) score+=2;
                    if(score<=best) continue;
                    best=score;s.A=a;s.B=b;
                }
                if(best==0) return;
                s.Score=best+cells.Count+(item.BlueprintName=="HollowLog"?65:0)-distance*4;
                offers.Add(s);
            }

            bool Install(Shelf a,Shelf b)
            {
                var plan=new UpperLevelLayout();
                var lift=new List<Entity>();
                bool Place(Shelf s)
                {
                    foreach(var c in s.Turf)
                    {
                        if(s==b && a.Turf.Exists(other=>Math.Abs(other.X-c.X)<=1 && Math.Abs(other.Y-c.Y)<=1)) return false;
                        if(!plan.TryAddSurface(c.X,c.Y,UpperSupport.Solid)) return false;
                    }
                    lift.Add(s.Store);
                    bool Link((Cell top,Cell foot) f)=>plan.TryAddStair(f.foot.X,f.foot.Y,f.top.X,f.top.Y);
                    return Link(s.A) && Link(s.B);
                }
                if(!Place(a) || b!=null && !Place(b) || !z.InstallUpperLevel(plan,false,lift)) return false;
                Cell Top(Cell c)=>z.GetCell(c.X,c.Y,WalkLevel.Upper);
                bool accepted=false;
                try
                {
                    if(!z.PlaceEntity(a.Store,Top(a.Seat)) || b!=null && !z.PlaceEntity(b.Store,Top(b.Seat))) return false;
                    var low=z.SurfaceReach(start,dry:true,groundOnly:true);
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    foreach(var c in required) if(!low.Contains(c)) return false;
                    bool Beside(Cell c,HashSet<Cell> route)
                    {
                        foreach(var d in Steps) if(route.Contains(z.GetCell(c.X+d.x,c.Y+d.y,c.Level))) return true;
                        return false;
                    }
                    // A speaker may stand in the final notch between two
                    // trunks. A shelf cannot claim the only conversation tile.
                    foreach(var c in visits) if(!Beside(c,low)) return false;
                    foreach(var store in stores)
                    {
                        var c=z.GetEntityCell(store);
                        if(c.Level==WalkLevel.Ground && !Beside(c,low)) return false;
                    }
                    bool Check(Shelf s)
                    {
                        if(!s.Home.IsFoundation && !low.Contains(s.Home)) return false;
                        var high=z.SurfaceReach(Top(s.A.top),sameLevel:true);
                        if(!Beside(Top(s.Seat),high)) return false;
                        int count=0;
                        foreach(var c in s.Turf)
                        {
                            var u=Top(c);
                            if(u.BlocksMovement()) continue;
                            if(!high.Contains(u)) return false;
                            count++;
                        }
                        if(high.Count!=count) return false;
                        bool Flight((Cell top,Cell foot) f)
                        {
                            var t=Top(f.top);
                            var g=f.foot;
                            return low.Contains(g) && low.Contains(z.GetCell(2*g.X-t.X,2*g.Y-t.Y)) &&
                                high.Contains(z.GetCell(2*t.X-g.X,2*t.Y-g.Y,WalkLevel.Upper)) &&
                                z.StepDestination(g,t.X,t.Y)==t && z.StepDestination(t,g.X,g.Y)==g;
                        }
                        return Flight(s.A) && Flight(s.B);
                    }
                    if(!Check(a) || b!=null && !Check(b)) return false;
                    foreach(var p in plan.Supports)
                        z.GetCell(p.Key.x,p.Key.y).Objects[0].SetIntProperty(SporeMarker,1);
                    z.RegisterSurfaceAccess(plan,spore:true);
                    accepted=true;
                    Diag.Record("worldgen","SporewalkOpened",payload:new {zoneId=z.ZoneID,cells=plan.Count,banks=b==null?1:2});
                    return true;
                }
                finally
                {
                    if(!accepted)
                    {
                        z.RemoveUnoccupiedSurface(plan);
                        if(z.GetEntityCell(a.Store)!=a.Home) z.PlaceEntity(a.Store,a.Home);
                        if(b!=null && z.GetEntityCell(b.Store)!=b.Home) z.PlaceEntity(b.Store,b.Home);
                    }
                }
            }
        }
    }
}
