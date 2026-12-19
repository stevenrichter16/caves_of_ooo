using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        enum MeadowPatch { Broad, Crossing, Lobe }
        const string MeadowMarker="Spread.FlowerBank";
        const string StubbleMarker="Spread.StubbleBank";
        internal SpreadCompositionPlan PendingStubble;
        public bool HasStubble { get; private set; }
        internal SpreadCompositionPlan PendingBellflower;
        public bool HasBellflower { get; private set; }
        internal bool LilacBank(int x,int y)=>GetCell(x,y) is { Objects: { Count:1 } } c &&
            c.Objects[0].GetIntProperty(MeadowMarker)==2;

        internal void FinishStubble()
        {
            var p=PendingStubble;
            PendingStubble=null;
            FitGrassBanks(p,true);
        }

        // Fit to the completed population. The original bells can climb with
        // their turf, but no other object gets swept up with the intended stop.
        internal void FinishBellflower()
        {
            var p=PendingBellflower;
            PendingBellflower=null;
            FitGrassBanks(p,false);
        }

        void FitGrassBanks(SpreadCompositionPlan p,bool fallow)
        {
            if(p==null || p.ZoneID!=ZoneID || UpperLayout!=null) return;
            bool crescent=!fallow && p.Landscape=="crescent hollow";
            string trailKey=fallow ? SpreadFallowBuilder.PathKey : SpreadMeadowBuilder.PathKey;
            var stops=new List<Entity>();
            var fruit=new List<Entity>();
            var keep=new List<Cell>{GetCell(0,p.WestY),GetCell(Width-1,p.EastY),
                GetCell(p.NorthX,0),GetCell(p.SouthX,Height-1),GetCell(40,12)};
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.HasPart<StairsDownPart>()) keep.Add(GetEntityCell(e));
                if(e.BlueprintName=="BerryBush" && e.GetPart<HarvestablePart>() is { Harvested:false }) fruit.Add(e);
                if(e.BlueprintName==(fallow ? "Crate" : "TokenDish") && e.HasPart<ContainerPart>()) stops.Insert(0,e);
                if(e.BlueprintName=="Sack" && e.HasPart<ContainerPart>()) stops.Add(e);
            }
            if(stops.Count+fruit.Count==0 || keep[0].BlocksMovement()) return;
            var dry=SurfaceReach(keep[0],dry:true,groundOnly:true);
            foreach(var c in keep) if(!dry.Contains(c)) return;
            bool Clear(Cell c)=>c!=null && dry.Contains(c) && !c.IsInterior &&
                c.Occupants.Count==1 && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass";

            bool Fit(Entity stop,Entity bush,int direction,MeadowPatch shape)
            {
                var layout=new UpperLevelLayout();
                var occupants=new List<Entity>();
                var landings=new HashSet<Cell>();
                bool Row(Entity focus,int y,int left,int right,int facing=1)
                {
                    var at=GetEntityCell(focus);
                    y+=at.Y;
                    for(int i=left;i<=right;i++)
                    {
                        int x=at.X+i*facing;
                        var c=GetCell(x,y);
                        if(x<3 || x>Width-4 || y<2 || y>Height-3 || p.IsApproach(x,y) || p.IsLawn(x,y) ||
                            c.IsInterior || c.Objects.Count==0 || c.Occupants.Count!=c.Objects.Count ||
                            c.Objects[0].BlueprintName!="Grass" || c.Objects[0].GetIntProperty(trailKey)!=0 ||
                            TileState.Get(x,y) is {IsEmpty:false} || keep.Contains(c) || landings.Contains(c)) return false;
                        bool obstacle=false;
                        for(int k=1;k<c.Objects.Count;k++)
                        {
                            var e=c.Objects[k];
                            if(fallow && e==focus && e.BlueprintName=="Crate") obstacle=true;
                            else if(e.BlueprintName=="Signpost" && focus.BlueprintName=="TokenDish" && x==at.X-1 && y==at.Y) obstacle=true;
                            else if(e!=focus && (fallow || e.BlueprintName!="CharmFlowers" || e.GetIntProperty(SpreadMeadowBuilder.BankKey)==0)) return false;
                            occupants.Add(e);
                        }
                        if(!obstacle && !dry.Contains(c) || !layout.TryAddSurface(x,y,UpperSupport.Solid)) return false;
                    }
                    return true;
                }
                bool Stair(Entity focus,int i,int j,int dx,int dy)
                {
                    var at=GetEntityCell(focus);
                    int x=at.X+i,y=at.Y+j;
                    if(!Clear(GetCell(x,y))) return false;
                    for(int n=1;n<=2;n++)
                    {
                        var c=GetCell(x+dx*n,y+dy*n);
                        if(!Clear(c) || layout.TrySupport(c.X,c.Y,out _) || !landings.Add(c)) return false;
                    }
                    return layout.TryAddStair(x+dx,y+dy,x,y);
                }
                if(fallow && stop!=null)
                {
                    int d=direction;
                    if(stop.BlueprintName=="Crate")
                    {
                        // Thorn island. Step off the old return trail and
                        // follow the cut straw. Keep the ground below
                        // the stair clear so its lower treads stay visible.
                        if(!Row(stop,-2,1,3,d) || !Row(stop,-1,1,4,d) || !Row(stop,0,0,5,d) ||
                           !Row(stop,1,1,4,d) || !Stair(stop,d,-2,-d,0) || !Stair(stop,5*d,0,d,0)) return false;
                    }
                    else
                    {
                        // Last gate. A smaller apron of turf opens through
                        // the near hedge gap. Leave the post on the ground.
                        if(!Row(stop,0,-1,2,d) || !Row(stop,1,-1,1,d) ||
                           !Stair(stop,-d,0,-d,0) || !Stair(stop,d,1,0,1)) return false;
                    }
                }
                else if(stop?.BlueprintName=="TokenDish")
                {
                    // A broad back of flowers behind the paired sign and dish.
                    // Front stair meets the path. Exit through the east shoulder.
                    if(!Row(stop,-3,-4,0) || !Row(stop,-2,-5,1) || !Row(stop,-1,-5,1) || !Row(stop,0,-2,1) ||
                       !Stair(stop,1,0,0,1) || !Stair(stop,1,-2,1,0)) return false;
                }
                else if(stop!=null)
                {
                    // Hook the lip around the end of the grove trail.
                    int d=direction;
                    if(!Row(stop,-1,1,3,d) || !Row(stop,0,0,4,d) || !Row(stop,1,0,4,d) || !Row(stop,2,1,3,d) ||
                       !Stair(stop,0,1,-d,0) || !Stair(stop,2*d,2,0,1)) return false;
                }
                if(bush!=null)
                {
                    var b=GetEntityCell(bush);
                    if(stop!=null)
                    {
                        var s=GetEntityCell(stop);
                        if(System.Math.Abs(s.X-b.X)<16 && System.Math.Abs(s.Y-b.Y)<10) return false;
                    }
                    if(shape==MeadowPatch.Crossing)
                    {
                        // Sidelong walk where the lower crossing cuts close.
                        int d=direction;
                        if(!Row(bush,-1,-1,4,d) || !Row(bush,0,-1,5,d) ||
                           !Stair(bush,-d,-1,-d,0) || !Stair(bush,5*d,0,d,0)) return false;
                    }
                    else if(shape==MeadowPatch.Lobe)
                    {
                        // A small lobe facing the field where the longer
                        // return would run into a grove or reserved crossing.
                        int d=direction;
                        if(!Row(bush,0,0,3,d) || !Row(bush,1,0,3,d) || !Row(bush,2,1,2,d) ||
                           !Stair(bush,0,1,-d,0) || !Stair(bush,d,2,0,1)) return false;
                    }
                    else if(!Row(bush,-3,1,3) || !Row(bush,-2,-1,4) || !Row(bush,-1,-1,4) || !Row(bush,0,0,3) ||
                            !Stair(bush,-1,-1,-1,0) || !Stair(bush,4,-1,1,0)) return false;
                }
                // A route that used to end beside the goods must still meet
                // the foot of a flight. Never paint an extra path to fix a fit.
                foreach(var e in occupants)
                {
                    if(e.BlueprintName=="CharmFlowers") continue;
                    var a=GetEntityCell(e);
                    for(int y=a.Y-1;y<=a.Y+1;y++)
                    for(int x=a.X-1;x<=a.X+1;x++)
                    {
                        var trail=GetCell(x,y).Objects;
                        if(trail.Count==0 || trail[0].GetIntProperty(trailKey) is not (1 or 2 or 4 or 8)) continue;
                        bool nearby=false;
                        foreach(var f in landings)
                            if(System.Math.Abs(f.X-x)<=1 && System.Math.Abs(f.Y-y)<=1 && layout.TryStair(f.X,f.Y,out _)) nearby=true;
                        if(!nearby) return false;
                    }
                }
                if(!InstallUpperLevel(layout,false,occupants)) return false;
                bool accepted=false;
                try
                {
                    foreach(var e in occupants)
                    {
                        var c=GetEntityCell(e);
                        if(!PlaceEntity(e,GetCell(c.X,c.Y,WalkLevel.Upper))) return false;
                    }
                    var low=SurfaceReach(keep[0],dry:true,groundOnly:true);
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    foreach(var c in landings) if(!low.Contains(c)) return false;
                    bool Beside(Cell at,HashSet<Cell> area)=>area.Contains(GetCell(at.X+1,at.Y,at.Level)) ||
                        area.Contains(GetCell(at.X-1,at.Y,at.Level)) || area.Contains(GetCell(at.X,at.Y+1,at.Level)) ||
                        area.Contains(GetCell(at.X,at.Y-1,at.Level));
                    foreach(var e in GetReadOnlyEntities())
                        if(LevelOf(e)==WalkLevel.Ground && (e.HasPart<ContainerPart>() || e.HasPart<HarvestablePart>() ||
                            e.BlueprintName is "Tree" or "Signpost" or "RiverShrine") && Beside(GetEntityCell(e),dry) && !Beside(GetEntityCell(e),low)) return false;
                    var reached=new HashSet<Cell>();
                    bool Visit(Entity purpose)
                    {
                        if(purpose==null) return true;
                        var at=GetEntityCell(purpose);
                        if(at.Level!=WalkLevel.Upper) return false;
                        // A solid crate is opened from the walk beside it.
                        // Never count the crate square itself as a route.
                        var start=at;
                        if(at.BlocksMovement() && purpose.BlueprintName=="Crate")
                            start=GetCell(at.X+direction,at.Y,WalkLevel.Upper);
                        if(start==null || start.BlocksMovement()) return false;
                        var area=SurfaceReach(start,sameLevel:true);
                        if(!Beside(at,area) || reached.Overlaps(area)) return false;
                        int stairs=0;
                        foreach(var c in area)
                        {
                            if(!layout.TryStair(c.X,c.Y,out var f)) continue;
                            var foot=GetCell(f.x,f.y);
                            if(!low.Contains(foot) || !area.Contains(GetCell(c.X*2-f.x,c.Y*2-f.y,WalkLevel.Upper)) ||
                               StepDestination(foot,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=foot) return false;
                            stairs++;
                        }
                        reached.UnionWith(area);
                        return stairs==2;
                    }
                    if(!Visit(stop) || !Visit(bush)) return false;
                    foreach(var c in UpperCells)
                        if(!reached.Contains(c) && !(c.Objects.Exists(e=>e.BlueprintName is "Signpost" or "Crate") && Beside(c,reached))) return false;
                    foreach(var c in UpperCells)
                        GetCell(c.X,c.Y).Objects[0].SetIntProperty(fallow ? StubbleMarker : MeadowMarker,crescent ? 2 : 1);
                    RegisterSurfaceAccess(layout,meadow:!fallow,stubble:fallow);
                    accepted=true;
                    Diag.Record("worldgen",fallow ? "StubbleOpened" : "BellflowerOpened",payload:new {zoneId=ZoneID,stop=stop?.BlueprintName,berries=bush!=null,area=layout.Count});
                    return true;
                }
                finally
                {
                    if(!accepted)
                    {
                        RemoveUnoccupiedSurface(layout);
                        foreach(var e in occupants)
                        {
                            var c=GetEntityCell(e);
                            if(c.Level==WalkLevel.Upper) PlaceEntity(e,GetCell(c.X,c.Y));
                        }
                    }
                }
            }

            bool WithFruit(Entity stop,int direction)
            {
                foreach(var bush in fruit)
                    if((stop!=null || direction>0) && Fit(stop,bush,direction,MeadowPatch.Broad) ||
                       Fit(stop,bush,direction,MeadowPatch.Crossing) || Fit(stop,bush,direction,MeadowPatch.Lobe)) return true;
                return false;
            }
            foreach(var stop in stops)
            {
                if(WithFruit(stop,1) || WithFruit(stop,-1) || Fit(stop,null,1,MeadowPatch.Broad) ||
                    (fallow || stop.BlueprintName=="Sack") && Fit(stop,null,-1,MeadowPatch.Broad)) return;
            }
            if(!WithFruit(null,1)) WithFruit(null,-1);
        }
    }
}
