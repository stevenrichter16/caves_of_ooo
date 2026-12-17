using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    // The agreed loading square is the first square inside. Only the final
    // threshold is special. All walking, including the approach, is ordinary.
    internal sealed class PickupEntrance
    {
        internal readonly Cell Inside, Sill, Outside;
        internal readonly DoorPart Door;
        internal readonly string Stamp;

        private PickupEntrance(Cell inside, Cell sill, Cell outside, DoorPart door, string stamp)
        {
            Inside = inside; Sill = sill; Outside = outside; Door = door; Stamp = stamp;
        }

        internal static PickupEntrance Read(Zone zone, Cell inside, Cell sill)
        {
            if (inside == null || sill?.Explored != true || System.Math.Abs(inside.X - sill.X) + System.Math.Abs(inside.Y - sill.Y) != 1) return null;
            var outside = zone.GetCell(2 * sill.X - inside.X, 2 * sill.Y - inside.Y);
            if (outside == null) return null;
            var fixture = sill.Occupants.FirstOrDefault(PackableFixturePart.IsDoorway);
            if (fixture?.GetPart<DoorPart>() is not { } door || !HeldFixtureActions.IsPlayerHeld(fixture)
                || !string.IsNullOrEmpty(door.OwnerId) || (door.QuarterTurns & 1) != (inside.X == sill.X ? 0 : 1)
                || WorldResourceActions.ExactGround(zone, PreparationActions.Escaped(fixture)) != fixture
                || FieldPickupPlanPart.Placement(fixture, zone) is not { } placement) return null;
            return new PickupEntrance(inside, sill, outside, door, PreparationActions.Escaped(fixture) + ":" + placement);
        }

        internal bool Clear(Entity worker, Zone zone)
            => LocalPorterPart.ClearWithDoorOpen(worker, zone, Sill, Door.ParentEntity)
                && LocalPorterPart.ClearStep(worker, zone, Outside)
                && !PlacementCheck.Hazard(zone, Sill, worker) && !PlacementCheck.Hazard(zone, Outside, worker);

        internal List<Cell> Approach(Entity worker, Zone zone)
            => LocalPorterPart.RouteToExactCell(worker, Outside, zone, LocalPorterPart.MaximumSteps - 2);

        internal List<Cell> Return(Entity worker, Zone zone, Cell home)
        {
            var back = LocalPorterPart.RouteToExactCell(worker, home, zone, LocalPorterPart.MaximumSteps - 2, Outside);
            if (back == null || back.Contains(Sill) || back.Contains(Inside)) return null;
            back.Insert(0, Outside);
            back.Insert(0, Sill);
            return back;
        }

        internal static PickupEntrance Offer(Entity owner, Entity worker, Zone zone, Cell inside, Cell home,
            out IReadOnlyList<Cell> outward, out IReadOnlyList<Cell> inward)
        {
            outward = inward = null;
            foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
            {
                var entry = Read(zone, inside, zone.GetCell(inside.X + dx, inside.Y + dy));
                if (entry == null || entry.Door.IsOpen || !entry.Door.CanOperate(owner, zone) || !entry.Clear(worker, zone)) continue;
                var there = entry.Approach(worker, zone);
                var back = entry.Return(worker, zone, home);
                if (there == null || back == null) continue;
                there.Add(entry.Sill);
                there.Add(inside);
                outward = there;
                inward = back;
                return entry;
            }
            return null;
        }
    }

    public sealed partial class PeatWorksClayOrderPart : IDoorVisit
    {
        // Keep coordinates after cancellation for exit only. No entity reference
        // to a removable fixture, no key item and no change to the buyer's tags.
        public string PickupDoorStamp;
        public int ThresholdX, ThresholdY, InsideX, InsideY;
        public bool OpenedForPickup;
        internal bool HasDoorVisit => !string.IsNullOrEmpty(PickupDoorStamp);

        private void SetVisit(PickupEntrance entry)
        {
            PickupDoorStamp = entry?.Stamp;
            ThresholdX = entry?.Sill.X ?? 0; ThresholdY = entry?.Sill.Y ?? 0;
            InsideX = entry?.Inside.X ?? 0; InsideY = entry?.Inside.Y ?? 0;
            OpenedForPickup = false;
        }

        private PickupEntrance Entrance(Zone zone)
        {
            if (!HasDoorVisit) return null;
            var entry = PickupEntrance.Read(zone, zone.GetCell(InsideX, InsideY), zone.GetCell(ThresholdX, ThresholdY));
            return entry?.Stamp == PickupDoorStamp ? entry : null;
        }

        private bool EntryReady(Zone zone) => Entrance(zone) is { } entry && entry.Inside == Landing(zone)
            && entry.Door.Usable(zone) && entry.Clear(Buyer, zone)
            && entry.Return(Buyer, zone, Home(zone)) != null;

        bool IDoorVisit.Allows(Entity actor, Zone zone, DoorPart door, bool open)
        {
            if (actor != Buyer || !CurrentAccount(zone) || !LocalPorterPart.CanDoLocalWork(actor, zone)
                || Entrance(zone) is not { } entry || entry.Door != door) return false;
            var here = zone.GetEntityCell(actor);
            if (!open) return here == entry.Outside && OpenedForPickup && Phase != PeatClayOrderPhase.AwaitingPickup;
            if (here == entry.Inside) return true; // Retain escape even after cancelling a sale.
            return here == entry.Outside && PendingStockCurrent(zone) && LandingSafe(zone) && EntryReady(zone);
        }

        private bool EnterForPickup(Zone zone, Cell here)
        {
            var entry = Entrance(zone);
            if (entry == null)
            {
                Execute(tx => Cancel(Buyer, zone, tx));
                return true;
            }
            bool Ready() => PendingStockCurrent(zone) && LandingSafe(zone) && EntryReady(zone);
            if (!Ready()) return true;
            if (here == entry.Inside)
            {
                Execute(tx => Collect(zone, tx));
                return true;
            }
            if (here == entry.Sill) { StepTo(zone, entry.Inside, Ready); return true; }
            if (here != entry.Outside)
            {
                var route = entry.Approach(Buyer, zone);
                return TrySupplyStop(zone, route, Ready) || Step(zone, route, Ready);
            }
            if (!entry.Door.IsClosed) StepTo(zone, entry.Sill, Ready);
            else if (entry.Door.TryVisit(Buyer, zone, true, this)) OpenedForPickup = true;
            return true;
        }

        // Run before normal return walking and after cancellation or loss.
        // Once on the outside there is never permission to enter again.
        private bool LeavePickup(Zone zone, Cell here)
        {
            var inside = zone.GetCell(InsideX, InsideY);
            var sill = zone.GetCell(ThresholdX, ThresholdY);
            var outside = zone.GetCell(2 * ThresholdX - InsideX, 2 * ThresholdY - InsideY);
            var entry = Entrance(zone);
            if (here == inside || here == sill)
            {
                if (here == inside && entry != null && entry.Door.IsClosed)
                {
                    if (entry.Door.TryVisit(Buyer, zone, true, this)) OpenedForPickup = true;
                    return true;
                }
                var next = here == inside ? sill : outside;
                if (next != null && LocalPorterPart.ClearStep(Buyer, zone, next) && !PlacementCheck.Hazard(zone, next, Buyer))
                    StepTo(zone, next, () => Phase != PeatClayOrderPhase.AwaitingPickup && HasDoorVisit);
                return true;
            }
            if (here == outside && OpenedForPickup && entry?.Door.IsOpen == true)
            {
                // Someone may have left a parcel on the sill. Never displace it
                // and never hold up the cargo after the buyer is safely outside.
                if (!entry.Door.TryVisit(Buyer, zone, false, this) && here.ShowsOccupant(Buyer) && sill.IsVisible)
                    MessageLog.Add("Ressa leaves the door open. She couldn't close it.");
                SetVisit(null);
                return true;
            }
            SetVisit(null);
            return false;
        }
    }
}
