using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// One thing a kind of creature always does on a hunt, plain enough to be noticed and then used (Docs/SYSTEMIC-DEPTH.md §S52). Most habits hold only until the creature is hurt; from
    /// then on it fights like any other. One that keeps somebody company goes by what they do instead.
    /// </summary>
    public abstract class HabitPart : Part, ICombatBehavior
    {
        /// <summary>Which of the <see cref="CreatureLessons"/> seeing it teaches.</summary>
        internal abstract string Habit { get; }

        protected bool Hurt => FireShy.Hurt(ParentEntity);

        public bool TryAct(Entity target, Zone zone, Random rng, bool targetVisible)
        {
            var brain = ParentEntity?.GetPart<BrainPart>();
            if (brain == null || brain.PartyLeader != null || target == null || zone?.GetEntityCell(ParentEntity) is not Cell at) return false;
            // Somebody posted to a place has that to see to first.
            if (ParentEntity.GetPart<WorksiteGuardPart>()?.Applies(brain, zone) == true) return false;
            return brain.FindGoal<KillGoal>() is KillGoal hunt && hunt.Target == target
                && Act(hunt, target, zone, at, rng, targetVisible ? SpatialQuery.Distance(zone, ParentEntity, target) : Unseen);
        }

        /// <summary>How far off a quarry is that it cannot see or hear.</summary>
        protected const int Unseen = int.MaxValue;

        /// <summary>True when the habit settled this whole turn. <paramref name="gap"/> is in cells, or <see cref="Unseen"/>.</summary>
        protected abstract bool Act(KillGoal hunt, Entity quarry, Zone zone, Cell at, Random rng, int gap);

        /// <summary>A new hunt begins. One carried on from a save does not.</summary>
        internal virtual void HuntBegan() { }

        /// <summary>For Look: what it is plainly doing just now, or null. Read-only.</summary>
        internal virtual string Posture(Zone zone) => null;

        protected bool Hunting => ParentEntity?.GetPart<BrainPart>()?.FindGoal<KillGoal>() is KillGoal { Abandoned: false };

        /// <summary>The quarry in a line about its hunter. One nobody can see is not named.</summary>
        protected static string Whom(Entity quarry) => quarry.HasTag("Player") ? "you" : MessageLog.CanObserve(quarry) ? quarry.GetDisplayName() : "its quarry";

        protected void Say(string words) => MessageLog.AddObserved(ParentEntity, ParentEntity.GetDisplayName() + " " + words);

        /// <summary>The habit has just shown itself.</summary>
        protected void Show(string kind, Entity other, Zone zone)
        {
            if (Diag.IsChannelEnabled("ai")) Diag.Record("ai", kind, ParentEntity, other, new { habit = Habit });
            if (CreatureLessons.LearnHabit(ParentEntity, zone, Habit) is string noticed) MessageLog.Add(noticed);
        }

        protected static int Apart(Cell a, int x, int y) => AIHelpers.ChebyshevDistance(a.X, a.Y, x, y);
    }
}
