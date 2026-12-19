using CavesOfOoo.Data;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        enum MeadowPatch { Broad, Crossing, Lobe }
        const string MeadowMarker="Spread.FlowerBank";
        const string StubbleMarker="Spread.StubbleBank";
        const string WillowMarker="Spread.WillowBank";
        internal SpreadCompositionPlan PendingWillowbank;
        public bool HasWillowbank { get; private set; }
        internal SpreadCompositionPlan PendingStubble;
        public bool HasStubble { get; private set; }
        internal SpreadCompositionPlan PendingBellflower;
        public bool HasBellflower { get; private set; }
        internal bool LilacBank(int x,int y)=>GetCell(x,y) is { Objects: { Count:1 } } c &&
            c.Objects[0].GetIntProperty(MeadowMarker)==2;

        internal void FinishWillowbank(EntityFactory factory)
        {
            var p=PendingWillowbank;
            PendingWillowbank=null;
            FitGrassBanks(p,false,true,factory);
            if(HasWillowbank && BankPool==null) OpenSpillway(factory);
        }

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

        void FitGrassBanks(SpreadCompositionPlan p,bool fallow,bool river=false,EntityFactory factory=null)
        {
            if(p==null || p.ZoneID!=ZoneID || UpperLayout!=null) return;
            bool crescent=!river && !fallow && p.Landscape=="crescent hollow";
            string trailKey=river ? SpreadRiverMeadowBuilder.PathKey : fallow ? SpreadFallowBuilder.PathKey : SpreadMeadowBuilder.PathKey;
            var stops=new List<Entity>();
            var fruit=new List<Entity>();
            var keep=new List<Cell>{GetCell(0,p.WestY),GetCell(Width-1,p.EastY),
                GetCell(p.NorthX,0),GetCell(p.SouthX,Height-1),GetCell(40,12)};
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.HasPart<StairsDownPart>()) keep.Add(GetEntityCell(e));
                if(river)
                {
                    if(e.BlueprintName=="RiverShrine" && e.HasPart<SanctuaryPart>()) stops.Insert(0,e);
                    if(e.BlueprintName is "StrongBox" or "Crate" or "Sack" && e.GetPart<ContainerPart>()?.Contents.Count>0)
                        stops.Add(e);
                    if(e.BlueprintName=="BerryBush" && e.GetPart<HarvestablePart>() is { Harvested:false }) fruit.Add(e);
                    continue;
                }
                if(e.BlueprintName=="BerryBush" && e.GetPart<HarvestablePart>() is { Harvested:false }) fruit.Add(e);
                if(e.BlueprintName==(fallow ? "Crate" : "TokenDish") && e.HasPart<ContainerPart>()) stops.Insert(0,e);
                if(e.BlueprintName=="Sack" && e.HasPart<ContainerPart>()) stops.Add(e);
            }
            if(stops.Count+fruit.Count==0 || keep[0].BlocksMovement()) return;
            var dry=SurfaceReach(keep[0],dry:true,groundOnly:true);
            foreach(var c in keep) if(!dry.Contains(c)) return;
            bool Clear(Cell c)=>c!=null && dry.Contains(c) && !c.IsInterior &&
                c.Occupants.Count==1 && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass";

            bool Fit(Entity stop,Entity second,int direction,MeadowPatch shape,int otherDirection=1,bool longBank=false)
            {
                var layout=new UpperLevelLayout();
                var occupants=new List<Entity>();
                var landings=new HashSet<Cell>();
                HashSet<(int,int)> gap=null;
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
                            TileState.Get(x,y) is {IsEmpty:false} || keep.Contains(c) || landings.Contains(c) || gap?.Contains((x,y))==true) return false;
                        bool obstacle=false;
                        for(int k=1;k<c.Objects.Count;k++)
                        {
                            var e=c.Objects[k];
                            // Lift only the shrine's own reeds, never a reed from the channel.
                            bool reed=river && focus.BlueprintName=="RiverShrine" && e.BlueprintName=="Reeds" &&
                                e.GetIntProperty(SpreadRiverMeadowBuilder.Reed)==0 && System.Math.Abs(i)+System.Math.Abs(y-at.Y)==1;
                            bool bells=!river && !fallow && e.BlueprintName=="CharmFlowers" && e.GetIntProperty(SpreadMeadowBuilder.BankKey)!=0;
                            if((fallow || river) && e==focus && e.BlueprintName is "Crate" or "StrongBox") obstacle=true;
                            else if(e.BlueprintName=="Signpost" && focus.BlueprintName=="TokenDish" && x==at.X-1 && y==at.Y) obstacle=true;
                            else if(e!=focus && !reed && !bells) return false;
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
                if(river)
                {
                    if(!RiverPlot(stop,direction,Row,Stair,longBank)) return false;
                    if(second!=null)
                    {
                        // Even opposite corners must have ground between
                        // them. Stair feet and runouts are reserved by Stair.
                        gap=new HashSet<(int,int)>();
                        foreach(var tile in layout.Supports)
                        for(int dx=-1;dx<=1;dx++)
                        for(int dy=-1;dy<=1;dy++) gap.Add((tile.Key.x+dx,tile.Key.y+dy));
                        if(!RiverPlot(second,otherDirection,Row,Stair,longBank)) return false;
                    }
                }
                else if(fallow && stop!=null)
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
                if(!river && second!=null)
                {
                    var b=GetEntityCell(second);
                    if(stop!=null)
                    {
                        var s=GetEntityCell(stop);
                        if(System.Math.Abs(s.X-b.X)<16 && System.Math.Abs(s.Y-b.Y)<10) return false;
                    }
                    if(shape==MeadowPatch.Crossing)
                    {
                        // Sidelong walk where the lower crossing cuts close.
                        int d=direction;
                        if(!Row(second,-1,-1,4,d) || !Row(second,0,-1,5,d) ||
                           !Stair(second,-d,-1,-d,0) || !Stair(second,5*d,0,d,0)) return false;
                    }
                    else if(shape==MeadowPatch.Lobe)
                    {
                        // A small lobe facing the field where the longer
                        // return would run into a grove or reserved crossing.
                        int d=direction;
                        if(!Row(second,0,0,3,d) || !Row(second,1,0,3,d) || !Row(second,2,1,2,d) ||
                           !Stair(second,0,1,-d,0) || !Stair(second,d,2,0,1)) return false;
                    }
                    else if(!Row(second,-3,1,3) || !Row(second,-2,-1,4) || !Row(second,-1,-1,4) || !Row(second,0,0,3) ||
                            !Stair(second,-1,-1,-1,0) || !Stair(second,4,-1,1,0)) return false;
                }
                // A route that used to end beside the goods must still meet
                // the foot of a flight. Never paint an extra path to fix a fit.
                foreach(var e in occupants)
                {
                    if(e.BlueprintName is "CharmFlowers" or "Reeds") continue;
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
                            e.BlueprintName is "Tree" or "Signpost" or "RiverShrine" or "SpreadDrawPoint") && Beside(GetEntityCell(e),dry) && !Beside(GetEntityCell(e),low)) return false;
                    var reached=new HashSet<Cell>();
                    bool Visit(Entity purpose)
                    {
                        if(purpose==null) return true;
                        var at=GetEntityCell(purpose);
                        if(river && purpose.BlueprintName=="Grass") at=GetCell(at.X,at.Y,WalkLevel.Upper);
                        if(at==null || at.Level!=WalkLevel.Upper) return false;
                        // A solid crate is opened from the walk beside it.
                        // Never count the crate square itself as a route.
                        var start=at;
                        if(at.BlocksMovement() && purpose.BlueprintName is "Crate" or "StrongBox")
                            start=GetCell(at.X+(purpose==stop ? direction : otherDirection),at.Y,WalkLevel.Upper);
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
                    if(!Visit(stop) || !Visit(second)) return false;
                    foreach(var c in UpperCells)
                        if(!reached.Contains(c) && !(c.Objects.Exists(e=>e.BlueprintName is "Signpost" or "Crate" or "StrongBox") && Beside(c,reached))) return false;
                    if(river && second?.BlueprintName=="Grass" && !OpenSpillway(factory,GetEntityCell(second))) return false;
                    foreach(var c in UpperCells)
                        GetCell(c.X,c.Y).Objects[0].SetIntProperty(river ? WillowMarker : fallow ? StubbleMarker : MeadowMarker,river ? p.River.Shape : crescent ? 2 : 1);
                    RegisterSurfaceAccess(layout,meadow:!fallow && !river,stubble:fallow,river:river);
                    accepted=true;
                    Diag.Record("worldgen",river ? "WillowbankOpened" : fallow ? "StubbleOpened" : "BellflowerOpened",payload:new {zoneId=ZoneID,stop=stop?.BlueprintName,second=second?.BlueprintName,area=layout.Count});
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

            if(river)
            {
                // Try every pair before accepting a single bank. Keep the
                // lower strip between them, even where footprints would fit.
                stops.AddRange(fruit);
                for(int i=0;i<stops.Count;i++)
                for(int j=i+1;j<stops.Count;j++)
                {
                    for(int d=1;d>=-1;d-=2)
                    for(int k=1;k>=-1;k-=2)
                        if(Fit(stops[i],stops[j],d,default,k,true) ||
                           Fit(stops[i],stops[j],d,default,k)) return;
                }
                // Look along the inside shore for a second useful route.
                // Only exposed water beside a dry, unreserved run qualifies.
                // Do not build a stand-alone pool to fill an empty field.
                int candidates=0;
                for(int x=7;x<Width-7 && candidates<8;x++)
                for(int y=4;y<Height-4 && candidates<8;y++)
                {
                    var lip=GetCell(x,y);
                    if(!Clear(lip) || p.IsApproach(x,y) || p.IsLawn(x,y) || ChannelBelow(lip)==null ||
                        !Clear(GetCell(x-1,y)) || !Clear(GetCell(x+1,y)) || !Clear(GetCell(x,y-2))) continue;
                    candidates++;
                    foreach(var stop in stops)
                    for(int d=1;d>=-1;d-=2)
                    for(int k=1;k>=-1;k-=2)
                        if(Fit(stop,lip.Objects[0],d,default,k,true) ||
                           Fit(stop,lip.Objects[0],d,default,k)) return;
                }
                foreach(var stop in stops)
                    if(Fit(stop,null,1,default,longBank:true) || Fit(stop,null,-1,default,longBank:true) ||
                       Fit(stop,null,1,default) || Fit(stop,null,-1,default)) return;
                return;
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
