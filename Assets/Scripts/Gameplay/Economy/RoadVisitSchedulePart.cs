namespace CavesOfOoo.Core
{
    /// <summary>One resident and one calendar slot. A missed outing never
    /// creates a second walker or skips the obligation to get home.</summary>
    public sealed class RoadVisitSchedulePart : Part, IWorldAppointment
    {
        public Entity Traveler;
        public string ID;
        public int NextTick, Interval;
        // Check the stall independently of road departures. A player can also
        // supply the panel at home. Old travelers have no workshop or work tick.
        internal const int WorkInterval = 100;
        public int WorkTick;
        string IWorldAppointment.AppointmentID => "visit." + ID;
        int IWorldAppointment.Due => WorkTick > 0 && (NextTick < 0 || WorkTick < NextTick) ? WorkTick : NextTick;

        void IWorldAppointment.Review(int now)
        {
            var world = ParentEntity;
            if (world == null || world != TurnManager.World || now != WorldClock.CurrentTick) return;
            if (Traveler?.GetPart<RoadTravelerPart>() is not { } person || !LocalGatheringClaims.Alive(Traveler))
            {
                WorkTick = 0;
                NextTick = -1;
                return;
            }
            if (WorkTick > 0 && now >= WorkTick)
            {
                WorkTick = now <= int.MaxValue - WorkInterval ? now + WorkInterval : 0;
                if (world.GetPart<JourneySchedulePart>() is { StopNewDepartures: false } && person.AtStall())
                {
                    person.MendAwning();
                    if (!person.NeedsPanel) WorkTick = 0;
                }
            }
            if (NextTick < 0 || now < NextTick) return;
            NextTick = Interval > 0 && now <= int.MaxValue - Interval ? now + Interval : -1;
            if (NextTick > now && world.GetPart<JourneySchedulePart>() is { StopNewDepartures: false } schedule
                && world.GetPart<EstablishedRoadPart>() is { } roads)
                person.Leave(ID, now, NextTick, schedule, roads);
        }
    }
}
