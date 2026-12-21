using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The camp fish trap (Docs/MACHINE-INVENTED-USES.md 3n): a wicker weir set down on the shore of a pond. While it stands it catches, at most one fish every <see cref="CatchTicks"/> and never more than
    /// <see cref="MaxHeld"/> at a time, drawing each from the pond's own place-bound supply (<see cref="FishStockPart"/>, shared by every trap on that water). It spends nothing and asks nothing, and a fished-out
    /// pond gives it nothing. Time is reconciled when you read it or empty it, never by a timer on a zone that is not loaded; reading it changes nothing.
    /// <para>A packed trap stops fishing. The traveler may remove fish already paid for at pickup.</para>
    /// </summary>
    public sealed class FishTrapPart : Part, IDescribeState, IDescribeUse, IInventoryActionReceiptOwner
    {
        public override string Name => "FishTrap";

        /// <summary>The fish of ordinary water. Which fish a given pond actually holds is <see cref="FishSpecies.ForPond"/>; this is what a trap beside no pond, or beside plain water, would bring up.</summary>
        public const string Command = "TakeTrapFish", FishBlueprint = FishSpecies.Ordinary;
        private const string StorePrefix = "StoreTrapFish|", UnpackPrefix = "UnpackTrapFish|";
        public const int MaxHeld = 4, CatchTicks = WorldClock.DayLengthTicks / 2, SoonTicks = WorldClock.DayLengthTicks / 100;

        /// <summary>
        /// How many fish this trap holds at once: the wicker weir's <see cref="MaxHeld"/>
        /// unless its blueprint says otherwise. A woven cord trap holds two, which is the
        /// whole difference between the trap you can make and the trap you must buy.
        /// </summary>
        public int Capacity = MaxHeld;

        private static bool IsStore(string command) => command?.StartsWith(StorePrefix, StringComparison.Ordinal) == true;
        private static bool IsUnpack(string command) => command?.StartsWith(UnpackPrefix, StringComparison.Ordinal) == true;
        public bool OwnsInventoryReceipt(string command) => (IsStore(command) || IsUnpack(command)) && ParentEntity?.GetPart<FishTrapPart>() == this;

        /// <summary>Fish in the trap; the tick it was last brought up to date (-1 never); and the part of a catch period already elapsed.</summary>
        public int Held, LastTick = -1, Progress;

        // Old saves stored only Held. New catches keep their species in capture order.
        public List<string> CaughtSpecies = new List<string>();

        List<string> CatchAt(Zone zone, Entity anchor, int count)
        {
            var catchList = CaughtSpecies?.Take(count).ToList() ?? new List<string>();
            if (catchList.Count < count)
            {
                string species = FishSpecies.ForPond(zone, anchor);
                while (catchList.Count < count) catchList.Add(species);
            }
            return catchList;
        }

        public override void OnAfterLoad(SaveReader reader)
        {
            if (Held <= 0 || CaughtSpecies?.Count == Held) return;
            var zone = ParentEntity?.SpatialZone;
            Entity anchor = null;
            if (Standing(zone) && zone.GetEntityCell(ParentEntity) is { } cell)
                FishPond.TryFind(zone, cell.X, cell.Y, out anchor);
            // A packed legacy trap has no recoverable source. Keep its fish as lake perch.
            CaughtSpecies = CatchAt(zone, anchor, Held);
        }

        bool Standing(Zone zone) => zone != null && ParentEntity?.SpatialZone == zone && !PackableFixturePart.IsInertKit(ParentEntity);

        /// <summary>The pure projection of the trap at <paramref name="now"/>: what it would hold and how far into the next catch it would be, and the stock draw. Changes nothing.</summary>
        readonly struct Projection
        {
            public readonly int Held, Progress, Taken; public readonly bool Pond; public readonly Entity Anchor; public readonly int StockLeft, Capacity;
            public Projection(int held, int progress, int taken, bool pond, Entity anchor, int stockLeft, int capacity) { Held = held; Progress = progress; Taken = taken; Pond = pond; Anchor = anchor; StockLeft = stockLeft; Capacity = capacity; }
        }

        Projection Project(Zone zone, int now)
        {
            if (!Standing(zone)) return new Projection(Held, Progress, 0, false, null, 0, 0);
            int from = Math.Max(LastTick, ParentEntity.GetPart<PackableFixturePart>()?.SetTick ?? -1);
            var at = zone.GetEntityCell(ParentEntity);
            if (at == null || !FishPond.FindTrapWater(zone, at.X, at.Y, out var anchor)) return new Projection(Held, 0, 0, false, null, 0, 0);
            var stock = anchor.GetPart<FishStockPart>();
            int capacity = stock?.Capacity ?? FishStockPart.MaxCapacity, available = stock != null ? stock.AvailableAt(now) : -1;
            if (stock == null) { /* a pond nobody has fished is full: its capacity is set when the stock is first made */ available = int.MaxValue; }
            if (from < 0 || now <= from) return new Projection(Held, Progress, 0, true, anchor, stock != null ? available : -1, stock?.Capacity ?? 0);
            if (Held >= Capacity || available <= 0) return new Projection(Held, 0, 0, true, anchor, stock != null ? available : -1, stock?.Capacity ?? 0);
            int elapsed = SillPerchRun.Owns(anchor) ? SillPerchRun.Elapsed(from, now) : now - from;
            // Bound the arithmetic even across a very long absence.
            int progress = Progress + Math.Min(elapsed, MaxHeld * CatchTicks), catches = progress / CatchTicks;
            if (catches <= 0) return new Projection(Held, progress, 0, true, anchor, stock != null ? available : -1, stock?.Capacity ?? 0);
            int take = Math.Min(Math.Min(catches, Capacity - Held), available);
            bool limited = take < catches || Held + take >= Capacity || (available != int.MaxValue && available - take <= 0);
            return new Projection(Held + take, limited ? 0 : progress - catches * CatchTicks, take, true, anchor, stock != null ? available - take : -1, stock?.Capacity ?? 0);
        }

        /// <summary>How many fish the trap would hold now (read-only).</summary>
        public int HeldNow(Zone zone, int now) => Project(zone, now).Held;

        // The float reports only a catch that can be lifted now. Most turns
        // cannot reach the next catch, so skip the pond search in those turns.
        internal bool ShowsCatch(Zone zone,int now)
        {
            if (Held > 0) return true;
            if (!Standing(zone)) return false;
            int from = Math.Max(LastTick, ParentEntity.GetPart<PackableFixturePart>()?.SetTick ?? -1);
            return from >= 0 && (long)now-from+Progress >= CatchTicks && HeldNow(zone,now) > 0;
        }

        /// <summary>Brings the trap and its pond up to date and commits the catch. Idempotent for the same tick.</summary>
        public int Reconcile(Zone zone, int now)
        {
            if (!Standing(zone)) return 0;
            var p = Project(zone, now);
            return ApplyProjection(zone, p, p.Taken > 0 ? FishStockPart.For(zone, p.Anchor, now) : null, now);
        }

        int ApplyProjection(Zone zone, Projection p, FishStockPart stock, int now)
        {
            int taken = 0;
            if (stock != null)
            {
                stock.Reconcile(now);
                taken = Math.Min(p.Taken, Math.Min(Capacity - Held, stock.Available));
                stock.Available -= taken;
            }
            if (taken > 0 || CaughtSpecies?.Count != Held)
                CaughtSpecies = CatchAt(zone, p.Anchor, Held + taken);
            Held += taken; Progress = taken == p.Taken ? p.Progress : 0; LastTick = now;
            return taken;
        }

        bool StageCatch(Entity actor, Zone zone, int now, Projection p, InventoryTransaction tx)
        {
            var anchor = p.Taken > 0 ? p.Anchor : null;
            if (anchor != null && !tx.TryClaim(anchor, actor, Command))
                return Block(actor, "in-progress", "The pond is already being worked.");

            var trap = ParentEntity;
            var priorStock = anchor?.GetPart<FishStockPart>();
            var stock = priorStock;
            var previousCatch = CaughtSpecies;
            int held = Held, last = LastTick, progress = Progress;
            int available = priorStock?.Available ?? 0, stockLast = priorStock?.LastTick ?? 0;
            tx.Do(null, () =>
            {
                if (trap.GetPart<FishTrapPart>() == this) { Held = held; CaughtSpecies = previousCatch; LastTick = last; Progress = progress; }
                if (stock == null || anchor.GetPart<FishStockPart>() != stock) return;
                if (priorStock == null) anchor.RemovePart(stock);
                else { stock.Available = available; stock.LastTick = stockLast; }
            });
            if (anchor != null) stock = FishStockPart.For(zone, anchor, now);
            ApplyProjection(zone, p, stock, now);
            return true;
        }

        // ── reader ──

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;

        static string CatchNames(IEnumerable<string> species) => string.Join(" and ", species.GroupBy(s => s)
            .Select(group => $"{group.Count()} {FishSpecies.NameOf(group.Key)}"));

        string CatchLabel(Zone zone, Entity anchor, int count)
        {
            if (count == 0) return "0 fish";
            var groups = CatchAt(zone, anchor, count).GroupBy(species => species);
            return count + " fish (" + string.Join(", ", groups.Select(g => g.Count() + " " + FishSpecies.NameOf(g.Key))) + ")";
        }

        public string DescribeState(DescribeContext context)
        {
            var zone = context.Zone ?? ParentEntity?.SpatialZone;
            if (!Standing(zone)) return Held > 0 ? $"It holds {CatchLabel(null, null, Held)}. Take the fish from the trap in your pack." : null;
            int now = WorldClock.CurrentTick; var p = Project(zone, now);
            if (!p.Pond) return p.Held > 0 ? $"Holds {CatchLabel(zone, p.Anchor, p.Held)}. No new fish can be caught here." : "No fishable water beside the trap.";
            // A pond nobody has fished has no stock record yet and is full.
            string look = p.StockLeft < 0 ? FishStockPart.Look(1, 1) : FishStockPart.Look(p.StockLeft, p.Capacity);
            // Naming the fish is how a fisher finds the deep basins: a reader beside the
            // water says what is in it before a trap has ever come up.
            string species = FishSpecies.NameOf(FishSpecies.ForPond(zone, p.Anchor));
            string next = p.Held >= Capacity ? " It is full: it catches no more until you empty it."
                : NextFish(zone, now, p, " The next fish is " + (species == null ? "" : "a " + species + ", "));
            if (SillPerchRun.Owns(p.Anchor))
                return $"Holds {CatchLabel(zone,p.Anchor,p.Held)}." + Sharing(zone,p.Anchor)
                    + (p.Held >= Capacity ? " It is full." : RunForecast(now,p));
            return $"Holds {CatchLabel(zone, p.Anchor, p.Held)}. The pond looks {look}." + Sharing(zone, p.Anchor) + next;
        }

        /// <summary>
        /// Whether anyone else is drawing on the same water, named in the reader. Two traps
        /// on one pond share its fish — set two on a pond of seven and they come up four
        /// and three, which reads as a bug until the reader says why. Found by measuring
        /// the yield curve (2026-12-11); the behaviour is the ecology and is unchanged.
        /// A reader-only scan, never a per-tick one.
        /// </summary>
        string Sharing(Zone zone, Entity anchor)
        {
            if (zone == null || anchor == null) return "";
            int others = 0;
            foreach (var other in zone.GetAllEntities())
            {
                if (other == null || other == ParentEntity) continue;
                var trap = other.GetPart<FishTrapPart>();
                if (trap == null || !trap.Standing(zone)) continue;
                var at = zone.GetEntityCell(other);
                if (at != null && FishPond.TryFind(zone, at.X, at.Y, out var theirs) && theirs == anchor) others++;
            }
            return others <= 0 ? ""
                : others == 1 ? " Another trap works this same water."
                : $" {others} other traps work this same water.";
        }

        /// <summary>How to use the trap, what it needs and what it gives, from the live constants (the owner, 2026-11-21). The "right now" line is built from <see cref="AddRows"/>'s rows.</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (Standing(ParentEntity?.SpatialZone))
                guide.How.Add("Press C beside the trap, then choose its direction. Choose Take the fish.");
            else
            {
                if (Held > 0) guide.How.Add("Choose Take on the packed trap to remove the catch. You only need a shore to catch more.");
                guide.How.Add("Choose Set down from your pack on open shore beside fishable water.");
                guide.Choices.Add("Try the cascade basin one stretch northwest of Morrowfast. Step off a dive shadow and stay clear until it passes.");
                if (!(NarrativeStatePart.Current?.GetFact(UrquPressure.StoryFact) > 0))
                    guide.Choices.Add("For quieter water, try the outer basins four stretches north of there.");
                guide.Choices.Add("Try Sill’s provisioner for a shade awning. It blocks dives, but snakes can slip under.");
                guide.Choices.Add("In Flourishing, set it on the open bank beside Sill’s swimming perch.");
                guide.Choices.Add("Once placed, use its C menu to Take the fish.");
                guide.Notes.Add("You can also press C toward suitable shoreline and choose Set down.");
            }
            if (Standing(ParentEntity?.SpatialZone) && ShoreWarning(ParentEntity.SpatialZone) is { } warning)
                guide.Limits.Add(warning);
            guide.Limits.Add($"Catches up to one fish every half day while placed beside water with fish. Holds up to {Capacity} fish.");
            guide.Choices.Add("Stand within reach of the trap and an adjacent camp box you placed to store the catch directly.");
            guide.Notes.Add("It needs no bait or fuel. Traps on the same pond share the same stock. The pond recovers one fish per day.");
            guide.Notes.Add("Taking it up keeps the catch. It stops fishing until set down again.");
            guide.WhyNot = "you are not beside it";
        }

        /// <summary>When the next fish is due, in the time of day the sidebar shows and never a tick count: "due soon" when about to come, else "due around Dusk". Empty when nothing more is coming
        /// (full trap, or a pond fished out for now: the water's own look already says that).</summary>
        static string RunForecast(int now, Projection p)
        {
            if (!SillPerchRun.Open(now)) return " The run is over. Fishing resumes next Flourishing.";
            if (p.StockLeft == 0) return " No perch left here for now.";
            int left = CatchTicks - p.Progress;
            return left > SillPerchRun.Remaining(now)
                ? " The run ends before the next catch. Leave the trap to resume next Flourishing."
                : $" Next lake perch in {WorldClock.DescribeDuration(left)}.";
        }

        string NextFish(Zone zone, int now, Projection p, string lead)
        {
            if (!p.Pond || p.Held >= Capacity || p.StockLeft == 0) return "";
            int remaining = CatchTicks - p.Progress; if (remaining < 0) remaining = 0;
            if (remaining <= SoonTicks) return lead + "due soon.";
            return lead + "due around " + WorldClock.BandName(WorldClock.GetBand(now + remaining), WorldMap.GetDepth(zone?.ZoneID)) + ".";
        }

        // ── the verb ──

        /// <summary>
        /// Water a sari hunts over. Found in play on 2026-12-12: every fishable shore
        /// within two world steps of the opening is inside the Urqu gradient. The first
        /// arrival is fair -- the snake starts four cells off, the sari seven, and the air
        /// says so (UrquPressureTests.Receipts_HowFarOffTheSariStartWhenYouFirstArrive) --
        /// but they stay where you leave them, and where they drift to is the water, which
        /// is the one place the work is. Four visits, three dead characters. The trap works
        /// and the buyer works, so the shore should say what it costs rather than teach it
        /// by killing you. Quieter fishable water is four world steps north.
        /// </summary>
        private static string ShoreWarning(Zone zone)
        {
            if (zone == null || !UrquPressure.IsActiveAt(zone.ZoneID)) return null;
            if (!UrquPressure.CanSpawnDiver(zone.ZoneID)) return null;
            const string warning = "Sari hunt this shore. If a shadow crosses you, move before the sky-sari dives.";
            var (x, y, _) = WorldMap.FromZoneID(zone.ZoneID);
            return UrquPressure.InGradient(x, y) && !(NarrativeStatePart.Current?.GetFact(UrquPressure.StoryFact) > 0)
                ? warning + " Fishers also work the outer basins north of Morrowfast."
                : warning;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == InstallEvents.Installed && ShoreWarning(e.GetParameter<Zone>("Zone")) is { } warning)
            {
                MessageLog.Add(warning);
                Diag.Record("furniture", "FishTrapOnHuntedWater", actor: e.GetParameter<Entity>("Actor"),
                    target: ParentEntity, payload: new { zone = e.GetParameter<Zone>("Zone")?.ZoneID });
                return true;
            }
            if (e.ID == InstallEvents.BeforeUninstall)
            {
                var zone = e.GetParameter<Zone>("Zone");
                if (!Standing(zone)) return true;
                var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
                int now = WorldClock.CurrentTick;
                return tx != null && StageCatch(e.GetParameter<Entity>("Actor"), zone, now, Project(zone, now), tx);
            }
            if (e.ID == "GetInventoryActions") { AddRows(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone") ?? e.GetParameter<Entity>("Actor")?.SpatialZone, e.GetParameter<InventoryActionList>("Actions")); return true; }
            var command = e.ID == "InventoryAction" ? e.GetStringParameter("Command") : null;
            if (command == Command || IsStore(command) || IsUnpack(command))
            {
                var actor = e.GetParameter<Entity>("Actor"); var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                if (Take(actor, zone, command, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) { e.Handled = true; return false; }
            }
            return true;
        }

        // Pickup already charged the pond. Opening this kit is a transfer of
        // that recorded catch, independent of the water or clock at this site.
        bool CarriedKit(Entity actor, Zone zone) => PackableFixturePart.CanUnload(actor, zone, this);

        string PackedChoice(Entity actor, Zone zone, out int count)
        {
            count = 0;
            if (Held <= 0 || Held > Capacity || Capacity > MaxHeld || CaughtSpecies?.Count != Held || !CarriedKit(actor, zone)
                || HarvestablePart.Factory == null || CaughtSpecies.Any(s => FishSpecies.NameOf(s) == null)) return null;
            var pack = actor.GetPart<InventoryPart>();
            int room = pack.MaxWeight < 0 ? int.MaxValue : Math.Max(0, pack.MaxWeight - pack.GetCarriedWeight());
            foreach (var species in CaughtSpecies)
            {
                int unit = SiftableStockPart.Weight(HarvestablePart.Factory, species);
                if (unit <= 0) return null;
                if (unit > room) break;
                count++;
                room -= unit;
            }
            var kit = ParentEntity.GetPart<PackableFixturePart>();
            return $"{UnpackPrefix}{PreparationActions.Escaped(ParentEntity)}|{PreparationActions.Escaped(actor)}|"
                + $"{kit.PlacementSerial},{LastTick},{Progress},{Capacity},{count}|{string.Join(",", CaughtSpecies)}";
        }

        void AddRows(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || actor == null || zone == null) return;
            if (!Standing(zone))
            {
                string choice = PackedChoice(actor, zone, out int count);
                if (choice == null) return;
                if (count == 0)
                    actions.AddDisabled("UnpackTrapFish", "take the fish", "no-room", "Make room in your pack for a fish.", 't', 20);
                else
                    actions.AddActionWithHint("UnpackTrapFish", "take " + CatchNames(CaughtSpecies.Take(count)), choice,
                        count < Held ? $"Room for {count} of {Held}. The rest stay in the trap." : "Move the catch into your pack. Keep the trap.",
                        't', 20, false, ActionTime.OneAction);
                return;
            }
            if (!WorldResourceActions.Nearby(actor, ParentEntity, zone)) return;
            var p = Project(zone, WorldClock.CurrentTick);
            const string hint = "Moves as many fish as you can carry to your pack.";
            if (p.Held > 0)
            {
                actions.AddActionWithHint("TakeTrapFish", "take the fish (" + p.Held + ")", Command, hint, 't', 20, false, ActionTime.OneAction);
                if (actor.GetPart<InventoryPart>() == null) return;
                foreach (var box in InventorySystem.GetDepositContainers(actor, zone))
                {
                    if (StoreStock(actor, box, zone) == null) continue;
                    var from = zone.GetEntityCell(ParentEntity);
                    var to = zone.GetEntityCell(box);
                    string direction = SoundingRodPart.Bearing(to.X - from.X, to.Y - from.Y).ToLowerInvariant();
                    actions.AddActionWithHint("StoreTrapFish", $"store {p.Held} fish in {box.GetDisplayName()} · {direction}",
                        StoreQuote(actor, box, zone, p), "Moves the whole catch. The fish stay in the trap if the box is full.", '\0', 19,
                        time: ActionTime.OneAction);
                }
            }
            else if (SillPerchRun.Owns(p.Anchor))
                actions.AddDisabled("TakeTrapFish", "take the fish", "empty", "Empty." + RunForecast(WorldClock.CurrentTick,p), 't',20);
            else if (!p.Pond) actions.AddDisabled("TakeTrapFish", "take the fish", "no-pond", "It is not beside a pond big enough to fish. Move it to the shore of fishable water, a cascade basin.", 't', 20);
            else actions.AddDisabled("TakeTrapFish", "take the fish", "empty", p.StockLeft == 0 ? "The pond is fished out for now. It fills slowly, one fish a day." : "Nothing in it yet. It catches at most one fish every half day." + NextFish(zone, WorldClock.CurrentTick, p, " The next is "), 't', 20);
        }

        private MaterialProcessStock StoreStock(Entity actor, Entity box, Zone zone)
        {
            var trap = ParentEntity;
            if (box == null || !WorldResourceActions.DisclosedGroundOccupant(trap, zone, zone.GetEntityCell(trap))
                || !HeldFixtureActions.IsPlayerHeld(trap) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || trap.GetPart<FishTrapPart>() != this || trap.HasEffect<BrokenEffect>()
                || !WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box))
                || SpatialQuery.Distance(zone, trap, box) != 1) return null;
            return MaterialProcessStock.Resolve(actor, box, zone);
        }

        private string TrapPlacement(Zone zone)
        {
            var trap = ParentEntity;
            var marker = trap.GetPart<InstallationMarkerPart>();
            var cell = zone.GetEntityCell(trap);
            return $"{PreparationActions.Escaped(trap)},{marker?.InstallationId},{marker?.Revision},{cell?.X},{cell?.Y}";
        }

        private string StoreQuote(Entity actor, Entity box, Zone zone, Projection p)
        {
            var marker = box.GetPart<InstallationMarkerPart>();
            string anchor = p.Anchor == null ? "" : PreparationActions.Escaped(p.Anchor);
            var at = zone.GetEntityCell(box);
            return $"{StorePrefix}{PreparationActions.Escaped(box)}|{marker.InstallationId},{marker.Revision}|{TrapPlacement(zone)}|"
                + $"{PreparationActions.Escaped(actor)}|{at.X},{at.Y}|{p.Held},{LastTick},{p.Taken},{anchor}|{string.Join(",", CatchAt(zone, p.Anchor, p.Held))}";
        }

        bool Take(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (actor == null || zone == null || pack == null) return false;
            bool packed = IsUnpack(command);
            int quoted = 0;
            var source = ParentEntity;
            var kit = source?.GetPart<PackableFixturePart>();
            var original = CaughtSpecies;
            var state = (source?.ID, actor.ID, kit?.PlacementSerial, LastTick, Progress, Capacity, Held);
            bool Reachable() => ParentEntity == source && actor.GetPart<InventoryPart>() == pack
                && (packed ? CarriedKit(actor, zone) && source.GetPart<PackableFixturePart>() == kit
                    && CaughtSpecies == original && (source.ID, actor.ID, kit?.PlacementSerial, LastTick, Progress, Capacity, Held) == state
                    : Standing(zone) && WorldResourceActions.Nearby(actor, source, zone));
            if (!Reachable()) return Block(actor, "invalid-context", "You cannot reach the trap now.");
            if (packed && (tx == null || command != PackedChoice(actor, zone, out quoted) || quoted == 0))
                return Block(actor, "changed-catch", "The catch or the room in your pack changed. Check the trap again.");
            int now = WorldClock.CurrentTick;
            var before = Project(zone, now); if (before.Held <= 0) return Block(actor, "empty", "There is nothing in the trap.");
            MaterialProcessStock storage = null;
            if (IsStore(command))
            {
                var box = WorldResourceActions.ExactGround(zone, command.Split('|')[1]);
                storage = StoreStock(actor, box, zone);
                if (storage == null || command != StoreQuote(actor, box, zone, before))
                    return Block(actor, "changed-storage", "The box or catch changed. Check the trap again.");
            }
            bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                if (!tx.TryClaim(ParentEntity, actor, Command) || !tx.TryClaim(actor, actor, Command)) return Block(actor, "in-progress", "The trap is already being worked.");
                if (storage != null && !tx.TryClaim(storage.Box, actor, Command)) return Block(actor, "in-progress", "The box is already being used.");
                var anchor = before.Anchor;
                if (anchor != null && !tx.TryClaim(anchor, actor, Command)) return Block(actor, "in-progress", "The pond is already being worked.");
                // Claim first; creating or receiving an item can run gameplay callbacks.
                var catchList = CatchAt(zone, anchor, before.Held);
                var landed = new List<string>();
                var outputs = new List<Entity>();
                int room = pack.MaxWeight < 0 ? int.MaxValue : Math.Max(0, pack.MaxWeight - pack.GetCarriedWeight());
                var selected = packed ? catchList.Take(quoted) : catchList;
                foreach (var group in selected.GroupBy(species => species))
                {
                    var fish = HarvestablePart.Factory?.CreateEntity(group.Key);
                    if (fish == null || fish.BlueprintName != group.Key) return Block(actor, "no-fish", "The trap holds nothing you can take.");
                    int unit = Math.Max(1, HandlingService.GetWeight(fish));
                    var stack = fish.GetPart<StackerPart>();
                    int maxStack = stack?.MaxStack ?? 1;
                    int count = storage == null ? Math.Min(group.Count(), Math.Min(room / unit, maxStack)) : group.Count();
                    if (count > maxStack) return Block(actor, "invalid-catch", "The catch cannot be stored.");
                    if (count == 0) continue;
                    if (storage == null) room -= count * unit;
                    if (stack != null) stack.StackCount = count;
                    outputs.Add(fish);
                    landed.AddRange(group.Take(count));
                }
                int want = landed.Count;
                if (want == 0) return Block(actor, "no-room", "You cannot carry any more fish.");
                if (!Reachable() || packed && (want != quoted || command != PackedChoice(actor, zone, out _)))
                    return Block(actor, "invalid-context", "Check the trap and the room in your pack again.");
                before = Project(zone, now);
                if (before.Anchor != anchor || !catchList.SequenceEqual(CatchAt(zone, anchor, before.Held)))
                    return Block(actor, "changed-source", "The catch changed before you could take it.");
                if (storage != null && (!storage.Current() || command != StoreQuote(actor, storage.Box, zone, before)))
                    return Block(actor, "changed-storage", "The box or catch changed. Check the trap again.");
                var incoming = outputs.ToArray();
                var receipt = storage == null ? InventoryTransferSnapshot.Capture(pack, incoming)
                    : InventoryTransferSnapshot.Capture(storage.Container, incoming);
                tx.Do(null, receipt.Restore);
                if (!receipt.Apply(() => outputs.All(fish => storage == null ? pack.AddObject(fish) : storage.Container.AddItem(fish)))
                    || !receipt.ClaimChanges(tx, actor, Command))
                    return Block(actor, "no-room", storage == null ? "You cannot carry the fish." : "The box cannot hold the catch.");
                var after = Project(zone, now);
                if (!Reachable() || after.Anchor != anchor || !catchList.SequenceEqual(CatchAt(zone, anchor, after.Held)))
                    return Block(actor, "changed-source", "The catch changed before you could take it.");
                if (packed)
                {
                    // Independent listeners can still change the catch. Validate
                    // the original list before debiting it at final settlement.
                    var remainder = catchList.Skip(want).ToList();
                    receipt.WatchChangedOwners(tx);
                    tx.BeforeCommit(() => Reachable() && original.SequenceEqual(catchList)
                        && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight));
                    tx.ApplyAtCommit(() => { CaughtSpecies = remainder; Held = remainder.Count; },
                        () => { CaughtSpecies = original; Held = before.Held; });
                }
                else
                {
                    if (!StageCatch(actor, zone, now, after, tx)) return false;
                    // Use a new list, so a late rollback still has the original catch.
                    foreach (string species in landed) catchList.Remove(species);
                    CaughtSpecies = catchList;
                    Held = catchList.Count;
                }
                var owner = ParentEntity;
                if (storage != null)
                {
                    string placement = TrapPlacement(zone);
                    var retained = (Held, LastTick, Progress);
                    var reconciled = after.Anchor?.GetPart<FishStockPart>();
                    var remainingStock = (reconciled?.Available, reconciled?.LastTick);
                    receipt.WatchChangedOwners(tx);
                    tx.BeforeCommit(() => owner.GetPart<FishTrapPart>() == this && Standing(zone) && storage.Current()
                        && WorldResourceActions.Nearby(actor, owner, zone) && TrapPlacement(zone) == placement
                        && (Held, LastTick, Progress) == retained && CaughtSpecies == catchList && after.Anchor?.GetPart<FishStockPart>() == reconciled
                        && (reconciled?.Available, reconciled?.LastTick) == remainingStock
                        && !owner.HasEffect<BrokenEffect>() && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true);
                }
                // A packed catch has no shore target. A box transfer does not go to the player.
                var bank = packed || storage != null ? null : zone.GetEntityCell(owner);
                tx.AfterCommit(() =>
                {
                    if (bank != null && zone.GetEntityCell(owner) == bank && owner.BlueprintName is ("CampFishTrap" or "WovenFishTrap"))
                        EntityVisualHooks.EmitTool(actor, zone, bank, ToolGesture.TakeTrapFish, owner.BlueprintName);
                    string catchNames = CatchNames(landed);
                    int left = after.Held - want;
                    string receipt = packed ? $"You take {catchNames} from the packed trap."
                        : storage == null ? $"You lift the trap and take {catchNames}."
                        : $"You store {catchNames} in the {storage.Box.GetDisplayName()}.";
                    if (storage == null && left > 0)
                        receipt += $" {left} {(left == 1 ? "stays" : "stay")} in the trap: your pack is full.";
                    MessageLog.Add(receipt);
                    Diag.Record("furniture", "FishTaken", actor, owner, new { taken = want, left = after.Held - want, box = storage?.Box.ID });
                });
                if (own) tx.Commit();
                return true;
            }
            finally { if (own) tx.Rollback(); }
        }

        bool Block(Entity actor, string code, string message)
        {
            MessageLog.Add(message);
            Diag.Record("furniture", "FishTrapRefused", actor: actor, target: ParentEntity, payload: new { code });
            return false;
        }
    }
}
