using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// P5 B3 — the stoop. Canon (FELLING-WORLD-DESIGN §3.4): "Sky-Sari shadow events (an
    /// aerial stoop: a shadow crosses your tile two turns before the hit)"; the bestiary:
    /// "avoidable by tracking sky-cells; punishing for players who don't".
    ///
    /// <para>When a hostile it can see is within <see cref="Range"/> and not adjacent, the
    /// bird rises and marks that cell (<see cref="ShadowTurns"/> turns). While aloft it does
    /// nothing else. Then it drops: if the quarry still stands in the shadow the strike lands
    /// at <see cref="DamagePercent"/>; otherwise the talons close on empty ground. Either way
    /// it lands beside the mark and rests <see cref="CooldownTurns"/> turns before it can rise
    /// again. Fields are public for the reflected save codec.</para>
    ///
    /// <para>Diag (ai): StoopMarked, StoopHit, StoopMissed.</para>
    /// </summary>
    public sealed class StoopPart : Part, ICombatBehavior, IPendingBehavior
    {
        public override string Name => "Stoop";

        public int Range = 8;
        public int ShadowTurns = 2;
        public int DamagePercent = 200;
        public int CooldownTurns = 4;

        public int Countdown;
        public int Cooldown;
        public int MarkX = -1, MarkY = -1;
        public string MarkZone;
        public Entity Quarry;

        public bool IsAloft => Countdown > 0;

        /// <summary>Is this cell under a shadow right now? (The cue layer reads it.)</summary>
        public bool Shadows(Zone zone, int x, int y)
            => IsAloft && zone != null && zone.ZoneID == MarkZone && x == MarkX && y == MarkY
                && !ShadePart.CoversFromAbove(zone, zone.GetCell(x, y, zone.LevelOf(ParentEntity)));

        private static readonly (int X, int Y)[] NearbySteps =
        {
            (0, -1), (-1, 0), (1, 0), (0, 1), (-1, -1), (1, -1), (-1, 1), (1, 1)
        };

        internal static bool TryTakeCover(BrainPart brain, Zone zone)
        {
            var birds = zone.GetReadOnlyEntitiesWithPart<StoopPart>();
            if (birds.Count == 0) return false;
            var actor = brain.ParentEntity;
            var here = zone.GetEntityCell(actor);
            for (int i = 0; i < birds.Count; i++)
            {
                var attack = birds[i].GetPart<StoopPart>();
                if (attack.Quarry == actor && attack.Shadows(zone, here.X, here.Y))
                    return attack.TryReachCover(brain, zone, here);
            }
            return false;
        }

        private bool TryReachCover(BrainPart brain, Zone zone, Cell here)
        {
            var actor = brain.ParentEntity;
            if (!CanReact()) return false;
            foreach (var (dx, dy) in NearbySteps)
            {
                var step = zone.GetCell(here.X + dx, here.Y + dy, here.Level);
                if (!SafeCover(step, dx, dy)) continue;
                bool moved = MovementSystem.TryMoveChecked(actor, zone, dx, dy,
                    () => zone.GetEntityCell(actor) == here && ParentEntity?.SpatialZone == zone
                        && Quarry == actor && Shadows(zone, here.X, here.Y)
                        && CanReact() && SafeCover(step, dx, dy));
                if (moved) MessageLog.AddObserved(actor, actor.GetDisplayName() + " ducks under cover as the shadow passes.");
                return moved;
            }
            return false;

            bool CanReact() => brain.SightRadius > 0 && !brain.InConversation && !actor.HasTag("Player")
                && actor.GetStatValue("Hitpoints") > 0 && !actor.HasPart<SpatialFootprintPart>()
                && !(brain.PeekGoal() is DormantGoal) && !CompanionOrders.IsStaying(actor)
                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true
                && !actor.HasEffect<RootedEffect>() && !actor.HasEffect<SittingEffect>()
                && !actor.HasEffect<ConfusedEffect>() && actor.GetEffect<GrappledEffect>() is not { Broken: false };

            bool SafeCover(Cell cell, int dx, int dy)
            {
                if (cell == null || !ShadePart.CoversFromAbove(zone, cell)
                    || !zone.CanPlaceFootprint(actor, cell.X, cell.Y) || PlacementCheck.Hazard(zone, cell, actor)
                    || TerrainNavigationWeight.ForStep(zone, cell.X, cell.Y, actor) != 0) return false;
                foreach (var occupant in cell.Occupants)
                    if (occupant.HasTag("Creature")) return false;
                return dx == 0 || dy == 0 || zone.CanPlaceFootprint(actor, here.X + dx, here.Y)
                    || zone.CanPlaceFootprint(actor, here.X, here.Y + dy);
            }
        }

        public bool TryAct(Entity target, Zone zone, Random rng, bool targetVisible)
        {
            if (IsAloft) return true;
            if (Cooldown > 0) { Cooldown--; return false; }
            var self = ParentEntity;
            if (!targetVisible || target == null || zone == null || self?.SpatialZone != zone) return false;
            int d = SpatialQuery.Distance(zone, self, target);
            if (d <= 1 || d > Range) return false;
            var cell = zone.GetEntityCell(target);
            if (cell == null || ShadePart.CoversFromAbove(zone, cell)
                || ShadePart.CoversFromAbove(zone, zone.GetEntityCell(self))) return false;
            MarkX = cell.X; MarkY = cell.Y; MarkZone = zone.ZoneID; Quarry = target;
            Countdown = Math.Max(1, ShadowTurns);
            MessageLog.AddObserved(target, target.HasTag("Player")
                ? "A shadow crosses you. Move off this spot and stay clear until the dive ends."
                : "A shadow crosses " + target.GetDisplayName() + ".");
            Record("StoopMarked", target, null);
            ZoneRenderHooks.MarkCellDirty(MarkX, MarkY, "stoop");
            return true;
        }

        public bool AdvancePending(Zone zone, Random rng)
        {
            if (!IsAloft) return false;
            var self = ParentEntity;
            if (self == null || zone == null || zone.ZoneID != MarkZone || self.SpatialZone != zone)
            { Clear(); return false; }
            if (--Countdown > 0) return true;
            Strike(zone, rng);
            return true;
        }

        void Strike(Zone zone, Random rng)
        {
            var self = ParentEntity;
            var victim = Quarry;
            bool there = victim != null && victim.SpatialZone == zone && zone.GetEntityCell(victim) is Cell c
                && c.X == MarkX && c.Y == MarkY && c.Level == zone.LevelOf(self) && victim.GetStatValue("Hitpoints") > 0;
            // Marking requires the same floor. Keep that rule through cover and landing.
            var mark = zone.GetCell(MarkX, MarkY, zone.LevelOf(self));
            bool playerTarget = victim?.HasTag("Player") == true && victim.SpatialZone == zone;
            bool seen = mark?.IsVisible == true || (there && playerTarget);
            if (!seen && playerTarget) MessageLog.Add("The dive is over.");
            if (ShadePart.CoversFromAbove(zone, mark))
            {
                WildAttackHooks.Emit(self, mark, WildAttack.PullUp);
                Record("StoopMissed", victim, "overhead-cover");
                if (seen) MessageLog.Add("The dive breaks off at the cover.");
            }
            else if (LandBeside(zone, MarkX, MarkY) && there)
            {
                WildAttackHooks.Emit(self, mark, WildAttack.Dive);
                Record("StoopHit", victim, null);
                if (seen)
                {
                    string who = MessageLog.CanObserve(self) ? self.GetDisplayName() : "Something";
                    MessageLog.Add(MessageLog.CanObserve(victim)
                        ? who + " drops out of the sky onto " + victim.GetDisplayName() + "!"
                        : who + " dives at the shadow!");
                }
                CombatSystem.PerformCommittedMeleeAttack(self, victim, zone, rng ?? new Random(), DamagePercent);
            }
            else
            {
                WildAttackHooks.Emit(self, mark, there ? WildAttack.PullUp : WildAttack.Miss);
                Record("StoopMissed", victim, there ? "no-landing" : "moved");
                if (seen)
                {
                    string result = "The dive misses. The shadow clears.";
                    if (there) result = "There is no room to land. The dive misses.";
                    else if (mark != null)
                    {
                        bool occupied = false;
                        foreach (var actor in mark.Occupants)
                            if (actor.HasTag("Creature") && MessageLog.CanObserve(actor)) { occupied = true; break; }
                        if (!occupied) result = "Talons close on empty ground. The shadow clears.";
                    }
                    MessageLog.Add(result);
                }
            }
            ZoneRenderHooks.MarkCellDirty(MarkX, MarkY, "stoop");
            Clear();
            Cooldown = CooldownTurns;
        }

        // The dive ends beside the mark; nearest open cell to it.
        bool LandBeside(Zone zone, int x, int y)
        {
            var self = ParentEntity;
            var here = zone.GetEntityCell(self);
            if (here != null && Math.Max(Math.Abs(here.X - x), Math.Abs(here.Y - y)) == 1
                && !ShadePart.CoversFromAbove(zone, here)) return true;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var cell = zone.GetCell(x + dx, y + dy, zone.LevelOf(self));
                    if (cell == null || cell.BlocksMovement() || ShadePart.CoversFromAbove(zone, cell)) continue;
                    bool free = true;
                    foreach (var o in cell.Occupants) if (o.HasTag("Creature")) { free = false; break; }
                    if (free && MovementSystem.ForceMoveTo(self, zone, x + dx, y + dy)) return true;
                }
            return false;
        }

        void Clear() { Countdown = 0; MarkX = MarkY = -1; MarkZone = null; Quarry = null; }

        void Record(string kind, Entity target, string reason)
        {
            if (Diag.IsChannelEnabled("ai"))
                Diag.Record("ai", kind, ParentEntity, target, new { x = MarkX, y = MarkY, reason, damagePercent = DamagePercent });
        }
    }
}
