using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string LampwellSurface="Overworld.12.3.0";

        // The entrance is on the east. Keep the hole, the lower route to the
        // descent, the pipe works and any existing visit completely intact.
        void FinishLamplight(OverworldZoneManager world)
        {
            var site=world.WorldMap?.GetPOI(12,3);
            if(site?.Type!=POIType.Sinkhole || site.Name!="Lampwell" || !string.IsNullOrEmpty(site.Profile) ||
               world.WorldMap.GetBiome(12,3)!=BiomeType.Spread || LairStacks.HasSavedColumn(world,ZoneID))return;
            var stair=GetCell(52,12);
            if(stair.BlocksMovement() || !stair.Objects.Exists(e=>e.HasPart<StairsDownPart>()))return;
            var before=SurfaceReach(stair,true,true);
            if(!before.Contains(GetCell(40,12)))return;

            // Prefer the gap nearest the mouth. Align the short bridge across
            // the actual approach, leaving room to move beneath it both ways.
            foreach(int y in new[]{10,9,11,8})
            for(int x=61;x<=72;x++)
                if(TryLampHouse(world.Factory,stair,before,x,y,false))return;

            // On wooded approaches there may be no room for a bridge.
            // Work outward from the gate and fold the medicine stop into
            // the entrance apron instead of clearing the native vegetation.
            for(int offset=0;offset<=9;offset++)
            for(int x=56;x<=71;x++)
            {
                if(11+offset<=20 && TryLampHouse(world.Factory,stair,before,x,11+offset,true))return;
                if(offset>0 && 11-offset>=5 && TryLampHouse(world.Factory,stair,before,x,11-offset,true))return;
            }
        }

        bool TryLampHouse(EntityFactory factory,Cell stair,HashSet<Cell> before,int x,int y,bool compact)
        {
            const WalkLevel top=WalkLevel.Upper;
            bool Open(int u,int v)
            {
                var c=GetCell(u,v);
                return c!=null && !c.IsInterior && !GenReservedCells.Contains((u,v)) &&
                    c.Occupants.Count==1 && c.Objects.Count==1 && c.Objects[0].BlueprintName=="Grass" &&
                    TileState.Get(u,v) is not {IsEmpty:false} && before.Contains(c);
            }
            if(!compact && (!Open(x-5,y) || !Open(x-6,y) || !Open(x-4,y+6) || !Open(x-5,y+6)
               || !Open(x+2,y+9) || !Open(x+2,y+10)))return false;
            if(compact && (!Open(x-1,y+2) || !Open(x-2,y+2) ||
               !Open(x+6,y-1) || !Open(x+7,y-1) || !Open(x+2,y+1)))return false;

            var plan=new UpperLevelLayout();
            bool Row(int j,int left,int right,UpperSupport support=UpperSupport.Solid)
            {
                for(int i=left;i<=right;i++)
                    if(!Open(x+i,y+j) || !plan.TryAddSurface(x+i,y+j,support))return false;
                return true;
            }
            if(compact)
            {
                if(!Row(-3,0,4) || !Row(-2,0,5) || !Row(-1,0,5) || !Row(0,0,5)
                   || !Row(2,0,4) || !Row(1,2,2))return false;
                // Round off the porch wherever the two shoulders are clear.
                // Do not leave single pockets of dry ground inside a U.
                for(int i=1;i>=0;i--)
                    if(!Open(x+i,y+1) || !Row(1,i,i))break;
                for(int i=3;i<=4;i++)
                    if(!Open(x+i,y+1) || !Row(1,i,i))break;
                if(!plan.TryAddStair(x-1,y+2,x,y+2) || !plan.TryAddStair(x+6,y-1,x+5,y-1))return false;
            }
            else
            {
                if(!Row(-6,-1,4))return false;
                for(int j=-5;j<=-2;j++)if(!Row(j,-1,5))return false;
                if(!Row(-1,-3,5) || !Row(0,-4,4))return false;
                for(int j=1;j<=4;j++)if(!Row(j,0,1,UpperSupport.Span))return false;
                if(!Row(5,-2,3) || !Row(6,-3,5) || !Row(7,-2,5) || !Row(8,0,4) ||
                   !plan.TryAddStair(x-5,y,x-4,y) || !plan.TryAddStair(x-4,y+6,x-3,y+6) ||
                   !plan.TryAddStair(x+2,y+9,x+2,y+8))return false;
            }
            if(!InstallUpperLevel(plan,false))return false;

            var placed=new List<Entity>();
            bool Place(Entity e,int u,int v)
            {
                if(e==null || !AddEntity(e,u,v,top))return false;
                placed.Add(e);
                return true;
            }
            bool Put(string id,int i,int j)=>Place(factory.CreateEntity(id),x+i,y+j);
            bool Stock(string id,string name,int i,int j)
            {
                var holder=factory.CreateEntity(id);
                return holder?.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity(name))==true &&
                    Place(holder,x+i,y+j);
            }
            bool keep=false;
            try
            {
                if(compact)
                {
                    if(!BuildingBlocks.Room(factory,x,y-3,Place,
                        "#####","#bfo#","#fff|","##-##") ||
                       !Stock("WoodenBarrel","LanternOil",1,-2) ||
                       !Put("Torch",3,-2) || !Stock("AlchemyShelf","Antidote",4,2))return false;
                }
                else
                {
                    // Brick oil bay, clear flagstone aisle and timber packing
                    // bay. The second door opens onto the east gallery.
                    if(!BuildingBlocks.Room(factory,x-1,y-6,Place,
                        "######","#bbfo#","#ffff|","#offo#","##-###") ||
                       !Stock("WoodenBarrel","LanternOil",0,-5) ||
                       !Put("Torch",2,-5) || !Put("Chair",3,-3) ||
                       !Put("Crate",-2,-1))return false;

                    // An open recovery station across the lane. The mat does
                    // not cover either stair landing or the bridge threshold.
                    for(int j=6;j<=7;j++)
                    for(int i=3;i<=4;i++)
                        if(!Place(BuildingBlocks.FloorBlock(factory,BuildingBlocks.Deck.Rush),x+i,y+j))return false;
                    if(!Put("Bed",4,6) || !Stock("AlchemyShelf","Antidote",-1,5) || !Put("Chair",3,7))return false;
                }
                var low=SurfaceReach(stair,true,true);
                foreach(var c in before)if(!c.IsFoundation && !low.Contains(c))return false;
                if(!CheckLandings(plan,low,GetCell(x+1,compact?y+2:y,top)))return false;
                foreach(var c in UpperCells)
                {
                    var support=GetCell(c.X,c.Y);
                    if(support.IsFoundation)support.Objects[0].SetIntProperty(BridleMarker,(int)BridleSite.LampHouse);
                }
                RegisterBridleway(plan,BridleSite.LampHouse);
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
