using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string PollenMarker="Spread.Pollen";
        internal enum PollenSite { None, Forage=1, Trapper=2, Grain=3, Apiary=4 }
        internal PollenSite Pollen { get; private set; }

        void RegisterPollen(UpperLevelLayout plan,PollenSite site)
        {
            Pollen=site;
            if(site==PollenSite.Forage)RegisterLarkspur(plan,false);
            else RegisterBridleway(plan,site==PollenSite.Trapper ? BridleSite.Trapper :
                site==PollenSite.Grain ? BridleSite.Kitchen : BridleSite.HoneyBank);
        }

        internal static bool PollenEligible(SpreadExplorationEntry e)
        {
            if(e.Family==SpreadExplorationFamily.SnakeForage)return SpreadMeadowBuilder.Eligible(e);
            return e.Family is SpreadExplorationFamily.TrappersStore or SpreadExplorationFamily.WaysideKitchen
                && e.Topology!=SpreadExplorationTopology.Legacy
                && e.ZoneID is not ("Overworld.11.9.0" or "Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0")
                && e.ZoneID!=ReferenceGladePlan.ZoneID && SpreadCompositionPlan.IsWildernessZone(e.ZoneID)
                && FormationSelector.For(BiomeType.Spread,e.ZoneID)==Formation.Fallow;
        }

        // Only on a fresh visit, after the encounters, ordinary banks and
        // larger crossings have had their turn. Never repurpose a worksite.
        void FinishPollen(OverworldZoneManager world,SpreadExplorationEntry e)
        {
            var form=FormationSelector.For(BiomeType.Spread,ZoneID);
            var p=SpreadCompositionPlan.Create(ZoneID,world.WorldSeed,form,e.Topology);
            var west=GetCell(0,p.WestY);
            if(west.BlocksMovement())return;
            bool At(int x,int y,string name)=>GetCell(x,y)?.Objects.Exists(o=>o.BlueprintName==name)==true;
            var anchors=new List<(PollenSite site,int x,int y)>();
            var vipers=new List<Cell>();
            var berries=new List<Cell>();
            var hives=new List<Cell>();
            foreach(var owner in GetReadOnlyEntities())
            {
                if(owner.Properties.ContainsKey(SpreadExplorationWorksites.RoleKey))return;
                var a=GetEntityCell(owner);
                int i=a.X,j=a.Y;
                if(form==Formation.FlowerMeadow)
                {
                    if(owner.BlueprintName=="Viper")vipers.Add(a);
                    if(owner.BlueprintName=="BerryBush")berries.Add(a);
                    if(owner.BlueprintName=="Beehive")hives.Add(a);
                }
                else if(e.Family==SpreadExplorationFamily.WaysideKitchen)
                {
                    if(owner.BlueprintName=="Oven" && At(i+2,j,"SpreadWaysideCook") && At(i-1,j+3,"MillStone")
                        && At(i+1,j,"Hedge") && At(i+1,j+2,"Hedge"))
                        anchors.Add((PollenSite.Grain,i,j+2));
                }
                else if(owner.BlueprintName=="StrongBox")
                {
                    // Match the gate itself. The box can sit anywhere in
                    // the receiving apron below the last two flights.
                    for(int v=j-5;v<=j-3;v++)
                    for(int u=i-23;u<=i-19;u++)
                        if(At(u,v-1,"Hedge") && At(u,v+2,"Hedge"))
                            anchors.Add((PollenSite.Trapper,u+9,v));
                }
            }
            foreach(var hive in hives)
                anchors.Add((PollenSite.Apiary,hive.X+2,hive.Y+1));
            foreach(var bush in berries)
            {
                if(!vipers.Exists(v=>System.Math.Abs(v.X-bush.X)+System.Math.Abs(v.Y-bush.Y)<=6))continue;
                for(int offset=0;offset<3;offset++)
                    anchors.Add((PollenSite.Forage,bush.X-5+offset,bush.Y-10));
            }
            foreach(var (site,x,y) in anchors)
                if(TryPollen(world.Factory,p,west,site,x,y))return;
        }

        bool TryPollen(EntityFactory factory,SpreadCompositionPlan p,Cell west,PollenSite site,int x,int y)
        {
            var plan=new UpperLevelLayout();
            bool valid=true;
            void Row(int v,int left,int right,bool span=false)
            {
                int j=y+v;
                for(int i=x+left;i<=x+right && valid;i++)
                {
                    var c=GetCell(i,j);
                    valid=i>0 && i<Width-1 && j>0 && j<Height-1 && !(i==40 && j==12) &&
                        !c.IsInterior && c.Occupants.Count==c.Objects.Count && c.Objects.Count>0 &&
                        c.Objects[0].BlueprintName=="Grass" && TileState.Get(i,j) is not {IsEmpty:false};
                    if(!valid)return;
                    var turf=c.Objects[0];
                    valid=turf.GetIntProperty(SpreadMeadowBuilder.PathKey)==0 &&
                          turf.GetIntProperty(SpreadFallowBuilder.PathKey)==0 &&
                          turf.GetIntProperty(SpreadFallowBuilder.SoilKey)==0;
                    if(span && site==PollenSite.Grain)
                        valid&=c.Objects.Count==2 && c.Objects[1].BlueprintName=="Hedge";
                    else valid&=c.Objects.Count==1 && (span ||
                            !GenReservedCells.Contains((i,j)) && !p.IsLawn(i,j) && !p.IsApproach(i,j));
                    if(valid)valid=plan.TryAddSurface(i,j,span ? UpperSupport.Span : UpperSupport.Solid);
                }
            }
            bool Step(int u,int v,int dx,int dy)=>plan.TryAddStair(x+u+dx,y+v+dy,x+u,y+v);
            switch(site)
            {
                case PollenSite.Forage:
                    // Wrap the water side of the open verge. The low trail
                    // still reaches both the berries and the cave directly.
                    Row(-4,2,6); Row(-3,-1,7); Row(-2,-3,8); Row(-1,-4,5);
                    Row(0,-5,1); Row(1,-5,0); Row(2,-4,2); Row(3,-2,3);
                    if(!valid || !Step(-5,1,-1,0) || !Step(8,-2,1,0) || !Step(2,3,0,1))return false;
                    break;
                case PollenSite.Trapper:
                    // A covered sorting room, a loading apron facing the
                    // cache and a narrow crossing to the actual hedge gate.
                    Row(-2,-7,-4); Row(-1,-8,-4); Row(0,-8,-4); Row(1,-7,-4);
                    Row(-1,-3,-1,true); Row(0,-3,-1,true);
                    Row(-3,3,11); Row(-2,1,12); Row(-1,0,13); Row(0,0,13);
                    Row(1,1,12); Row(2,4,11);
                    if(!valid || !Step(-8,0,-1,0) || !Step(13,0,1,0) || !Step(11,2,0,1))return false;
                    break;
                case PollenSite.Grain:
                    // Span the living thorn without uprooting it or paving
                    // the ground between the cook, oven and hand mill.
                    Row(0,0,0); Row(0,1,1,true); Row(0,2,3);
                    Row(1,0,0); Row(1,1,1,true); Row(1,2,3);
                    Row(2,0,0); Row(2,2,5);
                    if(!valid || !Step(0,0,-1,0) || !Step(3,0,1,0) ||
                       !Step(0,2,0,1) || !Step(3,2,0,1))return false;
                    break;
                case PollenSite.Apiary:
                    // Follow the flowering edge from the two low hives to
                    // the far side of the croft. Leave a lane below the bank.
                    Row(-2,3,6); Row(-1,1,8); Row(-1,10,12);
                    Row(0,0,12); Row(1,1,4); Row(1,8,11);
                    if(!valid || !Step(0,0,-1,0) || !Step(12,-1,1,0) || !Step(6,0,0,1))return false;
                    break;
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
            bool Put(string name,int u,int v)=>Place(factory.CreateEntity(name),x+u,y+v);
            bool Stock(string container,string item,int u,int v)
            {
                var o=factory.CreateEntity(container);
                return o?.GetPart<ContainerPart>()?.AddItem(factory.CreateEntity(item))==true && Place(o,x+u,y+v);
            }
            bool keep=false;
            try
            {
                switch(site)
                {
                    case PollenSite.Forage:
                        if(!Stock("AlchemyShelf","Antidote",-3,0) || !Put("Torch",0,2) ||
                           !Stock("WoodenBarrel","LanternOil",4,-3))return false;
                        break;
                    case PollenSite.Trapper:
                        if(!BuildingBlocks.Room(factory,x+5,y-3,Place,
                            "######","#bbfo#","#ffff|","#offo#","##-###") ||
                           !Stock("WoodenBarrel","LanternOil",6,-2) || !Put("Torch",9,-2) ||
                           !Put("Hatchet",6,0) || !Put("Crate",3,-2) ||
                           !Stock("WovenBasket","WildBerries",-5,-2))return false;
                        break;
                    case PollenSite.Grain:
                        if(!Put("RipeCropRow",4,2) || !Put("CropRow",5,2) ||
                           !Put("RipeCropRow",2,2) || !Put("WovenBasket",2,1))return false;
                        break;
                    case PollenSite.Apiary:
                        if(!Put("BerryBush",3,-2) || !Put("BerryBush",5,-2) ||
                           !Stock("WovenBasket","Honeycomb",2,1) || !Put("WickrushCandle",8,-1) ||
                           !Put("Beehive",10,1))return false;
                        break;
                }
                // Enter the west flight from the open ground beside the oven.
                // Extending the deck north would hide the oven behind its lip.
                if(!CheckSpreadWalk(p,plan,west,dry,GetCell(x,y,WalkLevel.Upper),
                    bendWest:site==PollenSite.Grain))return false;
                foreach(var c in UpperCells)
                    if(GetCell(c.X,c.Y).IsFoundation)GetCell(c.X,c.Y).Objects[0].SetIntProperty(PollenMarker,(int)site);
                RegisterPollen(plan,site);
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
