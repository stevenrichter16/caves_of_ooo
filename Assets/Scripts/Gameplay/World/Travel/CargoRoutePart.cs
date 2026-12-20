using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Optional equipment and parking on an ordinary itinerary.
    /// A paid crossing effort persists at the source until the whole group
    /// can land. Position, work time and inventory each retain one owner.</summary>
    public sealed class CargoRoutePart : Part
    {
        public Entity Box, Support;
        public string DutyID;
        public int Loading, Counter, InitialX, InitialY;
        public int EffortAt = -1;
        public bool Gripped, ParkedAtCounter;

        internal static bool Attach(Entity worker, Entity box, CargoRoute route, InventoryTransaction tx)
        {
            var trip = worker?.GetPart<JourneyPart>();
            if (trip == null || trip.Cursor != 0 || route == null || tx == null || !trip.Steps.SequenceEqual(route.Steps)
                || worker.HasPart<CargoRoutePart>() || box == null || worker.SpatialZone != box.SpatialZone
                || !WorkerCalendarPart.TryUseClaim(worker, trip.WorkID, trip.OwnerID, tx)) return false;
            var part = new CargoRoutePart
            {
                Box = box, Support = box.GetPart<SledLoadPart>()?.Sled, DutyID = trip.WorkID,
                Loading = route.Loading, Counter = route.Counter, InitialX = route.InitialBox.X, InitialY = route.InitialBox.Y
            };
            bool Legal() => trip.ParentEntity == worker && !DragSystem.IsDragging(worker)
                && !DragSystem.IsBeingDragged(box) && worker.SpatialZone == box.SpatialZone
                && box.SpatialZone?.GetEntityCell(box) is { } at && CargoRoutePlanner.Point(at).Equals(route.InitialBox)
                && !trip.RequiredVisits.Any(i => i > 0 && route.Steps[i-1].ZoneID != route.Steps[i].ZoneID)
                && DragRules.CanDrag(worker, box) == DragVerdict.Ok
                && (part.Support == null ? !box.HasPart<SledLoadPart>() : CargoSledSupport.Paired(box, part.Support));
            if (!Legal()) return false;
            tx.Do(() => worker.AddPart(part), () => worker.RemovePart(part));
            tx.BeforeCommit(() => worker.GetPart<CargoRoutePart>() == part && Legal());
            return true;
        }
    }
}
