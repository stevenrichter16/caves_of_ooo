using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Keep the founding pair. A single nursery space limits how
    /// much stock can accumulate while the keeper or market is absent.</summary>
    public sealed class BreedingPenPart : Part
    {
        public int GrowingTicks, Births, Culled;
        public string YoungID;

        internal IEnumerable<Entity> Ready(TendedPenPart pen)
        {
            if (YoungID == null) yield break;
            var stock = pen.Stock().ToList();
            var young = stock.FirstOrDefault(a => a.ID == YoungID);
            if (young != null && stock.Count(a => a.HasTag("Breeder")) == 2
                && !young.HasTag("Breeder") && !WorkerCalendarPart.Booked(young)
                && !DragSystem.IsDragging(young) && !DragSystem.IsBeingDragged(young)
                && young.GetPart<Body>()?.GetEquippedParts(null).Count == 0
                && young.GetPart<InventoryPart>() is { Objects: { Count: 0 } }
                && young.GetIntProperty("MatureAt", int.MaxValue) <= WorldClock.CurrentTick)
                yield return young;
        }

        // Called once per shift, independent of sales. There is no queue of
        // missed births. The adults need grass and a vacant, safe nursery.
        internal void Raise(int tick)
        {
            var gate = ParentEntity;
            var zone = gate?.SpatialZone;
            var cell = zone?.GetEntityCell(gate);
            if (cell == null || !LocalLabor.Sound(gate) || gate.GetPart<TendedPenPart>() is not { } pen
                || GrowingTicks < 1 || tick > int.MaxValue - GrowingTicks) return;
            if (YoungID != null && zone.GetReadOnlyEntitiesWithPart<BrainPart>().FirstOrDefault(a => a.ID == YoungID) is { } current)
            {
                if (current.GetIntProperty("MatureAt", 0) == tick)
                    ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(current), "Maturity");
                return;
            }
            var pair = pen.Stock().Where(a => a.HasTag("Breeder")).ToArray();
            if (pair.Length != 2) return;
            var nest = zone.GetCell(cell.X + pen.InwardX, cell.Y + pen.InwardY);
            if (nest == null || nest.Objects.Any(o => o.HasTag("Creature"))
                || !nest.Objects.Any(o => o.BlueprintName == "Grass" && LocalLabor.Sound(o))
                || !LocalPorterPart.ClearStep(pair[0], zone, nest)) return;
            var young = WorldLocationContext.For(zone)?.Factory?.CreateEntity(pen.Species);
            if (!Stockyard.Domesticate(young, gate, pair[0], nest.X, nest.Y)) return;
            young.SetIntProperty("MatureAt", tick + GrowingTicks);
            if (!zone.AddEntity(young, nest.X, nest.Y)) return;
            YoungID = young.ID;
            Births++;
            ZoneRenderHooks.MarkCellDirty(nest, "Birth");
            if (TurnManager.Active is { } turns && turns.IsRegistered(pair[0]))
            {
                young.GetPart<BrainPart>().CurrentZone = zone;
                turns.AddEntity(young);
            }
            if (MessageLog.CanObserve(young)) MessageLog.Add($"A young {young.GetDisplayName()} appears in the pen.");
        }

        internal bool StageCull(Entity actor, TendedPenPart pen, Entity animal, InventoryTransaction tx)
        {
            var zone = actor.SpatialZone;
            var cell = zone.GetEntityCell(animal);
            if (cell == null || animal.ID != YoungID) return false;
            bool seen = MessageLog.CanObserve(actor) && MessageLog.CanObserve(animal);
            tx.BeforeCommit(() => ParentEntity == pen.ParentEntity && Ready(pen).SingleOrDefault() == animal
                && zone.GetEntityCell(animal) == cell);
            bool removed = false;
            tx.ApplyAtCommit(() =>
            {
                if (!zone.RemoveEntity(animal)) throw new InvalidOperationException("The animal has left the pen.");
                removed = true;
                YoungID = null;
                Culled++;
            }, () =>
            {
                if (!removed) return;
                Culled--;
                YoungID = animal.ID;
                zone.AddEntity(animal, cell.X, cell.Y);
            });
            tx.AfterCommit(() =>
            {
                TurnManager.Active?.RemoveEntity(animal);
                ZoneRenderHooks.MarkCellDirty(cell, "Livestock");
                if (seen) MessageLog.Add($"The {actor.GetDisplayName()} dresses a {animal.GetDisplayName()} for meat.");
            });
            return true;
        }
    }
}
