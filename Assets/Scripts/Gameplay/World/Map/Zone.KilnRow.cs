using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // A standing strip between a cooling hearth and a brine margin. The
        // two side flights serve the work sites, the front one serves the lane.
        private bool TryKilnRow(SpreadCompositionPlan p,Entity harvest,HashSet<Cell> dry,List<Cell> exits)
        {
            if(p==null || p.ZoneID!=ZoneID || UpperLayout!=null) return false;
            Cell hearth=null;
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.HasPart<SpreadGrazerPart>()) return false;
                if(e.BlueprintName=="SpreadCookingCoals" && e.GetPart<CampfirePart>() is {FiniteCooking:true})
                    hearth=GetEntityCell(e);
            }
            if(hearth==null || !dry.Contains(hearth)) return false;

            if(!SpreadExplorationCooking.Eligible(this,harvest)) return false;
            var at=GetEntityCell(harvest);
            if(at.X<6 || at.X>=Width-8 || at.Y<5 || at.Y>=Height-7 ||
               hearth.X>at.X-3 || hearth.X<at.X-5 || hearth.Y>at.Y-3 || hearth.Y<at.Y-5) return false;
            if(!GetCell(at.X+5,at.Y-3).Objects.Exists(e=>e.BlueprintName=="BrinePool") ||
               !dry.Contains(GetCell(at.X+5,at.Y-2))) return false;
            return Fit(harvest,at.X,at.Y);

            bool Clear(int x,int y)
            {
                var c=GetCell(x,y);
                return dry.Contains(c) && !c.IsInterior && c.Occupants.Count==1 &&
                    c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass";
            }

            bool Fit(Entity row,int x,int y)
            {
                var plan=new UpperLevelLayout();
                var beds=new List<Entity>();
                // Pull back from the water on the north and leave the old
                // west field approach open beside the southern end of the rows.
                for(int j=-2;j<=3;j++)
                {
                    int left=j==-2 ? -1 : j<=0 ? -2 : j<=2 ? -1 : 0;
                    int right=j==-2 ? 2 : j<=0 ? 4 : 3;
                    for(int i=left;i<=right;i++)
                    {
                        int u=x+i,v=y+j;
                        var c=GetCell(u,v);
                        if(!dry.Contains(c) || c.IsInterior || exits.Contains(c) ||
                           GenReservedCells.Contains((u,v)) || p.IsApproach(u,v) || p.IsLawn(u,v) ||
                           c.Occupants.Count!=c.Objects.Count || c.Objects.Count==0 ||
                           c.Objects[0].BlueprintName!="Grass" ||
                           c.Objects[0].GetIntProperty(SpreadFieldLayout.WearKey)!=0 ||
                           !plan.TryAddSurface(u,v,UpperSupport.Solid)) return false;
                        for(int n=1;n<c.Objects.Count;n++)
                        {
                            var bed=c.Objects[n];
                            if((bed!=row && bed.BlueprintName!="CropRow") || bed.HasPart<SpatialFootprintPart>()) return false;
                            beds.Add(bed);
                        }
                    }
                }
                bool Flight(int u,int v,int dx,int dy)
                    => Clear(u-dx,v-dy) && Clear(u,v) && Clear(u+dx,v+dy) && Clear(u+2*dx,v+2*dy)
                        && plan.TryAddStair(u,v,u+dx,v+dy);
                if(!beds.Contains(row) || !Flight(x-3,y-1,1,0) || !Flight(x+5,y-1,-1,0) ||
                    !Flight(x+2,y+4,0,-1) || !Clear(x-1,y) || !InstallUpperLevel(plan,false,beds)) return false;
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
                    var stand=GetCell(x-1,y,WalkLevel.Upper);
                    var high=SurfaceReach(stand,sameLevel:true);
                    foreach(var c in UpperCells)
                    {
                        if(!high.Contains(c) || c.BlocksMovement()) return false;
                        if(!plan.TryStair(c.X,c.Y,out var f)) continue;
                        var foot=GetCell(f.x,f.y);
                        if(!low.Contains(foot) || !low.Contains(GetCell(2*f.x-c.X,2*f.y-c.Y)) ||
                           !high.Contains(GetCell(2*c.X-f.x,2*c.Y-f.y,WalkLevel.Upper)) ||
                           StepDestination(foot,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=foot) return false;
                    }
                    if(!WithinHeatBudget(stand)) return false;
                    foreach(var c in UpperCells) GetCell(c.X,c.Y).Objects[0].SetIntProperty(GleanMarker,1);
                    RegisterSurfaceAccess(plan,glean:true);
                    foreach(var pos in surfaceAccess) GenReservedCells.Add(pos);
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

            // Recheck SpreadExplorationCooking's finite window using actual
            // stair edges. One reverse search covers all four entrances.
            bool WithinHeatBudget(Cell stand)
            {
                var unsafeCells=new HashSet<(int,int)>();
                foreach(var actor in GetReadOnlyEntities())
                {
                    if(!SpreadExplorationCooking.ColdHostile(this,actor)) continue;
                    var pos=GetEntityCell(actor);
                    for(int i=-3;i<=3;i++) for(int j=-3;j<=3;j++) unsafeCells.Add((pos.X+i,pos.Y+j));
                }
                if(unsafeCells.Contains((stand.X,stand.Y))) return false;
                var steps=new Dictionary<Cell,int>{{stand,0}};
                var queue=new Queue<Cell>();
                queue.Enqueue(stand);
                while(queue.Count>0)
                {
                    var c=queue.Dequeue();
                    void Visit(int x,int y)
                    {
                        var to=StepDestination(c,x,y);
                        if(to==null || to==hearth || to.IsInterior || steps.ContainsKey(to) ||
                           unsafeCells.Contains((x,y)) || to.BlocksMovement() ||
                           (to.Level==WalkLevel.Ground && !dry.Contains(to))) return;
                        foreach(var item in to.Occupants)
                            if(item.HasTag("Creature") || item.HasPart<LiquidPoolPart>() ||
                               item.HasPart<GasPoolPart>() || item.HasPart<TriggerOnStepPart>()) return;
                        steps.Add(to,steps[c]+1);
                        queue.Enqueue(to);
                    }
                    Visit(c.X-1,c.Y);
                    Visit(c.X+1,c.Y);
                    Visit(c.X,c.Y-1);
                    Visit(c.X,c.Y+1);
                }
                var cook=GetCell(hearth.X,hearth.Y+1);
                if(!steps.TryGetValue(cook,out int last) || last>8) return false;
                for(int i=0;i<4;i++)
                    if(!steps.TryGetValue(exits[i],out int first) || first+last+3>60) return false;
                return true;
            }
        }
    }
}
