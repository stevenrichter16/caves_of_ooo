using System;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // The edge of a river cell can uncover a shoal without draining the
    // channel. Its one deposit and the water supply have separate receipts.
    public sealed class RiverClayShelfPart : HarvestablePart, IDescribeState, IPostCommitInventoryActionNotification
    {
        public override string Name => "RiverClayShelf";
        const string Clay = "FireClay", Mix = "DryClaySpoil", Whole = "LiftRiverSpoil";
        const string Composition = "FireClay:2:0;CoarseGrit:1:2";
        internal enum Exposure { None, Submerged, Open, Dug }
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 37;
        internal override bool RetainsFixedSource => true;
        public bool OwnsInventoryReceipt(string command) => command is "Harvest" or Whole
            && ParentEntity?.GetPart<HarvestablePart>() == this;
        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        // One stable sediment trap in the straight reach below Sill. Never
        // search for a substitute if a previous visitor changed that spot.
        internal const int BankY = 20;
        internal static int BankX(int seed) => 45 + (int)((uint)seed % 4);

        static bool Natural(Entity source) => source?.BlueprintName == "WaterPuddle"
            && source.HasTag("FlowsEast") && source.HasTag("Water") && source.HasTag("Terrain")
            && source.GetPart<LiquidPoolPart>() is { LiquidId:"water", Volume:>0 }
            && source.GetPart<PhysicsPart>() is { Solid:false, Takeable:false }
            && source.GetPart<RenderPart>() is { Visible:true, RenderString:"~" } render
            && string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant);

        internal static void Bind(OverworldZoneManager world, Zone zone)
        {
            if (zone?.ZoneID != WorldMap.StartingZoneID || !SillCourtComposition.MatchesSite(world, zone.ZoneID)
                || zone.GetReadOnlyEntitiesWithPart<RiverClayShelfPart>().Count > 1) return;
            var cell = zone.GetCell(BankX(world.WorldSeed), BankY);
            Entity source = null;
            foreach (var item in cell.Objects)
            {
                if (!item.HasPart<LiquidPoolPart>()) continue;
                if (source != null || !Natural(item)
                    || item.GetPart<HarvestablePart>() is { } harvest && harvest is not RiverClayShelfPart) return;
                source = item;
            }
            if (source == null) return;
            if (!source.HasPart<RiverClayShelfPart>())
            {
                if (zone.GetReadOnlyEntitiesWithPart<RiverClayShelfPart>().Count != 0) return;
                source.AddPart(new RiverClayShelfPart { YieldBlueprint=Clay, ActionText="take fire clay by hand (1 lb)" });
            }
            // Older saves may already carry the (possibly empty) clay shelf.
            // Attach to that same pool without replacing either resource.
            if (!source.HasPart<RiverFrostLichenPart>()) source.AddPart(new RiverFrostLichenPart());
        }

        internal static bool LowWater(Zone zone, int tick)
        {
            var weather = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion);
            return weather.Valid && weather.Season == 1 && !weather.Raining;
        }

        internal Exposure Read(Zone zone)
        {
            var world = WorldLocationContext.For(zone);
            var source = ParentEntity;
            if (zone?.ZoneID != WorldMap.StartingZoneID || world?.ActiveZone != zone
                || !SillCourtComposition.MatchesSite(world,zone.ZoneID)
                || source?.GetPart<HarvestablePart>() != this || !Natural(source)
                || YieldBlueprint != Clay || YieldMin != 1 || YieldMax != 1 || YieldChance != 100
                || zone.GetReadOnlyEntitiesWithPart<RiverClayShelfPart>().Count != 1) return Exposure.None;
            var here = zone.GetCell(BankX(world.WorldSeed),BankY);
            var bank = zone.GetCell(here.X,here.Y-1);
            if (!WorldResourceActions.DisclosedGroundOccupant(source,zone,here)
                || !RouteWorkMenu.Visible(bank) || bank.IsInterior || here.IsInterior
                || source.GetPart<ThermalPart>() is not { } heat || !float.IsFinite(heat.Temperature)
                || heat.Temperature <= heat.FreezeTemperature || heat.Temperature >= heat.VaporTemperature
                || heat.IsAflame || source.HasEffect<BurningEffect>() || SecondExplorationActions.Special(source)
                || LocalPorterReservationPart.Blocks(source)) return Exposure.None;
            var state = zone.TileState.Get(here.X,here.Y);
            if (state?.Coatings == null || state.Coatings.Count != 1 ||
                state.Coatings[0] is not { Id:"water", Turns:ZoneTileState.Permanent } water ||
                !string.IsNullOrEmpty(water.ProjectionOwnerId)) return Exposure.None;
            foreach (var item in here.Objects)
                if (item!=source && (item.HasPart<LiquidPoolPart>() || item.HasPart<PackableFixturePart>()
                    || item.HasTag("Wall") || item.HasPart<GasPoolPart>())) return Exposure.None;
            bool grass=false;
            foreach (var item in bank.Objects)
            {
                if (item.HasPart<LiquidPoolPart>() || item.HasPart<PackableFixturePart>() || item.HasTag("Wall")
                    || item.HasPart<CropPart>() || item.HasPart<CultivatedSoilPart>()) return Exposure.None;
                if (item.BlueprintName=="Grass" && WorldResourceActions.DisclosedGroundOccupant(item,zone,bank))
                    grass=true;
            }
            if (!grass) return Exposure.None;
            if (!LowWater(zone,WorldClock.CurrentTick)) return Exposure.Submerged;
            return Harvested ? Exposure.Dug : Exposure.Open;
        }

        public string DescribeState(DescribeContext context) => Read(context?.Zone ?? ParentEntity?.SpatialZone) switch
        {
            Exposure.Submerged when !Harvested => "Clay shows beneath the shallows. Look again in dry High Sun.",
            Exposure.Open => "The river has receded. Take one fire clay by hand, or sieve the whole deposit for two fire clay and one grit. Either choice empties it.",
            Exposure.Dug => "A shallow scoop marks the bank. The clay is gone.",
            _ => null
        };

        internal override string CollectionMessage(int packed, int dropped, string yieldName) => dropped>0
            ? $"You loosen the {yieldName}. Your pack is full. It lies in the shallows."
            : $"You take the {yieldName} from the riverbank.";

        internal override string AlternateFixedYield(string choice)
        {
            if (choice != Whole || Factory?.Blueprints == null || !Factory.Blueprints.TryGetValue(Mix,out var bp)
                || bp?.Parts == null || !bp.Parts.TryGetValue("SiftableStock",out var stock)
                || stock == null || !stock.TryGetValue(nameof(SiftableStockPart.Contents),out var contents)
                || contents != Composition || SiftableStockPart.Weight(Factory,Mix) != 3) return null;
            return Mix;
        }

        internal override bool CanGatherFixedSource(Entity actor, Zone zone)
            => Read(zone) is Exposure.Open or Exposure.Dug && SeasonalHarvestPart.ActorCanGather(actor,zone)
                && SpatialQuery.Distance(zone, actor, ParentEntity) <= 1;

        internal override Func<bool> CaptureFixedGathering(Entity actor, Zone zone, Cell cell)
        {
            var owner = ParentEntity;
            var pool = owner.GetPart<LiquidPoolPart>();
            int volume = pool.Volume;
            var start = zone.GetEntityCell(actor);
            var identity = RouteWorkMenu.Identity(owner);
            return () => Harvested && ParentEntity==owner && identity() && pool.Volume==volume
                && owner.GetPart<LiquidPoolPart>()==pool && zone.GetEntityCell(owner)==cell
                && zone.GetEntityCell(actor)==start && CanGatherFixedSource(actor,zone);
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID=="GetInventoryActions")
            {
                var actor=e.GetParameter<Entity>("Actor");
                var zone=e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                if (Harvested || !CanGatherFixedSource(actor,zone)
                    || e.GetParameter<InventoryActionList>("Actions") is not InventoryActionList list) return true;
                if (CanCreateYield(Factory,Clay) && MaterialProcessTemplate.Capture(Factory,Clay,true)!=null)
                    list.AddActionWithHint("Harvest",ActionText,"Harvest",
                        "Keep one fire clay, enough for a tonic flask at a forge. The rest washes away.",'h',20,time:ActionTime.OneAction);
                if (AlternateFixedYield(Whole)!=null && MaterialProcessTemplate.CaptureFixedHarvest(Factory,Mix)!=null)
                {
                    string load=PacketLoadHint(actor,zone,Whole,weightInLabel:true);
                    const string use="A hand sieve separates two fire clay and one coarse grit. Two clay make a larger flask at a forge.";
                    list.AddActionWithHint(Whole,"take unsifted clay and grit (3 lb)",Whole,load==null ? use : use+" "+load,
                        '\0',19,time:ActionTime.OneAction);
                }
                return true;
            }
            if (e.ID!="InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))) return true;
            var taker=e.GetParameter<Entity>("Actor");
            var world=e.GetParameter<Zone>("Zone") ?? taker?.SpatialZone;
            var tx=e.GetParameter<InventoryTransaction>("InventoryTransaction");
            string pick=e.GetStringParameter("Command");
            if (tx==null || !DoHarvest(taker,world,tx,fixedChoice: pick==Whole ? Whole : null)) return true;
            var cell=world.GetEntityCell(ParentEntity);
            tx.AfterCommit(()=>DirtyReach(cell));
            e.Handled=true;
            return false;
        }

        internal static void DirtyReach(Cell center)
        {
            if (center==null) return;
            for (int x=center.X-1;x<=center.X+1;x++)
                if (center.ParentZone.GetCell(x,center.Y) is {IsVisible:true,Explored:true} cell)
                    ZoneRenderHooks.MarkCellDirty(cell,"River edge");
        }
    }
}
