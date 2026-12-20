using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string FarmsteadMarker="Spread.Farmstead";
        public int FarmsteadKind { get; private set; }
        public bool HasFarmstead => FarmsteadKind!=0;
        public bool HasBakehouse => FarmsteadKind==2;

        void RegisterFarmstead(UpperLevelLayout plan,int kind)
        {
            FarmsteadKind=kind;
            RegisterSurfaceAccess(plan,glean:true);
            foreach(var point in surfaceAccess) GenReservedCells.Add(point);
        }

        // Leave the wagon lane open beneath the gantry. The dog, sacks and
        // grain keep their coordinates. No extra harvest for the grazing quest.
        bool TryThreshingBarn(SpreadCompositionPlan p,EntityFactory factory,List<Entity> loads)
        {
            foreach(var sack in loads)
            {
                if(sack.BlueprintName!="Sack") continue;
                var at=GetEntityCell(sack);
                int x=at.X,y=at.Y;
                if(x<6 || x>=Width-13 || y<8 || y>Height-8 ||
                   !GetCell(x,y+1).Objects.Exists(e=>e.GetIntProperty(SpreadFieldLayout.WearKey)!=0)) continue;
                var plan=new UpperLevelLayout();
                void Row(int j,int left,int right)
                {
                    for(int i=left;i<=right;i++) plan.TryAddSurface(x+i,y+j,UpperSupport.Solid);
                }
                Row(-5,-1,3);
                Row(-4,-1,4);
                Row(-3,-2,4);
                Row(-2,-2,5);
                Row(-1,-2,6);
                Row(0,-1,6);
                for(int i=3;i<=4;i++) plan.TryAddSurface(x+i,y+1,UpperSupport.Span);
                Row(2,1,9);
                Row(3,1,11);
                Row(4,3,10);
                if(plan.TryAddStair(x-3,y-1,x-2,y-1) && plan.TryAddStair(x+9,y+5,x+9,y+4) &&
                   FinishFarmstead(p,plan,factory,x,y,false)) return true;
            }
            return false;
        }

        // Only the ordinary wandering kitchen. The connected kitchen's clay
        // workers, contracts and couriers retain their original ground court.
        bool TryBakehouse(SpreadCompositionPlan p,EntityFactory factory)
        {
            if(ZoneID==KitchenBatchPart.KitchenZoneID) return false;
            foreach(var e in GetReadOnlyEntities())
            {
                if(e.BlueprintName!="SpreadWaysideCook" ||
                    e.GetProperty(SpreadExplorationResidents.RoleKey)!="resident") continue;
                var at=GetEntityCell(e);
                int x=at.X,y=at.Y;
                if(x<13 || x>=Width-4 || y<6 || y>=Height-5 ||
                   !GetCell(x-2,y).Objects.Exists(o=>o.BlueprintName=="Oven") ||
                   !GetCell(x-2,y-2).Objects.Exists(o=>o.BlueprintName=="StoneWall")) return false;
                var plan=new UpperLevelLayout();
                // The orchard follows the inside of the hedge. The lower
                // cot and chair stay accessible from the public road.
                for(int j=-4;j<=1;j++)
                {
                    int left=j==-4 ? -7 : j==1 ? -6 : j==-3 ? -8 : -9;
                    int right=j==-4 ? -5 : j==-3 ? -4 : 0;
                    for(int i=left;i<=right;i++) plan.TryAddSurface(x+i,y+j,UpperSupport.Solid);
                }
                return plan.TryAddStair(x-10,y-1,x-9,y-1) && plan.TryAddStair(x-1,y+2,x-1,y+1) &&
                    FinishFarmstead(p,plan,factory,x,y,true);
            }
            return false;
        }

        bool FinishFarmstead(SpreadCompositionPlan p,UpperLevelLayout plan,EntityFactory factory,int x,int y,bool kitchen)
        {
            var origin=GetCell(0,p.WestY);
            if(origin.BlocksMovement()) return false;
            var before=SurfaceReach(origin,dry:true,groundOnly:true);
            var lifted=new List<Entity>();
            var placed=new List<Entity>();
            var exits=new List<Cell>{GetCell(p.NorthX,0),GetCell(p.SouthX,Height-1),GetCell(Width-1,p.EastY),GetCell(40,12)};
            foreach(var e in GetReadOnlyEntities())
                if(e.HasPart<StairsDownPart>()) exits.Add(GetEntityCell(e));
            int grain=0;
            foreach(var pair in plan.Supports)
            {
                var (u,v)=pair.Key;
                var c=GetCell(u,v);
                if(c.IsInterior || exits.Contains(c) || c.Objects.Count==0 || c.Occupants.Count!=c.Objects.Count ||
                   c.Objects[0].BlueprintName!="Grass" || TileState.Get(u,v) is {IsEmpty:false}) return false;
                if(pair.Value==UpperSupport.Span)
                {
                    if(c.Objects.Count!=1 || !before.Contains(c) ||
                       c.Objects[0].GetIntProperty(SpreadFieldLayout.WearKey)==0) return false;
                    continue;
                }
                if(c.Objects[0].GetIntProperty(SpreadFieldLayout.WearKey)!=0) return false;
                for(int i=1;i<c.Objects.Count;i++)
                {
                    var e=c.Objects[i];
                    if(e.HasPart<SpatialFootprintPart>()) return false;
                    if(kitchen)
                    {
                        if(e.BlueprintName is not ("SpreadWaysideCook" or "StoneWall" or "Oven") ||
                           e.GetProperty(SpreadExplorationResidents.RoleKey) is not ("resident" or "shelter" or "oven")) return false;
                    }
                    else if(e.BlueprintName=="CropRow") grain++;
                    else if(e.BlueprintName!="PetDog" && !(e.BlueprintName=="Sack" && u==x && v==y)) return false;
                    lifted.Add(e);
                }
            }
            if((kitchen ? lifted.Count!=4 : grain<12) || !InstallUpperLevel(plan,false,lifted)) return false;
            const WalkLevel top=WalkLevel.Upper;
            bool Place(Entity e,int u,int v)
            {
                if(e==null || !AddEntity(e,u,v,top)) return false;
                placed.Add(e);
                return true;
            }
            bool accepted=false;
            try
            {
                foreach(var e in lifted)
                {
                    var c=GetEntityCell(e);
                    if(!PlaceEntity(e,GetCell(c.X,c.Y,top))) return false;
                }
                if(kitchen)
                {
                    // Reuse the existing stone back wall. Leave the serving
                    // edge open for a customer on the stair landing.
                    for(int i=-4;i<=0;i++)
                    for(int j=-1;j<=0;j++)
                    {
                        bool left=i==-4,right=i==0,front=j==0;
                        var panel=BuildingBlocks.RoofBlock(factory,BuildingBlocks.Panel(left,right,i==-2,!front,front),
                            BuildingBlocks.Sign.None);
                        if(panel==null) return false;
                        // The oven is a layer-one fixture. Draw the eaves on their
                        // own building map without claiming the oven's Look target.
                        panel.GetPart<RenderPart>().RenderLayer=0;
                        if(!Place(BuildingBlocks.FloorBlock(factory,front ? BuildingBlocks.Deck.Sill : BuildingBlocks.Deck.Boards,
                           BuildingBlocks.Post(left,right,front),BuildingBlocks.Sign.None),x+i,y+j) ||
                           !Place(panel,x+i,y+j)) return false;
                    }
                    foreach(var (dx,dy) in new[]{(-7,-3),(-5,-3),(-8,0),(-6,0)})
                        if(!Place(factory.CreateEntity("BerryBush"),x+dx,y+dy)) return false;
                    if(!Place(factory.CreateEntity("Cistern"),x-6,y-2)) return false;
                }
                else
                {
                    var skin=factory.CreateEntity("Waterskin");
                    if(skin?.GetPart<WaterskinPart>() is not WaterskinPart bottle) return false;
                    bottle.Charges=0;
                    if(!BuildingBlocks.Porch(factory,x-1,y-4,5,3,BuildingBlocks.Sign.Produce,Place) ||
                       !Place(factory.CreateEntity("Cistern"),x+4,y-2) || !Place(skin,x+3,y-2) ||
                       !Place(factory.CreateEntity("WovenBasket"),x,y-3)) return false;
                }

                var low=SurfaceReach(origin,dry:true,groundOnly:true);
                foreach(var exit in exits) if(!low.Contains(exit)) return false;
                foreach(var c in before) if(!c.IsFoundation && !low.Contains(c)) return false;
                var work=GetCell(kitchen ? x-1 : x,y-1,top);
                if(work.BlocksMovement()) return false;
                var high=SurfaceReach(work,sameLevel:true);
                bool Beside(Cell c)=>high.Contains(GetCell(c.X+1,c.Y,top)) || high.Contains(GetCell(c.X-1,c.Y,top)) ||
                    high.Contains(GetCell(c.X,c.Y-1,top)) || high.Contains(GetCell(c.X,c.Y+1,top));
                foreach(var c in UpperCells)
                {
                    if(!high.Contains(c) && (!c.BlocksMovement() || !Beside(c))) return false;
                    if(!plan.TryStair(c.X,c.Y,out var f)) continue;
                    var foot=GetCell(f.x,f.y);
                    if(!high.Contains(c) || !low.Contains(foot) || !low.Contains(GetCell(2*f.x-c.X,2*f.y-c.Y)) ||
                       !high.Contains(GetCell(2*c.X-f.x,2*c.Y-f.y,top)) ||
                       StepDestination(foot,c.X,c.Y)!=c || StepDestination(c,f.x,f.y)!=foot) return false;
                }
                if(kitchen)
                {
                    // Preserve two usable sides at every service after fitting the counter.
                    foreach(var owner in GetReadOnlyEntities())
                    {
                        if(owner.GetProperty(SpreadExplorationResidents.RoleKey) is not ("resident" or "oven" or "cot" or "chair")) continue;
                        var c=GetEntityCell(owner);
                        var reach=c.Level==top ? high : low;
                        int ports=0;
                        if(reach.Contains(GetCell(c.X+1,c.Y,c.Level))) ports++;
                        if(reach.Contains(GetCell(c.X-1,c.Y,c.Level))) ports++;
                        if(reach.Contains(GetCell(c.X,c.Y+1,c.Level))) ports++;
                        if(reach.Contains(GetCell(c.X,c.Y-1,c.Level))) ports++;
                        if(ports<2) return false;
                    }
                }
                foreach(var c in UpperCells)
                    if(GetCell(c.X,c.Y).IsFoundation)
                        GetCell(c.X,c.Y).Objects[0].SetIntProperty(FarmsteadMarker,kitchen ? 2 : 1);
                RegisterFarmstead(plan,kitchen ? 2 : 1);
                accepted=true;
                return true;
            }
            finally
            {
                if(!accepted)
                {
                    foreach(var e in placed) RemoveEntity(e);
                    RemoveUnoccupiedSurface(plan);
                    foreach(var e in lifted)
                    {
                        var c=GetEntityCell(e);
                        if(c.Level==top) PlaceEntity(e,GetCell(c.X,c.Y));
                    }
                }
            }
        }
    }
}
