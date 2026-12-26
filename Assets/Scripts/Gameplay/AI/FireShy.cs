using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Where the open flames are: a fire, anything burning, or a lit torch in somebody's hand. What would light a torch counts, so a lamp behind glass does not.</summary>
    internal static class OpenFlame
    {
        internal const int None = int.MaxValue;

        /// <summary>Squared distance to the nearest flame within <paramref name="reach"/> cells, or <see cref="None"/>. No allocation.</summary>
        internal static int Near(Zone zone, int x, int y, int reach, Entity except)
        {
            int best = None;
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int away = dx * dx + dy * dy;
                    // Light must reach the square. Check sight only after finding a flame.
                    if (away < best && Burns(zone.GetCell(x + dx, y + dy), except)
                        && AIHelpers.HasLineOfSight(zone, x, y, x + dx, y + dy)) best = away;
                }
            return best;
        }

        static bool Burns(Cell cell, Entity except)
        {
            if (cell == null) return false;
            var here = cell.Occupants;
            for (int i = 0; i < here.Count; i++)
            {
                var who = here[i];
                if (who == null || who == except) continue;
                if (IgnitionSources.Hot(who)) return true;
                var worn = who.GetPart<InventoryPart>()?.EquippedItems;
                if (worn == null || worn.Count == 0) continue;
                foreach (var held in worn) if (held.Value != null && IgnitionSources.Hot(held.Value)) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// What an animal does about an open flame (Docs/SYSTEMIC-DEPTH.md §S51). It leaves two cells between itself and any flame: it backs off when one comes closer, looks for a way round,
    /// and after a while gives up and goes. Once it is hurt, or has nowhere left to go, it stops caring. Whose animal it is, whose fire it is and what hour it is make no difference,
    /// except that an animal in somebody's company is used to theirs.
    /// </summary>
    internal static class FireShy
    {
        /// <summary>Blueprint tag on kinds that mind a flame.</summary>
        internal const string Tag = "ShunsFire";
        internal const string Habit = "flame";
        internal const int Clearance = 2, Patience = 12;
        const int SaidHurt = 1, SaidCornered = 2, SaidHeld = 4;
        internal const int KeepsQuiet = SaidHurt | SaidCornered;

        internal static bool Shuns(Entity who) => who != null && who.HasTag(Tag) && who.GetPart<BrainPart>()?.PartyLeader == null;
        internal static bool Hurt(Entity who) => who?.GetStat("Hitpoints") is Stat hp && hp.Value < hp.Max;

        /// <summary>True when a flame settled what a hunting animal does this turn.</summary>
        internal static bool TakeAction(KillGoal hunt, Zone zone)
        {
            var self = hunt.ParentBrain.ParentEntity;
            if (!Shuns(self) || zone.GetEntityCell(self) is not Cell at) return false;
            int flame = OpenFlame.Near(zone, at.X, at.Y, Clearance + 1, self);
            if (flame == OpenFlame.None) return false;
            if (Hurt(self)) return Defies(hunt, SaidHurt, "is hurt, and no longer minds the flame.", "hurt");

            int tx = hunt.LastSeenX, ty = hunt.LastSeenY, far = AIHelpers.ChebyshevDistance(at.X, at.Y, tx, ty);
            // Three cells off along either axis is nine or more; anything nearer is eight or less.
            if (flame <= 2 * Clearance * Clearance)
            {
                if (!Step(zone, self, at, tx, ty, flame, 0, hunt, out _)) return Defies(hunt, SaidCornered, "has nowhere left to go.", "cornered");
                Held(hunt, zone); return true;
            }
            if (far <= 1) return false;
            if (Step(zone, self, at, tx, ty, flame, far, hunt, out _)) return true;
            Held(hunt, zone);
            if (hunt.HeldByFire > Patience)
            {
                MessageLog.AddObserved(self, self.GetDisplayName() + " gives up and slinks away.");
                Record("FlameGaveUp", hunt, null); hunt.GiveUp("kept-off-by-fire", new SlinkOffGoal(tx, ty)); return true;
            }
            // No way in from here: pace round the edge of it without doubling straight back.
            if (Step(zone, self, at, tx, ty, flame, int.MaxValue, hunt, out var moved) && moved) { hunt.HeldFromX = at.X; hunt.HeldFromY = at.Y; }
            return true;
        }

        /// <summary>
        /// The best single step. With <paramref name="within"/> 0 it is the one that gets farthest from the flame, and it must get farther. Otherwise it is the one nearest the quarry that
        /// stays clear of every flame and lies nearer to it than <paramref name="within"/> cells.
        /// </summary>
        static bool Step(Zone zone, Entity self, Cell at, int tx, int ty, int flame, int within, KillGoal hunt, out bool moved)
        {
            int bestX = 0, bestY = 0, best = within == 0 ? flame : int.MaxValue, second = -1; moved = false; bool found = false;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = at.X + dx, y = at.Y + dy;
                    if (dx == 0 && dy == 0 || !zone.InBounds(x, y) || !zone.CanPlaceFootprint(self, x, y) || TerrainNavigationWeight.ForStep(zone, x, y, self) > 0) continue;
                    int quarry = (x - tx) * (x - tx) + (y - ty) * (y - ty);
                    if (within == 0)
                    {
                        int gap = OpenFlame.Near(zone, x, y, Clearance + 1, self);
                        if (gap <= flame || gap < best || gap == best && quarry <= second) continue;
                        best = gap; second = quarry;
                    }
                    else
                    {
                        if (quarry >= best || AIHelpers.ChebyshevDistance(x, y, tx, ty) >= within || within == int.MaxValue && hunt.HeldByFire > 1 && x == hunt.HeldFromX && y == hunt.HeldFromY
                            || OpenFlame.Near(zone, x, y, Clearance, self) != OpenFlame.None) continue;
                        best = quarry;
                    }
                    found = true; bestX = dx; bestY = dy;
                }
            if (found) moved = MovementSystem.TryMoveDetailed(self, zone, bestX, bestY).Moved;
            return found && moved;
        }

        static void Held(KillGoal hunt, Zone zone)
        {
            hunt.HeldByFire++;
            if ((hunt.SaidOfFire & SaidHeld) != 0) return;
            hunt.SaidOfFire |= SaidHeld; Record("FlameKeptOff", hunt, null);
            CreatureLessons.LearnHabit(hunt.ParentBrain.ParentEntity, zone, Habit)?.Tell();
        }

        /// <summary>The flame would have kept it off, and does not. Said once a hunt, because it looks like the rule failing.</summary>
        static bool Defies(KillGoal hunt, int said, string words, string reason)
        {
            if ((hunt.SaidOfFire & said) != 0) return false;
            hunt.SaidOfFire |= said; Record("FlameDefied", hunt, reason);
            MessageLog.AddObserved(hunt.ParentBrain.ParentEntity, hunt.ParentBrain.ParentEntity.GetDisplayName() + " " + words); return false;
        }

        static void Record(string kind, KillGoal hunt, string reason)
        { if (Diag.IsChannelEnabled("ai")) Diag.Record("ai", kind, hunt.ParentBrain.ParentEntity, hunt.Target, new { reason, held = hunt.HeldByFire }); }

        /// <summary>May an animal with nothing on its mind wander there? Not up to a flame, but always away from one.</summary>
        internal static bool MayWander(Entity self, Zone zone, Cell from, int x, int y)
        {
            int there = OpenFlame.Near(zone, x, y, Clearance, self);
            return there == OpenFlame.None || there > OpenFlame.Near(zone, from.X, from.Y, Clearance, self);
        }

        /// <summary>For Look, while a flame is what holds it. Read-only.</summary>
        internal static string Describe(Entity who, Zone zone)
            => Shuns(who) && !Hurt(who) && who.GetPart<BrainPart>()?.FindGoal<KillGoal>() is KillGoal { HeldByFire: > 0, Abandoned: false } && zone.GetEntityCell(who) is Cell at
                && OpenFlame.Near(zone, at.X, at.Y, Clearance + 1, who) != OpenFlame.None ? "Keeping clear of the flame." : null;
    }
}
