namespace CavesOfOoo.Core
{
    /// <summary>Optional personal instruction to tell one dated account
    /// at a physical meeting. No copy of the report exists on the order.
    /// A relay neither refreshes the sighting nor assigns blame or credit.</summary>
    public sealed class CarryReportPart : Part, IJourneyReaction
    {
        public string ReportID;
        public Entity Listener;
        public int Earliest, SharedAt = -1;

        bool IJourneyReaction.TryReact(Entity speaker, OverworldZoneManager map, TurnManager turns)
        {
            if (speaker != ParentEntity || Listener == null || SharedAt >= 0 || turns.TickCount < Earliest
                || speaker.GetPart<BrainPart>()?.Target != null || speaker.SpatialZone != Listener.SpatialZone
                || !WayReportsPart.TryShare(speaker, Listener, ReportID)) return false;
            SharedAt = turns.TickCount;
            return true;
        }
    }
}
