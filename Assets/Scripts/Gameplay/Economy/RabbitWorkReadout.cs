using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Read the local assignment and the things in sight. Neither a
    /// standing shift nor a grown rabbit promises that a cull will happen.</summary>
    internal static class RabbitWorkReadout
    {
        internal static bool IsPen(Entity gate) => gate?.SpatialZone?.ZoneID == TradeFounding.Sill
            && gate.GetPart<TendedPenPart>()?.Species == "DomesticRabbit" && gate.HasPart<BreedingPenPart>();

        internal static Entity Rack(Entity worker)
        {
            if (worker?.SpatialZone?.ZoneID != TradeFounding.Sill || !worker.HasTag("MeatCurer")
                || !LocalGatheringClaims.Alive(worker) || TurnManager.World is not { } world) return null;
            foreach (var part in world.Parts)
                if (part is LocalDryingPart job && job.Worker == worker && job.Rack is { } rack
                    && LocalGatheringClaims.Ground(rack, worker.SpatialZone, "PhysicalObject")
                    && rack.GetPart<DryingRackPart>()?.ParentEntity == rack && rack.GetPart<InventoryPart>()?.ParentEntity == rack
                    && !rack.HasPart<ProductionBenchPart>() && !rack.HasPart<LocalYieldPart>()) return rack;
            return null;
        }

        internal static GatheringShiftPart Shift(Entity worker)
        {
            if (Rack(worker) is not { } rack || !LocalLabor.Sound(rack)) return null;
            var zone = worker.SpatialZone;
            var world = TurnManager.World;
            foreach (var part in world.Parts)
                if (part is GatheringShiftPart shift && shift.Worker == worker && shift.Workplace == rack
                    && shift.NextTick >= 0 && shift.Goods == "RawMeat" && shift.Product == "DriedMeat"
                    && shift.Source?.SpatialZone == zone && IsPen(shift.Source) && LocalLabor.Sound(shift.Source)
                    && shift.Crop is { Closed: false } crop && crop.KeeperID == worker.ID && crop.Site == zone.ZoneID
                    && zone.GetEntityCell(shift.Source) is { } gate && gate.X == crop.X && gate.Y == crop.Y
                    && shift.Market?.SpatialZone == zone && LocalGatheringClaims.Alive(shift.Market)
                    && world.Parts.OfType<MarketSupplyPart>().Any(m => m.Seller == worker && m.Buyer == shift.Market
                        && m.Site == crop.Site && m.Goods == shift.Product))
                    return shift;
            return null;
        }

        internal static string Describe(Entity owner, Zone zone, Cell cell, Entity viewer, bool brief = false)
        {
            if (zone?.ZoneID != TradeFounding.Sill || owner == null || !owner.HasTag("MeatCurer") && !IsPen(owner)
                || !CellStatusReadout.IsDisclosedCell(zone, cell) || viewer?.HasTag("Player") != true
                || !WorldResourceActions.Ground(viewer, zone) || zone.LevelOf(viewer) != cell.Level
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)) return null;
            if (IsPen(owner)) return Stock(owner, zone);
            if (Rack(owner) is not { } rack || owner.GetPart<InventoryPart>() is not { } pack) return null;

            bool Carries(string goods) => pack.Objects.Any(item => item?.BlueprintName == goods
                && item.GetPart<RenderPart>()?.Visible == true && WorldResourceActions.Carried(owner, item, single: false)
                && LooseStock.IsFree(item));
            string load = Carries("RawMeat") ? "The curer carries raw meat."
                : Carries("DriedMeat") ? "The curer carries dried meat." : null;
            string hanging = WorldResourceActions.DisclosedGroundOccupant(rack, zone, cell)
                ? rack.GetPart<DryingRackPart>().DescribeState(new DescribeContext { Owner = rack }) : null;
            if (brief && (load ?? hanging) != null) return load ?? hanging;
            string line = load == null ? hanging : hanging == null ? load : load + " " + hanging;
            // Give the actual work precedence over the next possible outing.
            if (load != null || hanging != null && rack.GetPart<InventoryPart>().Objects.Count > 0
                || !LocalLabor.AtStation(owner, rack) || Shift(owner) is not { } shift) return line;
            string band = WorldClock.BandName(WorldClock.GetBand(shift.NextTick), 0);
            int days = WorldClock.DayIndex(shift.NextTick) - WorldClock.DayIndex(WorldClock.CurrentTick);
            string when = days == 1 ? $"{band} tomorrow" : band;
            string walk = $"At {when} the curer may visit the rabbit pen if the shop runs short.";
            return line == null ? walk : line + " " + walk;
        }

        static string Stock(Entity gate, Zone zone)
        {
            var pen = gate.GetPart<TendedPenPart>();
            var herd = gate.GetPart<BreedingPenPart>();
            int adults = 0;
            Entity young = null;
            foreach (var animal in pen.Stock())
            {
                if (!WorldResourceActions.DisclosedGroundOccupant(animal, zone, zone.GetEntityCell(animal))) continue;
                if (animal.HasTag("Breeder")) adults++;
                else if (animal.ID == herd.YoungID) young = animal;
            }
            if (adults != 2) return adults == 1 ? "One breeder in sight." : null;
            if (young != null)
            {
                if (herd.Ready(pen).Contains(young)) return "A breeding pair and a third, fully grown rabbit.";
                if (young.GetIntProperty("MatureAt", 0) > WorldClock.CurrentTick) return "A breeding pair and a kit.";
            }
            return "A breeding pair in sight.";
        }
    }
}
