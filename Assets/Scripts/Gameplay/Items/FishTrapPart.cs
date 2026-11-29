using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The camp fish trap (Docs/MACHINE-INVENTED-USES.md 3n): a wicker weir set down on the shore of a pond. While it stands it catches, at most one fish every <see cref="CatchTicks"/> and never more than
    /// <see cref="MaxHeld"/> at a time, drawing each from the pond's own place-bound supply (<see cref="FishStockPart"/>, shared by every trap on that water). It spends nothing and asks nothing, and a fished-out
    /// pond gives it nothing. Time is reconciled when you read it or empty it, never by a timer on a zone that is not loaded; reading it changes nothing.
    /// <para>Carried it is a kit (no rows, no catching); the clock starts at the set-down. Fish it holds stay in it when it is taken up.</para>
    /// </summary>
    public sealed class FishTrapPart : Part, IDescribeState, IDescribeUse
    {
        public override string Name => "FishTrap";

        public const string Command = "TakeTrapFish", FishBlueprint = "LakePerch";
        public const int MaxHeld = 4, CatchTicks = WorldClock.DayLengthTicks / 2, SoonTicks = 120;

        /// <summary>Fish in the trap; the tick it was last brought up to date (-1 never); and the part of a catch period already elapsed.</summary>
        public int Held, LastTick = -1, Progress;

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
            if (at == null || !FishPond.TryFind(zone, at.X, at.Y, out var anchor)) return new Projection(Held, 0, 0, false, null, 0, 0);
            var stock = anchor.GetPart<FishStockPart>();
            int capacity = stock?.Capacity ?? FishStockPart.MaxCapacity, available = stock != null ? stock.AvailableAt(now) : -1;
            if (stock == null) { /* a pond nobody has fished is full: its capacity is set when the stock is first made */ available = int.MaxValue; }
            if (from < 0 || now <= from) return new Projection(Held, Progress, 0, true, anchor, stock != null ? available : -1, stock?.Capacity ?? 0);
            if (Held >= MaxHeld || available <= 0) return new Projection(Held, 0, 0, true, anchor, stock != null ? available : -1, stock?.Capacity ?? 0);
            int progress = Progress + (now - from), catches = progress / CatchTicks;
            if (catches <= 0) return new Projection(Held, progress, 0, true, anchor, stock != null ? available : -1, stock?.Capacity ?? 0);
            int take = Math.Min(Math.Min(catches, MaxHeld - Held), available);
            bool limited = take < catches || Held + take >= MaxHeld || (available != int.MaxValue && available - take <= 0);
            return new Projection(Held + take, limited ? 0 : progress - catches * CatchTicks, take, true, anchor, stock != null ? available - take : -1, stock?.Capacity ?? 0);
        }

        /// <summary>How many fish the trap would hold now (read-only).</summary>
        public int HeldNow(Zone zone, int now) => Project(zone, now).Held;

        /// <summary>Brings the trap and its pond up to date and commits the catch. Idempotent for the same tick.</summary>
        public int Reconcile(Zone zone, int now)
        {
            if (!Standing(zone)) return 0;
            var p = Project(zone, now);
            return ApplyProjection(p, p.Taken > 0 ? FishStockPart.For(zone, p.Anchor, now) : null, now);
        }

        int ApplyProjection(Projection p, FishStockPart stock, int now)
        {
            int taken = 0;
            if (stock != null)
            {
                stock.Reconcile(now);
                taken = Math.Min(p.Taken, Math.Min(MaxHeld - Held, stock.Available));
                stock.Available -= taken;
            }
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
            int held = Held, last = LastTick, progress = Progress;
            int available = priorStock?.Available ?? 0, stockLast = priorStock?.LastTick ?? 0;
            tx.Do(null, () =>
            {
                if (trap.GetPart<FishTrapPart>() == this) { Held = held; LastTick = last; Progress = progress; }
                if (stock == null || anchor.GetPart<FishStockPart>() != stock) return;
                if (priorStock == null) anchor.RemovePart(stock);
                else { stock.Available = available; stock.LastTick = stockLast; }
            });
            if (anchor != null) stock = FishStockPart.For(zone, anchor, now);
            ApplyProjection(p, stock, now);
            return true;
        }

        // ── reader ──

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;

        public string DescribeState(DescribeContext context)
        {
            var zone = context.Zone ?? ParentEntity?.SpatialZone;
            if (!Standing(zone)) return Held > 0 ? $"It holds {Held} fish. Set the trap down to collect them." : null;
            int now = WorldClock.CurrentTick; var p = Project(zone, now);
            if (!p.Pond) return p.Held > 0 ? $"Holds {p.Held} fish. No new fish can be caught here." : "No fishable water beside the trap.";
            // A pond nobody has fished has no stock record yet and is full.
            string look = p.StockLeft < 0 ? FishStockPart.Look(1, 1) : FishStockPart.Look(p.StockLeft, p.Capacity);
            string next = p.Held >= MaxHeld ? " It is full: it catches no more until you empty it." : NextFish(zone, now, p, " The next fish is ");
            return $"Holds {p.Held} fish. The pond looks {look}." + next;
        }

        /// <summary>How to use the trap, what it needs and what it gives, from the live constants (the owner, 2026-11-21). The "right now" line is built from <see cref="AddRows"/>'s rows.</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            if (Standing(ParentEntity?.SpatialZone))
                guide.How.Add("Press C beside the trap, then choose its direction. Choose Take the fish.");
            else
            {
                guide.How.Add("Choose Set down from your pack. Place it on open shore beside fishable water, such as a cascade basin.");
                guide.Choices.Add("Once placed, use its C menu to Take the fish.");
                guide.Notes.Add("You can also press C toward suitable shoreline and choose Set down.");
            }
            guide.Limits.Add($"Catches up to one fish every half day while placed beside water with fish. Holds up to {MaxHeld} fish.");
            guide.Notes.Add("It needs no bait or fuel. Traps on the same pond share the same stock. The pond recovers one fish per day.");
            guide.Notes.Add("Taking it up keeps the catch. It stops fishing until set down again.");
            guide.WhyNot = "you are not beside it";
        }

        /// <summary>When the next fish is due, in the time of day the sidebar shows and never a tick count: "due soon" when about to come, else "due around Dusk". Empty when nothing more is coming
        /// (full trap, or a pond fished out for now: the water's own look already says that).</summary>
        string NextFish(Zone zone, int now, Projection p, string lead)
        {
            if (!p.Pond || p.Held >= MaxHeld || p.StockLeft == 0) return "";
            int remaining = CatchTicks - p.Progress; if (remaining < 0) remaining = 0;
            if (remaining <= SoonTicks) return lead + "due soon.";
            return lead + "due around " + WorldClock.BandName(WorldClock.GetBand(now + remaining), WorldMap.GetDepth(zone?.ZoneID)) + ".";
        }

        // ── the verb ──

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == InstallEvents.BeforeUninstall)
            {
                var zone = e.GetParameter<Zone>("Zone");
                if (!Standing(zone)) return true;
                var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
                int now = WorldClock.CurrentTick;
                return tx != null && StageCatch(e.GetParameter<Entity>("Actor"), zone, now, Project(zone, now), tx);
            }
            if (e.ID == "GetInventoryActions") { AddRows(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone") ?? e.GetParameter<Entity>("Actor")?.SpatialZone, e.GetParameter<InventoryActionList>("Actions")); return true; }
            if (e.ID == "InventoryAction" && e.GetStringParameter("Command") == Command)
            {
                var actor = e.GetParameter<Entity>("Actor"); var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
                if (Take(actor, zone, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) { e.Handled = true; return false; }
            }
            return true;
        }

        void AddRows(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || actor == null || zone == null || !Standing(zone) || !WorldResourceActions.Nearby(actor, ParentEntity, zone)) return;
            var p = Project(zone, WorldClock.CurrentTick);
            const string hint = "Moves as many fish as you can carry to your pack.";
            if (p.Held > 0) actions.AddActionWithHint("TakeTrapFish", "take the fish (" + p.Held + ")", Command, hint, 't', 20, false, ActionTime.OneAction);
            else if (!p.Pond) actions.AddDisabled("TakeTrapFish", "take the fish", "no-pond", "It is not beside a pond big enough to fish. Move it to the shore of fishable water, a cascade basin.", 't', 20);
            else actions.AddDisabled("TakeTrapFish", "take the fish", "empty", p.StockLeft == 0 ? "The pond is fished out for now. It fills slowly, one fish a day." : "Nothing in it yet. It catches at most one fish every half day." + NextFish(zone, WorldClock.CurrentTick, p, " The next is "), 't', 20);
        }

        bool Take(Entity actor, Zone zone, InventoryTransaction tx)
        {
            var pack = actor?.GetPart<InventoryPart>();
            if (actor == null || zone == null || pack == null || !Standing(zone) || !WorldResourceActions.Nearby(actor, ParentEntity, zone)) return Block(actor, "invalid-context", "You cannot reach the trap now.");
            int now = WorldClock.CurrentTick;
            var before = Project(zone, now); if (before.Held <= 0) return Block(actor, "empty", "There is nothing in the trap.");
            bool own = tx == null; tx ??= new InventoryTransaction();
            try
            {
                if (!tx.TryClaim(ParentEntity, actor, Command) || !tx.TryClaim(actor, actor, Command)) return Block(actor, "in-progress", "The trap is already being worked.");
                var anchor = before.Anchor;
                if (anchor != null && !tx.TryClaim(anchor, actor, Command)) return Block(actor, "in-progress", "The pond is already being worked.");
                // Creation callbacks can run other actions. Claim the trap,
                // actor and common pond before creating any output, then use
                // the current projection rather than the pre-callback amount.
                var factory = HarvestablePart.Factory; var fish = factory?.CreateEntity(FishBlueprint);
                if (fish == null) return Block(actor, "no-fish", "The trap holds nothing you can take.");
                if (!Standing(zone) || actor.GetPart<InventoryPart>() != pack || !WorldResourceActions.Nearby(actor, ParentEntity, zone))
                    return Block(actor, "invalid-context", "You cannot reach the trap now.");
                before = Project(zone, now);
                if (before.Anchor != anchor || before.Held <= 0) return Block(actor, "changed-source", "The catch changed before you could take it.");
                int unit = Math.Max(1, HandlingService.GetWeight(fish)), room = pack.MaxWeight < 0 ? int.MaxValue : Math.Max(0, (pack.MaxWeight - pack.GetCarriedWeight()) / unit);
                int want = Math.Min(before.Held, Math.Min(room, fish.GetPart<StackerPart>()?.MaxStack ?? 1));
                if (want <= 0) return Block(actor, "no-room", "You cannot carry any more fish.");
                if (fish.GetPart<StackerPart>() != null) fish.GetPart<StackerPart>().StackCount = want;
                var receipt = InventoryTransferSnapshot.Capture(pack, fish);
                tx.Do(null, receipt.Restore);
                if (!receipt.Apply(() => pack.AddObject(fish)) || !receipt.ClaimChanges(tx, actor, Command)) return Block(actor, "no-room", "You cannot carry the fish.");
                var after = Project(zone, now);
                if (!Standing(zone) || actor.GetPart<InventoryPart>() != pack || !WorldResourceActions.Nearby(actor, ParentEntity, zone)
                    || after.Anchor != anchor || after.Held < want)
                    return Block(actor, "changed-source", "The catch changed before you could take it.");
                if (!StageCatch(actor, zone, now, after, tx)) return false;
                Held -= want;
                var owner = ParentEntity;
                tx.AfterCommit(() =>
                {
                    MessageLog.Add("You lift the weir and take " + want + " fish." + (after.Held > want ? " " + (after.Held - want) + " stay in the trap: your pack is full." : ""));
                    Diag.Record("furniture", "FishTaken", actor, owner, new { taken = want, left = after.Held - want });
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
