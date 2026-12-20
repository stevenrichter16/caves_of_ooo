using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        internal const string WheelBin="Spread.WheelBin";

        // Fit the existing spill and pollinator patch after the population has
        // settled. Leave the rolled cache, encounter actors and waysites alone.
        void FinishSheafgate(OverworldZoneManager world,SpreadExplorationEntry entry,bool orchard)
        {
            var p=SpreadCompositionPlan.Create(ZoneID,world.WorldSeed,
                orchard ? Formation.Hedgerow : Formation.OldRoad,entry.Topology);
            var west=GetCell(0,p.WestY);
            if(west.BlocksMovement())return;
            bool Has(int i,int j,string key)=>GetCell(i,j)?.Objects.Exists(e=>e.BlueprintName==key)==true;
            bool Track(int i,int j)=>GetCell(i,j)?.Objects.Exists(e=>e.GetIntProperty(SpreadFieldLayout.WearKey)>0)==true;
            var anchors=new List<Cell>();
            foreach(var e in GetReadOnlyEntities())
                if(e.BlueprintName==(orchard ? "Beehive" : "Crate"))anchors.Add(GetEntityCell(e));

            foreach(var at in anchors)
            {
                if(orchard)
                {
                    int i=at.X,j=at.Y;
                    if(i<8 || i+14>=Width || j<3 || j+10>=Height ||
                       !Has(i-1,j,"BerryBush") || !Has(i+1,j,"BerryBush") ||
                       !Has(i-3,j+2,"Hedge") || !Has(i-2,j+2,"Hedge") ||
                       !Track(i+4,j+3) || !Track(i+4,j+4))continue;
                    if(TrySheafgate(world.Factory,p,west,i,j,true))return;
                }
                else
                {
                    // Trace the northern feeder back from the south turnout.
                    int j=at.Y-4;
                    if(j<9 || !Track(at.X+1,at.Y) || !Has(at.X,j,"RoadStone"))continue;
                    for(int i=at.X-4;i>=at.X-15;i--)
                    {
                        if(i<17 || i+18>=Width || !Has(i,j-1,"RoadStone") ||
                           !Has(i+2,j-1,"RoadStone") || Has(i-1,j-1,"RoadStone") ||
                           Has(i+3,j-1,"RoadStone") || !Has(i,j-7,"RoadStone"))continue;
                        if(TrySheafgate(world.Factory,p,west,i,j,false))return;
                    }
                }
            }
        }

        bool TrySheafgate(EntityFactory factory,SpreadCompositionPlan p,Cell west,int x,int y,bool orchard)
        {
            var plan=new UpperLevelLayout();
            bool valid=true;
            void Row(int dy,int left,int right,bool bridge=false)
            {
                int j=y+dy;
                for(int i=x+left;i<=x+right && valid;i++)
                {
                    var c=GetCell(i,j);
                    valid=!c.IsInterior && c.Occupants.Count==c.Objects.Count && c.Objects.Count>0 &&
                          c.Objects[0].BlueprintName=="Grass" && !(i==40 && j==12) &&
                          TileState.Get(i,j) is not {IsEmpty:false};
                    if(!valid)return;
                    valid=bridge ? c.Objects.Count==1 || c.Objects.Count==2 && c.Objects[1].BlueprintName=="Hedge" :
                        c.Objects.Count==1 && !GenReservedCells.Contains((i,j)) && !p.IsApproach(i,j) &&
                        !p.IsLawn(i,j) && c.Objects[0].GetIntProperty(SpreadFieldLayout.WearKey)==0;
                    if(valid)valid=plan.TryAddSurface(i,j,bridge ? UpperSupport.Span : UpperSupport.Solid);
                }
            }
            bool Step(int i,int j,int dx,int dy)=>plan.TryAddStair(x+i+dx,y+j+dy,x+i,y+j);
            if(orchard)
            {
                // Two short plank runs at right angles. One clears the living
                // thorn, the other keeps the path to the berry patch open.
                Row(-1,-3,-2); Row(0,-4,-2); Row(1,-4,-2);
                Row(2,-3,-2,true);
                Row(3,-3,2); Row(4,-3,2); Row(5,-3,2);
                Row(6,-2,2); Row(7,-2,1);
                for(int j=3;j<=4;j++)Row(j,3,5,true);
                Row(3,6,10); Row(4,6,11);
                if(!valid || !Step(-4,0,-1,0) || !Step(-3,5,-1,0) ||
                   !Step(0,7,0,1) || !Step(11,4,1,0))return false;
            }
            else
            {
                // The west workshop opens onto a stone apron. A separate
                // first-aid stop wraps the inside of the bend across the lane.
                Row(-7,-11,-4); Row(-6,-12,-3);
                Row(-5,-13,-2); Row(-4,-13,-2);
                Row(-3,-12,-2); Row(-2,-11,-6);
                Row(-8,7,10); Row(-7,6,12); Row(-6,5,13);
                Row(-5,5,14); Row(-4,5,13); Row(-3,6,13); Row(-2,6,9);
                if(!valid || !Step(-13,-5,-1,0) || !Step(-3,-6,1,0) || !Step(-4,-3,0,1) ||
                   !Step(5,-4,-1,0) || !Step(12,-3,0,1) || !Step(14,-5,1,0))return false;
            }
            var before=SurfaceReach(west,true,true);
            if(!InstallUpperLevel(plan,false))return false;
            var placed=new List<Entity>();
            bool Place(Entity item,int i,int j)
            {
                if(item==null || !AddEntity(item,i,j,WalkLevel.Upper))return false;
                placed.Add(item);
                return true;
            }
            bool Put(string name,int dx,int dy)=>Place(factory.CreateEntity(name),x+dx,y+dy);
            bool Stock(string holder,string contents,int dx,int dy)
            {
                var item=factory.CreateEntity(holder);
                if(item?.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity(contents))!=true)return false;
                if(contents=="SalvagedTimber")
                {
                    item.SetIntProperty(WheelBin,1);
                    item.GetPart<RenderPart>().DisplayName="wheelwright's bin";
                }
                return Place(item,x+dx,y+dy);
            }
            bool keep=false;
            try
            {
                if(orchard)
                {
                    if(!Put("WickrushCandle",-2,-1) || !Put("Beehive",1,3) ||
                       !Put("BerryBush",-2,6) || !Put("BerryBush",1,6) ||
                       !Stock("WovenBasket","Honeycomb",-1,4) ||
                       !Put("Beehive",7,3) || !Put("Beehive",9,3) ||
                       !Put("WovenBasket",6,3))return false;
                }
                else
                {
                    if(!BuildingBlocks.Room(factory,x-11,y-7,Place,
                        "#######","#oofbb#","|oofbb|","#offoo#","###-###") ||
                       !Stock("WoodenBarrel","SalvagedTimber",-10,-6) ||
                       !Put("Hatchet",-6,-6) || !Put("Torch",-6,-4) ||
                       !Put("Crate",-10,-4) || !Put("Crate",-12,-3) ||
                       !Stock("AlchemyShelf","Antidote",5,-5) ||
                       !Put("WoodenBarrel",11,-7) || !Put("Torch",11,-6) ||
                       !Stock("WovenBasket","WildBerries",7,-3))return false;
                    // Leave the first landing free. Someone coming in off the
                    // road can open the antidote shelf before walking to the mat.
                    for(int i=7;i<=10;i++)
                    for(int j=-7;j<=-6;j++)
                        if(!Place(BuildingBlocks.FloorBlock(factory,BuildingBlocks.Deck.Rush),x+i,y+j))return false;
                    if(!Put("Bed",8,-7) || !Put("Chair",10,-7))return false;
                }
                var first=GetCell(x+(orchard ? -2 : -8),y+(orchard ? 4 : -5),WalkLevel.Upper);
                var second=orchard ? null : GetCell(x+9,y-5,WalkLevel.Upper);
                if(!CheckSpreadWalk(p,plan,west,before,first,second))return false;
                var kind=orchard ? BridleSite.HoneyBank : BridleSite.WheelYard;
                foreach(var c in UpperCells)
                    if(GetCell(c.X,c.Y).IsFoundation)GetCell(c.X,c.Y).Objects[0].SetIntProperty(BridleMarker,(int)kind);
                RegisterBridleway(plan,kind);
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
