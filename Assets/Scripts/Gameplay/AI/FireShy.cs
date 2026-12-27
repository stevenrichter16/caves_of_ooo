using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Where the open flames are: a fire, anything burning, or a lit torch in somebody's hand. What would light a torch counts, so a lamp behind glass does not.</summary>
    internal static class OpenFlame
    {
        internal const int None = int.MaxValue;

        /// <summary>Squared distance to the nearest flame within <paramref name="reach"/> cells, or <see cref="None"/>. No allocation.</summary>
        internal static int Near(Zone zone, int x, int y, int reach, Entity except)
            => Near(zone, x, y, reach, except, out _);

        /// <summary>For a held torch the visible owner is the bearer. Never substitute a different, more visible fire.</summary>
        internal static int Near(Zone zone, int x, int y, int reach, Entity except, out Entity owner)
        {
            owner = null;
            int best = None;
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int away = dx * dx + dy * dy;
                    // Light must reach the square. Check sight only after finding a flame.
                    if (away < best && BurningOwner(zone.GetCell(x + dx, y + dy), except) is Entity fire
                        && AIHelpers.HasLineOfSight(zone, x, y, x + dx, y + dy))
                    { best = away; owner = fire; }
                }
            return best;
        }

        static Entity BurningOwner(Cell cell, Entity except)
        {
            if (cell == null) return null;
            var here = cell.Occupants;
            for (int i = 0; i < here.Count; i++)
            {
                var who = here[i];
                if (who == null || who == except) continue;
                if (IgnitionSources.Hot(who)) return who;
                var worn = who.GetPart<InventoryPart>()?.EquippedItems;
                if (worn == null || worn.Count == 0) continue;
                foreach (var held in worn) if (held.Value != null && IgnitionSources.Hot(held.Value)) return who;
            }
            return null;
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
            int flame = OpenFlame.Near(zone, at.X, at.Y, Clearance + 1, self, out var fire);
            if (flame == OpenFlame.None) return false;
            if (Hurt(self)) return Defies(hunt, zone, fire, SaidHurt, "is hurt, and no longer minds the flame.", "hurt");

            int tx = hunt.LastSeenX, ty = hunt.LastSeenY, far = AIHelpers.ChebyshevDistance(at.X, at.Y, tx, ty);
            // Three cells off along either axis is nine or more; anything nearer is eight or less.
            if (flame <= 2 * Clearance * Clearance)
            {
                if (!Step(zone, self, at, tx, ty, flame, 0, hunt, out _)) return Defies(hunt, zone, fire, SaidCornered, "has nowhere left to go.", "cornered");
                hunt.HeldByFire++;
                Held(hunt, zone, at, fire, "Backs off"); return true;
            }
            if (far <= 1) return false;
            if (Step(zone, self, at, tx, ty, flame, far, hunt, out var blockedBy)) return true;
            if (++hunt.HeldByFire > Patience)
            {
                MessageLog.AddObserved(self, self.GetDisplayName() + " gives up and slinks away.");
                Record("FlameGaveUp", hunt, null); hunt.GiveUp("kept-off-by-fire", new SlinkOffGoal(tx, ty)); return true;
            }
            // No way in from here: pace round the edge of it without doubling straight back.
            if (Step(zone, self, at, tx, ty, flame, int.MaxValue, hunt, out _)) { hunt.HeldFromX = at.X; hunt.HeldFromY = at.Y; }
            Held(hunt, zone, at, blockedBy, "Hangs back");
            return true;
        }

        /// <summary>
        /// The best single step. With <paramref name="within"/> 0 it is the one that gets farthest from the flame, and it must get farther. Otherwise it is the one nearest the quarry that
        /// stays clear of every flame and lies nearer to it than <paramref name="within"/> cells.
        /// </summary>
        static bool Step(Zone zone, Entity self, Cell at, int tx, int ty, int flame, int within, KillGoal hunt, out Entity blockedBy)
        {
            int bestX = 0, bestY = 0, best = within == 0 ? flame : int.MaxValue, second = -1; blockedBy = null; bool found = false;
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
                        if (quarry >= best || AIHelpers.ChebyshevDistance(x, y, tx, ty) >= within
                            || within == int.MaxValue && hunt.HeldByFire > 1 && x == hunt.HeldFromX && y == hunt.HeldFromY) continue;
                        if (OpenFlame.Near(zone, x, y, Clearance, self, out var fire) != OpenFlame.None)
                        { blockedBy ??= fire; continue; }
                        best = quarry;
                    }
                    found = true; bestX = dx; bestY = dy;
                }
            return found && MovementSystem.TryMoveDetailed(self, zone, bestX, bestY).Moved;
        }

        // The animal saw the fire from its actual position. The player saw the cause and both ends of the move.
        static bool Witnessed(Zone zone, Entity self, Cell from, Entity fire)
            => fire != null && AsciiFxBus.IsReadoutOriginVisible(zone, from) && CombatIntentReadout.IsVisibleActor(self, zone)
                && MessageLog.CanObserve(self) && MessageLog.CanObserve(fire) && AsciiFxBus.CanShowEventText(zone, fire)
                && zone.GetEntityCell(fire) is Cell source && AIHelpers.HasLineOfSight(zone, from.X, from.Y, source.X, source.Y);

        static void Held(KillGoal hunt, Zone zone, Cell at, Entity fire, string cue)
        {
            if (hunt.HeldByFire == 1) Record("FlameKeptOff", hunt, null);
            var self = hunt.ParentBrain.ParentEntity;
            if ((hunt.SaidOfFire & SaidHeld) != 0 || !Witnessed(zone, self, at, fire)) return;
            hunt.SaidOfFire |= SaidHeld;
            var lesson = CreatureLessons.LearnHabit(self, zone, Habit);
            // Territorial creatures borrow a fresh hunt every step. Give them only the discovery cue.
            if (lesson != null || (hunt.SaidOfFire & KeepsQuiet) != KeepsQuiet)
                AsciiFxBus.EmitEventText(zone, self, cue, "&Y");
            lesson?.Tell();
        }

        /// <summary>The flame would have kept it off, and does not. Said once a hunt, because it looks like the rule failing.</summary>
        static bool Defies(KillGoal hunt, Zone zone, Entity fire, int said, string words, string reason)
        {
            if ((hunt.SaidOfFire & said) != 0) return false;
            hunt.SaidOfFire |= said; Record("FlameDefied", hunt, reason);
            var self = hunt.ParentBrain.ParentEntity;
            if (Witnessed(zone, self, zone.GetEntityCell(self), fire)) MessageLog.AddObserved(self, self.GetDisplayName() + " " + words);
            return false;
        }

        static void Record(string kind, KillGoal hunt, string reason)
        { if (Diag.IsChannelEnabled("ai")) Diag.Record("ai", kind, hunt.ParentBrain.ParentEntity, hunt.Target, new { reason, held = hunt.HeldByFire }); }

        /// <summary>May an animal with nothing on its mind wander there? Not up to a flame, but always away from one.</summary>
        internal static bool MayWander(Entity self, Zone zone, Cell from, int x, int y, out Entity fire)
        {
            int there = OpenFlame.Near(zone, x, y, Clearance, self, out fire);
            return there == OpenFlame.None || there > OpenFlame.Near(zone, from.X, from.Y, Clearance, self);
        }

        /// <summary>One first sighting per kind. A discarded plan without a real change of course teaches nothing.</summary>
        internal static void Veered(Entity self, Zone zone, Cell from, Entity fire)
        {
            if (Hurt(self) || !Shuns(self) || !Witnessed(zone, self, from, fire)
                || CreatureLessons.LearnHabit(self, zone, Habit) is not CreatureLesson lesson) return;
            AsciiFxBus.EmitEventText(zone, self, "Veers off", "&Y");
            lesson.Tell();
        }

        /// <summary>For Look, while a flame is what holds it. Read-only.</summary>
        internal static string Describe(Entity who, Zone zone)
            => Shuns(who) && !Hurt(who) && who.GetPart<BrainPart>()?.FindGoal<KillGoal>() is KillGoal { HeldByFire: > 0, Abandoned: false } && zone.GetEntityCell(who) is Cell at
                && OpenFlame.Near(zone, at.X, at.Y, Clearance + 1, who, out var fire) != OpenFlame.None
                && Witnessed(zone, who, at, fire) ? "Keeping clear of the flame." : null;
    }
}
