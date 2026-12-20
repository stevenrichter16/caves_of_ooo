using System.Linq;

namespace CavesOfOoo.Core
{
    public sealed partial class FreightStopsPart : ILoadedPassage
    {
        public string SignedRoad;
        public int ProvenThere, ProvenHome;
        public string ThereItem, HomeItem;

        void ILoadedPassage.OnPaidStep(JourneyPart trip)
        {
            var worker = ParentEntity;
            if (!AllowDiversion || string.IsNullOrEmpty(SignedRoad) || worker == null || !trip.Enrolled
                || trip.WorkID != DutyID || worker != trip.ParentEntity || worker.HasPart<CargoRoutePart>()
                || !trip.LastStep.Relocated || trip.LastStep.Actual is not { } at || !at.Equals(trip.Current)
                || worker.GetPart<InventoryPart>() is not { } pack) return;
            bool returning = Stage == FreightStopStage.Returning;
            if (!returning && Stage != FreightStopStage.Outbound) return;
            int prior = returning ? Counter + ProvenHome : ProvenThere;
            if (trip.Cursor != prior+1) return;
            string id = returning ? ReturnID : DutyID;
            string previous = returning ? HomeItem : ThereItem;
            foreach (var item in pack.Objects)
            {
                if (item?.GetPart<CommercialLotPart>()?.OrderID != id
                    || item.GetPart<PhysicsPart>()?.InInventory != worker || item.SpatialZone != null
                    || string.IsNullOrEmpty(item.ID) || previous != null && item.ID != previous) continue;
                if (returning) { HomeItem = item.ID; ProvenHome++; }
                else { ThereItem = item.ID; ProvenThere++; }
                return;
            }
        }

        internal void ConfirmLoadedWalk(Entity worker, JourneyPart trip)
        {
            var owner = TurnManager.World;
            if (owner?.GetPart<ShortcutBookPart>() is not { } book || !AllowDiversion
                || string.IsNullOrEmpty(SignedRoad) || Stage != FreightStopStage.Finished || !trip.Arrived
                || trip.WorkID != DutyID || trip.WorkerID != worker?.ID || Counter <= 0 || Counter >= trip.Steps.Count
                || owner.GetPart<EstablishedRoadPart>() is not { } roads || !roads.TryGet(SignedRoad, out var road)
                || WorldLocationContext.For(worker.SpatialZone)?.WorldSeed != road.WorldSeed) return;
            if (ProvenThere == Counter && Counter+1 < road.Outward.Count
                && Outward is { Phase: CommercialPhase.Accepted } sale && sale.LotID == ThereItem && sale.Worker == worker)
                book.Complete(road, trip.Revision, false, DutyID, trip.Steps.Take(Counter+1).ToArray());
            if (ProvenHome == trip.Steps.Count-Counter-1 && ProvenHome+1 < road.Home.Count
                && Return is { Phase: CommercialPhase.Accepted } back && back.LotID == HomeItem && back.Worker == worker)
                book.Complete(road, trip.Revision, true, DutyID, trip.Steps.Skip(Counter).ToArray());
        }
    }
}
