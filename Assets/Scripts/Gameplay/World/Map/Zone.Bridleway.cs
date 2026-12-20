using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string BridleMarker="Spread.Bridleway";
        // Values 1 and 2 are already present in saved kitchen and spring visits.
        enum BridleSite { None, Kitchen=1, Drovers=2, HoneyBank=3, WheelYard=4, LampHouse=5, Trapper=6 }
        BridleSite bridleSite;
        public bool HasKitchenWalk=>bridleSite==BridleSite.Kitchen;
        public bool HasDroversYard=>bridleSite==BridleSite.Drovers;
        public bool HasHoneyBank=>bridleSite==BridleSite.HoneyBank;
        public bool HasWheelYard=>bridleSite==BridleSite.WheelYard;
        public bool HasLampHouse=>bridleSite==BridleSite.LampHouse;
        public bool HasTrapperLoft=>bridleSite==BridleSite.Trapper;
        public bool HasStoneYard=>HasDroversYard || HasWheelYard || HasLampHouse || HasTrapperLoft;
        public bool HasBridleway=>bridleSite!=BridleSite.None;

        void RegisterBridleway(UpperLevelLayout plan,BridleSite kind)
        {
            bridleSite=kind;
            RegisterSurfaceAccess(plan);
            foreach(var at in surfaceAccess)GenReservedCells.Add(at);
        }

        internal void FinishBridleway(OverworldZoneManager world)
        {
            if(UpperLayout!=null || ZoneID==KitchenBatchPart.KitchenZoneID ||
               ZoneID is "Overworld.9.14.0" or "Overworld.8.7.0")return;
            if(ZoneID==LampwellSurface)
            {
                FinishLamplight(world);
                return;
            }
            var e=world.Exploration?.Find(ZoneID);
            if(e?.PlacementEligible!=true)return;
            if(PollenEligible(e))
            {
                FinishPollen(world,e);
                return;
            }
            if(SpreadRiverMeadowBuilder.Eligible(e) ||
               e.Family is SpreadExplorationFamily.LastGleanings or SpreadExplorationFamily.CoolingWorkPatch &&
               SpreadFieldLayout.Eligible(ZoneID,e.Topology))
            {
                FinishHaywater(world,e);
                return;
            }
            bool orchard=e.Family==SpreadExplorationFamily.None && SpreadHedgerowLayout.Eligible(ZoneID,e.Topology);
            if(orchard || e.Family==SpreadExplorationFamily.RoadSpill && SpreadOldRoadBuilder.Eligible(e))
            {
                FinishSheafgate(world,e,orchard);
                return;
            }
            bool kitchen=e.Family==SpreadExplorationFamily.WaysideKitchen &&
                         SpreadHedgerowLayout.Eligible(ZoneID,e.Topology);
            if(!kitchen && !(e.Family==SpreadExplorationFamily.None && SpreadOldRoadBuilder.Eligible(e)))return;
            var p=SpreadCompositionPlan.Create(ZoneID,world.WorldSeed,
                kitchen ? Formation.Hedgerow : Formation.OldRoad,e.Topology);
            var west=GetCell(0,p.WestY);
            if(west.BlocksMovement())return;

            // Work from the hinge in the hedge or the paved fork. Only make
            // the crossing if both ends still serve the intended destinations.
            bool Has(int i,int j,string key)=>GetCell(i,j)?.Objects.Exists(a=>a.BlueprintName==key)==true;
            bool Track(int i,int j)=>GetCell(i,j).Objects.Exists(a=>a.GetIntProperty(SpreadFieldLayout.WearKey)>0);
            var stops=new List<Cell>();
            foreach(var o in GetReadOnlyEntities())
                if(kitchen ? o.BlueprintName=="Oven" && o.GetProperty(SpreadExplorationResidents.RoleKey)=="oven" :
                   o.BlueprintName=="DroversTrough" && o.GetPart<WellPart>()?.HasWater==true)
                    stops.Add(GetEntityCell(o));
            foreach(var stop in stops)
            {
                if(kitchen)
                {
                    if(!Has(stop.X+2,stop.Y,"SpreadWaysideCook"))continue;
                    for(int i=stop.X-10;i>=stop.X-16;i--)
                    {
                        if(i<6 || i+14>=Width || !Has(i,7,"Hedge") || !Has(i,8,"Hedge") ||
                           !Track(i+3,12) || !Track(i+4,12) || !Has(i-2,9,"Crate"))continue;
                        if(TryBridleway(world.Factory,p,west,i,true))return;
                    }
                }
                else
                {
                    if(!Has(stop.X-1,stop.Y,"HitchingPost") || stop.Y!=15)continue;
                    int x=stop.X-9;
                    if(x<10 || x+14>=Width || !Track(x-7,19) || !Track(x-8,19) ||
                       !Has(x,14,"RoadStone") || Has(x-1,14,"RoadStone") || Has(x+3,14,"RoadStone"))continue;
                    if(TryBridleway(world.Factory,p,west,x,false))return;
                }
            }
        }

        bool TryBridleway(EntityFactory factory,SpreadCompositionPlan p,Cell west,int x,bool kitchen)
        {
            var plan=new UpperLevelLayout();
            bool valid=true;
            void Row(int j,int left,int right,bool span=false)
            {
                for(int i=x+left;i<=x+right && valid;i++)
                {
                    var c=GetCell(i,j);
                    valid=!c.IsInterior && c.Occupants.Count==c.Objects.Count && c.Objects.Count>0 &&
                        !(i==40 && j==12) && TileState.Get(i,j) is not {IsEmpty:false};
                    if(!valid)return;
                    var ground=c.Objects[0];
                    if(span)
                        valid=kitchen ? ground.BlueprintName=="Grass" &&
                            (c.Objects.Count==1 || c.Objects.Count==2 && c.Objects[1].BlueprintName=="Hedge") :
                            c.Objects.Count==1 && ground.BlueprintName=="RoadStone" &&
                            ground.GetIntProperty(SpreadOldRoadBuilder.PavingKey)>0;
                    else valid=c.Objects.Count==1 && ground.BlueprintName=="Grass" &&
                        ground.GetIntProperty(SpreadFieldLayout.WearKey)==0 && !GenReservedCells.Contains((i,j)) &&
                        !p.IsLawn(i,j) && !p.IsApproach(i,j);
                    if(valid)valid=plan.TryAddSurface(i,j,span ? UpperSupport.Span : UpperSupport.Solid);
                }
            }
            bool Step(int u,int v,int dx,int dy)=>plan.TryAddStair(x+u+dx,v+dy,x+u,v);
            if(kitchen)
            {
                // Cross the standing thorn beside the grain crate. The long
                // beds turn south across the footpath to the kitchen wicket.
                Row(6,-2,-1); Row(6,2,9);
                for(int j=7;j<=8;j++){Row(j,-2,-1); Row(j,0,0,true); Row(j,1,10);}
                Row(9,1,9); Row(10,2,6);
                for(int j=11;j<=13;j++)Row(j,3,4,true);
                Row(14,2,4);
                for(int j=15;j<=17;j++)Row(j,1,5);
                Row(18,2,5);
                if(!valid || !Step(-2,7,-1,0) || !Step(10,8,1,0) ||
                   !Step(5,16,1,0) || !Step(3,18,0,1))return false;
            }
            else
            {
                // A loading door off the turnout, a high crosswalk over the
                // south fork and a flight down beside the working spring.
                for(int j=16;j<=19;j++)Row(j,-6,-1);
                Row(20,-5,-1);
                Row(18,0,2,true); Row(19,0,2,true);
                Row(16,4,7); Row(17,3,7);
                Row(18,3,9); Row(19,3,10);
                Row(20,4,10); Row(21,7,9);
                if(!valid || !Step(-6,19,-1,0) || !Step(7,16,1,0) || !Step(8,21,0,1))return false;
            }
            var dry=SurfaceReach(west,true,true);
            if(!InstallUpperLevel(plan,false))return false;
            var placed=new List<Entity>();
            bool Place(Entity o,int i,int j)
            {
                if(o==null || !AddEntity(o,i,j,WalkLevel.Upper))return false;
                placed.Add(o);
                return true;
            }
            bool Put(string name,int i,int j)=>Place(factory.CreateEntity(name),x+i,j);
            bool keep=false;
            try
            {
                if(kitchen)
                {
                    for(int i=2;i<=8;i++)
                    {
                        if(i==4 || i==5)continue;
                        if(!Put(i==7 ? "RipeCropRow" : "CropRow",i,6) ||
                           !Put(i==3 || i==8 ? "RipeCropRow" : "CropRow",i,7))return false;
                    }
                    if(!Put("WovenBasket",5,9) || !Put("BerryBush",2,15) ||
                       !Put("BerryBush",2,17) || !Put("WovenBasket",4,17))return false;
                }
                else
                {
                    var skin=factory.CreateEntity("Waterskin");
                    var barrel=factory.CreateEntity("WoodenBarrel");
                    if(skin?.GetPart<WaterskinPart>() is not WaterskinPart vessel ||
                       barrel?.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity("LanternOil"))!=true)return false;
                    vessel.Charges=0;
                    if(!BuildingBlocks.Room(factory,x-5,16,Place,"#####","#off#","##-##") ||
                       !Place(barrel,x-4,17) || !Put("Torch",-2,17) ||
                       !Place(skin,x+5,16) || !Put("WovenBasket",8,18) || !Put("Crate",9,20))return false;
                }
                var first=GetCell(x+(kitchen ? 4 : 1),kitchen ? 8 : 19,WalkLevel.Upper);
                if(!CheckSpreadWalk(p,plan,west,dry,first))return false;
                foreach(var c in UpperCells)
                    if(GetCell(c.X,c.Y).IsFoundation)GetCell(c.X,c.Y).Objects[0].SetIntProperty(BridleMarker,kitchen ? 1 : 2);
                RegisterBridleway(plan,kitchen ? BridleSite.Kitchen : BridleSite.Drovers);
                keep=true;
                return true;
            }
            finally
            {
                if(!keep)UndoSpreadWalk(plan,placed,new List<Entity>());
            }
        }
    }
}
