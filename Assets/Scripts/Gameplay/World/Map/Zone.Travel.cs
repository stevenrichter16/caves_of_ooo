using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        /// <summary>
        /// One checked ground step for a single unconnected body. Claims the
        /// same cells as staged freight. A veto never invokes removal or
        /// placement observers. Once committed, landing effects own the result.
        /// </summary>
        internal bool TryCrossTraveler(Entity actor, Cell landing, TurnManager turns, Func<bool> authorize)
        {
            var from = actor == null ? null : GetEntityCell(actor);
            var destination = landing?.ParentZone;
            var brain = actor?.GetPart<BrainPart>();
            var world = WorldLocationContext.For(this);
            if (from == null || destination == null || destination == this || turns == null || brain == null
                || world == null || authorize == null || !_cargoClaims.Add(from)) return false;
            bool claimed = false;
            try
            {
                claimed = destination._cargoClaims.Add(landing);
                if (!claimed) return false;
                int dx = Math.Sign(from.X - landing.X), dy = Math.Sign(from.Y - landing.Y);
                if (Math.Abs(dx) + Math.Abs(dy) != 1
                    || !TravelPlanner.AreNeighbors(new TravelPoint(ZoneID, from.X, from.Y, from.Level),
                        new TravelPoint(destination.ZoneID, landing.X, landing.Y, landing.Level))) return false;

                bool Current()
                {
                    if (actor.SpatialZone != this || GetEntityCell(actor) != from || from.IsFoundation || landing.IsFoundation
                        || brain.CurrentZone != this || actor.GetPart<BrainPart>() != brain
                        || WorldLocationContext.For(destination) != world || !turns.OwnsJourneyAction(world, actor, this)
                        || destination.GetCell(landing.X, landing.Y) != landing || destination._entityCells.ContainsKey(actor)
                        || from.HasObjectWithTag("ExcludeZoneArrival") || landing.HasObjectWithTag("ExcludeZoneArrival")
                        || landing.HasClosedArchiveBarrier() || landing.BlocksMovement(actor)
                        || !destination.KeepsSurfaceAccess(landing, actor) || actor.HasPart<SpatialFootprintPart>()
                        || actor.HasPart<MultiCellPilotPropPart>() || actor.HasPart<LiquidPoolPart>() || actor.HasPart<CargoWreckPart>()
                        || actor.HasPart<SledLoadPart>() || actor.HasPart<CargoSledPart>() || DragSystem.IsDragging(actor)
                        || DragSystem.IsBeingDragged(actor) || actor.HasTag("Barren") || BarrenGroundRules.IsVegetation(actor)
                        || !destination.CanPlaceFootprint(actor, landing.X, landing.Y)) return false;
                    foreach (var other in destination.GetReadOnlyEntities())
                        if (other.ID == actor.ID) return false;
                    return true;
                }
                if (!Current()) return false;
                var before = GameEvent.New("BeforeMove");
                before.SetParameter("Actor", (object)actor);
                before.SetParameter("SourceCell", (object)from);
                before.SetParameter("TargetCell", (object)landing);
                before.SetParameter("DX", dx);
                before.SetParameter("DY", dy);
                try { if (!actor.FireEvent(before)) return false; }
                catch (Exception error)
                {
                    Diag.Record("freight", "TravelVetoFailed", actor, payload: new { error = error.GetType().Name });
                    return false;
                }
                finally { before.Release(); }
                if (!authorize() || !Current()) return false;

                // This restricted transfer has no pools, followers or indexed
                // footprints. Publish both memberships before any callbacks.
                from.RemoveObject(actor);
                _entityCells.Remove(actor);
                UnindexEntityTags(actor);
                landing.AddObject(actor);
                destination._entityCells[actor] = landing;
                actor.SpatialZone = destination;
                brain.CurrentZone = destination;
                destination.IndexEntityTags(actor);
                _entityOrderSnapshot = destination._entityOrderSnapshot = null;
                NotifyEntityPartsChanged(actor);
                destination.NotifyEntityPartsChanged(actor);
                RecordSpatialChange(actor);
                destination.RecordSpatialChange(actor);
                turns.RecordWalkingFooting(actor, landing);
                Noise.LeftCell(this, actor);
                try { ThrowingRules.OnEntityRelocated(actor); }
                catch (Exception error)
                {
                    Diag.Record("freight", "TravelObserverFailed", actor, payload: new { error = error.GetType().Name });
                }
                MovementSystem.CompleteLanding(actor, destination, from, landing, forced: false);
                return true;
            }
            finally
            {
                _cargoClaims.Remove(from);
                if (claimed) destination._cargoClaims.Remove(landing);
            }
        }
    }
}
