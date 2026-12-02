using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Hears recent creature activity through darkness and corners.
    /// A committed clattering throw also leaves a short, saved location memory.
    /// Idle investigation never replaces a living target or a higher AI goal.</summary>
    public sealed class HuntsBySoundPart : Part, IPerceptionBehavior, IDescribeState
    {
        public override string Name => "HuntsBySound";
        public int Window = 1;
        public const int InvestigationActions = 8, MaximumMemoryTicks = 80;
        public string SoundZoneID;
        public int SoundX, SoundY, SoundTick = -1, InvestigationRemaining;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 42;

        public bool TryPerceive(Entity other, Zone zone, out bool perceived)
        {
            perceived = Noise.Recent(other, Window);
            return true;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == ItemLandedEvent.ID) HearLanding(e);
            else if (e.ID == AIBoredEvent.ID && Investigate())
            { e.Handled = true; return false; }
            return true;
        }

        bool Available(out BrainPart brain, out Zone zone)
        {
            brain = ParentEntity?.GetPart<BrainPart>(); zone = brain?.CurrentZone;
            return brain?.ParentEntity == ParentEntity && brain.PartyLeader == null && !brain.InConversation
                && !ParentEntity.HasTag("Player") && ParentEntity.GetPart<HuntsBySoundPart>() == this
                && WorldResourceActions.ActorCurrent(ParentEntity, zone)
                && ParentEntity.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;
        }

        void HearLanding(GameEvent e)
        {
            if (!Available(out var brain, out var zone) || !IdleGoals(brain)) return;
            var item = e.GetParameter<Entity>("Item");
            var cell = e.GetParameter<Cell>("LandingCell");
            if (!ClatteringPart.Applies(item) || item.HasTag("Creature")
                || cell?.ParentZone != zone || zone.GetCell(cell.X,cell.Y) != cell
                || !WorldResourceActions.Ground(item, zone) || zone.GetEntityCell(item) != cell
                || item.GetPart<PhysicsPart>()?.Takeable != true
                || item.GetPart<StackerPart>() is { StackCount: <= 0 }
                || ThrowPayloadResolver.HasTonicPayload(item) || item.HasPart<GasGrenadePart>()) return;
            var at = zone.GetEntityCell(ParentEntity);
            if (AIHelpers.ChebyshevDistance(at.X,at.Y,cell.X,cell.Y) > brain.SightRadius) return;
            // Recheck live perception rather than a cached hostile scan: noise
            // can change without changing zone membership or entity positions.
            if (AIHelpers.FindNearestHostile(ParentEntity,zone,brain.SightRadius) != null) return;
            if (CurrentMemory(zone) && SoundX == cell.X && SoundY == cell.Y) return;
            SoundZoneID = zone.ZoneID; SoundX = cell.X; SoundY = cell.Y;
            SoundTick = WorldClock.CurrentTick; InvestigationRemaining = InvestigationActions;
            Diag.Record("ai","ClatterHeard",ParentEntity,item,new { x=SoundX,y=SoundY,tick=SoundTick });
            if (Visible(zone)) MessageLog.Add(ParentEntity.GetDisplayName() + " turns toward the clatter.");
        }

        static bool IdleGoals(BrainPart brain)
        {
            for (int i = 0; i < brain.GoalCount; i++)
                if (brain.PeekGoalAt(i).IsBusy() || !brain.PeekGoalAt(i).CanFight()) return false;
            return true;
        }

        bool CurrentMemory(Zone zone) => zone != null && SoundZoneID == zone.ZoneID
            && InvestigationRemaining > 0 && InvestigationRemaining <= InvestigationActions
            && zone.InBounds(SoundX,SoundY) && SoundTick >= 0
            && WorldClock.CurrentTick >= SoundTick && (long)WorldClock.CurrentTick - SoundTick < MaximumMemoryTicks;

        bool Investigate()
        {
            if (!Available(out var brain,out var zone)) return false;
            if (!CurrentMemory(zone)) { Clear(); return false; }
            if (AIHelpers.FindNearestHostile(ParentEntity,zone,brain.SightRadius) != null)
            { Clear(); return false; }
            var at = zone.GetEntityCell(ParentEntity);
            if (at.X == SoundX && at.Y == SoundY) { Clear(); return false; }
            InvestigationRemaining--;
            brain.CurrentState = AIState.Wander;
            AIHelpers.TryApproachWithPathfinding(ParentEntity,zone,at.X,at.Y,SoundX,SoundY);
            var after = zone.GetEntityCell(ParentEntity);
            if (after == null || after.X == SoundX && after.Y == SoundY || InvestigationRemaining == 0) Clear();
            return true;
        }

        void Clear() { SoundZoneID = null; SoundTick = -1; InvestigationRemaining = 0; }
        bool Visible(Zone zone) => CombatIntentReadout.IsVisibleActor(ParentEntity, zone);
        public string DescribeState(DescribeContext context)
        {
            if (context?.Owner != ParentEntity || context.Zone == null || !Visible(context.Zone)) return null;
            return CurrentMemory(context.Zone)
                ? "Remembers a recent clatter. Audible living prey still takes priority."
                : "Hunts by sound. A clattering thrown object can draw it away while it has no audible prey.";
        }
    }
}
