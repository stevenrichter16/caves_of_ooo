using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Qud parity — pressing <c>&gt;</c> or <c>&lt;</c> when you are not
    /// standing on the staircase walks you to it. Qud's CmdMoveD does
    /// not scold you for being in the wrong cell; it travels, and it
    /// stops when something is worth stopping for.
    ///
    /// <para>This is the pure half — which staircase, what path, and
    /// when to stop — so all three are testable without an input loop.
    /// InputHandler owns the per-turn stepping.</para>
    /// </summary>
    public static class StairTravel
    {
        internal const string DangerMessage = "The way to the stairs crosses a visible hazard. Choose your next step.";

        /// <summary>Nearest staircase reachable without crossing a visible step hazard.</summary>
        public static (int x, int y)? FindTarget(Zone zone, Entity actor, bool goingDown)
            => Plan(zone, actor, goingDown, true, out _, out _);

        internal static (int x, int y)? Plan(Zone zone, Entity actor, bool goingDown,
            bool ignoreCreatures, out List<(int dx, int dy)> steps, out bool blockedByDanger)
        {
            steps = null;
            blockedByDanger = false;
            if (zone == null || actor == null) return null;
            var from = zone.GetEntityPosition(actor);
            if (from.x < 0) return null;

            (int x, int y)? best = null;
            int bestDist = int.MaxValue;
            foreach (var e in zone.GetAllEntities())
            {
                bool match = goingDown
                    ? e.GetPart<StairsDownPart>() != null
                    : e.GetPart<StairsUpPart>() != null;
                if (!match) continue;
                var p = zone.GetEntityPosition(e);
                if (p.x < 0) continue;

                int dist = System.Math.Max(System.Math.Abs(p.x - from.x),
                                           System.Math.Abs(p.y - from.y));
                if (dist >= bestDist) continue;
                var path = PathTo(zone, actor, p.x, p.y, ignoreCreatures);
                if (path == null)
                {
                    // Distinguish an unsafe route from missing or unreachable stairs.
                    // Only the latter may fall through to world-map travel.
                    if (!best.HasValue && !blockedByDanger)
                        blockedByDanger = FindPath.Search(zone, from.x, from.y, p.x, p.y,
                            ignoreCreatures: ignoreCreatures, actor: actor).Usable;
                    continue;
                }
                blockedByDanger = false;
                steps = path;
                bestDist = dist;
                best = (p.x, p.y);
            }
            return best;
        }

        /// <summary>The steps from the actor to a cell, or null when no
        /// route exists. Creatures are ignored for planning (they move);
        /// the per-step walk re-checks and gives up if it is blocked.</summary>
        public static List<(int dx, int dy)> PathTo(Zone zone, Entity actor, int x, int y)
            => PathTo(zone, actor, x, y, ignoreCreatures: true);

        /// <summary>Close-out hypothesis H11 — planning ignores
        /// creatures because they normally move, but W5.5 introduced
        /// creatures that NEVER do (the encased elders are held in the
        /// wall). A plan straight through one dead-ends: the blocked
        /// step cancelled the whole walk at the elder's feet. The
        /// walker re-plans around what is actually standing there
        /// (<c>ignoreCreatures: false</c>) before giving up.</summary>
        public static List<(int dx, int dy)> PathTo(Zone zone, Entity actor,
            int x, int y, bool ignoreCreatures)
        {
            if (zone == null || actor == null) return null;
            var from = zone.GetEntityPosition(actor);
            if (from.x < 0) return null;
            var path = FindPath.Search(zone, from.x, from.y, x, y,
                ignoreCreatures: ignoreCreatures, actor: actor,
                canEnterCell: cell => !HasVisibleStepRisk(zone,actor,cell.X,cell.Y,cell.Level));
            if (!path.Usable) return null;
            return path.Steps;
        }

        internal static bool HasVisibleStepRisk(Zone zone, Entity actor, int x, int y)
        {
            var from=zone.GetEntityCell(actor);
            var to=zone.StepDestination(from,x,y);
            return to==null || HasVisibleStepRisk(zone,actor,x,y,to.Level);
        }

        private static bool HasVisibleStepRisk(Zone zone,Entity actor,int x,int y,WalkLevel level)
        {
            foreach (var cell in zone.GetOccupiedCells(actor,x,y,level))
            {
                if (cell == null || !cell.IsVisible || !cell.Explored) continue;
                foreach (var owner in cell.Occupants)
                    if (TriggerOnStepPart.PosesRisk(owner, actor, cell, avoidUnknown: false)) return true;
            }
            return false;
        }

        /// <summary>Stop walking. Travel that continues while something
        /// hostile closes on you is how a player loses a character to a
        /// convenience feature — so any hostile in the zone ends it.</summary>
        /// <summary>How near a hostile has to be to stop you. Cold-eye
        /// 🟡: this used to be the whole zone, which meant travel
        /// refused to start in essentially every underground zone —
        /// the population builder seeds marlbacks in the strips a
        /// village or vault does not claim, and one of them asleep in a
        /// far corner cancelled the feature outright. Something you
        /// cannot see is not a reason to stop walking.
        ///
        /// <para>Verify-pass correction: 9 sat one cell UNDER the AI's
        /// own SightRadius (BrainPart.cs:32 — 10), so a hostile at
        /// exactly its sight range could see you while the walk
        /// insisted it could not. The gate must be at least as wide as
        /// the eyes it is modelling.</para></summary>
        public const int NoticeRadius = 10;

        public static bool ShouldInterrupt(Zone zone, Entity actor)
        {
            if (zone == null || actor == null) return true;
            var me = zone.GetEntityPosition(actor);
            if (me.x < 0) return true;
            foreach (var e in zone.GetAllEntities())
            {
                if (e == actor || !e.Tags.ContainsKey("Creature")) continue;
                if (e.GetStatValue("Hitpoints", 0) <= 0) continue;
                var p = zone.GetEntityPosition(e);
                if (p.x < 0) continue;
                int dist = System.Math.Max(System.Math.Abs(p.x - me.x),
                                           System.Math.Abs(p.y - me.y));
                // Close-out 🔵 — SightRadius is blueprint-settable, and
                // a const compared against a default reintroduces the
                // one-cell-blind bug for the first far-sighted creature
                // authored. The gate is as wide as THIS hostile's eyes.
                int notice = NoticeRadius;
                var brain = e.GetPart<BrainPart>();
                if (brain != null && brain.SightRadius > notice)
                    notice = brain.SightRadius;
                if (dist > notice && !(SeenByLight.Shows(e, actor, zone, dist, notice) && AIHelpers.HasLineOfSight(zone, p.x, p.y, me.x, me.y))) continue;
                // Close-out hypothesis H2 — a PASSIVE creature never
                // initiates (BrainPart.cs:47: canInitiate = !Passive ||
                // personally hostile), so a fleeing gin frog must not
                // veto travel across its own floor. It still vetoes
                // once it is personally in a fight with you.
                if (brain != null && brain.Passive
                    && !brain.PersonalEnemies.Contains(actor)) continue;
                if (FactionManager.IsHostile(e, actor)) return true;
            }
            return false;
        }
    }
}
