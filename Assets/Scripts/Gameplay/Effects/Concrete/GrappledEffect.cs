using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// P5 B4 (Docs/UPPER-TIER-BESTIARY.md §3.2) — held in a grip. The bearer can act
    /// (strike, cast, use an ability) but cannot walk away: each move it attempts is a
    /// Strength contest against the grappler, one roll per tick (repeating the key in the
    /// same tick does not re-roll). Winning frees the bearer and the move goes ahead.
    ///
    /// <para>The grip ends when the grappler dies, loses the ability to act, or loses
    /// contact. A constrictor's grip also squeezes for
    /// <see cref="SqueezeDamage"/> at the start of each of the bearer's turns. The
    /// grappler is recorded by ID (a reference would write its body into the save).</para>
    ///
    /// <para>Diag (ai): GrappleBroken, GrippedFast, Squeezed.</para>
    /// </summary>
    public class GrappledEffect : Effect
    {
        public override string DisplayName => "held";
        public override int GetEffectType() => TYPE_GENERAL;

        public string GrapplerId;
        public int SqueezeDamage;
        public int LastAttemptTick = -1;
        /// <summary>Broken free: moves pass until the ordinary cleanup removes the effect
        /// (removing it here would mutate the list the move check is walking).</summary>
        public bool Broken;

        /// <summary>The contest's d20. Tests may replace it.</summary>
        public static Random Rng = new Random();

        public GrappledEffect() { Duration = DURATION_INDEFINITE; }

        public GrappledEffect(Entity grappler, int squeeze) : this()
        {
            GrapplerId = grappler?.ID;
            SqueezeDamage = Math.Max(0, squeeze);
        }

        public Entity FindGrappler(Entity bearer)
        {
            var zone = bearer?.SpatialZone;
            if (zone == null || string.IsNullOrEmpty(GrapplerId)) return null;
            foreach (var e in zone.GetReadOnlyEntities()) if (e.ID == GrapplerId) return e;
            return null;
        }

        // A haul advances two bodies in order. Only this pair may temporarily
        // separate between those moves. No transient movement state is saved.
        [NonSerialized] internal bool Hauling;

        internal static bool CanHold(Entity holder, Entity bearer)
            => holder?.SpatialZone != null && holder.SpatialZone == bearer?.SpatialZone
                && holder.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(holder)
                && holder.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        bool Holds(Entity bearer, Entity holder)
            => CanHold(holder, bearer) && (Hauling || SpatialQuery.Distance(bearer.SpatialZone, bearer, holder) == 1);

        internal void CheckContact(Entity bearer, Entity holder)
        {
            if (!Broken && !Holds(bearer, holder)) Release(bearer);
        }

        internal void Release(Entity bearer, bool duringMoveCheck = false, bool escaped = false)
        {
            if (Broken) return;
            Broken = true;
            Duration = 0;
            if (!CombatSystem.IsDeathHandled(bearer))
            {
                if (escaped)
                    MessageLog.AddObserved(bearer, bearer.HasTag("Player") ? "You tear free of the grip." : bearer.GetDisplayName() + " tears free.");
                else ReportFreedom(bearer);
            }
            // BeforeMove is iterating this list. The ordinary end-turn sweep
            // handles that path. Elsewhere remove the stale status immediately.
            if (!duringMoveCheck) bearer.GetPart<StatusEffectsPart>()?.RemoveEffect(this);
        }

        public override void OnApply(Entity target)
        {
            var holder = FindGrappler(target);
            WildAttackHooks.Emit(holder, target.SpatialZone?.GetEntityCell(target), WildAttack.Seize, target);
            string who = MessageLog.CanObserve(holder) ? MessageLog.CombatName(holder, target, target.SpatialZone) : "Something";
            ReportObservedOnset(target, who + (target.HasTag("Player") ? " seizes you!" : " seizes " + target.GetDisplayName() + "!"));
        }

        void ReportFreedom(Entity target)
            => ReportObservedRemoval(target, target.HasTag("Player") ? "You are free of the grip." : target.GetDisplayName() + " is free of the grip.");

        public override void OnRemove(Entity target)
        {
            if (!Broken) ReportFreedom(target);
        }

        public override bool HoldsInPlace(Entity target) => !Broken && Holds(target, FindGrappler(target));

        public override bool AllowMovement(Entity target)
        {
            if (Broken) return true;
            var grappler = FindGrappler(target);
            if (!Holds(target, grappler)) { Release(target, duringMoveCheck: true); return true; }
            int tick = WorldClock.CurrentTick;
            if (LastAttemptTick == tick) return false;
            LastAttemptTick = tick;
            int mine = Rng.Next(1, 21) + StatUtils.GetModifier(target, "Strength");
            int theirs = 10 + StatUtils.GetModifier(grappler, "Strength");
            if (mine > theirs)
            {
                Record("GrappleBroken", target, grappler, mine, theirs);
                Release(target, duringMoveCheck: true, escaped: true);
                return true;
            }
            Record("GrippedFast", target, grappler, mine, theirs);
            WildAttackHooks.Emit(grappler, target.SpatialZone?.GetEntityCell(target), WildAttack.Strain, target);
            MessageLog.AddObserved(target, target.HasTag("Player")
                ? "You're still held. You can attack now or try moving next turn."
                : target.GetDisplayName() + " strains against the grip.");
            return false;
        }

        public override void OnTurnStart(Entity target)
        {
            if (Broken) return;
            var grappler = FindGrappler(target);
            CheckContact(target, grappler);
            if (Broken || SqueezeDamage <= 0) return;
            Record("Squeezed", target, grappler, SqueezeDamage, 0);
            WildAttackHooks.Emit(grappler, target.SpatialZone?.GetEntityCell(target), WildAttack.Squeeze, target);
            ApplyPeriodicDamage(target, new Damage(SqueezeDamage), grappler, target.SpatialZone, "constriction");
        }

        internal void Drown(Entity target, Entity holder, int amount)
        {
            WildAttackHooks.Emit(holder, target.SpatialZone?.GetEntityCell(target), WildAttack.Drown, target);
            ApplyPeriodicDamage(target, new Damage(amount), holder, target.SpatialZone, "drowning");
        }

        public override bool OnStack(Effect incoming) => true; // one grip at a time; the first holds

        static void Record(string kind, Entity bearer, Entity grappler, int a, int b)
        {
            if (Diag.IsChannelEnabled("ai")) Diag.Record("ai", kind, grappler, bearer, new { roll = a, against = b });
        }
    }
}
