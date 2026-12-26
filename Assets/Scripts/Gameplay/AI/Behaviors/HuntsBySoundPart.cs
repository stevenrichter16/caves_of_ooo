using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    // A later sound outside this hunter's range must not renew an earlier one.
    public sealed class HeardSound
    {
        public Entity Source;
        public int Tick;
    }

    /// <summary>
    /// P5 B5 — eyeless. Canon (catacomb_village_design.md): the dead-zone "eyeless apex
    /// predators" the catacomb Wardens hunt. This creature perceives by hearing alone:
    /// a noise within its radius can be heard through darkness and around corners
    /// on its next action. Standing still gives it no new position.
    /// It replaces line of sight wherever an AI asks what it can perceive
    /// (<see cref="AIHelpers"/>), so finding, hunting and losing a target all follow it.
    /// </summary>
    public sealed class HuntsBySoundPart : Part, IPerceptionBehavior
    {
        public override string Name => "HuntsBySound";

        public int Window = 1;

        // Saved identity references, at most one per physical source. Noise.LeftCell
        // removes a moving source before a fresh step (or a silent landing).
        public List<HeardSound> HeardSources;
        private List<HeardSound> duringAction;

        // A throw is a place, never a quarry. Coordinates stay put even if
        // another creature picks up the item. Old saves have zero steps.
        public int ClatterX, ClatterY, ClatterTick, ClatterSteps;
        private bool followedClatter;
        private const int InvestigationSteps = 3;

        internal void HearLanding(Cell at)
        {
            ClatterX = at.X;
            ClatterY = at.Y;
            ClatterTick = WorldClock.CurrentTick;
            ClatterSteps = InvestigationSteps;
        }

        // Called after an ordinary attempt to locate prey. Do not replace
        // orders, a truce, or a real contact with a new fight or a goal.
        internal bool Investigate(BrainPart brain, Zone zone)
        {
            if (ClatterSteps <= 0) return false;
            var self = ParentEntity;
            const int normalAction = TurnManager.ActionThreshold / TurnManager.DefaultSpeed;
            long age = (long)WorldClock.CurrentTick - ClatterTick;
            if (age < 0 || age > InvestigationSteps * normalAction || ClatterSteps > InvestigationSteps
                || self == null || zone == null || self.SpatialZone != zone || !zone.InBounds(ClatterX, ClatterY)
                || zone.LevelOf(self) != WalkLevel.Ground || CreatureBehaviors.PerceptionOf(self) != this
                || brain.PartyLeader != null || brain.Staying || brain.HasGoal<NoFightGoal>()
                || self.GetPart<GuardDutyPart>()?.HasActiveDuty == true
                || self.GetPart<WorksiteGuardPart>()?.Applies(brain, zone) == true
                || self.GetPart<CommittedMeleePart>()?.IsWindingUp == true
                || self.GetPart<BidesPart>()?.Rooted == true)
            {
                ClatterSteps = 0;
                return false;
            }

            var pos = zone.GetEntityPosition(self);
            if ((pos.x == ClatterX && pos.y == ClatterY)
                || !AIHelpers.TryApproachWithPathfinding(self, zone, pos.x, pos.y, ClatterX, ClatterY))
            {
                ClatterSteps = 0;
                return false;
            }

            if (ClatterSteps == InvestigationSteps && zone.GetCell(ClatterX, ClatterY).IsVisible
                && CombatHistory.Seen(self) && zone.GetEntityPosition(self) != pos)
            {
                MessageLog.Add(CombatHistory.Name(self) + " turns toward the clatter.");
                CreatureLessons.LearnHabit(self, zone, "sound")?.Tell();
            }
            followedClatter = true;
            ClatterSteps--;
            return true;
        }

        private static int Find(List<HeardSound> sounds, Entity source)
        {
            if (sounds != null && source != null)
                for (int i = 0; i < sounds.Count; i++)
                    if (sounds[i]?.Source == source) return i;
            return -1;
        }

        internal void Hear(Entity source, bool acting)
        {
            var sounds = acting ? (duringAction ??= new List<HeardSound>()) : (HeardSources ??= new List<HeardSound>());
            int index = Find(sounds, source);
            if (index >= 0) sounds[index].Tick = WorldClock.CurrentTick;
            else sounds.Add(new HeardSound { Source = source, Tick = WorldClock.CurrentTick });
        }

        internal void Forget(Entity source)
        {
            int index = Find(HeardSources, source);
            if (index >= 0) HeardSources.RemoveAt(index);
            index = Find(duringAction, source);
            if (index >= 0) duringAction.RemoveAt(index);
        }

        internal void ForgetAll()
        {
            HeardSources?.Clear();
            duringAction?.Clear();
            ClatterSteps = 0;
            followedClatter = false;
        }

        // Multiple perception queries in one decision see the same sounds. A
        // reaction during that decision first becomes available on the next one.
        internal void EndOpportunity()
        {
            // Actual prey or any higher priority action ends the diversion.
            if (!followedClatter) ClatterSteps = 0;
            followedClatter = false;
            HeardSources?.Clear();
            if (duringAction?.Count > 0)
                (HeardSources, duringAction) = (duringAction, HeardSources);
        }

        public bool TryPerceive(Entity other, Zone zone, out bool perceived)
        {
            var turns = TurnManager.Active;
            if (turns == null || ParentEntity == null ||
                (turns.CurrentActor != ParentEntity && !turns.IsRegistered(ParentEntity)))
            {
                perceived = Noise.Recent(other, Window);
                return true;
            }

            // Don't carry an unspent sound across a long absence or unloaded zone.
            const int normalAction = TurnManager.ActionThreshold / TurnManager.DefaultSpeed;
            int index = Find(HeardSources, other);
            long age = index < 0 ? -1 : (long)WorldClock.CurrentTick - HeardSources[index].Tick;
            perceived = age >= 0 && age <= System.Math.Max(Window, normalAction)
                && zone != null && ParentEntity.SpatialZone == zone && other.SpatialZone == zone;
            return true;
        }
    }
}
