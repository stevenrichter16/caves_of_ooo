using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class FreightStopsPart : IWalkAuthority
    {
        public int NextSurvey, RefugeStep;
        public string LastOpening;
        public WalkResponse Response;
        int IWalkAuthority.ReviewAfter { get => NextSurvey; set => NextSurvey = value; }
        int IWalkAuthority.Refuge { get => RefugeStep; set => RefugeStep = value; }
        string IWalkAuthority.CheckedReport { get => LastOpening; set => LastOpening = value; }
        WalkResponse IWalkAuthority.Decision { get => Response; set => Response = value; }

        bool IWalkAuthority.AllowsChange(JourneyPart trip) =>
            AllowDiversion && trip.WorkID == DutyID && trip.ParentEntity == ParentEntity
            && trip.RequiredVisits.Count == 3 && trip.RequiredVisits[1] == Counter
            && Stage is FreightStopStage.Outbound or FreightStopStage.Returning or FreightStopStage.Empty;

        IReadOnlyList<TravelPoint> IWalkAuthority.Alternate(JourneyPart trip, OverworldZoneManager world)
        {
            if (string.IsNullOrEmpty(AlternateRoadID)
                || TurnManager.World?.GetPart<EstablishedRoadPart>() is not { } roads
                || !roads.TryGet(AlternateRoadID, out var other) || other.WorldSeed != world.WorldSeed
                || other.PolicyVersion != trip.PolicyVersion || !other.Outward[0].Equals(trip.Home)
                || !other.Home[0].Equals(trip.Steps[Counter])) return null;
            return Stage == FreightStopStage.Outbound ? other.Outward : other.Home;
        }

        bool IWalkAuthority.TryShiftVisit(JourneyPart trip, int before, int after, InventoryTransaction tx)
        {
            if (Stage != FreightStopStage.Outbound) return before == trip.Steps.Count - 1;
            if (Counter != before || after <= trip.Cursor) return false;
            tx.Do(() => Counter = after, () => Counter = before);
            return true;
        }
    }
}
