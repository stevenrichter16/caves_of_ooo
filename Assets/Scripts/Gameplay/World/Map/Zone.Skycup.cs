using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string SkyMarker="Stump.Skycup";
        internal const string SummitCloth="Stump.SummitCloth";
        internal StumpCompositionPlan PendingSkycup;
        public bool HasSkycup { get; private set; }

        internal static bool SkyFoundation(Cell ground,Entity owner)
            => ground.Objects.Count==1 && owner?.BlueprintName=="TepuiStone" &&
               owner.GetIntProperty(SkyMarker)==1 && !owner.HasTag("Solid") &&
               !owner.HasTag("Creature") && owner.GetPart<PhysicsPart>() is {Solid:false};

        sealed class SummitShelf
        {
            internal readonly List<(int x,int y)> Cells=new();
            internal int X,Y,Left,Right,Score,Side;
            internal bool Camp;
            internal Cell Tank;
            internal int Front=>X+Side;
            internal int End=>Side>0?Left:Right;

            // Trim a narrow projection from its tip toward the spine only
            // if exposed ground connects back into the low route. Otherwise
            // the footprint would leave a trapped pocket at a dome or tree.
            internal bool Add(UpperLevelLayout plan,Zone zone,HashSet<Cell> low)
            {
                var keep=new HashSet<(int x,int y)>(Cells);
                bool Open(int x,int y)=>!keep.Contains((x,y)) && low.Contains(zone.GetCell(x,y));
                for(int i=Cells.Count-1;i>=0;i--)
                {
                    var (x,y)=Cells[i];
                    if(y==Y || Tank!=null && x==Tank.X && y==Tank.Y ||
                       keep.Contains((x-1,y)) || keep.Contains((x+1,y)))continue;
                    int outside=y+Math.Sign(y-Y);
                    if(!keep.Contains((x,outside)) && (Open(x,outside) || Open(x-1,y) || Open(x+1,y)))
                        keep.Remove((x,y));
                }
                foreach(var p in Cells)
                    if(keep.Contains(p) && !plan.TryAddSurface(p.x,p.y,UpperSupport.Solid))return false;
                return Camp
                    ? plan.TryAddStair(End-Side,Y,End,Y) && plan.TryAddStair(Front,Y+3,Front,Y+2)
                    : plan.TryAddStair(Left-1,Y,Left,Y) && plan.TryAddStair(Right+1,Y,Right,Y);
            }
        }

        // Fit to the live dry traverse after all habitats, actors and descents.
        // Keep the original tank, at its original horizontal address, in the
        // lee of the same tree or dome that sheltered it on the flat map.
        internal void FinishSkycup(EntityFactory factory)
        {
            var site=PendingSkycup;
            PendingSkycup=null;
            if(UpperLayout!=null || site==null || site.ZoneID!=ZoneID ||
               site.Band!=StumpBand.Summit || !StumpCompositionPlan.IsWildernessZone(ZoneID))return;
            var origin=GetCell(0,site.WestY);
            var before=SurfaceReach(origin,true,true);
            if(!before.Contains(GetCell(79,site.EastY)) || !before.Contains(GetCell(site.NorthX,0)) ||
               !before.Contains(GetCell(site.SouthX,24)) || !before.Contains(GetCell(site.FocalX,site.FocalY)))return;
            bool forest=site.Formation==Formation.RimForest;
            var (wx,wy,_)=WorldMap.FromZoneID(ZoneID);
            var open=new bool[Width,Height];
            var clear=new bool[Width,Height];
            var tanks=new List<Cell>();
            foreach(var cell in before)
            {
                int x=cell.X,y=cell.Y;
                if(x<1 || x>78 || y<1 || y>23 || cell.IsInterior ||
                   !cell.Objects.Exists(e=>e.BlueprintName=="TepuiStone"))continue;
                bool bare=cell.Objects.Count==1;
                clear[x,y]=bare;
                if(x<3 || x>76 || y<2 || y>21 || site.IsApproach(x,y) ||
                   x==40 && y==12 || x==site.FocalX && y==site.FocalY)continue;
                open[x,y]=bare;
                if(!bare && cell.Objects.Count==2 && cell.Objects.Exists(e=>
                   e.BlueprintName=="TankBrocchinia" && e.HasPart<WellPart>()))tanks.Add(cell);
            }
            // A sentinel retreats to its nearby ground-level rosette.
            // Keep that refuge on its own floor even if the tank is unoccupied.
            foreach(var actor in GetEntitiesWithTag("Creature"))
            {
                if(actor.BlueprintName!="BrocchiniaSentinel")continue;
                var at=GetEntityCell(actor);
                tanks.RemoveAll(c=>Math.Abs(c.X-at.X)<=2 && Math.Abs(c.Y-at.Y)<=2);
            }
            int Compare(SummitShelf a,SummitShelf b)
            {
                int rank=b.Score.CompareTo(a.Score);
                if(rank!=0)return rank;
                rank=(a.Y*Width+a.X).CompareTo(b.Y*Width+b.X);
                return rank!=0 ? rank : (a.Tank?.Y??0).CompareTo(b.Tank?.Y??0);
            }
            var sources=new List<SummitShelf>();
            foreach(var tank in tanks)
            {
                int x=tank.X,y=tank.Y;
                // A broad lee, a long windward spur, or a narrow ribbon
                // through the trees. Taper at both cuts and skirt obstacles.
                for(int row=y-1;row<=y+1;row++)
                {
                    if(row<2 || row>21 || row!=y && !open[x,row])continue;
                    int l=x,r=x;
                    while(l>3 && open[l-1,row] && x-l<(wx==4?5:10))l--;
                    while(r<76 && open[r+1,row] && r-x<(wy==2?6:11))r++;
                    while(l<x && (!clear[l-1,row] || !clear[l-2,row]))l++;
                    while(r>x && (!clear[r+1,row] || !clear[r+2,row]))r--;
                    if(l>=x || r<=x || r-l<5)continue;
                    var s=new SummitShelf{Tank=tank,X=x,Y=row,Left=l,Right=r};
                    for(int i=l;i<=r;i++)
                    {
                        int depth=Math.Min(i-l,r-i);
                        s.Cells.Add((i,row));
                        for(int d=-1;d<=1;d+=2)
                        {
                            int extent=forest?2:wy==4 && d<0?4:wx==4 && d>0?4:3;
                            if(Math.Abs(i-x)>4)extent--;
                            for(int j=1;j<=Math.Min(depth,extent);j++)
                            {
                                int b=row+d*j;
                                if(!open[i,b] && (i!=x || b!=y))break;
                                s.Cells.Add((i,b));
                            }
                        }
                    }
                    s.Score=s.Cells.Count+2*(r-l)+Math.Abs(x-40)/3;
                    sources.Add(s);
                }
            }
            if(sources.Count==0)return;
            sources.Sort(Compare);
            var stops=new List<SummitShelf>();
            for(int y=4;y<=19;y++)
            for(int x=6;x<=73;x++)
            {
                int side=wx==4 || wy==4?-1:1;
                int front=x+side;
                if(!clear[front,y+3] || !clear[front,y+4])continue;
                bool room=true;
                for(int i=x-2;i<=x+2 && room;i++)
                    for(int j=y-2;j<=y+2;j++)
                        if(!open[i,j]){room=false;break;}
                if(!room)continue;
                int l=x-2,r=x+2;
                while(open[l-1,y] && x-l<(forest?10:wy==2?8:5))l--;
                while(open[r+1,y] && r-x<(wx==4?10:wy==4?7:5))r++;
                if(side>0)while(l<x-2 && (!clear[l-1,y] || !clear[l-2,y]))l++;
                else while(r>x+2 && (!clear[r+1,y] || !clear[r+2,y]))r--;
                if(x-l<3 || r-x<3)continue;
                var s=new SummitShelf{Camp=true,X=x,Y=y,Left=l,Right=r,Side=side};
                for(int i=l;i<=r;i++)
                {
                    s.Cells.Add((i,y));
                    int width=Math.Min(i-l,r-i);
                    for(int d=-1;d<=1;d+=2)
                    {
                        int depth=Math.Abs(i-x)<=2 ? 2 : Math.Min(width,forest?1:d==side?3:2);
                        for(int j=1;j<=depth && open[i,y+d*j];j++)s.Cells.Add((i,y+d*j));
                    }
                }
                // Prefer a sheltered edge near the lower crossing.
                int near=0;
                foreach(var p in s.Cells)
                    if(!open[p.x,p.y-1] || !open[p.x,p.y+1])near++;
                s.Score=s.Cells.Count+near*2-Math.Abs(x-site.FocalX)/2-Math.Abs(y-site.FocalY);
                stops.Add(s);
            }
            stops.Sort(Compare);
            foreach(var source in sources)
            {
                int tries=0;
                foreach(var stop in stops)
                {
                    if(Math.Abs(stop.X-source.X)<13 && Math.Abs(stop.Y-source.Y)<10)continue;
                    if(stop.Right>=source.Left-2 && stop.Left<=source.Right+2 &&
                       Math.Abs(stop.Y-source.Y)<9)continue;
                    var plan=new UpperLevelLayout();
                    if(!source.Add(plan,this,before) || !stop.Add(plan,this,before))continue;
                    if(OpenSkycup(plan,stop,source.Tank,before,origin,factory,forest))return;
                    if(++tries>=5)break;
                }
            }
        }

        bool OpenSkycup(UpperLevelLayout plan,SummitShelf stop,Cell source,HashSet<Cell> before,
            Cell origin,EntityFactory factory,bool forest)
        {
            var cup=source.Objects.Find(e=>e.BlueprintName=="TankBrocchinia");
            if(cup==null)return false;
            var lift=new List<Entity>(plan.Count+1);
            foreach(var pair in plan.Supports)lift.AddRange(GetCell(pair.Key.x,pair.Key.y).Objects);
            if(!InstallUpperLevel(plan,false,lift))return false;
            bool keep=false;
            var added=new List<Entity>();
            const WalkLevel high=WalkLevel.Upper;
            bool Fixture(Entity e,int x,int y)
            {
                if(e==null || !AddEntity(e,x,y,high))return false;
                added.Add(e);
                return true;
            }
            try
            {
                var low=SurfaceReach(origin,true,true);
                foreach(var c in before)if(!c.IsFoundation && !low.Contains(c))return false;
                foreach(var c in UpperCells)
                    if(plan.TryStair(c.X,c.Y,out var foot) && !low.Contains(GetCell(foot.x,foot.y)))return false;
                foreach(var e in GetReadOnlyEntities())
                    if(e.HasPart<StairsDownPart>() && !low.Contains(GetEntityCell(e)))return false;
                if(!PlaceEntity(cup,GetCell(source.X,source.Y,high)))return false;
                int x=stop.X,y=stop.Y;
                var box=factory.CreateEntity("Crate");
                // Turn the back wall into the wind and stop the low wall
                // before the stair. The ninth panel covers the crate approach.
                // The open end of the aisle always faces the actual supply.
                var room=forest ? new[]{" ### "," #oo "," oom "," oooo"," ##  "}
                                : new[]{" ### "," #mf "," mff "," ffff","###  "};
                if(stop.Side<0)
                    for(int j=0;j<room.Length;j++)
                    {
                        var row=room[j].ToCharArray();
                        Array.Reverse(row);
                        room[j]=new string(row);
                    }
                if(box?.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity(forest?"SalvagedTimber":"KnotflaxBandage"))!=true ||
                   !BuildingBlocks.Room(factory,x-2,y-2,Fixture,room) ||
                   !Fixture(box,x+2*stop.Side,y))return false;
                var both=SurfaceReach(origin,true);
                foreach(var e in added)
                {
                    if(BuildingBlocks.Flooring(e)==BuildingBlocks.Deck.None)continue;
                    var work=GetEntityCell(e);
                    if(!both.Contains(work) || !ShadePart.CoversFromAbove(this,work))return false;
                }
                foreach(var c in UpperCells)
                {
                    if(both.Contains(c))continue;
                    if(!c.BlocksMovement() || !both.Contains(GetCell(c.X-1,c.Y,high)) &&
                       !both.Contains(GetCell(c.X+1,c.Y,high)) && !both.Contains(GetCell(c.X,c.Y-1,high)) &&
                       !both.Contains(GetCell(c.X,c.Y+1,high)))return false;
                }
                foreach(var c in UpperCells)GetCell(c.X,c.Y).Objects[0].SetIntProperty(SkyMarker,1);
                RegisterSurfaceAccess(plan,sky:true);
                keep=true;
                return true;
            }
            finally
            {
                if(!keep)
                {
                    foreach(var e in added)RemoveEntity(e);
                    RemoveUnoccupiedSurface(plan);
                    if(GetEntityCell(cup)!=source)PlaceEntity(cup,source);
                }
            }
        }
    }
}
