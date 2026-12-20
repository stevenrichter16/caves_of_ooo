using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string HeadgateMarker="Spread.Hedgebank";
        internal SpreadCompositionPlan PendingHeadgate;
        public bool HasHeadgate { get; private set; }
        internal bool IsPackingYard(int x,int y)=>HasHeadgate && GetCell(x,y)?.Objects.Count==1 &&
            GetCell(x,y).Objects[0].GetIntProperty(HeadgateMarker)==1;

        // The normal stock roll chooses the place and the work. Leave the
        // track, the screen and all the stock at their original coordinates.
        internal void FinishHeadgate(CavesOfOoo.Data.EntityFactory factory)
        {
            var p=PendingHeadgate;
            PendingHeadgate=null;
            if(p?.Hedges==null || p.ZoneID!=ZoneID || UpperLayout!=null) return;
            if(TryBakehouse(p,factory) || TryWicketMill(p,factory)) return;
            var loads=new List<Entity>();
            var orchard=new List<Entity>();
            var route=new List<Cell>{GetCell(0,p.WestY),GetCell(Width-1,p.EastY),
                GetCell(p.NorthX,0),GetCell(p.SouthX,Height-1),GetCell(40,12)};
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.HasPart<StairsDownPart>()) route.Add(GetEntityCell(e));
                if(e.BlueprintName is "Sack" or "Crate" && e.HasPart<ContainerPart>()) loads.Add(e);
                else if(e.BlueprintName=="Hatchet") orchard.Insert(0,e);
                else if(e.BlueprintName=="BerryBush" && e.GetPart<HarvestablePart>() is {Harvested:false}) orchard.Add(e);
            }
            if(loads.Count==0 || route[0].BlocksMovement()) return;
            var dry=SurfaceReach(route[0],dry:true,groundOnly:true);
            foreach(var c in route) if(!dry.Contains(c)) return;

            bool Clear(Cell c)=>c!=null && dry.Contains(c) && !c.IsInterior && c.Occupants.Count==1 &&
                c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass";
            bool Buildable(int x,int y,Entity load)
            {
                if(x<3 || x>=Width-3 || y<2 || y>Height-4 || p.IsApproach(x,y) || p.IsLawn(x,y) ||
                    x==40 && y==12 || TileState.Get(x,y) is { IsEmpty:false }) return false;
                var c=GetCell(x,y);
                if(c==GetEntityCell(load))
                {
                    if(c.IsInterior || c.Occupants.Count!=2 || c.Objects.Count!=2 || c.Objects[0].BlueprintName!="Grass") return false;
                }
                else if(!Clear(c)) return false;
                return c.Objects[0].GetIntProperty(SpreadFieldLayout.WearKey)==0;
            }

            // The sack or crate sits at a corner. Walk in from the path just
            // beside it. The other flight turns towards the open field.
            bool Yard(UpperLevelLayout plan,Entity load,int dx,int dy,int width,bool alongHedge=false)
            {
                var at=GetEntityCell(load);
                int X(int i)=>at.X+i*dx;
                int Y(int j)=>at.Y+j*dy;
                bool Ground(int i,int j)=>Clear(GetCell(X(i),Y(j)));
                bool Raise(int i,int j)=>Buildable(X(i),Y(j),load) &&
                    plan.TryAddSurface(X(i),Y(j),UpperSupport.Solid);
                if(!Ground(-1,1) || !Ground(-2,1)) return false;
                int stair=width/2,front=dy>0 ? 2 : 0;
                if(!alongHedge && (!Ground(stair,front+dy) || !Ground(stair,front+2*dy))) return false;
                for(int i=0;i<width;i++)
                {
                    if(!Raise(i,0) || !Raise(i,1)) return false;
                    if(i>0 && (i<width-1 || width==4) && !Raise(i,2)) return false;
                }
                if(!plan.TryAddStair(X(-1),Y(1),X(0),Y(1))) return false;
                if(!alongHedge) return plan.TryAddStair(X(stair),Y(front)+1,X(stair),Y(front));
                // Cross the end of the packing aisle and leave beside the next
                // hedge gap. The stock spur to the north stays at ground level.
                if(dx!=1 || dy!=-1 || width!=4 || at.X+8>=Width || at.Y+2>=Height ||
                   !HedgeAt(X(4),Y(-2)) || !HedgeAt(X(6),Y(-2))) return false;
                for(int i=1;i<=6;i++)
                    if(!Raise(i,-1)) return false;
                return Ground(7,-1) && Ground(8,-1) &&
                    plan.TryAddStair(X(7),Y(-1),X(6),Y(-1));
            }

            // A tool found above a windbreak gets a short through walk.
            // Keep a strip of grass along the hedge and both side approaches.
            bool ToolWalk(UpperLevelLayout plan,Entity tool)
            {
                var at=GetEntityCell(tool);
                for(int i=-3;i<=3;i++)
                for(int j=-1;j<=0;j++)
                {
                    int x=at.X+i,y=at.Y+j;
                    if(!Buildable(x,y,tool) || !plan.TryAddSurface(x,y,UpperSupport.Solid)) return false;
                }
                bool End(int d)=>Clear(GetCell(at.X+4*d,at.Y)) && Clear(GetCell(at.X+5*d,at.Y)) &&
                    plan.TryAddStair(at.X+4*d,at.Y,at.X+3*d,at.Y);
                return End(-1) && End(1);
            }

            bool HedgeAt(int x,int y)
            {
                foreach(var e in GetCell(x,y).Objects) if(e.BlueprintName=="Hedge") return true;
                return false;
            }
            // Cross the hedge without cutting it. The second plank leaves
            // room below to reach the hedge from the eastern field.
            bool HedgeCrossing(UpperLevelLayout plan,Entity crate)
            {
                var c=GetEntityCell(crate);
                int x=c.X,y=c.Y-2;
                if(crate.BlueprintName!="Crate" || y<4 || y>8 || x<6 || x+9>=Width ||
                    !HedgeAt(x+2,y-1) || !HedgeAt(x+2,y) || !HedgeAt(x+2,y+1)) return false;
                int west=Buildable(x-1,y,crate) ? x-1 : x;
                for(int j=y-2;j<=y+2;j++)
                for(int i=west;i<=x+7;i++)
                {
                    if(i<=x+1)
                    {
                        if(j==y-2 && i==west && west<x) continue;
                    }
                    else if(i<=x+3)
                    {
                        if(j!=y) continue;
                        var below=GetCell(i,j);
                        if(p.IsApproach(i,j) || p.IsLawn(i,j) || below.IsInterior ||
                            TileState.Get(i,j) is { IsEmpty:false } ||
                            (i==x+2 ? below.Objects.Count!=2 || below.Occupants.Count!=2 ||
                                below.Objects[0].BlueprintName!="Grass" : !Clear(below)) ||
                            below.Objects[0].GetIntProperty(SpreadFieldLayout.WearKey)!=0 ||
                            !plan.TryAddSurface(i,j,UpperSupport.Span)) return false;
                        continue;
                    }
                    else if(j<y-1 || j>y+1 || j!=y && i==x+7 || j==y-1 && i==x+4) continue;
                    if(!Buildable(i,j,crate) || !plan.TryAddSurface(i,j,UpperSupport.Solid)) return false;
                }
                return Clear(GetCell(west-1,y)) && Clear(GetCell(west-2,y)) &&
                    Clear(GetCell(x+8,y)) && Clear(GetCell(x+9,y)) &&
                    plan.TryAddStair(west-1,y,west,y) && plan.TryAddStair(x+8,y,x+7,y);
            }

            bool TrySite(Entity cargo,int dx,int dy,int width,Entity other,bool alongHedge=false)
            {
                var plan=new UpperLevelLayout();
                if(!Yard(plan,cargo,dx,dy,width,alongHedge)) return false;
                var lifted=new List<Entity>{cargo};
                int packing=plan.Count;
                if(other!=null)
                {
                    // No diagonal contact or shared stairs between banks.
                    var a=GetEntityCell(cargo);
                    var b=GetEntityCell(other);
                    int end=a.X+dx*(width-1);
                    int reach=other.BlueprintName=="Hatchet" ? 3 : 4;
                    if(b.X+reach+3>=System.Math.Min(a.X,end) && b.X-reach-3<=System.Math.Max(a.X,end)
                       && System.Math.Abs(a.Y-b.Y)<8) return false;
                    if(other.BlueprintName=="Crate")
                    {
                        if(!HedgeCrossing(plan,other)) return false;
                    }
                    else if(other.BlueprintName=="Hatchet")
                    {
                        if(!ToolWalk(plan,other)) return false;
                    }
                    else if(!Yard(plan,other,b.X<40 ? -1 : 1,b.Y<12 ? 1 : -1,5)) return false;
                    lifted.Add(other);
                }
                if(!InstallUpperLevel(plan,false,lifted)) return false;
                bool accepted=false;
                try
                {
                    foreach(var e in lifted)
                    {
                        var c=GetEntityCell(e);
                        if(!PlaceEntity(e,GetCell(c.X,c.Y,WalkLevel.Upper))) return false;
                    }
                    var low=SurfaceReach(route[0],dry:true,groundOnly:true);
                    foreach(var c in route) if(!low.Contains(c)) return false;
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;

                    bool Beside(Cell at,HashSet<Cell> area)=>area.Contains(GetCell(at.X+1,at.Y,at.Level)) ||
                        area.Contains(GetCell(at.X-1,at.Y,at.Level)) || area.Contains(GetCell(at.X,at.Y+1,at.Level)) ||
                        area.Contains(GetCell(at.X,at.Y-1,at.Level));
                    foreach(var e in loads)
                        if(e!=cargo && e!=other && !Beside(GetEntityCell(e),low)) return false;

                    var yard=SurfaceReach(GetCell(GetEntityCell(cargo).X,GetEntityCell(cargo).Y+dy,WalkLevel.Upper),sameLevel:true);
                    var second=other==null ? null : GetEntityCell(other);
                    var grove=second==null ? null : SurfaceReach(other.BlueprintName=="Crate"
                        ? GetCell(second.X,second.Y-1,WalkLevel.Upper) : second,sameLevel:true);
                    if(!Beside(GetEntityCell(cargo),yard) || grove!=null &&
                       (grove.Overlaps(yard) || !Beside(GetEntityCell(other),grove))) return false;
                    int doors=0,outer=0;
                    foreach(var c in UpperCells)
                    {
                        if(c.BlocksMovement())
                        {
                            if(!(c.Objects.Contains(cargo) && cargo.BlueprintName=="Crate" || other?.BlueprintName=="Crate" && c.Objects.Contains(other))) return false;
                            continue;
                        }
                        var area=yard.Contains(c) ? yard : grove;
                        if(area==null || !area.Contains(c)) return false;
                        if(!plan.TryStair(c.X,c.Y,out var f)) continue;
                        var foot=GetCell(f.x,f.y);
                        if(!low.Contains(foot) || !low.Contains(GetCell(f.x*2-c.X,f.y*2-c.Y)) ||
                           !area.Contains(GetCell(c.X*2-f.x,c.Y*2-f.y,WalkLevel.Upper)) ||
                           StepDestination(foot,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=foot) return false;
                        if(area==yard) doors++; else outer++;
                    }
                    if(doors!=2 || outer!=(other==null ? 0 : 2)) return false;
                    foreach(var c in UpperCells)
                        if(GetCell(c.X,c.Y).IsFoundation)
                            GetCell(c.X,c.Y).Objects[0].SetIntProperty(HeadgateMarker,other?.BlueprintName!="Crate" && grove?.Contains(c)==true ? 2 : 1);
                    RegisterSurfaceAccess(plan,headgate:true);
                    accepted=true;
                    Diag.Record("worldgen","HeadgateOpened",payload:new {zoneId=ZoneID,packing,second=other?.BlueprintName,area=plan.Count});
                    return true;
                }
                finally
                {
                    if(!accepted)
                    {
                        RemoveUnoccupiedSurface(plan);
                        foreach(var e in lifted)
                        {
                            var c=GetEntityCell(e);
                            if(c.Level==WalkLevel.Upper) PlaceEntity(e,GetCell(c.X,c.Y));
                        }
                    }
                }
            }

            foreach(var e in loads)
            {
                var at=GetEntityCell(e);
                // Face away from the loading spur. Keep the central sight
                // line open when the player cuts the woven screen.
                int dx=at.X<44 || at.X>=48 ? 1 : -1;
                int dy=at.Y<12 ? 1 : -1;
                int size=at.X>=48 ? 7 : 4;
                for(int width=size;width>=4;width--)
                {
                    foreach(var extra in orchard) if(TrySite(e,dx,dy,width,extra)) return;
                    if(at.Y>=15)
                        foreach(var load in loads)
                            if(load.BlueprintName=="Crate" && GetEntityCell(load).Y<11 &&
                               (width==4 && TrySite(e,dx,dy,width,load,true) || TrySite(e,dx,dy,width,load))) return;
                    if(TrySite(e,dx,dy,width,null)) return;
                }
            }
        }
    }
}
