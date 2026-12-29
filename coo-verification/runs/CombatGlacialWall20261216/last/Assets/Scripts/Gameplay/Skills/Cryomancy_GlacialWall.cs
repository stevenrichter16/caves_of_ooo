using CavesOfOoo.Core;
using CavesOfOoo.Data;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Cryomancy active: raises a short wall of ice across a chosen
    /// direction. It melts on its own after a few turns.
    ///
    /// <para>Three crosswise slots, centred two cells ahead, change where
    /// creatures can walk without dealing damage. Occupied slots remain open.</para>
    ///
    /// <para><b>Why the ice melts.</b> A permanent wall would let a
    /// player brick a corridor and farm it forever. The power buys a few
    /// turns of tempo — long enough to finish a setup, short enough that
    /// it is a decision rather than a solution.</para>
    ///
    /// <para><b>It never buries anyone.</b> Occupied cells are skipped,
    /// so the wall forms AROUND whatever is standing in the line. Raising
    /// solid rock on top of a creature would either delete it from play
    /// or stack a solid on an occupied cell; neither is a state the rest
    /// of the game is prepared for.</para>
    /// </summary>
    public class Cryomancy_GlacialWall : SpellSkillPart
    {
        public override string Name => nameof(Cryomancy_GlacialWall);

        public const int COOLDOWN = 40;
        public const int WALL_LENGTH = 3;
        public const int DISTANCE = 2;

        internal enum Placement { Ice, Gap, Solid, Edge, Unknown }

        // A creature leaves a gap but does not stop the approach. Stone in
        // the middle stops the spell, stone off to one side only clips it.
        private static Placement Terrain(Cell cell, bool observedOnly)
        {
            if (cell == null) return Placement.Edge;
            if (observedOnly && (!cell.IsVisible || !cell.Explored)) return Placement.Unknown;
            return cell.IsSolid(observedOnly) ? Placement.Solid : Placement.Ice;
        }

        internal static Placement Approach(Cell origin, int dx, int dy, bool observedOnly)
        {
            for (int step = 1; step <= DISTANCE; step++)
            {
                var cell = origin.ParentZone.GetCell(origin.X + dx * step, origin.Y + dy * step);
                var terrain = Terrain(cell, observedOnly);
                if (terrain != Placement.Ice) return terrain;
            }
            return Placement.Ice;
        }

        // Negative offsets are to the caster's left, including diagonals.
        // Aiming sees disclosed body cells only. Casting reads live occupancy.
        internal static Placement Slot(Cell origin, int dx, int dy, int offset, bool observedOnly, out Cell cell)
        {
            cell = origin.ParentZone.GetCell(origin.X + dx * DISTANCE - dy * offset,
                origin.Y + dy * DISTANCE + dx * offset);
            var terrain = Terrain(cell, observedOnly);
            if (terrain != Placement.Ice) return terrain;
            var occupants = cell.Occupants;
            for (int i = 0; i < occupants.Count; i++)
            {
                var body = occupants[i];
                if (body != null && (!observedOnly || cell.ShowsOccupant(body)) && body.HasTag("Creature"))
                    return Placement.Gap;
            }
            return Placement.Ice;
        }

        /// <summary>Blueprint raised in each free cell. Carries a
        /// LifespanPart so it melts without anyone driving it.</summary>
        public const string IceBlueprint = "IceWall";

        /// <summary>Injected by GameBootstrap; null = graceful no-op with
        /// a diag record (the CorpsePart.Factory convention).</summary>
        public static EntityFactory Factory;

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Glacial Wall",
                Command = "CommandGlacialWall",
                Class = "Skills",
                TargetingMode = AbilityTargetingMode.DirectionLine,
                Range = DISTANCE,
                Cooldown = COOLDOWN,
            };
        }

        protected override bool ResolveSpell(SkillEventContext ctx)
        {
            if (ctx == null || ctx.Attacker == null) return false;
            var actor = ctx.Attacker;
            if (ctx.Zone == null) { EmitSkillRejectedDiag(ctx, "no_zone"); return false; }

            int dx = ctx.DirectionX, dy = ctx.DirectionY;
            if (dx == 0 && dy == 0) { EmitSkillRejectedDiag(ctx, "no_direction"); return false; }

            if (Factory == null)
            {
                // Headless contexts have no factory. Decline loudly
                // rather than throw — and say WHY, because "my wall did
                // nothing" is otherwise unanswerable.
                EmitSkillRejectedDiag(ctx, "no_factory");
                return false;
            }

            var origin = ctx.Zone.GetEntityCell(actor);
            if (origin == null) { EmitSkillRejectedDiag(ctx, "actor_not_in_zone"); return false; }

            dx = System.Math.Sign(dx); dy = System.Math.Sign(dy);
            if (Approach(origin, dx, dy, observedOnly: false) != Placement.Ice)
            {
                EmitSkillRejectedDiag(ctx, "approach_blocked");
                if (actor.HasTag("Player"))
                    MessageLog.Add("Glacial Wall needs a clear path two spaces ahead. Try another direction. No turn spent.");
                return false;
            }
            int raised = 0, skipped = 0;
            for (int offset = -WALL_LENGTH / 2; offset <= WALL_LENGTH / 2; offset++)
            {
                if (Slot(origin, dx, dy, offset, observedOnly: false, out var cell) != Placement.Ice)
                { skipped++; continue; }

                Entity ice;
                try { ice = Factory.CreateEntity(IceBlueprint); }
                catch (System.Exception) { continue; }
                if (ice == null) continue;

                if (!ctx.Zone.AddEntity(ice, cell.X, cell.Y)) continue;
                SpellFxCapture.AffectCell(ctx.Zone, cell.X, cell.Y);
                raised++;
            }

            if (raised == 0)
            {
                EmitSkillRejectedDiag(ctx, skipped > 0 ? "line_obstructed" : "no_room");
                MessageLog.Add(actor.HasTag("Player")
                    ? "No space for Glacial Wall. Try another direction. No turn spent."
                    : actor.GetDisplayName() + "'s glacial wall finds no ground to take.");
                return false;
            }

            string action = actor.HasTag("Player") ? "You raise " : actor.GetDisplayName() + " raises ";
            MessageLog.Add(action + raised + (raised == 1 ? " section of ice." : " sections of ice."));

            return true;
        }
    }
}
