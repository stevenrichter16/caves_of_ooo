using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string LoamMarker="Grovelands.CompostBank";
        internal GrovelandsCompositionPlan PendingCompost;

        /// <summary>A solid bed and a working strip beside it. Restored from
        /// the supporting turf even after all the pockets have been searched.</summary>
        public bool HasLoamyard { get; private set; }

        // No new finds. Move one complete, straight course with its original
        // pocket contents. A separate packing bed can use an existing basket.
        internal void FinishLoamyard()
        {
            var site=PendingCompost;
            PendingCompost=null;
            if(site?.Field==null || site.ZoneID!=ZoneID || UpperLayout!=null ||
               !GrovelandsCompositionPlan.IsWildernessZone(ZoneID)) return;
            var field=site.Field;
            var west=GetCell(0,site.WestY);
            if(west.BlocksMovement() || Wet(west)) return;
            var dry=SurfaceReach(west,dry:true,groundOnly:true);
            var mustReach=new List<Cell>
            {
                GetCell(Width-1,site.EastY), GetCell(site.NorthX,0), GetCell(site.SouthX,Height-1),
                GetCell(Width/2,Height/2), GetCell(site.FocalX,site.FocalY)
            };
            var work=new List<Entity>();
            var finds=new List<Cell>();
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.HasPart<StairsDownPart>()) mustReach.Add(GetEntityCell(e));
                if(e.BlueprintName is "WovenBasket" or "Sack" or "HollowLog" or "FallenBeam" or "Bedroll")
                    work.Add(e);
                if(e.BlueprintName=="CompostCache" && e.GetPart<HarvestablePart>() is
                    {Harvested:false,YieldBlueprint:"GoldCoin",YieldChance:>0}) finds.Add(GetEntityCell(e));
            }
            if(finds.Count<2) return;
            foreach(var c in mustReach) if(!dry.Contains(c)) return;

            bool Wet(Cell c)=>TileState.Get(c.X,c.Y) is { IsEmpty:false };
            bool Free(Cell c)=>c!=null && !c.IsInterior && dry.Contains(c) &&
                c.Occupants.Count==1 && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass";
            bool Bed(int x,int y)=>GetCell(x,y)?.Objects.Exists(e=>e.BlueprintName=="CompostRow")==true;
            bool CanBuild(int x,int y)=>!site.IsApproach(x,y) && !field.Quiet(x,y) &&
                (x!=Width/2 || y!=Height/2);
            bool Beside(Cell c,HashSet<Cell> route)=>route.Contains(GetCell(c.X+1,c.Y,c.Level)) ||
                route.Contains(GetCell(c.X-1,c.Y,c.Level)) || route.Contains(GetCell(c.X,c.Y-1,c.Level)) ||
                route.Contains(GetCell(c.X,c.Y+1,c.Level));

            // Prefer the tended rows nearest the yard. The broken end by the
            // old logs is a second choice. Don't roll or reorder population.
            bool square=site.GetBed(1).X-site.FocalX==8;
            var tried=new HashSet<(int,int)>();
            for(int pass=0;pass<2;pass++)
            foreach(var pocket in finds)
            {
                int y=pocket.Y,left=pocket.X,right=left;
                bool older=site.GetBed(2).Contains(left,y);
                if(older!=(pass==1) || !Bed(left,y)) continue;
                while(Bed(left-1,y)) left--;
                while(Bed(right+1,y)) right++;
                if(!tried.Add((left,y)) || right-left<3 || left<3 || right>=Width-3 || y<3 || y>Height-4) continue;
                if(TryBed(left,right,y,square) || square && TryBed(left,right,y,false)) return;
            }

            bool TryBed(int left,int right,int y,bool apron)
            {
                // Each attempt assembles a complete layout before touching
                // any cells. A failed second bed cannot spoil the first one.
                foreach(var store in work)
                {
                    if(store.BlueprintName!="WovenBasket" || !store.HasPart<ContainerPart>()) continue;
                    var source=GetEntityCell(store);
                    if(source.IsInterior || source.Objects.Count!=2 || source.Occupants.Count!=2 ||
                       Wet(source) || work.Exists(e=>e.BlueprintName=="Bedroll" &&
                           System.Math.Abs(GetEntityCell(e).X-source.X)+System.Math.Abs(GetEntityCell(e).Y-source.Y)<=4)) continue;
                    // Keep stock on its own side of the crossing. Only a
                    // basket already at a row head may move to the packing end.
                    bool west=source.X<site.FocalX;
                    for(int distance=0;distance<=3;distance++)
                    for(int dy=-distance;dy<=distance;dy++)
                    {
                        int stockY=source.Y+dy;
                        int dx=distance-System.Math.Abs(dy);
                        for(int i=0;i<=(dx==0?0:1);i++)
                        {
                            int head=source.X+(i==0 ? dx : -dx);
                            int dir=west ? -1 : 1;
                            if(head<3 || head>=Width-3 || stockY<3 || stockY>Height-5 ||
                               !CanBuild(head,stockY) || (head<site.FocalX)!=west) continue;
                            // Rest the basket behind the last plant. Where a
                            // tree crowds its neighbor, leave that turf below.
                            int row=stockY+1;
                            if(!Bed(head,row) || Bed(head-dir,row)) continue;
                            int end=head;
                            while(Bed(end+dir,row)) end+=dir;
                            if(System.Math.Abs(end-head)<4 || end<3 || end>=Width-3) continue;
                            int lo=System.Math.Min(head,end),hi=System.Math.Max(head,end);
                            if(!(hi+4<left || right+4<lo || row+5<y || y+6<row)) continue;
                            if(Trial(left,right,y,apron,store,lo,hi,head,row)) return true;
                        }
                    }
                }
                return Trial(left,right,y,apron,null,0,0,0,0);
            }

            bool Trial(int left,int right,int y,bool apron,Entity basket,int lo,int hi,int headX,int rowY)
            {
                var origin=basket==null ? null : GetEntityCell(basket);
                var plan=new UpperLevelLayout();
                var moved=new List<Entity>();
                int pockets=0;
                // The head of a working row can have a basket directly below.
                // Tuck the stair into the longer face, leaving a level loading
                // space at the head. The planted course never has to split.
                bool westRow=right<site.FocalX;
                int recess=0;
                if(apron)
                {
                    int head=westRow ? right : left, dir=westRow ? 1 : -1;
                    for(int cut=System.Math.Min(4,right-left-4);cut>=0;cut--)
                    {
                        int edge=head-dir*cut;
                        if(!Free(GetCell(edge+dir,y+1)) || !Free(GetCell(edge+2*dir,y+1))) continue;
                        recess=cut;
                        break;
                    }
                }
                int a=westRow ? left : left+recess;
                int b=westRow ? right-recess : right;
                bool Shelf(int x,int row)=>CanBuild(x,row) && Free(GetCell(x,row)) &&
                    plan.TryAddSurface(x,row,UpperSupport.Solid);
                for(int x=left;x<=right;x++)
                {
                    var c=GetCell(x,y);
                    if(!CanBuild(x,y) || !Free(GetCell(x,y-1)) || !dry.Contains(c) || Wet(c) ||
                       c.IsInterior || c.Occupants.Count!=c.Objects.Count ||
                       c.Objects[0].BlueprintName!="Grass" || !plan.TryAddSurface(x,y,UpperSupport.Solid)) return false;
                    foreach(var e in c.Objects)
                    {
                        if(e.BlueprintName=="Grass") continue;
                        if(e.BlueprintName=="CompostCache" && finds.Contains(c)) pockets++;
                        else if(e.BlueprintName!="CompostRow") return false;
                        moved.Add(e);
                    }
                    if(x>=a && x<=b && !Shelf(x,y+1)) return false;
                }
                if(pockets==0 || pockets>=finds.Count) return false;
                bool Side(int x,int dx)=>Free(GetCell(x+dx,y+1)) && Free(GetCell(x+2*dx,y+1)) &&
                    plan.TryAddStair(x+dx,y+1,x,y+1);
                if(apron)
                {
                    // Turn one end into the square. The wide tread has solid
                    // cheeks and leaves two empty cells in front of the flight.
                    int radius=b-a>=6 ? 2 : 1;
                    int front=westRow ? left+radius : right-radius;
                    if(y+4>=Height-1 || !Free(GetCell(front,y+3)) || !Free(GetCell(front,y+4))) return false;
                    for(int x=front-radius;x<=front+radius;x++) if(!Shelf(x,y+2)) return false;
                    if(!plan.TryAddStair(front,y+3,front,y+2) || !(westRow ? Side(b,1) : Side(a,-1))) return false;
                }
                else if(!Side(left,-1) || !Side(right,1)) return false;

                if(basket!=null)
                {
                    // A second independent low rise, separated by a ground
                    // lane, never a stair leading from one platform to another.
                    // Narrow the walking strip where the existing aisle or
                    // a resident needs the turf. Keep both landings full width.
                    for(int x=lo;x<=hi;x++)
                    {
                        var c=GetCell(x,rowY);
                        var behind=GetCell(x,rowY-1);
                        if(!CanBuild(x,rowY) || !plan.TryAddSurface(x,rowY,UpperSupport.Solid)) return false;
                        if(!Shelf(x,rowY+1) && (x<lo+2 || x>hi-2)) return false;
                        if(!dry.Contains(c) || c.IsInterior || c.Objects.Count!=2 || c.Occupants.Count!=2 ||
                           c.Objects[0].BlueprintName!="Grass" || c.Objects[1].BlueprintName!="CompostRow") return false;
                        moved.Add(c.Objects[1]);
                        if(System.Math.Abs(x-headX)<=1)
                        {
                            if((behind==origin || Free(behind)) && Free(GetCell(x,rowY-2)) && CanBuild(x,rowY-1))
                            {
                                if(!plan.TryAddSurface(x,rowY-1,UpperSupport.Solid)) return false;
                            }
                            else if(x==headX) return false;
                        }
                    }
                    moved.Add(basket);
                    bool End(int x,int dx)=>Free(GetCell(x+dx,rowY+1)) && Free(GetCell(x+2*dx,rowY+1)) &&
                        plan.TryAddStair(x+dx,rowY+1,x,rowY+1);
                    if(!End(lo,-1) || !End(hi,1)) return false;
                }
                if(!InstallUpperLevel(plan,false,moved)) return false;
                bool accepted=false;
                try
                {
                    foreach(var e in moved)
                    {
                        var c=GetEntityCell(e);
                        var to=e==basket ? GetCell(headX,rowY-1,WalkLevel.Upper) : GetCell(c.X,c.Y,WalkLevel.Upper);
                        if(!PlaceEntity(e,to)) return false;
                    }
                    var low=SurfaceReach(west,dry:true,groundOnly:true);
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    foreach(var c in mustReach) if(!low.Contains(c)) return false;
                    foreach(var e in work) if(e!=basket && !Beside(GetEntityCell(e),low)) return false;
                    var high=SurfaceReach(GetCell(a,y+1,WalkLevel.Upper),sameLevel:true);
                    var packing=basket==null ? null : SurfaceReach(GetCell(lo,rowY+1,WalkLevel.Upper),sameLevel:true);
                    if(packing!=null && (packing.Overlaps(high) || !Beside(GetEntityCell(basket),packing))) return false;
                    int exits=0,loadingExits=0;
                    foreach(var c in UpperCells)
                    {
                        bool main=high.Contains(c);
                        var deck=main ? high : packing;
                        if(c.BlocksMovement() || deck==null || !deck.Contains(c)) return false;
                        if(!plan.TryStair(c.X,c.Y,out var f)) continue;
                        if(main) exits++; else loadingExits++;
                        var foot=GetCell(f.x,f.y);
                        if(!low.Contains(foot) || !low.Contains(GetCell(2*f.x-c.X,2*f.y-c.Y)) ||
                           !deck.Contains(GetCell(2*c.X-f.x,2*c.Y-f.y,WalkLevel.Upper)) ||
                           StepDestination(foot,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=foot) return false;
                    }
                    if(exits!=2 || loadingExits!=(basket==null ? 0 : 2)) return false;
                    foreach(var c in finds)
                        if(c.IsFoundation ? !Beside(GetCell(c.X,c.Y,WalkLevel.Upper),high) : !Beside(c,low)) return false;
                    foreach(var s in plan.Supports)
                        GetCell(s.Key.x,s.Key.y).Objects[0].SetIntProperty(LoamMarker,1);
                    RegisterSurfaceAccess(plan,loam:true);
                    accepted=true;
                    Diag.Record("worldgen","LoamyardOpened",payload:new {zoneId=ZoneID,square,apron,packing=basket!=null,pockets,left,right,y});
                    return true;
                }
                finally
                {
                    if(!accepted)
                    {
                        RemoveUnoccupiedSurface(plan);
                        foreach(var e in moved)
                        {
                            var c=GetEntityCell(e);
                            if(c.Level==WalkLevel.Upper) PlaceEntity(e,e==basket ? origin : GetCell(c.X,c.Y));
                        }
                    }
                }
            }
        }
    }
}
