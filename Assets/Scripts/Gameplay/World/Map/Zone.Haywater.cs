using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        const string HaywaterMarker="Spread.Haywater";
        internal enum HaywaterSite { None, Camp=1, Timber=2, Mill=3, Barn=4 }
        internal HaywaterSite Haywater {get; private set;}

        void RegisterHaywater(UpperLevelLayout plan,HaywaterSite site)
        {
            Haywater=site;
            if(site is HaywaterSite.Camp or HaywaterSite.Timber)RegisterRillway(plan,true);
            else RegisterFarmstead(plan,site==HaywaterSite.Mill ? 2 : 1);
        }

        // Fit on the final population. Existing crossings get first refusal.
        // Read real work sites rather than matching a particular world seed.
        void FinishHaywater(OverworldZoneManager world,SpreadExplorationEntry e)
        {
            var site=e.Family switch
            {
                SpreadExplorationFamily.WateringMargin=>HaywaterSite.Timber,
                SpreadExplorationFamily.LastGleanings=>HaywaterSite.Mill,
                SpreadExplorationFamily.CoolingWorkPatch=>HaywaterSite.Barn,
                _=>HaywaterSite.Camp
            };
            bool river=site is HaywaterSite.Camp or HaywaterSite.Timber;
            var p=SpreadCompositionPlan.Create(ZoneID,world.WorldSeed,
                river ? Formation.RiverMeadow : Formation.FieldStrips,e.Topology);
            var west=GetCell(0,p.WestY);
            if(west.BlocksMovement())return;
            bool Has(int i,int j,string key)=>GetCell(i,j)?.Objects.Exists(o=>o.BlueprintName==key)==true;
            bool Track(int i,int j)=>GetCell(i,j)?.Objects.Exists(o=>o.GetIntProperty(SpreadFieldLayout.WearKey)>0)==true;
            var anchors=new List<Cell>();
            bool works=false;
            foreach(var o in GetReadOnlyEntities())
            {
                if(o.BlueprintName==(river ? "SpreadDrawPoint" : "CopperPipe"))works=true;
                if(site switch
                {
                    HaywaterSite.Camp=>o.BlueprintName=="Campfire",
                    HaywaterSite.Timber=>o.BlueprintName=="FallenBeam",
                    HaywaterSite.Mill=>o.BlueprintName=="MillStone",
                    _=>o.BlueprintName=="Hedge"
                })anchors.Add(GetEntityCell(o));
            }
            if(!works && site is HaywaterSite.Timber or HaywaterSite.Barn)return;
            foreach(var anchor in anchors)
            {
                int x=anchor.X,y=anchor.Y;
                if(site==HaywaterSite.Camp && (!Has(x+2,y,"Bedroll") || !Has(x,y-1,"Sack")))continue;
                if(site==HaywaterSite.Mill && (!Has(x-5,y-1,"CropRow") || !Has(x-5,y+1,"CropRow")))continue;
                if(site==HaywaterSite.Barn && (Has(x-1,y,"Hedge") || !Has(x+9,y,"Hedge") ||
                   !Track(x+2,y+2) || !Track(x+24,y+2) || !Has(x+15,y,"CropRow")))continue;
                if(TryHaywater(world.Factory,p,west,x,y,site))return;
            }
        }

        bool TryHaywater(EntityFactory factory,SpreadCompositionPlan p,Cell west,int x,int y,HaywaterSite site)
        {
            var plan=new UpperLevelLayout();
            bool valid=true;
            void Row(int j,int left,int right,bool span=false)
            {
                int v=y+j;
                for(int u=x+left;valid && u<=x+right;u++)
                {
                    var c=GetCell(u,v);
                    valid=u>0 && v>0 && u<Width-1 && v<Height-1 && !(u==40 && v==12) &&
                        !c.IsInterior && c.Occupants.Count==c.Objects.Count && c.Objects.Count>0 &&
                        c.Objects[0].BlueprintName=="Grass" &&
                        !p.IsApproach(u,v) && !p.IsLawn(u,v);
                    if(!valid)return;
                    var soil=c.Objects[0];
                    bool wet=soil.GetIntProperty(SpreadRiverMeadowBuilder.Channel)>0 &&
                        TileState.CoatingTurns(u,v,"water")==ZoneTileState.Permanent;
                    // The builder reserves channel beds. Span them without
                    // occupying them. A solid bank must use unreserved turf.
                    bool clear=!GenReservedCells.Contains((u,v)) && TileState.Get(u,v) is not {IsEmpty:false} &&
                        soil.GetIntProperty(SpreadRiverMeadowBuilder.PathKey)==0 &&
                        soil.GetIntProperty(SpreadFieldLayout.WearKey)==0;
                    if(site==HaywaterSite.Barn && span)
                        valid=clear && c.Objects.Count==2 && c.Objects[1].BlueprintName=="Hedge";
                    else if(span)
                        valid=wet && c.Objects.Count==1 || clear &&
                            (c.Objects.Count==1 || c.Objects.Count==2 && c.Objects[1].BlueprintName=="Reeds");
                    else valid=clear && c.Objects.Count==1;
                    if(valid)valid=plan.TryAddSurface(u,v,span ? UpperSupport.Span : UpperSupport.Solid);
                }
            }
            bool Step(int i,int j,int dx,int dy)=>plan.TryAddStair(x+i+dx,y+j+dy,x+i,y+j);
            (int i,int j) start;
            switch(site)
            {
                case HaywaterSite.Camp:
                    // Leave the fire and bedding low. A branch of the bridge
                    // follows the rushes to a little spring above the bend.
                    Row(-1,4,6); Row(-1,7,8,true); Row(-1,9,13);
                    Row(0,4,6); Row(0,7,8,true); Row(0,9,13);
                    Row(1,4,5,true); Row(1,10,13); Row(2,10,12);
                    for(int j=2;j<=6;j++)Row(j,4,5,true);
                    Row(7,3,6); Row(8,4,6);
                    if(!valid || !Step(4,-1,-1,0) || !Step(13,0,1,0) || !Step(3,7,-1,0))return false;
                    start=(5,0);
                    break;
                case HaywaterSite.Timber:
                    // A beam can be worked from the open notch. The fork
                    // carries its tool down to the beam or out over the river.
                    Row(-2,2,5); Row(-1,2,6); Row(0,2,6);
                    Row(1,1,5);
                    Row(2,-2,-2); Row(2,-1,0,true); Row(2,1,6);
                    Row(3,-2,0,true); Row(3,1,4); Row(3,5,6,true);
                    Row(4,5,6,true); Row(5,5,6,true);
                    if(!valid || !Step(2,-1,-1,0) || !Step(-2,2,-1,0) || !Step(6,2,1,0))return false;
                    start=(2,1);
                    break;
                case HaywaterSite.Mill:
                    // Wrap the crop margin without moving the millstone or
                    // increasing the amount of ripe grain in Last Gleanings.
                    Row(-4,-2,1); Row(-3,-3,2); Row(-2,-3,3); Row(-1,-3,2);
                    Row(0,-3,-2); Row(1,-3,-2); Row(2,-3,-2);
                    if(!valid || !Step(-2,2,0,1) || !Step(3,-2,1,0))return false;
                    start=(0,-2);
                    break;
                default:
                    // The hedge remains alive beneath a gangway. The cart
                    // track and standing grain divide that plot from the inn.
                    Row(-3,1,7); Row(-2,-1,8); Row(-1,-1,8);
                    Row(0,2,3,true); Row(1,1,4);
                    Row(-3,17,28); Row(-2,17,28); Row(-1,17,28); Row(0,18,28); Row(1,19,27);
                    if(!valid || !Step(-1,-2,-1,0) || !Step(2,1,0,1) ||
                       !Step(17,-3,-1,0) || !Step(28,-1,1,0))return false;
                    start=(22,-1);
                    break;
            }
            var before=SurfaceReach(west,true,true);
            if(!InstallUpperLevel(plan,false))return false;
            var placed=new List<Entity>();
            const WalkLevel high=WalkLevel.Upper;
            Cell Top(int i,int j)=>GetCell(x+i,y+j,high);
            bool Place(Entity o,int u,int v)
            {
                if(o==null || !AddEntity(o,u,v,high))return false;
                placed.Add(o);
                return true;
            }
            bool Put(string key,int i,int j)
            {
                var o=factory.CreateEntity(key);
                if(o?.GetPart<WaterskinPart>() is WaterskinPart skin)skin.Charges=0;
                return Place(o,x+i,y+j);
            }
            bool keep=false;
            try
            {
                switch(site)
                {
                    case HaywaterSite.Camp:
                        if(!Put("Waterskin",10,0) || !Put("WickrushCandle",6,-1) ||
                           !Put("WovenBasket",6,8))return false;
                        break;
                    case HaywaterSite.Timber:
                        if(!Put("Hatchet",3,0) || !Put("WovenBasket",5,5) ||
                           !Put("Waterskin",4,1))return false;
                        break;
                    case HaywaterSite.Mill:
                        // The base Oven is scenery. Only the new field oven
                        // receives the wayside kitchen's cooking action.
                        var oven=factory.CreateEntity("Oven");
                        if(oven==null || oven.HasPart<CampfirePart>())return false;
                        oven.AddPart(new CampfirePart { AllowRest=false, FiniteCooking=false });
                        if(!Place(oven,x-1,y-3) || !Put("Cistern",-3,-1) || !Put("Chair",1,-3) ||
                           !Put("BerryBush",-2,-4) || !Put("BerryBush",0,-4) ||
                           !Put("BerryBush",-3,1))return false;
                        break;
                    case HaywaterSite.Barn:
                        if(!BuildingBlocks.Room(factory,x+19,y-3,Place,
                            "########","#mmooff#","|mmooff|","###-####") ||
                           !Put("Bed",20,-2) || !Put("Chair",23,-2) || !Put("WovenBasket",25,-2) ||
                           !Put("Cistern",27,-2) || !Put("Waterskin",27,0))return false;
                        for(int i=0;i<=7;i++)
                        {
                            if(i==2 || i==3)continue;
                            if(!Put(i==1 || i==6 ? "RipeCropRow" : "CropRow",i,-2) ||
                               !Put("CropRow",i,-1))return false;
                        }
                        if(!Put("WovenBasket",5,-3))return false;
                        break;
                }
                if(!CheckSpreadWalk(p,plan,west,before,Top(start.i,start.j),
                    site==HaywaterSite.Barn ? Top(2,-1) : null))return false;
                bool river=site is HaywaterSite.Camp or HaywaterSite.Timber;
                if(river && !OpenSpillway(factory,site==HaywaterSite.Camp ? Top(11,2) : Top(2,3)))return false;
                foreach(var c in UpperCells)
                {
                    var ground=GetCell(c.X,c.Y);
                    if(!ground.IsFoundation)continue;
                    ground.Objects[0].SetIntProperty(HaywaterMarker,(int)site);
                    if(river)ground.Objects[0].SetIntProperty(RillMarker,1);
                }
                RegisterHaywater(plan,site);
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
