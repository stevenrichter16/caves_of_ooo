using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>One gate faces a row of livestock. A keeper works from the
    /// open threshold, with one measure available per living animal in reach.</summary>
    public sealed class TendedPenPart : GatheringSitePart, IInventoryActionReceiptOwner
    {
        public string Species;
        public bool FillGourd;

        public bool OwnsInventoryReceipt(string command) =>
            command?.StartsWith("RestockPen|", StringComparison.Ordinal) == true;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions" || e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command")))
                return LiveCatchPart.AtGate(this, e);
            return true;
        }

        internal IEnumerable<Entity> Stock()
        {
            var zone = ParentEntity?.SpatialZone;
            var gate = zone?.GetEntityCell(ParentEntity);
            if (gate == null) yield break;
            for (int across = -1; across <= 1; across++)
            {
                var cell = zone.GetCell(gate.X + InwardX - across * InwardY, gate.Y + InwardY + across * InwardX);
                if (cell == null) continue;
                foreach (var animal in cell.Objects)
                    if (animal.BlueprintName == Species && animal.HasTag("Creature") && !animal.HasTag("Player")
                        && animal.GetTag("Stockyard") == ParentEntity.ID
                        && LocalGatheringClaims.Alive(animal) && LocalLabor.Sound(animal)
                        && animal.SpatialZone == zone && zone.GetEntityCell(animal) == cell
                        && animal.GetPart<BrainPart>() is { PartyLeader: null })
                        yield return animal;
            }
        }

        internal IEnumerable<Entity> HarvestStock() =>
            ParentEntity.GetPart<BreedingPenPart>() is { } breeding ? breeding.Ready(this) : Stock();

        internal override int Available() => HarvestStock().Count();

        internal override string Condition() => HarvestStock().Any() ? " is ready for gathering."
            : ParentEntity.HasPart<BreedingPenPart>() ? " has no mature surplus." : " has no livestock in reach.";

        internal override void StartShift(int tick) => ParentEntity.GetPart<BreedingPenPart>()?.Raise(tick);

        internal override bool CanReach(Entity worker)
        {
            var zone = ParentEntity?.SpatialZone;
            return zone != null && worker.SpatialZone == zone
                && zone.GetEntityCell(worker) == zone.GetEntityCell(ParentEntity)
                && ParentEntity.GetPart<DoorPart>() is { IsClosed: false };
        }

        internal override bool StageHarvest(Entity worker, Entity[] products, InventoryTransaction tx)
        {
            int count = products.Length;
            var animals = HarvestStock().Take(count).ToArray();
            if (animals.Length != count || animals.Any(a => !tx.TryClaim(a, worker, "Gather"))) return false;
            if (ParentEntity.GetPart<BreedingPenPart>() is { } breeding)
                return count == 1 && breeding.StageCull(worker, this, animals[0], tx);

            var zone = ParentEntity.SpatialZone;
            tx.BeforeCommit(() => animals.All(a => Stock().Contains(a)));
            tx.AfterCommit(() =>
            {
                if (!MessageLog.CanObserve(worker) || !MessageLog.CanObserve(animals[0])) return;
                MessageLog.Add($"The {worker.GetDisplayName()} gathers {count} measure{(count == 1 ? "" : "s")} of {products[0].GetDisplayName()} from the {animals[0].GetDisplayName()} pen.");
                if (FillGourd)
                    EntityVisualHooks.EmitTool(worker, zone, zone.GetEntityCell(animals[0]), ToolGesture.FillGourd, products[0].BlueprintName);
            });
            return true;
        }
    }

    /// <summary>Fit a small stockyard on unused level ground. A clear ring
    /// leaves a walk around all four sides without consuming a road or doorway.</summary>
    internal static class Stockyard
    {
        internal static bool Domesticate(Entity animal, Entity gate, Entity owner, int x, int y)
        {
            if (animal?.GetPart<BrainPart>() is not { } brain) return false;
            animal.SetTag("Stockyard", gate.ID);
            animal.SetTag("Faction", owner.GetTag("Faction"));
            brain.Wanders = brain.WandersRandomly = false;
            brain.Passive = true;
            brain.Stay(x, y);
            return true;
        }

        internal static IEnumerable<(int x, int y, int dx, int dy)> Plots(Entity world, Entity anchor,
            bool staffed, bool plantPasture) =>
            WorksitePlots.Find(world, anchor, staffed, plantPasture ? "Floor" : "Grass", 2, 4);

        internal static Entity Place(Entity world, Entity anchor, string species, string name, bool staffed = true,
            int growingTicks = 0, bool plantPasture = false)
        {
            var zone = anchor?.SpatialZone;
            var origin = zone?.GetEntityCell(anchor);
            var map = WorldLocationContext.For(zone);
            if (origin == null || map?.Factory == null) return null;
            if (plantPasture && !map.Factory.Blueprints.ContainsKey("Grass")) return null;
            foreach (var (x, y, dx, dy) in Plots(world, anchor, staffed, plantPasture))
            {
                (int x,int y) At(int side, int depth) => (x + depth*dx - side*dy, y + depth*dy + side*dx);
                var pen = new TendedPenPart { Species = species, InwardX = dx, InwardY = dy };
                var gate = map.Factory.CreateEntity("SpreadFieldGate");
                if (gate?.GetPart<DoorPart>() is not { IsClosed: true } door) return null;
                door.QuarterTurns = dx == 0 ? 0 : 1;
                gate.GetPart<RenderPart>().DisplayName = name + " gate";
                gate.GetPart<ExaminablePart>().Description = staffed
                    ? "Tended by the " + anchor.GetDisplayName() + "." : "This pen has no keeper.";
                gate.AddPart(pen);
                var breeding = growingTicks > 0 ? new BreedingPenPart { GrowingTicks = growingTicks } : null;
                if (breeding != null) gate.AddPart(breeding);
                bool placed = BusinessAction.Try(tx =>
                {
                    for (int row = 0; row < 4; row++)
                    for (int side = -2; side <= 2; side++)
                    {
                        var p = At(side, row);
                        // Dry settlements can lay turf inside the enclosure at founding.
                        // Never replace a road, a building, or grass lost during play.
                        if (plantPasture && row is 1 or 2 && Math.Abs(side) < 2)
                        {
                            var floor = zone.GetCell(p.x, p.y).Objects.Single();
                            var grass = map.Factory.CreateEntity("Grass");
                            if (grass == null || floor.BlueprintName != "Floor") return false;
                            bool lifted = false, planted = false;
                            tx.Do(() => lifted = zone.RemoveEntity(floor),
                                () => { if (lifted) zone.AddEntity(floor, p.x, p.y); });
                            if (!lifted) return false;
                            tx.Do(() => planted = zone.AddEntity(grass, p.x, p.y),
                                () => { if (planted) zone.RemoveEntity(grass); });
                            if (!planted) return false;
                        }
                        bool animal = row == 1 && (Math.Abs(side) == 1 || side == 0 && breeding != null);
                        if (!animal && row != 0 && row != 3 && Math.Abs(side) < 2) continue;
                        var piece = row == 0 && side == 0 ? gate : map.Factory.CreateEntity(animal ? species : "Hedge");
                        if (piece == null) return false;
                        if (piece.BlueprintName == "Hedge") piece.SetTag("PenHedge");
                        if (animal)
                        {
                            if (!Domesticate(piece, gate, anchor, p.x, p.y)) return false;
                            if (breeding != null)
                            {
                                if (side != 0) piece.SetTag("Breeder");
                                else
                                {
                                    breeding.YoungID = piece.ID;
                                    piece.SetIntProperty("MatureAt", 0);
                                }
                            }
                        }
                        bool added = false;
                        tx.Do(() => added = zone.AddEntity(piece, p.x, p.y), () => { if (added) zone.RemoveEntity(piece); });
                        if (!added) return false;
                    }
                    return true;
                });
                return placed ? gate : null;
            }
            return null;
        }
    }
}
