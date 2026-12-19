using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string SpringMarker="Grovelands.Springwell";
        internal GrovelandsCompositionPlan PendingSpring;
        public bool HasSpringwell { get; private set; }

        // Lift a living part of the grove in place, after the last population
        // pass. A bank can carry a voice or part of the harvest and its basket.
        // Neither the water nor its four drinking places ever change level.
        internal void FinishSpringwell()
        {
            var site=PendingSpring;
            PendingSpring=null;
            if(site==null || site.ZoneID!=ZoneID || site.Spring==null || UpperLayout!=null ||
               !GrovelandsCompositionPlan.IsWildernessZone(ZoneID)) return;
            var source=GetCell(site.FocalX,site.FocalY);
            if(!source.Objects.Exists(e=>e.BlueprintName=="GroveSeep") ||
               !TileState.HasCoating(source.X,source.Y,"water")) return;

            var west=GetCell(0,site.WestY);
            if(west.BlocksMovement() || Wet(west)) return;
            var dry=SurfaceReach(west,dry:true,groundOnly:true);
            var protectedGround=new List<Cell>();
            var places=new List<Entity>();
            var voices=new List<Cell>();
            var crop=new List<Cell>();
            foreach(var e in GetReadOnlyEntities())
            {
                var c=GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) protectedGround.Add(c);
                if(e.BlueprintName is "GroveSign" or "Bedroll" or "WovenBasket" or "Sack" or
                    "HollowLog" or "ChoirTendril" or "GroveRedGrowth") places.Add(e);
                if(e.BlueprintName=="ChoirTendril" && e.HasPart<ConversationPart>()) voices.Add(c);
                if(e.BlueprintName=="GroveRedGrowth" && e.GetPart<HarvestablePart>()?.YieldBlueprint=="GroveRed")
                    crop.Add(c);
            }
            if(crop.Count<2) return;
            protectedGround.Add(GetCell(Width-1,site.EastY));
            protectedGround.Add(GetCell(site.NorthX,0));
            protectedGround.Add(GetCell(site.SouthX,Height-1));
            foreach(var n in Cardinal(source)) protectedGround.Add(n);
            foreach(var c in protectedGround) if(!dry.Contains(c)) return;

            bool Wet(Cell c)=>TileState.Get(c.X,c.Y) is { IsEmpty:false };
            bool Free(Cell c)=>c!=null && !c.IsInterior && c.Objects.Count==1 && c.Occupants.Count==1 &&
                c.Objects[0].BlueprintName=="Grass" && dry.Contains(c);
            static IEnumerable<Cell> Cardinal(Cell c)
            {
                var z=c.ParentZone;
                yield return z.GetCell(c.X-1,c.Y,c.Level);
                yield return z.GetCell(c.X+1,c.Y,c.Level);
                yield return z.GetCell(c.X,c.Y-1,c.Level);
                yield return z.GetCell(c.X,c.Y+1,c.Level);
            }
            bool Beside(Cell c,HashSet<Cell> route)
            {
                foreach(var n in Cardinal(c)) if(n!=null && route.Contains(n)) return true;
                return false;
            }

            // An aisle follows the long line of columns. In an older grove
            // the turf extends forwards, with one stair cut into that lip.
            // Try an actual resident first. Empty seats don't qualify.
            bool aisle=site.Character=="young fringe";
            foreach(var seat in voices) if(At(seat,true,false)) return;
            for(int pass=0;pass<2;pass++)
            foreach(var patch in crop) if(At(patch,false,pass==0)) return;

            bool At(Cell anchor,bool speaking,bool wantStore)
            {
                int size=speaking?4:aisle?6:5;
                for(int width=size;width>=4;width--)
                for(int side=0;side<3;side++)
                for(int k=0;k<width;k++)
                {
                    // Try the sheltered middle before the two exposed ends.
                    int inset=k==width-1 ? 0 : k+1;
                    int left=anchor.X-inset, y=anchor.Y-(side==1?1:0);
                    if(left<3 || left+width>Width-3 || y<3 || y>Height-5) continue;
                    if(TryBank(left,y,width,speaking,wantStore,side==2 ? anchor : null)) return true;
                }
                return false;
            }

            bool TryBank(int left,int y,int width,bool speaking,bool wantStore,Cell spur)
            {
                int right=left+width-1;
                var plan=new UpperLevelLayout();
                var moved=new List<Entity>();
                int fruit=0;
                bool store=false;
                bool Cap(int x,int row)
                {
                    if(site.IsApproach(x,row) || (x==Width/2 && row==Height/2) ||
                       System.Math.Abs(x-source.X)+System.Math.Abs(row-source.Y)<3) return false;
                    var c=GetCell(x,row);
                    if(!Free(c))
                    {
                        if(c.IsInterior || Wet(c) || c.Occupants.Count!=2 || c.Objects.Count!=2 ||
                            c.Objects[0].BlueprintName!="Grass") return false;
                        var e=c.Objects[1];
                        if(crop.Contains(c)) fruit++;
                        else if(!speaking && e.BlueprintName is "WovenBasket" or "Sack" &&
                            e.HasPart<ContainerPart>()) store=true;
                        else if(!speaking || !voices.Contains(c)) return false;
                        moved.Add(e);
                    }
                    return plan.TryAddSurface(x,row,UpperSupport.Solid);
                }
                // Where the red patch meets a turn, retain only the part
                // of the back row with clear sightlines. Keep a through
                // route across the front even with a resident on the spur.
                for(int x=left;x<=right;x++)
                {
                    if(!Cap(x,y+1)) return false;
                    if(spur==null || x==spur.X)
                    {
                        if(!Free(GetCell(x,y-1)) || !Cap(x,y)) return false;
                    }
                    else if(!Free(GetCell(x,y))) return false;
                }
                if(spur!=null)
                {
                    foreach(int d in new[]{-1,1})
                    for(int x=spur.X+d;x>=left && x<=right;x+=d)
                    {
                        if(!Free(GetCell(x,y-1)) || !Cap(x,y)) break;
                    }
                    if(plan.Count<width+2) return false;
                }
                if(fruit>=crop.Count || wantStore && !store) return false;
                if(!speaking && !aisle && width>=5 && Free(GetCell(left+1,y+2)) &&
                   Free(GetCell(left+2,y+2)) && !site.IsApproach(left+1,y+2) && !site.IsApproach(left+2,y+2))
                {
                    if(!Cap(left+1,y+2) || !Cap(left+2,y+2)) return false;
                }
                bool Flight(int x,int row,int dx,int dy)
                {
                    // Stair ends stay empty. A soft harvest one step
                    // beyond the landing is walkable before and after picking.
                    var beyond=GetCell(x-dx,row-dy);
                    if(!plan.TrySupport(x,row,out _) || !plan.TrySupport(x-dx,row-dy,out _) ||
                       !Free(GetCell(x,row)) || (!Free(beyond) && (!crop.Contains(beyond) || beyond.BlocksMovement())) ||
                       !Free(GetCell(x+dx,row+dy)) || !Free(GetCell(x+2*dx,row+2*dy))) return false;
                    return plan.TryAddStair(x+dx,row+dy,x,row);
                }
                bool Side(int x,int d)=>Flight(x,y+1,d,0) || Flight(x,y,d,0);
                bool Front(int x)=>Flight(x,y+2,0,1) || Flight(x,y+1,0,1);
                if(!Side(left,-1) && !Front(left) && !Front(left+1)) return false;
                if(!(aisle || speaking ? Side(right,1) || Front(right)
                    : Front(right) || Side(right,1)) && !Front(right-1)) return false;
                if(!InstallUpperLevel(plan,false,moved)) return false;
                bool accepted=false;
                try
                {
                    foreach(var e in moved)
                    {
                        var at=GetEntityCell(e);
                        if(!PlaceEntity(e,GetCell(at.X,at.Y,WalkLevel.Upper))) return false;
                    }
                    var low=SurfaceReach(west,dry:true,groundOnly:true);
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    foreach(var c in protectedGround) if(!low.Contains(c)) return false;
                    HashSet<Cell> high=null;
                    foreach(var c in UpperCells)
                    {
                        if(!plan.TryStair(c.X,c.Y,out var f)) continue;
                        var foot=GetCell(f.x,f.y);
                        if(!low.Contains(foot) || !low.Contains(GetCell(2*f.x-c.X,2*f.y-c.Y)) ||
                           StepDestination(foot,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=foot) return false;
                        high??=SurfaceReach(c,sameLevel:true);
                    }
                    if(high==null) return false;
                    foreach(var c in UpperCells) if(!c.BlocksMovement() && !high.Contains(c)) return false;
                    foreach(var e in places)
                    {
                        var c=GetEntityCell(e);
                        if(!Beside(c,c.Level==WalkLevel.Upper ? high : low)) return false;
                    }
                    foreach(var p in plan.Supports)
                        GetCell(p.Key.x,p.Key.y).Objects[0].SetIntProperty(SpringMarker,1);
                    RegisterSurfaceAccess(plan,spring:true);
                    accepted=true;
                    Diag.Record("worldgen","SpringwellOpened",payload:new {zoneId=ZoneID,speaking,fruit,store,cells=plan.Count});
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
                            if(c.Level==WalkLevel.Upper) PlaceEntity(e,GetCell(c.X,c.Y));
                        }
                    }
                }
            }
        }
    }
}
