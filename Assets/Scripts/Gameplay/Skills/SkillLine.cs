using System.Collections.Generic;
using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>Only spells that act on the entire elemental contact list.
    /// A direction key alone does not tell us whether a spell stops, chains,
    /// paints the ground or hits every intervening body.</summary>
    public interface IWholeLineSpell
    {
        WholeLineAim LineAim { get; }
    }

    public enum LineRequirement { Contact, OpenGround, ContactOrGround }

    public readonly struct WholeLineAim
    {
        public readonly string Hint;
        public readonly LineRequirement Requirement;
        public readonly bool Pulls;

        public WholeLineAim(string hint, LineRequirement requirement = LineRequirement.Contact,
            bool pulls = false)
        {
            Hint = hint;
            Requirement = requirement;
            Pulls = pulls;
        }
    }

    /// <summary>
    /// Shared line-walk for the actives that hit everything in a
    /// direction rather than chaining through conductors.
    ///
    /// <para>Named for the shape, not a tree: it started inside
    /// Galvanism but SM4's <see cref="Pyromancy_EmberSpit"/> needs the
    /// identical walk, and a tree-specific name would have every future
    /// caller look like it was borrowing someone else's code.</para>
    ///
    /// <para>SPELLCRAFT SM3. <see cref="Galvanism_GroundSurge"/> and
    /// <see cref="Galvanism_RailSpike"/> need the identical walk —
    /// stop at stone, collect every creature, skip the caster — and
    /// differ only in what they then DO with the list. Two copies of a
    /// walk is how the two powers would drift apart the first time
    /// either is tuned.</para>
    ///
    /// <para><b>Why collect-then-act.</b> Both callers mutate their
    /// targets (shove, kill). Acting during the walk would let a shoved
    /// target land in a cell the walk has not reached yet and be hit
    /// twice from a single cast. Returning a snapshot makes that class
    /// of bug unrepresentable in the callers.</para>
    ///
    /// <para><b>Not</b> shared with <see cref="Galvanism_Overload"/>,
    /// which walks the same geometry but with different stopping rules:
    /// its chain breaks on the first non-conductor and continues through
    /// empty cells. Merging the two would mean a walk with a behaviour
    /// flag, which is harder to read than two honest walks.</para>
    /// </summary>
    /// <remarks>
    /// Public rather than internal so the walk can be tested directly:
    /// the project has no <c>InternalsVisibleTo</c>, and the stop-order
    /// rule below (collect the cell, THEN check solidity) is exactly the
    /// kind of thing that regresses invisibly through a caller.
    /// </remarks>
    public static class SkillLine
    {
        /// <summary>Only open ground before the first solid cell. In
        /// contrast, Collect can hit a target on the solid boundary.</summary>
        public static List<Point> CollectCells(
            Zone zone, Entity actor, int startX, int startY,
            int dx, int dy, int range)
        {
            var cells = new List<Point>();
            // These callers write the ground-only elemental tile state.
            if (zone?.LevelOf(actor) == WalkLevel.Upper) return cells;
            if (zone == null || range <= 0 || (dx == 0 && dy == 0)) return cells;

            int x = startX, y = startY;
            for (int step = 0; step < range; step++)
            {
                x += dx; y += dy;
                if (!zone.InBounds(x, y)) break;
                var cell = zone.GetCell(x, y);
                if (cell == null) break;
                if (cell.IsSolid()) break;
                cells.Add(new Point(x, y));
                SpellFxCapture.PathCell(zone, x, y);
            }
            return cells;
        }

        public static List<Entity> Collect(
            Zone zone, Entity actor, int startX, int startY,
            int dx, int dy, int range)
        {
            bool ignored;
            return Collect(zone, actor, startX, startY, dx, dy, range, out ignored);
        }

        /// <summary>
        /// As <see cref="Collect(Zone, Entity, int, int, int, int, int)"/>,
        /// but also reports whether the walk was cut short by stone.
        /// Callers use it to tell "nothing was there" from "a wall was in
        /// the way" in their reject diag — two very different answers to
        /// a player asking why a cast did nothing.
        /// </summary>
        public static List<Entity> Collect(
            Zone zone, Entity actor, int startX, int startY,
            int dx, int dy, int range, out bool blockedByWall, List<Point> visitedCells = null, bool aimAtCoals = false)
        {
            var found = new List<Entity>();
            Trace(zone, actor, startX, startY, dx, dy, range, found, visitedCells,
                out blockedByWall, out _, aimAtCoals: aimAtCoals);
            return found;
        }

        /// <summary>
        /// Only what the caster can see. Invisible contacts neither appear nor
        /// change the forecast. Do not record paths, roll, or touch effects.
        /// </summary>
        public static Entity FirstVisibleContact(Cell origin, Entity actor, int dx, int dy, int range,
            out int distance, out bool blocked, bool aimAtCoals = false)
        {
            return Trace(origin.ParentZone, actor, origin.X, origin.Y, dx, dy, range,
                null, null, out blocked, out distance, aimAtCoals: aimAtCoals);
        }

        // Caller reuses one buffer across the compass. Duplicates are per ray,
        // not per frame. One large body may be in two different directions.
        public static void VisibleContacts(Cell origin, Entity actor, int dx, int dy, int range,
            List<(Entity Target, int Distance)> contacts, out int distance, out bool blocked)
        {
            contacts.Clear();
            Trace(origin.ParentZone, actor, origin.X, origin.Y, dx, dy, range,
                null, null, out blocked, out distance, contacts);
        }

        private static Entity Trace(Zone zone, Entity actor, int x, int y, int dx, int dy, int range,
            List<Entity> found, List<Point> visitedCells, out bool blockedByWall, out int distance,
            List<(Entity Target, int Distance)> visible = null, bool aimAtCoals = false)
        {
            blockedByWall = false;
            distance = 0;
            if (zone == null || range <= 0 || (dx == 0 && dy == 0)) return null;

            bool preview = found == null;
            var seen = preview ? null : new HashSet<Entity>();
            for (int step = 1; step <= range; step++)
            {
                x += dx; y += dy;
                if (!zone.InBounds(x, y)) break;
                var cell = zone.GetCell(x, y, zone.LevelOf(actor));
                if (cell == null || (preview && (!cell.Explored || !cell.IsVisible))) break;

                distance = step;
                if (!preview)
                {
                    visitedCells?.Add(new Point(x, y));
                    SpellFxCapture.PathCell(zone, x, y);
                }

                // Nearest cell first, creatures before scenery WITHIN it.
                var occupants = cell.Occupants;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < occupants.Count; i++)
                    {
                        var e = occupants[i];
                        if (e == null || (preview && !cell.ShowsOccupant(e))) continue;
                        bool matches = pass == 0 ? AbilityTargeting.IsCreatureTarget(e, actor)
                            : !e.HasTag("Creature") && AbilityTargeting.IsElementalTarget(e, actor);
                        if (!matches) continue;
                        if (aimAtCoals && pass == 1 && Pyromancy_Kindle.UnderHearth(e, actor, cell, preview)) continue;
                        if (!preview)
                        {
                            if (seen.Add(e)) found.Add(e);
                            continue;
                        }
                        if (visible == null) return e;
                        // Short rays (3 to 6 squares). Avoid a new set for each
                        // empty line every frame while choosing a direction.
                        int index = 0;
                        while (index < visible.Count && visible[index].Target != e) index++;
                        if (index == visible.Count) visible.Add((e, step));
                    }
                }

                // An eligible tree is hit before it stops the line.
                if (cell.IsSolid(visibleOnly: preview)) { blockedByWall = true; break; }
            }
            return null;
        }
    }
}
