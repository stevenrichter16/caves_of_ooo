using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>The soil holds the job. The standing crop owns the produce and
    /// one seed for replanting. A player can cut or replant that same crop.</summary>
    public sealed class CultivatedBedPart : GatheringSitePart
    {
        public string Plant, Produce, Seed;
        public int Portion;

        internal CropPart Standing()
        {
            var soil = ParentEntity;
            var zone = soil?.SpatialZone;
            var cell = zone?.GetEntityCell(soil);
            if (cell == null || CultivatedSoilPart.ExactBed(zone, cell)?.ParentEntity != soil
                || FieldworkActions.SoilCovered(cell)) return null;
            CropPart found = null;
            foreach (var entity in cell.Objects)
            {
                if (entity.GetPart<CropPart>() is not { } crop) continue;
                if (found != null || entity.BlueprintName != Plant || !CropTime.IsCurrentOwner(crop, zone)
                    || !LocalLabor.Sound(entity) || !crop.HarvestAtMaturity || crop.YieldBlueprint != Produce
                    || crop.YieldCount != Portion || crop.SeedYieldBlueprint != Seed || crop.SeedYieldCount != 1)
                    return null;
                found = crop;
            }
            return found;
        }

        internal override void StartShift(int tick)
        {
            if (Standing() is { } crop) CropTime.Reconcile(crop, ParentEntity.SpatialZone, tick);
        }

        internal override string Condition() => Standing() switch
        {
            null => " needs a healthy plant.",
            { GrowthStage: 2 } => " is ripe.",
            { MoistureTicks: 0 } => " needs water.",
            _ => " is growing."
        };

        internal override bool WholeYield => true;
        internal override int Available() => Standing()?.GrowthStage == 2 ? Portion : 0;
        internal override bool CanReach(Entity worker) => worker?.SpatialZone is { } zone && ParentEntity.SpatialZone == zone
            && zone.GetEntityCell(ParentEntity) is { } bed && zone.GetEntityCell(worker) is { Level: WalkLevel.Ground } at
            && at.X == bed.X - InwardX && at.Y == bed.Y - InwardY;

        internal override bool StageHarvest(Entity worker, Entity[] products, InventoryTransaction tx)
        {
            if (Standing() is not { GrowthStage: 2 } crop || !CanReach(worker)
                || products.Length != Portion || products.Any(i => i.BlueprintName != Produce)) return false;
            var zone = ParentEntity.SpatialZone;
            var at = zone.GetEntityCell(ParentEntity);
            var plant = crop.ParentEntity;
            int index = at.Objects.IndexOf(plant);
            var factory = WorldLocationContext.For(zone).Factory;
            // Sow the crop's single seed directly. A new planting starts dry,
            // with its own identity, growth clock and unmodified stage length.
            if (!tx.TryClaim(plant, worker, "Replant") || !factory.Blueprints.ContainsKey(Plant)) return false;
            var next = factory.CreateEntity(Plant);
            if (next?.GetPart<CropPart>() is not { GrowthStage: 0, TicksInStage: 0, MoistureTicks: 0 } seedling
                || next.SpatialZone != null || !tx.TryClaim(next, worker, "Replant")
                || Standing() != crop || crop.GrowthStage != 2) return false;
            bool cut = false, sown = false;
            tx.Do(() =>
            {
                cut = zone.RemoveEntity(plant);
                if (cut) sown = zone.AddEntity(next, at.X, at.Y);
            }, () =>
            {
                if (sown) zone.RemoveEntity(next);
                if (cut && zone.AddEntity(plant, at.X, at.Y))
                {
                    at.Objects.Remove(plant);
                    at.Objects.Insert(System.Math.Min(index, at.Objects.Count), plant);
                }
                ZoneRenderHooks.MarkCellDirty(at, "Replant rollback");
            });
            if (!sown || !CropTime.Reconcile(seedling, zone, WorldClock.CurrentTick)) return false;
            bool Valid() => Standing() == seedling && seedling.GrowthStage == 0 && plant.SpatialZone == null
                && crop.GrowthStage == 2 && crop.YieldBlueprint == Produce && crop.YieldCount == products.Length
                && crop.SeedYieldCount == 1 && crop.SeedYieldBlueprint == Seed && CanReach(worker);
            tx.BeforeCommit(Valid);
            tx.AfterCommit(() =>
            {
                ZoneRenderHooks.MarkCellDirty(at, "Replanted crop");
                if (!MessageLog.CanObserve(worker) || !MessageLog.CanObserve(next)) return;
                MessageLog.Add($"The {worker.GetDisplayName()} gathers {plant.GetDisplayName()} and plants the saved seed.");
                EntityVisualHooks.EmitTool(worker, zone, at, ToolGesture.Till, Produce);
            });
            return Valid();
        }
    }

    /// <summary>Short irrigation channels to neighbouring beds. Reconcile
    /// elapsed growth before admitting a dose so dry time never earns growth.</summary>
    public sealed class GardenIrrigationPart : Part, IWorldAppointment
    {
        const int Interval = WorldClock.DayLengthTicks / 4;
        public Entity Source;
        public int NextTick = Interval;
        string IWorldAppointment.AppointmentID => "irrigate." + Source?.ID;
        int IWorldAppointment.Due => NextTick;

        void IWorldAppointment.Review(int tick)
        {
            NextTick = tick <= int.MaxValue - Interval ? tick + Interval : -1;
            var zone = Source?.SpatialZone;
            if (zone?.GetEntityCell(Source) is not { } at || !LocalLabor.Sound(Source)
                || Source.GetPart<WellPart>() is not { Stock: >= -1 } well || Source.HasPart<LiquidPoolPart>()) return;
            foreach (var direction in TravelGround.Directions)
            {
                var cell = zone.GetCell(at.X + direction.x, at.Y + direction.y);
                var bed = CultivatedSoilPart.ExactBed(zone, cell)?.ParentEntity.GetPart<CultivatedBedPart>();
                if (bed == null || !LocalLabor.Sound(bed.ParentEntity) || bed.Standing() is not { } crop || !CropTime.Reconcile(crop, zone, tick)
                    || crop.GrowthStage == 2 || crop.MoistureTicks > 0 || !WellDrinkingService.SourceAvailable(well, zone)) continue;
                if (well.Stock > 0) well.Stock--;
                crop.ApplyWater(CropWateringService.MoisturePerUnit);
            }
        }
    }
}
