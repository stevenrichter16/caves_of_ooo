using System;
using CavesOfOoo.Data;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // Rain wets the old cuts. The peat itself keeps the two small harvest
    // receipts, even if the pool is subsequently drained or hidden.
    public sealed class PeatCapPart : Part, IDescribeQuickWorldState, IInventoryActionReceiptOwner
    {
        const string Prefix="PickMushroom|", Product="Mushroom";
        public override string Name => "PeatCap";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;
        public int RootX, RootY, PickedYear, PickedCount;
        public enum Growth { None, Threads, Dry, Pins, Single, Pair, Picked, Dormant }

        static bool Bank(Entity owner, Zone zone) => owner?.BlueprintName=="PeatBank"
            && owner.HasTag("Wall") && !owner.HasTag("Creature")
            && owner.GetPart<PhysicsPart>() is { Solid:true, Takeable:false }
            && owner.GetPart<MaterialPart>()?.MaterialID=="Peat"
            && owner.GetPart<DestructiblePart>() is { Gone:false, HP:>0, Indestructible:false }
            && WorldResourceActions.Ground(owner,zone);

        // Discover actual faces along the north lip of each cut once on
        // generation or old-save hydration. Never create a bank or pool.
        internal static void Bind(OverworldZoneManager world, Zone zone)
        {
            if (zone?.ZoneID!=SoddenDistrictPlan.WorksZoneID || !SoddenDistrict.Eligible(world,zone.ZoneID)) return;
            int offset=unchecked(world.WorldSeed+5)&7;
            for(int y=4;y<=17;y+=13)
            for(int x=8+offset;x<Zone.Width-1;x+=8)
            {
                var at=zone.GetCell(x,y);
                if(at.IsInterior)continue;
                foreach(var bank in at.Objects)
                {
                    if(!Bank(bank,zone) || bank.HasPart<PeatCapPart>())continue;
                    foreach(var pool in zone.GetCell(x,y+1).Objects)
                        if(pool.BlueprintName=="MirePool" && pool.HasPart<LiquidPoolPart>())
                        {
                            bank.AddPart(new PeatCapPart {RootX=x,RootY=y});
                            break;
                        }
                }
            }
        }

        bool SecondFlush(int seed,int year) => ((RootX/8+RootY+seed+year-1)&1)==0;
        public Growth Stage(Zone zone,int tick) => Read(zone,tick,out _,out _,out _);
        Growth Read(Zone zone,int tick,out int year,out int taken,out bool later)
        {
            year=taken=0;
            later=false;
            var bank=ParentEntity;
            if(zone?.ZoneID!=SoddenDistrictPlan.WorksZoneID || bank?.GetPart<PeatCapPart>()!=this
                || !Bank(bank,zone) || bank.GetPart<DestructiblePart>().HP!=bank.GetPart<DestructiblePart>().MaxHP
                || bank.HasEffect<BurningEffect>() || bank.GetPart<ThermalPart>()?.IsAflame!=false
                || SecondExplorationActions.Special(bank) || LocalPorterReservationPart.Blocks(bank)
                || zone.GetCell(RootX,RootY) is not { IsInterior:false } cell
                || !WorldResourceActions.DisclosedGroundOccupant(bank,zone,cell))return Growth.None;
            var world=WorldLocationContext.For(zone);
            if(world?.ActiveZone!=zone || world.WorldMap==null)return Growth.None;
            var now=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion);
            if(!now.Valid)return Growth.None;
            year=now.Window/RegionalWeather.CycleWindows+1;
            if(now.Season==0)return Growth.Threads;
            if(now.Season==1)return Growth.Dry;
            if(now.Season==3)return Growth.Dormant;
            if(PickedYear>year || PickedCount<0 || PickedCount>2)return Growth.None;
            taken=PickedYear==year ? PickedCount : 0;
            int start=now.Window-now.Window%RegionalWeather.WindowsPerSeason;
            int rain=0;
            for(int w=start;w<now.Window && rain<3;w++)
                if(RegionalWeather.IsRainWindow(world.WorldSeed,BiomeType.Sodden,w))rain++;
            if(rain==0)return Growth.Pins;
            bool rich=SecondFlush(world.WorldSeed,year);
            later=rich && rain<3;
            int ripe=rich && rain>=3 ? 2 : 1;
            return (ripe-taken) switch { 2=>Growth.Pair, 1=>Growth.Single, _=>Growth.Picked };
        }

        public string DescribeState(DescribeContext context)
        {
            if(context==null || context.Owner!=ParentEntity)return null;
            return Read(context.Zone,WorldClock.CurrentTick,out _,out _,out var later) switch
            {
                Growth.Threads=>"White threads run through the peat. Mushrooms grow here in Gathering.",
                Growth.Dry=>"The threads have shriveled. Look for mushrooms after rain in Gathering.",
                Growth.Pins=>"Tiny mushrooms. Let the first Gathering rain pass before picking.",
                Growth.Single=>"One mushroom is ready. Pick it by hand to eat or roast.",
                Growth.Pair=>"Two mushrooms are ready. Pick one at a time to eat or roast.",
                Growth.Picked when later=>"A mushroom was picked here. A second cap needs more rain.",
                Growth.Picked=>"Only cut stems remain. Check again next Gathering.",
                Growth.Dormant=>"The colony is dormant until next Gathering.",
                _=>null
            };
        }

        bool Reach(Entity actor,Zone zone) => WorldResourceActions.Nearby(actor,ParentEntity,zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true;
        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix,StringComparison.Ordinal)==true;

        public override bool HandleEvent(GameEvent e)
        {
            bool query=e.ID=="GetInventoryActions";
            if(!query && (e.ID!="InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))))return true;
            var actor=e.GetParameter<Entity>("Actor");
            var zone=e.GetParameter<Zone>("Zone")??actor?.SpatialZone;
            var crop=Read(zone,WorldClock.CurrentTick,out int year,out int taken,out _);
            if(crop is not (Growth.Single or Growth.Pair) || !Reach(actor,zone)
                || actor.GetPart<InventoryPart>() is not { } pack)return true;
            var factory=WorldLocationContext.For(zone).Factory;
            if(!HarvestablePart.CanCreateYield(factory,Product))return true;
            int weight=SiftableStockPart.Weight(factory,Product);
            if(weight<0)return true;
            bool fits=pack.MaxWeight<0 || (long)pack.GetCarriedWeight()+weight<=pack.MaxWeight;
            string key=Prefix+ParentEntity.ID+"|"+year+"|"+taken;
            if(query)
            {
                var list=e.GetParameter<InventoryActionList>("Actions");
                string label=crop==Growth.Pair ? "pick one mushroom (2 here)" : "pick one mushroom";
                if(fits)list?.AddActionWithHint("PickMushroom",label,key,"Put one mushroom in your pack. Eat it raw or roast it over a fire.",'m',100,time:ActionTime.OneAction);
                else list?.AddDisabled("PickMushroom",label,"pack_full","Make room for a "+weight+" lb mushroom.",'m',100);
            }
            else if(fits && key==e.GetStringParameter("Command") && e.GetParameter<Entity>("Item")==ParentEntity
                && Pick(actor,pack,zone,factory,year,taken,key,e.GetParameter<InventoryTransaction>("InventoryTransaction")))
            {
                e.Handled=true;
                return false;
            }
            return true;
        }

        bool Pick(Entity actor,InventoryPart pack,Zone zone,EntityFactory factory,int year,int taken,string key,InventoryTransaction tx)
        {
            if(tx==null || !tx.TryClaim(ParentEntity,actor,key))return false;
            var from=zone.GetEntityCell(actor);
            var cell=zone.GetEntityCell(ParentEntity);
            var item=factory.CreateEntity(Product);
            if(!PreparationActions.Fresh(item,Product) || !item.HasPart<FoodPart>() || !item.HasPart<CookablePart>())return false;
            int oldYear=PickedYear, oldCount=PickedCount;
            tx.Do(()=>{PickedYear=year;PickedCount=taken+1;},()=>{PickedYear=oldYear;PickedCount=oldCount;});
            var receipt=InventoryTransferSnapshot.Capture(pack,item);
            tx.Do(null,receipt.Restore);
            if(!receipt.Apply(()=>pack.AddCraftedUnitWithinCapacity(item,out _)) || !receipt.ClaimChanges(tx,actor,key))return false;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(()=>Read(zone,WorldClock.CurrentTick,out var current,out var count,out _) is Growth.Picked or Growth.Single
                && current==year && count==taken+1 && zone.GetEntityCell(actor)==from && actor.GetPart<InventoryPart>()==pack
                && zone.GetEntityCell(ParentEntity)==cell && Reach(actor,zone));
            tx.AfterCommit(()=>{
                ZoneRenderHooks.MarkCellDirty(cell,"Mushroom picked");
                MessageLog.Add("You pick a mushroom from the peat.");
            });
            return true;
        }
    }
}
