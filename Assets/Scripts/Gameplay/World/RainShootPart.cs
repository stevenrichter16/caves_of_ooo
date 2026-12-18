using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A tender tip is separate from the woody plant's one-off Harvest.
    // The root bed remembers picking even after the shrub is stripped.
    public sealed class RainShootPart : Part, IDescribeQuickWorldState, IMenuStatus, IMarksActionCells
    {
        const string Action="PickRainShoot", Prefix=Action+"|", Receipt="RainShoot.LastYear";
        const string Sprig="SaltbriarSprig", Fruit="EmberFruit";
        public override string Name => "RainShoot";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;
        public int RootX, RootY;
        public string Basin;
        internal enum Growth { Dry, Tender, Buds, Flowers, Ripe, Clipped }

        static bool Wild(OverworldZoneManager world,Zone zone)
        {
            if(!BeatingCompositionPlan.IsWildernessZone(zone?.ZoneID) || world?.WorldMap==null
                || !world.CachedZones.TryGetValue(zone.ZoneID,out var current) || current!=zone)return false;
            var p=WorldMap.FromZoneID(zone.ZoneID);
            return world.WorldMap.GetBiome(p.x,p.y)==BiomeType.Beating && world.WorldMap.GetPOI(p.x,p.y)==null
                && !LairStacks.HasSavedColumn(world,zone.ZoneID);
        }

        static bool Living(Entity plant,Zone zone) => plant?.BlueprintName=="Saltbriar"
            && plant.HasTag("Vegetation") && !plant.HasTag("Creature")
            && plant.GetPart<PhysicsPart>() is {Solid:false,Takeable:false}
            && plant.GetPart<HarvestablePart>() is {Harvested:false,YieldBlueprint:Sprig,YieldMin:1,YieldMax:2,YieldChance:100}
            && plant.GetPart<MaterialPart>()?.MaterialID=="Plant"
            && plant.GetPart<DestructiblePart>() is {Gone:false,HP:>0}
            && WorldResourceActions.Ground(plant,zone);

        static Entity Bed(Cell at)
        {
            if(at==null || at.IsInterior)return null;
            Entity floor=null;
            foreach(var e in at.Objects)
            {
                if(e.HasPart<CultivatedSoilPart>() || e.HasPart<CropPart>() || e.HasPart<LiquidPoolPart>())return null;
                if(e.BlueprintName!="Sand")continue;
                if(floor!=null || SecondExplorationActions.Special(e)
                    || e.GetIntProperty(BeatingPassageBuilder.Surface)==(int)BeatingSurface.Track)return null;
                floor=e;
            }
            return floor;
        }

        internal static void Bind(OverworldZoneManager world,Zone zone)
        {
            if(!Wild(world,zone))return;
            foreach(var plant in zone.GetReadOnlyEntitiesWithPart<HarvestablePart>())
            {
                if(!Living(plant,zone) || plant.HasPart<RainShootPart>())continue;
                var at=zone.GetEntityCell(plant);
                if(Bed(at) is not { } soil)continue;
                // Zero means an undisturbed root. It also lets eviction detect
                // a missing shrub after ordinary harvesting or destruction.
                if(!soil.IntProperties.ContainsKey(Receipt))soil.IntProperties[Receipt]=0;
                plant.AddPart(new RainShootPart{RootX=at.X,RootY=at.Y,Basin=zone.ZoneID});
            }
        }

        internal static bool Retain(OverworldZoneManager world,string id)
        {
            if(!BeatingCompositionPlan.IsWildernessZone(id) || !world.CachedZones.TryGetValue(id,out var zone))return false;
            foreach(var item in zone.GetReadOnlyEntities())
            {
                if(item.BlueprintName!="Sand" || !item.IntProperties.TryGetValue(Receipt,out int last))continue;
                if(last!=0)return true;
                var at=zone.GetEntityCell(item);
                bool standing=false;
                foreach(var plant in at.Objects)
                    if(plant.GetPart<RainShootPart>() is { } tip && tip.Basin==id
                        && tip.RootX==at.X && tip.RootY==at.Y && Living(plant,zone)){standing=true;break;}
                if(!standing)return true;
            }
            return false;
        }

        // Basins flower together. About one year in six the second real
        // shower opens the buds. No random draws on visits or world updates.
        internal static bool BloomYear(int seed,int x,int y,int year)
        {
            unchecked
            {
                uint h=((uint)seed^(uint)x)*16777619u;
                h=(h^(uint)y)*16777619u;
                h=(h^(uint)year)*16777619u;
                h=(h^(h>>16))*0x7feb352du;
                h=(h^(h>>15))*0x846ca68bu;
                return (h^(h>>16))%6==0;
            }
        }

        internal Growth Stage(Zone zone,int tick) => Read(zone,tick,out _,out _);
        Growth Read(Zone zone,int tick,out int year,out Entity floor)
        {
            year=0;
            floor=null;
            var world=WorldLocationContext.For(zone);
            var plant=ParentEntity;
            if(zone==null || zone.ZoneID!=Basin || world?.ActiveZone!=zone || !Wild(world,zone)
                || plant?.GetPart<RainShootPart>()!=this || !Living(plant,zone) || plant.HasEffect<BurningEffect>()
                || plant.GetPart<ThermalPart>() is not { IsAflame:false } heat || !(heat.Temperature>heat.FreezeTemperature)
                || SecondExplorationActions.Special(plant) || LocalPorterReservationPart.Blocks(plant)
                || zone.GetCell(RootX,RootY) is not { } at || !WorldResourceActions.DisclosedGroundOccupant(plant,zone,at)
                || (floor=Bed(at))==null)return Growth.Dry;
            var now=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion);
            if(!now.Valid)return Growth.Dry;
            int offset=now.Window%RegionalWeather.CycleWindows;
            // A last-window flower can ripen just inside High Sun.
            if(offset>RegionalWeather.WindowsPerSeason+1)return Growth.Dry;
            int start=now.Window-offset;
            int first=RegionalWeather.NextRainWindow(world.WorldSeed,BiomeType.Beating,start);
            if(first<0 || now.Window<first)return Growth.Dry;
            year=now.Window/RegionalWeather.CycleWindows+1;
            // Fresh sand under a displaced or replaced shrub is not its old root.
            int picked=floor.GetIntProperty(Receipt,-1);
            if(picked<0 || picked>year)return Growth.Dry;
            if(picked==year)return now.Season==0 ? Growth.Clipped : Growth.Dry;
            int second=RegionalWeather.NextRainWindow(world.WorldSeed,BiomeType.Beating,first+1);
            var p=WorldMap.FromZoneID(Basin);
            if(second>=0 && second<start+RegionalWeather.WindowsPerSeason && BloomYear(world.WorldSeed,p.x,p.y,year))
            {
                if(now.Window<second)return Growth.Buds;
                if(now.Window==second)return Growth.Flowers;
                return now.Window<=second+2 ? Growth.Ripe : Growth.Dry;
            }
            return now.Season==0 && (now.Raining || RegionalWeather.IsRainWindow(world.WorldSeed,BiomeType.Beating,now.Window-1))
                ? Growth.Tender : Growth.Dry;
        }

        static string Guide(Growth stage) => stage switch
        {
            Growth.Tender=>"Clip one edible sprig while the tips are green. The shrub survives.",
            Growth.Buds=>"Leave the buds for the next shower to get ember-fruit. Clipping takes the buds too.",
            Growth.Flowers=>"Desert bloom. Leave the flowers until the rain stops for one ember-fruit.",
            Growth.Ripe=>"Pick one ember-fruit before it shrivels. Press it into a tonic flask for heat-proofing.",
            Growth.Clipped=>"The tip is gone until next Flourishing. Harvesting removes the whole shrub.",
            _=>null
        };

        public string DescribeState(DescribeContext context)=>context!=null && context.Owner==ParentEntity
            ? Guide(Stage(context.Zone,WorldClock.CurrentTick)) : null;
        public void AppendMenuStatus(DescribeContext context,List<string> lines)
        {
            if(context==null || context.Owner!=ParentEntity)return;
            var stage=Stage(context.Zone,WorldClock.CurrentTick);
            if(stage is Growth.Buds or Growth.Flowers)lines.Add(Guide(stage));
            else if(stage==Growth.Clipped)lines.Add("The tip is gone until next Flourishing.");
            else if(stage==Growth.Ripe)lines.Add("Pick the fruit first if you want to keep it.");
        }

        public bool OwnsInventoryReceipt(string command)=>command?.StartsWith(Prefix,StringComparison.Ordinal)==true;
        bool Reach(Entity actor,Zone zone)=>WorldResourceActions.Nearby(actor,ParentEntity,zone)
            && CellStatusReadout.IsDisclosedCell(zone,zone.GetEntityCell(actor))
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true;

        public override bool HandleEvent(GameEvent e)
        {
            bool query=e.ID=="GetInventoryActions";
            if(!query && (e.ID!="InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))))return true;
            var actor=e.GetParameter<Entity>("Actor");
            var zone=e.GetParameter<Zone>("Zone")??actor?.SpatialZone;
            if(!Reach(actor,zone) || actor.GetPart<InventoryPart>() is not { } pack)return true;
            var stage=Read(zone,WorldClock.CurrentTick,out int year,out var floor);
            if(stage is Growth.Dry or Growth.Clipped)return true;
            bool ripe=stage==Growth.Ripe;
            string product=ripe ? Fruit : Sprig;
            var factory=WorldLocationContext.For(zone).Factory;
            if(!HarvestablePart.CanCreateYield(factory,product))return true;
            int weight=SiftableStockPart.Weight(factory,product);
            if(weight<0)return true;
            bool fits=pack.MaxWeight<0 || (long)pack.GetCarriedWeight()+weight<=pack.MaxWeight;
            string key=Prefix+ParentEntity.ID+"|"+year+"|"+stage;
            if(query)
            {
                var list=e.GetParameter<InventoryActionList>("Actions");
                string label=ripe ? "pick ember-fruit" : "clip one saltbriar sprig";
                string hint=stage is Growth.Buds or Growth.Flowers
                    ? "Take one edible sprig now. This shrub won’t bear ember-fruit this year." : Guide(stage);
                if(fits)list?.AddActionWithHint(Action,label,key,hint,'p',100,time:ActionTime.OneAction);
                else list?.AddDisabled(Action,label,"pack_full","Make room for "+weight+" lb in your pack.",'p',100);
                return true;
            }
            if(!fits || key!=e.GetStringParameter("Command") || e.GetParameter<Entity>("Item")!=ParentEntity
                || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx
                || !tx.TryClaim(ParentEntity,actor,key) || !tx.TryClaim(floor,actor,key))return true;
            var item=factory.CreateEntity(product);
            if(!PreparationActions.Fresh(item,product) || (ripe ? item.GetPart<ReagentPart>()?.PropertiesRaw!="heat:1, sweet:1"
                : !item.HasPart<FoodPart>()))return true;
            var from=zone.GetEntityCell(actor);
            var at=zone.GetEntityCell(ParentEntity);
            int old=floor.IntProperties[Receipt];
            tx.Do(()=>floor.IntProperties[Receipt]=year,()=>floor.IntProperties[Receipt]=old);
            var receipt=InventoryTransferSnapshot.Capture(pack,item);
            tx.Do(null,receipt.Restore);
            if(!receipt.Apply(()=>pack.AddCraftedUnitWithinCapacity(item,out _)) || !receipt.ClaimChanges(tx,actor,key))return true;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(()=>{
                Read(zone,WorldClock.CurrentTick,out int current,out var bed);
                return current==year && bed==floor && floor.GetIntProperty(Receipt)==year
                    && zone.GetEntityCell(actor)==from && actor.GetPart<InventoryPart>()==pack && Reach(actor,zone);
            });
            tx.AfterCommit(()=>{
                ZoneRenderHooks.MarkCellDirty(at,"Saltbriar tip");
                MessageLog.Add(ripe ? "You pick one ember-fruit." : "You clip one edible sprig. The saltbriar survives.");
            });
            e.Handled=true;
            return false;
        }
    }
}
