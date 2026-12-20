namespace CavesOfOoo.Core
{
    public partial class Zone
    {
        // Movement requests can nest during a veto. Claims exist for one local
        // step only and never prevent a real knockback or destruction.
        readonly System.Collections.Generic.HashSet<Cell> _cargoClaims = new();

        internal sealed class CargoStep : System.IDisposable
        {
            readonly Zone zone;
            readonly Entity actor, load, sled;
            readonly Cell from, target, origin;
            readonly DragPart grip;
            readonly System.Func<bool> equipment;
            readonly int mass;
            bool claimed;
            internal bool Blocked => !claimed;

            internal static CargoStep Claim(Zone zone, Entity actor, Cell from, Cell target)
            {
                var load = DragSystem.GetDragged(actor);
                if (from == null || target == from || load == null
                    || !load.HasPart<SledLoadPart>() && !load.HasPart<PublicCargoStoragePart>()) return null;
                return new CargoStep(zone, actor, load, from, target);
            }

            CargoStep(Zone zone, Entity actor, Entity load, Cell from, Cell target)
            {
                this.zone = zone;
                this.actor = actor;
                this.load = load;
                this.from = from;
                this.target = target;
                grip = actor.GetPart<DragPart>();
                origin = zone.GetEntityCell(load);
                sled = load.GetPart<SledLoadPart>()?.Sled;
                mass = DragRules.WeightOf(load);
                equipment = CargoFittingsPart.Snapshot(load);
                var cells = zone._cargoClaims;
                if (origin == null || cells.Contains(from) || cells.Contains(target) || cells.Contains(origin)) return;
                cells.Add(from);
                cells.Add(target);
                cells.Add(origin);
                claimed = true;
            }

            public void Dispose()
            {
                if (!claimed) return;
                claimed = false;
                zone._cargoClaims.Remove(from);
                zone._cargoClaims.Remove(target);
                zone._cargoClaims.Remove(origin);
            }

            internal bool Vacates(Entity follower, Cell cell, Entity occupant)
                => claimed && cell == from && (follower == load || follower == sled) && occupant == actor;

            bool Current() => claimed && actor.GetPart<DragPart>() == grip && grip.Dragged == load
                && grip.HaulerGripX == 0 && grip.HaulerGripY == 0 && grip.LoadGripX == 0 && grip.LoadGripY == 0
                && DragSystem.GetDragger(load) == actor && equipment() && mass == DragRules.WeightOf(load)
                && DragRules.CanDrag(actor, load) == DragVerdict.Ok && !CombatSystem.IsDeathHandled(actor)
                && zone.FreightPlacement(actor, from, target) && zone.FreightPlacement(load, origin, from)
                && System.Math.Abs(from.X - origin.X) <= 1 && System.Math.Abs(from.Y - origin.Y) <= 1
                && System.Math.Abs(from.X - target.X) <= 1 && System.Math.Abs(from.Y - target.Y) <= 1
                && target != origin && !target.BlocksMovement(actor) && !from.BlocksMovement(actor)
                && (sled == null ? !load.HasPart<SledLoadPart>() : CargoSledSupport.Paired(load, sled)
                    && zone.FreightPlacement(sled, origin, from));

            bool Permit(Entity follower)
            {
                var e = GameEvent.New("BeforeMove");
                e.SetParameter("Actor", (object)follower);
                e.SetParameter("TargetCell", (object)from);
                e.SetParameter("SourceCell", (object)origin);
                e.SetParameter("DX", from.X - origin.X);
                e.SetParameter("DY", from.Y - origin.Y);
                e.SetParameter("CargoStep", (object)this);
                return follower.FireEventAndRelease(e);
            }

            internal bool Commit(System.Func<bool> currentChoice = null)
            {
                if (!Current() || !Permit(load) || !Current()
                    || sled != null && (!Permit(sled) || !Current())
                    || currentChoice != null && !currentChoice() || !Current()) return false;
                zone.ShiftCargo(actor, from, target);
                zone.ShiftCargo(load, origin, from);
                if (sled != null) zone.ShiftCargo(sled, origin, from);
                zone.PublishCargoShift(actor);
                zone.PublishCargoShift(load);
                if (sled != null) zone.PublishCargoShift(sled);
                return true;
            }

            internal void Publish()
            {
                MovementSystem.CompleteLanding(load, zone, origin, from, true);
                if (sled != null) MovementSystem.CompleteLanding(sled, zone, origin, from, true);
                DragSystem.ValidateLink(actor, zone);
            }
        }

        // Restricted to ordinary single-cell, same-level freight. Check every
        // placement rule before publishing either new position to observers.
        internal bool TryMoveCargo(Entity load, Entity sled, Cell to)
        {
            var from = GetEntityCell(load);
            if (!CargoSledSupport.Paired(load, sled) || !FreightPlacement(load, from, to)
                || !FreightPlacement(sled, from, to) || to.BlocksMovement(load)) return false;

            ShiftCargo(load, from, to);
            ShiftCargo(sled, from, to);
            PublishCargoShift(load);
            PublishCargoShift(sled);
            return true;
        }

        bool FreightPlacement(Entity item, Cell from, Cell to) => item != null && item.SpatialZone == this
            && from != null && !from.IsFoundation && from == GetEntityCell(item) && to != null && to != from
            && from.Level == to.Level && GetCell(to.X, to.Y, to.Level) == to && !to.IsFoundation
            && !to.HasClosedArchiveBarrier() && !item.HasPart<LiquidPoolPart>()
            && !item.HasPart<SpatialFootprintPart>() && !item.HasPart<MultiCellPilotPropPart>()
            && !item.HasTag("Barren") && !BarrenGroundRules.IsVegetation(item)
            && (surfaceAccess == null || KeepsSurfaceAccess(to, item));

        void ShiftCargo(Entity entity, Cell from, Cell to)
        {
            from.RemoveObject(entity);
            to.AddObject(entity);
            _entityCells[entity] = to;
        }

        void PublishCargoShift(Entity entity)
        {
            RecordSpatialChange(entity, true);
            Noise.LeftCell(this, entity);
            ThrowingRules.OnEntityRelocated(entity);
        }
    }
}
