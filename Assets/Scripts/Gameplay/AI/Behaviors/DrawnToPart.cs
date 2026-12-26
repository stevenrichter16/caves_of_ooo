using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Leaves off hunting for something lying on the ground (Docs/SYSTEMIC-DEPTH.md §S52). An eater goes and eats it, one piece, and wanders off; it does the same with nobody about. A thief
    /// picks it up and is gone. Neither comes for what lies at its quarry's feet, and once hurt neither has a thought for it.
    /// </summary>
    public sealed class DrawnToPart : HabitPart
    {
        public override string Name => "DrawnTo";

        /// <summary>Tags on what it wants, any one of them, with ';' between. Empty for anything worth at least <see cref="Worth"/> drams.</summary>
        public string What = "";
        public string Lesson = "";
        public int Worth, Notices = 6, Mouthfuls = 3;
        /// <summary>Carries it off instead of eating it there.</summary>
        public bool Takes;

        public int Bites;
        /// <summary>What it has made of the things lying about since this hunt began: turned aside, refused them, or tried and failed.</summary>
        public bool Turned, Refused, Thwarted;

        string[] wanted;
        internal override string Habit => Lesson;
        internal override void HuntBegan() => Turned = Refused = Thwarted = false;

        protected override bool Act(KillGoal hunt, Entity quarry, Zone zone, Cell at, Random rng, int gap)
        {
            if (Hurt) Bites = 0;
            if (Thwarted || gap <= 1 || Nearest(zone, at, hunt) is not Entity bait) return false;
            if (!Hurt) return Go(zone, at, bait, hunt);
            if (!Refused) { Refused = true; Say("is hurt, and has no thought for the " + bait.GetDisplayName() + "."); }
            return false;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != AIBoredEvent.ID || Takes) return true;
            var brain = ParentEntity.GetPart<BrainPart>(); var zone = brain?.CurrentZone;
            if (brain == null || brain.PartyLeader != null || zone?.GetEntityCell(ParentEntity) is not Cell at) return true;
            var bait = Nearest(zone, at, null); if (bait == null) { Bites = 0; Turned = false; return true; }
            if (!Go(zone, at, bait, null)) return true;
            e.Handled = true; return false;
        }

        bool Go(Zone zone, Cell at, Entity bait, KillGoal hunt)
        {
            var there = zone.GetEntityCell(bait); int far = Apart(at, there.X, there.Y);
            if (far > 1 || far == 1 && zone.CanPlaceFootprint(ParentEntity, there.X, there.Y))
            {
                Bites = 0; var path = FindPath.Search(zone, at.X, at.Y, there.X, there.Y, maxNodes: 400, actor: ParentEntity);
                if (!path.Usable || path.Steps.Count == 0) return false;
                Turn(zone, bait); MovementSystem.TryMoveDetailed(ParentEntity, zone, path.Steps[0].dx, path.Steps[0].dy); return true;
            }
            Turn(zone, bait);
            return Takes ? Take(zone, bait, hunt) : Eat(zone, there, bait, hunt);
        }

        void Turn(Zone zone, Entity bait)
        { if (Turned) return; Turned = true; Say("turns aside for the " + bait.GetDisplayName() + "."); Show("TurnedAside", bait, zone); }

        bool Eat(Zone zone, Cell there, Entity bait, KillGoal hunt)
        {
            if (++Bites < Mouthfuls) { EntityVisualHooks.EmitInteraction(ParentEntity, bait, zone); return true; }
            Bites = 0; Turned = false; string what = bait.GetDisplayName(); var pile = bait.GetPart<StackerPart>();
            if (pile != null && pile.StackCount > 1) pile.StackCount--; else if (!zone.RemoveEntity(bait)) { Thwarted = true; return false; }
            ZoneRenderHooks.MarkCellDirty(there, "DrawnTo"); Record("AteBait", bait);
            Say(hunt == null ? "eats the " + what + "." : "eats the " + what + " and loses interest in " + Whom(hunt.Target) + "."); Leave("fed", hunt); return true;
        }

        bool Take(Zone zone, Entity bait, KillGoal hunt)
        {
            bool taken; using (MessageLog.CanObserve(ParentEntity) ? null : MessageLog.WithoutObserver()) taken = InventorySystem.Pickup(ParentEntity, bait, zone);
            if (!taken) { Thwarted = true; return false; }
            Record("TookBait", bait); Say("makes off with it."); Leave("took-it", hunt); return true;
        }

        static void Leave(string reason, KillGoal hunt) => hunt?.GiveUp(reason, new SlinkOffGoal(hunt.LastSeenX, hunt.LastSeenY));
        void Record(string kind, Entity bait) { if (Diagnostics.Diag.IsChannelEnabled("ai")) Diagnostics.Diag.Record("ai", kind, ParentEntity, bait, new { habit = Habit }); }

        /// <summary>The nearest thing it wants that it can see, away from the quarry's feet and, for an animal, away from any flame.</summary>
        Entity Nearest(Zone zone, Cell at, KillGoal hunt)
        {
            Entity best = null; int nearest = int.MaxValue; bool shy = FireShy.Shuns(ParentEntity);
            for (int dy = -Notices; dy <= Notices; dy++)
                for (int dx = -Notices; dx <= Notices; dx++)
                {
                    int away = dx * dx + dy * dy; if (away >= nearest) continue;
                    var cell = zone.GetCell(at.X + dx, at.Y + dy); if (cell == null || cell.Objects.Count == 0) continue;
                    for (int i = 0; i < cell.Objects.Count; i++)
                    {
                        var item = cell.Objects[i];
                        if (!Wants(item, zone) || hunt != null && Apart(cell, hunt.LastSeenX, hunt.LastSeenY) <= 1 || !AIHelpers.HasLineOfSight(zone, at.X, at.Y, cell.X, cell.Y)
                            || shy && OpenFlame.Near(zone, cell.X, cell.Y, FireShy.Clearance, ParentEntity) != OpenFlame.None) continue;
                        best = item; nearest = away; break;
                    }
                }
            return best;
        }

        bool Wants(Entity item, Zone zone)
        {
            if (item?.GetPart<PhysicsPart>() is not { Takeable: true } || item.HasTag("Creature")) return false;
            if (What.Length == 0) { if ((item.GetPart<CommercePart>()?.Value ?? 0) * SecondExplorationActions.Units(item) < Math.Max(1, Worth)) return false; }
            else if (!Tagged(item)) return false;
            return SecondExplorationActions.Units(item) > 0 && !SecondExplorationActions.Special(item) && WorldResourceActions.Ground(item, zone) && !item.HasPart<ContainerPart>()
                && !item.HasPart<CommercialLotPart>() && !item.HasPart<CargoGroundLotPart>() && !item.HasPart<LocalPorterReservationPart>() && item.GetPart<ReserveYieldPart>()?.Released != false
                // A key is worth something only to whoever is looking for its lock.
                && (!Takes || HandlingService.IsCarryable(item) && !item.HasPart<KeyPart>());
        }

        bool Tagged(Entity item)
        {
            wanted ??= What.Split(';');
            for (int i = 0; i < wanted.Length; i++) if (item.HasTag(wanted[i])) return true;
            return false;
        }

        internal override string Posture(Zone zone) => Bites > 0 && !Hurt ? "Eating." : null;
    }
}
