using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        internal SpreadCompositionPlan PendingGleanbank;
        const string GleanMarker="Spread.Gleanbank";
        public bool HasGleanbank { get; private set; }

        // Fit the headland to the standing crop or existing store after the
        // encounter has claimed its rows. Never reroll a harvest or its cargo.
        internal void FinishGleanbank()
        {
            var p=PendingGleanbank;
            PendingGleanbank=null;
            if(p==null || p.ZoneID!=ZoneID || UpperLayout!=null) return;
            var loads=new List<Entity>();
            var exits=new List<Cell>{GetCell(0,p.WestY),GetCell(Width-1,p.EastY),
                GetCell(p.NorthX,0),GetCell(p.SouthX,Height-1),GetCell(40,12)};
            bool grazed=false;
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.HasPart<StairsDownPart>()) exits.Add(GetEntityCell(e));
                if(e.HasPart<SpreadGrazerPart>()) grazed=true;
                if(e.BlueprintName=="Sack" && e.HasPart<ContainerPart>()) loads.Add(e);
                if(e.BlueprintName=="RipeCropRow" && e.GetPart<FieldHarvestPart>() is {Harvested:false,YieldCount:>0})
                    loads.Insert(0,e);
            }
            if(loads.Count==0 || exits[0].BlocksMovement()) return;
            var dry=SurfaceReach(exits[0],dry:true,groundOnly:true);
            foreach(var c in exits) if(!dry.Contains(c)) return;

            bool Open(Cell c)=>c!=null && dry.Contains(c) && !c.IsInterior &&
                c.Occupants.Count==1 && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass";

            bool Fit(Entity load,int left,int right,int back,int front,int side)
            {
                var at=GetEntityCell(load);
                int bottom=at.Y+front,top=at.Y-back;
                int west=at.X-left,east=at.X+right;
                int edge=side<0 ? west : east;
                int cross=bottom-1;
                if(west<3 || east>=Width-3 || top<2 || bottom>=Height-3 ||
                    !Open(GetCell(edge+side,cross)) || !Open(GetCell(edge+2*side,cross))) return false;
                int far=side<0 ? east : west;
                if(!Open(GetCell(edge,cross)) || !Open(GetCell(edge-side,cross))) return false;
                var plan=new UpperLevelLayout();
                var beds=new List<Entity>();
                for(int y=top;y<=bottom;y++)
                for(int x=west;x<=east;x++)
                {
                    if(y==top && (x==west || x==east) || y==bottom && x==far) continue;
                    var c=GetCell(x,y);
                    if(c==exits[4] || !dry.Contains(c) || c.IsInterior || c.Objects.Count<1 ||
                        c.Occupants.Count!=c.Objects.Count || c.Objects[0].BlueprintName!="Grass" ||
                        c.Objects[0].GetIntProperty(SpreadFieldLayout.WearKey)!=0 ||
                        !plan.TryAddSurface(x,y,UpperSupport.Solid)) return false;
                    for(int i=1;i<c.Objects.Count;i++)
                    {
                        var item=c.Objects[i];
                        if(item!=load && item.BlueprintName!="CropRow" || item.HasPart<SpatialFootprintPart>()) return false;
                        beds.Add(item);
                    }
                }
                if(!beds.Contains(load) ||
                    !plan.TryAddStair(edge+side,cross,edge,cross)) return false;
                int aisle=west+2;
                while(aisle<east-1 && !(Open(GetCell(aisle,bottom-1)) && Open(GetCell(aisle,bottom)) &&
                    Open(GetCell(aisle,bottom+1)) && Open(GetCell(aisle,bottom+2)))) aisle++;
                if(aisle>=east-1 || !plan.TryAddStair(aisle,bottom+1,aisle,bottom) ||
                    !InstallUpperLevel(plan,false,beds)) return false;
                bool accepted=false;
                try
                {
                    foreach(var e in beds)
                    {
                        var c=GetEntityCell(e);
                        if(!PlaceEntity(e,GetCell(c.X,c.Y,WalkLevel.Upper))) return false;
                    }
                    var low=SurfaceReach(exits[0],dry:true,groundOnly:true);
                    foreach(var c in exits) if(!low.Contains(c)) return false;
                    foreach(var c in dry) if(!c.IsFoundation && !low.Contains(c)) return false;
                    var high=SurfaceReach(GetCell(edge,cross,WalkLevel.Upper),sameLevel:true);
                    foreach(var c in UpperCells)
                    {
                        if(!high.Contains(c) || c.BlocksMovement()) return false;
                        if(!plan.TryStair(c.X,c.Y,out var f)) continue;
                        var foot=GetCell(f.x,f.y);
                        if(!low.Contains(foot) || !low.Contains(GetCell(f.x*2-c.X,f.y*2-c.Y)) ||
                           !high.Contains(GetCell(c.X*2-f.x,c.Y*2-f.y,WalkLevel.Upper)) ||
                           StepDestination(foot,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=foot) return false;
                    }
                    foreach(var c in UpperCells) GetCell(c.X,c.Y).Objects[0].SetIntProperty(GleanMarker,1);
                    RegisterSurfaceAccess(plan,glean:true);
                    accepted=true;
                    return true;
                }
                finally
                {
                    if(!accepted)
                    {
                        RemoveUnoccupiedSurface(plan);
                        foreach(var e in beds)
                        {
                            var c=GetEntityCell(e);
                            if(c.Level==WalkLevel.Upper) PlaceEntity(e,GetCell(c.X,c.Y));
                        }
                    }
                }
            }

            foreach(var load in loads)
            {
                var location=GetEntityCell(load);
                if(!dry.Contains(location) || GenReservedCells.Contains((location.X,location.Y))) continue;
                bool store=load.BlueprintName=="Sack";
                if(grazed && !store) continue;
                for(int depth=store ? 5 : 6;depth>=3;depth--)
                for(int width=10;width>=5;width--)
                for(int offset=2;offset<=width-2;offset++)
                {
                    int front=store ? 0 : depth/2;
                    int back=depth-front-1;
                    if(Fit(load,offset,width-offset-1,back,front,-1) ||
                       Fit(load,offset,width-offset-1,back,front,1)) return;
                }
            }
        }
    }
}
