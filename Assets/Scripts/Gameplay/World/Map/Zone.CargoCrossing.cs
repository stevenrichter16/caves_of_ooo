using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // No removal event, installation, player transition or normal follow.
        // Both edges are claimed for this action only, never across paid efforts.
        internal bool TryCrossCargo(Entity actor, CargoRoutePart route, Cell lead, Cell trailing,
            TurnManager turns, Func<bool> authorize, Action accepted)
        {
            var destination = lead?.ParentZone;
            var world = WorldLocationContext.For(this);
            var brain = actor?.GetPart<BrainPart>();
            var box = route?.Box;
            var support = route?.Support;
            var grip = actor?.GetPart<DragPart>();
            var inverse = box?.GetPart<DraggedPart>();
            if (destination == null || destination == this || trailing == lead || trailing?.ParentZone != destination
                || actor == null || box == null || world == null || brain == null || turns == null
                || authorize == null || accepted == null || grip?.Dragged != box || inverse?.Dragger != actor) return false;
            var start = GetEntityCell(actor);
            var oldBox = GetEntityCell(box);
            if (start == null || oldBox == null || start == oldBox) return false;
            var members = new List<(Entity item, string id, Cell from, Cell to)>
            {
                (actor, actor.ID, start, lead), (box, box.ID, oldBox, trailing)
            };
            if (support != null) members.Add((support, support.ID, oldBox, trailing));
            var equipment = CargoFittingsPart.Snapshot(box);
            var mass = DragRules.WeightOf(box);
            int dx = lead.X - trailing.X, dy = lead.Y - trailing.Y;
            if (members.Select(m => m.id).Distinct().Count() != members.Count
                || _cargoClaims.Contains(start) || _cargoClaims.Contains(oldBox)
                || destination._cargoClaims.Contains(lead) || destination._cargoClaims.Contains(trailing)) return false;

            bool Current()
            {
                if (actor.GetPart<BrainPart>() != brain || brain.CurrentZone != this
                    || actor.GetPart<DragPart>() != grip || grip.Dragged != box
                    || box.GetPart<DraggedPart>() != inverse || inverse.Dragger != actor
                    || grip.LoadGripX != 0 || grip.LoadGripY != 0 || grip.HaulerGripX != 0 || grip.HaulerGripY != 0
                    || !equipment() || mass != DragRules.WeightOf(box) || grip.SpeedPenalty != DragSystem.PenaltyFor(box)
                    || route.Box != box || route.Support != support || !turns.OwnsJourneyAction(world, actor, this)
                    || WorldLocationContext.For(destination) != world || !authorize()) return false;
                foreach (var m in members)
                {
                    if (string.IsNullOrEmpty(m.id) || m.id != m.item.ID || m.item.SpatialZone != this
                        || GetEntityCell(m.item) != m.from || m.from.Objects.Count(e => e == m.item) != 1
                        || m.from.Level != WalkLevel.Ground || m.from.IsFoundation
                        || m.to.Level != WalkLevel.Ground || m.to.IsFoundation || m.to.HasClosedArchiveBarrier()
                        || destination.GetCell(m.to.X, m.to.Y) != m.to || destination._entityCells.ContainsKey(m.item)
                        || m.item.HasPart<LiquidPoolPart>() || m.item.HasPart<SpatialFootprintPart>()
                        || m.item.HasPart<MultiCellPilotPropPart>() || m.item.HasTag("Barren")
                        || BarrenGroundRules.IsVegetation(m.item) || !destination.CanPlaceFootprint(m.item, m.to.X, m.to.Y))
                        return false;
                    foreach (var other in destination.GetReadOnlyEntities())
                        if (other.ID == m.id) return false;
                }
                return true;
            }

            _cargoClaims.Add(start); _cargoClaims.Add(oldBox);
            destination._cargoClaims.Add(lead); destination._cargoClaims.Add(trailing);
            try
            {
                if (!Current()) return false;
                foreach (var m in members)
                {
                    var before = GameEvent.New("BeforeMove");
                    before.SetParameter("Actor", (object)m.item);
                    before.SetParameter("SourceCell", (object)m.from);
                    before.SetParameter("TargetCell", (object)m.to);
                    before.SetParameter("DX", dx); before.SetParameter("DY", dy);
                    try { if (!m.item.FireEvent(before)) return false; }
                    catch (Exception ex)
                    {
                        Diag.Record("freight", "CargoVetoFailed", actor, m.item, new { error = ex.GetType().Name });
                        return false;
                    }
                    finally { before.Release(); }
                    if (!Current()) return false;
                }

                // Stage only the cell lists first. No callback can observe an
                // incomplete group. A refused removal restores the old order.
                var original = start.Objects.ToArray();
                var behind = oldBox.Objects.ToArray();
                foreach (var m in members)
                {
                    if (m.from.RemoveObject(m.item)) continue;
                    start.Objects.Clear(); start.Objects.AddRange(original);
                    oldBox.Objects.Clear(); oldBox.Objects.AddRange(behind);
                    return false;
                }
                foreach (var m in members) m.to.AddObject(m.item);
                foreach (var m in members)
                {
                    _entityCells.Remove(m.item);
                    UnindexEntityTags(m.item);
                    destination._entityCells[m.item] = m.to;
                    m.item.SpatialZone = destination;
                    destination.IndexEntityTags(m.item);
                }
                _entityOrderSnapshot = destination._entityOrderSnapshot = null;
                brain.CurrentZone = destination;
                foreach (var m in members)
                {
                    NotifyEntityPartsChanged(m.item);
                    destination.NotifyEntityPartsChanged(m.item);
                    RecordSpatialChange(m.item);
                    destination.RecordSpatialChange(m.item);
                }
                turns.RecordWalkingFooting(actor, lead);
                accepted();
                foreach (var m in members) Noise.LeftCell(this, m.item);
                foreach (var m in members)
                {
                    if (destination.GetEntityCell(m.item) != m.to) continue;
                    try { ThrowingRules.OnEntityRelocated(m.item); }
                    catch (Exception ex)
                    {
                        Diag.Record("freight", "CargoObserverFailed", actor, m.item, new { error = ex.GetType().Name });
                    }
                }
                foreach (var m in members)
                    MovementSystem.CompleteLanding(m.item, destination, m.from, m.to, forced: m.item != actor,
                        followersPlaced: m.item == actor);
                DragSystem.ValidateLink(actor, actor.SpatialZone);
                return true;
            }
            finally
            {
                _cargoClaims.Remove(start); _cargoClaims.Remove(oldBox);
                destination._cargoClaims.Remove(lead); destination._cargoClaims.Remove(trailing);
            }
        }
    }
}
