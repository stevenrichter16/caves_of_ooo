using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A local worker keeps one ripe field row for seed if it is still
    /// standing when they reach it. Travel and absence do not simulate work.</summary>
    public sealed class PenSeedGleanerPart : AIBehaviorPart, IDescribeQuickWorldState
    {
        public override string Name => "PenSeedGleaner";
        public Entity Row, Grazer;
        public int RowX, RowY, EarliestTick, Attempts;
        public bool Finished, Seeded;

        private const int MaxAttempts = 24;
        private const string SeedBlueprint = "EmberwheatSeed";
        private bool acting;

        public bool Configure(Zone zone, Entity row, Entity grazer, int earliestTick)
        {
            if (Row != null || Grazer != null || Finished || Seeded || earliestTick < 0
                || zone?.ZoneID != SecondExplorationSites.PenZone
                || !PhysicalWorker(zone, out _) || !PublicRow(row, zone, out var field) || field.Harvested
                || grazer?.GetPart<SpreadGrazerPart>() is not { Configured: true } forage
                || grazer.GetPart<GrazerPenPart>()?.ParentEntity != grazer || forage.ParentEntity != grazer
                || !SpreadActorContext.Actor(grazer, zone, out _) || forage.ZoneID != zone.ZoneID
                || forage.Food != row || forage.ReservedRow == null || forage.ReservedRow == row) return false;
            var cell = zone.GetEntityCell(row);
            if (forage.FoodX != cell.X || forage.FoodY != cell.Y
                || SpatialQuery.Distance(zone, ParentEntity, row) > 12) return false;
            Row = row;
            Grazer = grazer;
            RowX = cell.X;
            RowY = cell.Y;
            EarliestTick = earliestTick;
            return true;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != AIBoredEvent.ID || Finished || Seeded || acting) return true;
            var zone = ParentEntity?.SpatialZone;
            if (!CanWork(zone)) return true;
            acting = true;
            try
            {
                var field = CurrentField(zone);
                if (field == null || field.Harvested || Attempts >= MaxAttempts)
                {
                    Finished = true;
                    return true;
                }
                Attempts++;
                var worker = ParentEntity;
                var from = zone.GetEntityCell(worker);
                if (SpatialQuery.Distance(zone, worker, Row) <= 1)
                    Gather(zone, field, from);
                else
                {
                    var path = FindPath.Search(zone, from.X, from.Y, RowX, RowY, maxNodes: 192, actor: worker, contactTarget: Row);
                    if (path.Usable && path.Steps.Count > 0)
                    {
                        var step = path.Steps[0];
                        MovementSystem.TryMoveChecked(worker, zone, step.dx, step.dy, () =>
                            CanWork(zone) && zone.GetEntityCell(worker) == from
                            && CurrentField(zone) == field && !field.Harvested);
                    }
                }
                e.Handled = true;
                return false;
            }
            finally { acting = false; }
        }

        private bool PhysicalWorker(Zone zone, out BrainPart brain) =>
            SpreadActorContext.Actor(ParentEntity, zone, out brain) && ParentEntity.BlueprintName == "Villager"
            && ParentEntity.GetPart<PenSeedGleanerPart>() == this && !ParentEntity.HasTag("Player")
            && brain.Passive && !CombatSystem.IsDeathHandled(ParentEntity);

        private bool CanWork(Zone zone)
        {
            return Row != null && zone?.ZoneID == SecondExplorationSites.PenZone && zone == SettlementRuntime.ActiveZone
                && EarliestTick >= 0 && WorldClock.CurrentTick >= EarliestTick && Attempts >= 0
                && !Finished && !Seeded && PhysicalWorker(zone, out var brain)
                && brain.CurrentZone == zone && brain.PeekGoal() is BoredGoal && brain.PartyLeader == null
                && !brain.InConversation && brain.Target == null && WorldResourceActions.ActorCurrent(ParentEntity, zone)
                && ParentEntity.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && !ParentEntity.HasEffect<RootedEffect>() && ParentEntity.GetEffect<GrappledEffect>() is not { Broken: false };
        }

        private static bool PublicRow(Entity row, Zone zone, out FieldHarvestPart field)
        {
            field = row?.GetPart<FieldHarvestPart>();
            return row?.BlueprintName == "RipeCropRow" && field?.ParentEntity == row && field != null
                && WorldResourceActions.Ground(row, zone) && !SecondExplorationActions.Special(row)
                && !row.HasPart<SpatialFootprintPart>() && !row.HasTag("Creature")
                && row.GetPart<PhysicsPart>() is { Takeable: false, Solid: false }
                && row.GetPart<RenderPart>()?.ParentEntity == row && row.GetPart<ExaminablePart>()?.ParentEntity == row
                && field.YieldBlueprint == "Emberwheat" && field.YieldCount == 1;
        }

        private FieldHarvestPart CurrentField(Zone zone)
        {
            if (!PublicRow(Row, zone, out var field)) return null;
            var cell = zone.GetEntityCell(Row);
            return cell.X == RowX && cell.Y == RowY ? field : null;
        }

        private void Gather(Zone zone, FieldHarvestPart field, Cell from)
        {
            var factory = HarvestablePart.Factory;
            if (factory == null || !factory.Blueprints.ContainsKey(SeedBlueprint)) return;
            var worker = ParentEntity;
            var row = field.ParentEntity;
            var at = zone.GetEntityCell(row);
            string rowID = row.ID;
            bool Ready() => CanWork(zone) && worker == ParentEntity && field == CurrentField(zone) && !field.Harvested
                && row == Row && row.ID == rowID && from == zone.GetEntityCell(worker) && at == zone.GetEntityCell(row)
                && SpatialQuery.Distance(zone, worker, row) <= 1;

            var tx = new InventoryTransaction();
            try
            {
                if (!tx.TryClaim(worker, worker, Name) || !tx.TryClaim(row, worker, Name) || !Ready()) return;
                var seed = factory.CreateEntity(SeedBlueprint);
                if (!Ready() || !CropYieldService.Fresh(seed, SeedBlueprint) || seed.HasTag("Barren")
                    || SecondExplorationActions.Special(seed) || seed.GetPart<SeedPart>() is not { CropBlueprint: "EmberwheatCrop" } planting
                    || planting.ParentEntity != seed || !tx.TryClaim(seed, worker, Name)) return;
                foreach (var entity in zone.GetReadOnlyEntities()) if (entity.ID == seed.ID) return;

                tx.Do(null, () => { if (zone.GetEntityCell(seed) == at) zone.RemoveEntity(seed); });
                if (!zone.AddEntity(seed, at.X, at.Y) || !Ready()) return;
                // Seed placement has finished. The row and job are claimed, and SetStubble
                // writes only local fields. Publish animations and cell dirtiness after commit.
                field.SetStubble("A neat pile of beaten husks marks where the gleaner threshed this row for planting seed.");
                Finished = Seeded = true;
                tx.Commit();
                ZoneRenderHooks.MarkCellDirty(at, "PenSeedGleaned");
                EntityVisualHooks.EmitInteraction(worker, row, zone);
            }
            finally { tx.Rollback(); }
        }

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 45;

        public string DescribeState(DescribeContext context)
        {
            var zone = context?.Zone;
            if (Row == null || zone?.ZoneID != SecondExplorationSites.PenZone || zone != SettlementRuntime.ActiveZone
                || !PhysicalWorker(zone, out _) || context.Owner != ParentEntity
                || zone.GetEntityCell(ParentEntity) is not { IsVisible: true } cell || context.Cell != cell
                || ParentEntity.GetPart<RenderPart>()?.Visible != true) return null;
            if (Seeded) return "I left an emberwheat seed on the cut row for whoever needs it.";
            var field = CurrentField(zone);
            if (field?.Harvested == true && zone.GetEntityCell(Row).IsVisible)
                return "Only stubble is left on that row. There's no seed for me to glean.";
            if (Finished) return "I finished my round without gathering seed.";
            if (WorldClock.CurrentTick < EarliestTick)
                return "From the next dusk, if the heads outside the gate are still standing, I'll thresh them and leave planting seed there for travellers. The southern row is yours to cut.";
            return "It's time to glean the row outside the gate. If it is still standing, I'll leave its seed there for travellers.";
        }
    }
}
