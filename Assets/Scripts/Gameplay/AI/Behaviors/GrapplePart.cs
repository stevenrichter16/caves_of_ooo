using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// P5 B4 — seize and hold. A grappler that strikes an adjacent target and draws blood
    /// may take hold (<see cref="Chance"/>%), putting a <see cref="GrappledEffect"/> on it.
    /// While it holds:
    /// <list type="bullet">
    /// <item>a <b>drag</b> grappler (the Riverwarden) hauls its quarry one step toward the
    /// nearest standing water each turn, and in water the quarry takes
    /// <see cref="DrownDamage"/> a turn on top of the bite — canon: "drags player into
    /// water for damage-over-time (drowning + bite)";</item>
    /// <item>a <b>constrictor</b> (the Canopy Strangler) squeezes for
    /// <see cref="SqueezeDamage"/> each of the quarry's turns and keeps striking.</item>
    /// </list>
    /// Diag (ai): Grappled, Dragged, Drowned.
    /// </summary>
    public sealed class GrapplePart : Part, ICombatBehavior
    {
        public override string Name => "Grapple";

        public int Chance = 50;
        public bool Drag;
        public int SqueezeDamage;
        public int DrownDamage = 4;
        public int WaterRadius = 10;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "AfterMove" && e.HasParameter("OldX") && e.HasParameter("OldY"))
                CheckNeighbors(e.GetIntParameter("OldX"), e.GetIntParameter("OldY"), release: false);
            else if (e.ID == "Died") ReleaseHolds();
            return true;
        }

        internal void ReleaseHolds()
        {
            var cell = ParentEntity?.SpatialZone?.GetEntityCell(ParentEntity);
            if (cell != null) CheckNeighbors(cell.X, cell.Y, release: true);
        }

        // Look around the old body, including its footprint. Reaching the
        // same victim again later in this turn does not restore a lost grip.
        void CheckNeighbors(int x, int y, bool release)
        {
            var self = ParentEntity;
            var zone = self?.SpatialZone;
            if (zone == null) return;
            foreach (var origin in zone.GetOccupiedCells(self, x, y))
            {
                if (origin == null) continue;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    var cell = zone.GetCell(origin.X + dx, origin.Y + dy);
                    if (cell == null) continue;
                    foreach (var victim in cell.Occupants)
                    {
                        var grip = victim.GetEffect<GrappledEffect>();
                        if (grip == null || grip.GrapplerId != self.ID) continue;
                        if (release) grip.Release(victim);
                        else grip.CheckContact(victim, self);
                    }
                }
            }
        }

        public bool TryAct(Entity target, Zone zone, Random rng, bool targetVisible)
        {
            var self = ParentEntity;
            if (target == null || zone == null || self?.SpatialZone != zone || !GrappledEffect.CanHold(self, target)
                || SpatialQuery.Distance(zone, self, target) != 1) return false;
            var held = target.GetEffect<GrappledEffect>();
            if (held != null && held.Broken) return false; // torn free; the grip is gone this turn
            if (held != null && held.GrapplerId == self.ID)
            {
                if (Drag && DragToward(zone, target, held)) return true;
                if (Drag && InWater(zone, zone.GetEntityCell(target)))
                {
                    Record("Drowned", target, DrownDamage);
                    held.Drown(target, self, DrownDamage);
                }
                return false; // and strike as usual
            }
            if (held != null || (rng ?? new Random()).Next(100) >= Chance) return false;
            int before = target.GetStatValue("Hitpoints");
            CombatSystem.PerformMeleeAttack(self, target, zone, rng ?? new Random());
            if (target.GetStatValue("Hitpoints") < before && target.GetStatValue("Hitpoints") > 0 && !target.HasEffect<GrappledEffect>()
                && GrappledEffect.CanHold(self, target) && SpatialQuery.Distance(zone, self, target) == 1)
            {
                target.ApplyEffect(new GrappledEffect(self, SqueezeDamage), self, zone);
                Record("Grappled", target, 0);
            }
            return true;
        }

        // Haul the quarry one step toward the water nearest to it, and follow.
        bool DragToward(Zone zone, Entity target, GrappledEffect hold)
        {
            var self = ParentEntity;
            var me = zone.GetEntityCell(self); var them = zone.GetEntityCell(target);
            if (me == null || them == null || InWater(zone, them)) return false;
            if (!NearestWater(zone, them.X, them.Y, out int wx, out int wy)) return false;
            var next = zone.GetCell(them.X + Math.Sign(wx - them.X), them.Y + Math.Sign(wy - them.Y));
            // The warden itself is solid. It is about to vacate this square.
            if (next == null || next.BlocksMovement(next == me ? self : null)) return false;
            // Too heavy to haul. It is still held, and still struck.
            if (MaterialTraits.Steady(target, 1) == 0) return false;
            // Both landings run normal hazards. If the first body dies, slips
            // away or is disabled, the other cannot follow a stale landing.
            bool CanContinue(Cell holderCell, Cell victimCell)
                => target.GetEffect<GrappledEffect>() == hold && !hold.Broken && target.GetStatValue("Hitpoints") > 0
                    && GrappledEffect.CanHold(self, target) && zone.GetEntityCell(self) == holderCell
                    && zone.GetEntityCell(target) == victimCell;

            hold.Hauling = true;
            try
            {
                if (next == me)
                {
                    // Follow the same free pool. Searching again from the
                    // holder could choose the water it is already standing in.
                    var back = zone.GetCell(me.X + Math.Sign(wx - me.X), me.Y + Math.Sign(wy - me.Y));
                    if (back == null || back.BlocksMovement() || Occupied(back)
                        || !MovementSystem.TryMoveTo(self, zone, back.X, back.Y)) return false;
                    // A landing reaction may have filled the vacated cell.
                    if (!CanContinue(back, them) || me.BlocksMovement() || Occupied(me)
                        || !MovementSystem.ForceMoveTo(target, zone, me.X, me.Y)) return true;
                }
                else
                {
                    if (Occupied(next) || !MovementSystem.ForceMoveTo(target, zone, next.X, next.Y)) return false;
                    if (!CanContinue(me, next)) return true;
                    if (SpatialQuery.Distance(zone, self, target) > 1 && !them.BlocksMovement() && !Occupied(them))
                        MovementSystem.TryMoveTo(self, zone, them.X, them.Y);
                }
                Record("Dragged", target, 0);
                string who = MessageLog.CanObserve(self) ? MessageLog.CombatName(self, target, zone) : "Something";
                MessageLog.AddObserved(target, who + (target.HasTag("Player") ? " drags you toward the water!" : " drags " + target.GetDisplayName() + " toward the water!"));
                return true;
            }
            finally
            {
                hold.Hauling = false;
                if (target.GetEffect<GrappledEffect>() == hold) hold.CheckContact(target, self);
            }
        }

        // The pool occupied by the holder is not a free destination.
        bool NearestWater(Zone zone, int x, int y, out int wx, out int wy)
        {
            for (int r = 0; r <= WaterRadius; r++)
                for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    var c = zone.GetCell(x + dx, y + dy);
                    if (c != null && InWater(zone, c) && !Occupied(c)) { wx = c.X; wy = c.Y; return true; }
                }
            wx = wy = -1; return false;
        }

        static bool InWater(Zone zone, Cell cell)
        {
            if (cell == null) return false;
            foreach (var o in cell.Objects)
                if (o.GetPart<LiquidPoolPart>() is LiquidPoolPart pool && pool.Volume > 0) return true; // water, mire, spray: all drown
            return false;
        }

        static bool Occupied(Cell cell)
        {
            foreach (var o in cell.Occupants) if (o.HasTag("Creature")) return true;
            return false;
        }

        void Record(string kind, Entity target, int amount)
        {
            if (Diag.IsChannelEnabled("ai")) Diag.Record("ai", kind, ParentEntity, target, new { drag = Drag, amount });
        }
    }
}
