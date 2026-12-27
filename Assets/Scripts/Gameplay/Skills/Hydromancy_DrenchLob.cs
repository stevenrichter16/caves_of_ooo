using System;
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
    /// The directional shortcut flies to range six. The optional cursor
    /// selects a nearer point. Both flights stop at bodies and short of
    /// walls. Only the impact receives a film, never the flight path.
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

        public const int FilmTurns = 3;

        // Both casts and previews use the same grid line. Round half steps
        // away from the origin, independently of the octant. The visible
        // prefix may be drawn even when the impact is unknown.
        internal readonly struct Flight
        {
            readonly Cell source;
            readonly int x, y, length;
            internal readonly int Steps;
            internal readonly Cell Impact;
            internal readonly bool Known;

            internal Flight(Cell source, int x, int y, int length, int steps, Cell impact, bool known)
            {
                this.source = source;
                this.x = x;
                this.y = y;
                this.length = length;
                Steps = steps;
                Impact = impact;
                Known = known;
            }

            static int Offset(int delta, int step, int length)
                => Math.Sign(delta) * ((Math.Abs(delta) * step + length / 2) / length);

            internal Point At(int step) => new Point(
                source.X + Offset(x, step, length), source.Y + Offset(y, step, length));
        }

        internal static Flight Preview(Zone zone, Entity actor, Cell selection, int dx = 0, int dy = 0)
            => Trace(zone, actor, selection, dx, dy, preview: true);

        static Flight Trace(Zone zone, Entity actor, Cell selection, int dx, int dy, bool preview)
        {
            var source = actor == null ? null : zone?.GetEntityCell(actor);
            if (source == null || source.Level != WalkLevel.Ground) return default;
            if (selection != null)
            {
                if (selection != zone.GetCell(selection.X, selection.Y)) return default;
                dx = selection.X - source.X;
                dy = selection.Y - source.Y;
            }
            else
            {
                if (dx < -1 || dx > 1 || dy < -1 || dy > 1) return default;
                dx *= LOB_RANGE;
                dy *= LOB_RANGE;
            }
            int length = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (length == 0 || length > LOB_RANGE) return default;

            int steps = 0;
            Cell impact = null;
            bool known = true;
            var ray = new Flight(source, dx, dy, length, 0, null, false);
            for (int step = 1; step <= length; step++)
            {
                var p = ray.At(step);
                if (!zone.InBounds(p.X, p.Y)) break;
                var cell = zone.GetCell(p.X, p.Y);
                known &= cell.IsVisible && cell.Explored;
                if (preview && !known) { impact = null; break; }
                if (cell.IsSolid(visibleOnly: preview))
                {
                    known &= cell.IsSolid(visibleOnly: true);
                    break;
                }
                impact = cell;
                steps = step;
                bool intercepted = false;
                foreach (var occupant in cell.Occupants)
                {
                    if (occupant == null || occupant == actor || preview && !cell.ShowsOccupant(occupant)) continue;
                    if (!occupant.HasTag("Creature")) continue;
                    known &= cell.ShowsOccupant(occupant);
                    intercepted = true;
                    break;
                }
                if (intercepted) break;
            }
            return new Flight(source, dx, dy, length, steps, impact, known);
        }

        protected override bool ResolveSpell(SkillEventContext ctx)
        {
            if (ctx?.Attacker == null) return false;
            var actor = ctx.Attacker;
            var zone = ctx.Zone;
            if (zone == null) { EmitSkillRejectedDiag(ctx, "no_zone"); return false; }
            if (zone.GetEntityCell(actor) == null) { EmitSkillRejectedDiag(ctx, "actor_not_in_zone"); return false; }

            // NPC tactics populate TargetCell even for ordinary directional powers.
            var aim = actor.HasTag("Player") ? ctx.TargetCell : null;
            int dx = ctx.DirectionX, dy = ctx.DirectionY;
            if (aim == null && (dx == 0 && dy == 0 || dx < -1 || dx > 1 || dy < -1 || dy > 1))
            {
                EmitSkillRejectedDiag(ctx, "no_direction");
                return false;
            }
            if (aim != null && Preview(zone, actor, aim).Impact == null)
            {
                EmitSkillRejectedDiag(ctx, "no_visible_landing");
                MessageLog.Add("Choose a visible landing within six cells.");
                return false;
            }
            var flight = Trace(zone, actor, aim, dx, dy, preview: false);
            var impact = flight.Impact;
            if (actor.HasTag("Player"))
                SpellFxCapture.LimitToObservation(zone, flight.Known);
            if (impact == null)
            {
                // A hidden obstruction immediately beside the caster must
                // not turn the ability into a free probe of the next tile.
                if (actor.HasTag("Player") && !flight.Known)
                {
                    MessageLog.Add(actor.GetDisplayName() + "'s drench lob bursts.");
                    return true;
                }
                EmitSkillRejectedDiag(ctx, "line_blocked");
                MessageLog.Add(actor.GetDisplayName() + "'s lob has nowhere to fly.");
                return false;
            }
            for (int step = 1; step <= flight.Steps; step++)
            {
                var p = flight.At(step);
                SpellFxCapture.PathCell(zone, p.X, p.Y);
            }

            var splash = new List<Cell>();
            var caught = SpellTargeting.GetCreaturesInRadius(zone, impact.X, impact.Y, LOB_RADIUS,
                exclude: actor, affectedCells: splash);
            int watered = CropWateringService.Splash(zone, splash, SOIL_ROUNDS, committed: true);
            CropWateringService.ReportSplash(watered);

            float moisture = HydromancySkill.ApplyMoistureBonus(actor, LOB_MOISTURE);
            int visibleHits = 0;
            foreach (var target in caught)
            {
                if (zone.GetEntityCell(target) == null) continue;
                if (CombatHistory.Seen(target)) visibleHits++;
                CombatHistory.SpellTarget(actor, target);
                target.ApplyEffect(new WetEffect(moisture), actor, zone);
            }

            // This is one short-lived surface layer, not a refillable pool.
            // Like Jet Blast, use the regular hearth and tile reaction paths.
            // An unwitnessed hit cannot supply a map coordinate to the
            // combat log via a ground-reaction link.
            using (flight.Known ? null : MessageLog.WithoutObserver())
                ZoneTileStateSystem.WriteCoating(zone, impact.X, impact.Y, "water", FilmTurns, actor, Name);
            FireDouse.Spray(actor, zone, impact);
            ZoneTileStateSystem.ResolveAfterAbility(zone, actor);

            bool observed = flight.Known && actor.HasTag("Player") && impact.IsVisible && impact.Explored;
            string where = observed ? $" {flight.Steps} cell{(flight.Steps == 1 ? "" : "s")} away" : "";
            string burst = actor.GetDisplayName() + "'s drench lob bursts" + where;
            if (visibleHits > 0)
                burst += ", splashing " + visibleHits + " target" + (visibleHits == 1 ? "" : "s");
            if (observed)
            {
                bool wet = zone.TileState.HasCoating(impact.X, impact.Y, "water");
                CombatHistory.Add(CombatChange.Ground, (wet ? "Water" : "Burst") + where, "Impact");
                if (wet) burst += ". Water coats the impact tile";
            }
            if (watered > 0)
                burst += ". Soil darkens around " + watered + " crop" + (watered == 1 ? "" : "s");
            MessageLog.Add(burst + ".");
            return true;
        }
    }
}
