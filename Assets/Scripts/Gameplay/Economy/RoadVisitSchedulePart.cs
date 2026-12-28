namespace CavesOfOoo.Core
{
    /// <summary>One resident and one calendar slot. A missed outing never
    /// creates a second walker or skips the obligation to get home.</summary>
    public sealed class RoadVisitSchedulePart : Part, IWorldAppointment
    {
        public Entity Traveler;
        public string ID;
        public int NextTick, Interval;
        string IWorldAppointment.AppointmentID => "visit." + ID;
        int IWorldAppointment.Due => NextTick;

        void IWorldAppointment.Review(int now)
        {
            var world = ParentEntity;
            if (world == null || world != TurnManager.World || NextTick < 0 || now < NextTick
                || now != WorldClock.CurrentTick) return;
            NextTick = Interval > 0 && now <= int.MaxValue - Interval ? now + Interval : -1;
            if (Traveler?.GetPart<RoadTravelerPart>() is not { } person || !LocalGatheringClaims.Alive(Traveler))
            {
                NextTick = -1;
                return;
            }
            if (NextTick > now && world.GetPart<JourneySchedulePart>() is { StopNewDepartures: false } schedule
                && world.GetPart<EstablishedRoadPart>() is { } roads)
                person.Leave(ID, now, NextTick, schedule, roads);
        }
    }
}
