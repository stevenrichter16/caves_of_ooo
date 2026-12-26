using System.Collections.Generic;
using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Hydromancy active: a heavy sphere of water lobbed down a line,
    /// bursting on the first body it reaches and soaking everything
    /// around the impact.
    ///
    /// <para>SPELLCRAFT SM5 (Docs/SPELLCRAFT-STATUS-SYNERGY.md §6.3) —
    /// the reach variant. <see cref="Hydromancy_JetBlast"/> soaks what is
    /// already on top of you; Drench Lob primes a clump BEFORE it
    /// closes, which is the difference between setting up a combo and
    /// reacting to one.</para>
    ///
    /// <para><b>No damage, no push.</b> Deliberate: it is pure setup, and
    /// the trade for its reach. Shoving here would scatter the very
    /// cluster it just soaked.</para>
    ///
    /// <para><b>SCOPE DIVERGENCE.</b> The plan called this "lobbed,
    /// radius 2 at range 6" with a freely chosen impact point. The
    /// targeting system has three modes — AdjacentCell, DirectionLine,
    /// SelfCentered (AbilityTargetingMode.cs:8-10) — and none of them
    /// lets a player pick an arbitrary cell at range. Rather than grow
    /// the input/UI layer inside a content milestone, the lob flies
    /// along an aimed line and bursts where it stops: on the first
    /// creature it meets, or at maximum range. Same radius, same reach,
    /// aimed the way every other ranged power in the game is aimed.</para>
    /// </summary>
    public class Hydromancy_DrenchLob : SpellSkillPart
    {
        public override string Name => nameof(Hydromancy_DrenchLob);

        public const int COOLDOWN = 30;
        public const int LOB_RANGE = 6;
        public const int LOB_RADIUS = 2;
        public const int SOIL_ROUNDS = CropWateringService.SplashRounds;

        /// <summary>Lighter than a point-blank jet: it is spread over an
        /// area and delivered at range.</summary>
        public const float LOB_MOISTURE = 0.6f;

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Drench Lob",
                Command = "CommandDrenchLob",
                Class = "Skills",
                TargetingMode = AbilityTargetingMode.DirectionLine,
                Range = LOB_RANGE,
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

            var actorPos = ctx.Zone.GetEntityPosition(actor);
            if (actorPos.x < 0) { EmitSkillRejectedDiag(ctx, "actor_not_in_zone"); return false; }

            // Fly until we hit a body or run out of range. Unlike a line
            // power we want the IMPACT CELL, not the creature list, so
            // the walk is here rather than in SkillLine.
            int impactX = actorPos.x, impactY = actorPos.y;
            bool foundBody = false;
            bool visibleFlight = actor.HasTag("Player");
            int distance = 0;
            for (int step = 0; step < LOB_RANGE; step++)
            {
                int nx = impactX + dx, ny = impactY + dy;
                if (!ctx.Zone.InBounds(nx, ny)) break;
                var cell = ctx.Zone.GetCell(nx, ny);
                if (cell == null) break;
                if (cell.IsSolid())
                {
                    visibleFlight &= cell.IsSolid(visibleOnly: true);
                    break; // splashes against the wall, short
                }

                impactX = nx; impactY = ny;
                distance++;
                visibleFlight &= cell.IsVisible && cell.Explored;
                SpellFxCapture.PathCell(ctx.Zone, nx, ny);

                bool creatureHere = false;
                for (int i = 0; i < cell.Occupants.Count; i++)
                {
                    var e = cell.Occupants[i];
                    if (e == null || e == actor) continue;
                    if (!e.HasTag("Creature")) continue;
                    visibleFlight &= cell.ShowsOccupant(e);
                    creatureHere = true;
                    break;
                }
                if (creatureHere) { foundBody = true; break; }
            }

            if (impactX == actorPos.x && impactY == actorPos.y)
            {
                // Never left the caster's cell — walled in immediately.
                EmitSkillRejectedDiag(ctx, "line_blocked");
                MessageLog.Add(actor.GetDisplayName() + "'s lob has nowhere to fly.");
                return false;
            }

            var splash = new List<Cell>();
            var caught = SpellTargeting.GetCreaturesInRadius(
                ctx.Zone, impactX, impactY, LOB_RADIUS, exclude: actor, affectedCells: splash);
            int watered = CropWateringService.Splash(ctx.Zone, splash, SOIL_ROUNDS, caught.Count > 0);
            string where = visibleFlight ? $" {distance} cell{(distance == 1 ? "" : "s")} away" : "";
            string burst = actor.GetDisplayName() + "'s drench lob bursts" + where;
            if (caught.Count == 0 && watered == 0)
            {
                EmitSkillRejectedDiag(ctx, foundBody ? "no_target" : "burst_on_empty_ground");
                MessageLog.Add(burst + " without effect.");
                return false;
            }

            float moisture = HydromancySkill.ApplyMoistureBonus(actor, LOB_MOISTURE);
            int visibleHits = 0;
            foreach (var target in caught)
            {
                if (ctx.Zone.GetEntityCell(target) == null) continue;
                if (CombatHistory.Seen(target)) visibleHits++;
                CombatHistory.SpellTarget(actor, target);
                target.ApplyEffect(new WetEffect(moisture), actor, ctx.Zone);
            }

            if (visibleHits > 0)
                burst += ", splashing " + visibleHits + " target" + (visibleHits == 1 ? "" : "s");
            if (watered > 0)
                burst += ". Soil darkens around " + watered + " crop" + (watered == 1 ? "" : "s");
            MessageLog.Add(burst + ".");
            return true;
        }
    }
}
