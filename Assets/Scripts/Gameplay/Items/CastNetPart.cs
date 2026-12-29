using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>One active cast from the bank draws on the same stock as every trap in the basin.</summary>
    public sealed class CastNetPart : Part, IDescribeUse, IMarksToolCells
    {
        public override string Name => "CastNet";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 40;
        const string Cast = "CastNet|";

        public bool MarksToolCells(string command) => command?.StartsWith(Cast,StringComparison.Ordinal)==true;

        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            guide.How.Add("Stand on the bank beside fish rings or rising perch. Use the net from your pack or choose Cast net on the water.");
            guide.How.Add("Look at the rings to name the catch. In the Stump, check each spray basin for cutlass perch. A pinch of frost lichen turns one into a blade.");
            guide.How.Add("One cast lands one fish. The shoal dives for a day. At Sill, cast again next Flourishing. Traps draw from the same stock and can still catch deep fish.");
        }

        internal bool Ready(Entity actor, Zone zone) => WorldResourceActions.ActorCurrent(actor, zone)
            && WorldResourceActions.Carried(actor, ParentEntity, false) && !ParentEntity.HasEffect<BrokenEffect>()
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true && !LocalPorterReservationPart.Blocks(ParentEntity);

        IEnumerable<(Entity anchor, List<Cell> shore)> Schools(Entity actor, Zone zone)
        {
            if (!Ready(actor, zone)) yield break;
            var at = zone.GetEntityCell(actor);
            if (at.Objects.Any(item => item?.GetPart<LiquidPoolPart>() is { Volume: > 0 })) yield break;
            var seen = new HashSet<Entity>();
            for (int y = at.Y - 1; y <= at.Y + 1; y++)
            for (int x = at.X - 1; x <= at.X + 1; x++)
            {
                var pool = FishPond.PoolAt(zone, x, y);
                var cell = zone.GetCell(x, y);
                if (pool == null || seen.Contains(pool) || !WorldResourceActions.DisclosedGroundOccupant(pool, zone, cell)) continue;
                var basin = FishPond.Component(zone, x, y);
                seen.UnionWith(basin);
                if (basin.Count < FishPond.MinCells) continue;
                var shore = basin.Select(zone.GetEntityCell).Where(c => c != null && Math.Max(Math.Abs(c.X - at.X), Math.Abs(c.Y - at.Y)) == 1
                    && WorldResourceActions.DisclosedGroundOccupant(FishPond.PoolAt(zone, c.X, c.Y), zone, c)).ToList();
                if (shore.Count != 0) yield return (FishPond.StockHolder(zone, basin), shore);
            }
        }

        static string Command(Entity anchor, Zone zone) => Cast + Uri.EscapeDataString(zone.ZoneID) + "|" + PreparationActions.Escaped(anchor);

        static string Unavailable(FishStockPart stock, int now)
        {
            if (stock == null) return null;
            int available = stock.AvailableAt(now);
            if (available <= 0) return "The water is quiet. A rested pond recovers one fish a day. Wait for strong rings or try another pond.";
            int remaining = stock.NetRecoveryTicks(now);
            if (remaining > 0)
            {
                string when = remaining <= TurnManager.ActionThreshold / TurnManager.DefaultSpeed
                    ? "very soon" : "in " + WorldClock.DescribeDuration(remaining);
                return "The shoal is deep. Check for fish rings " + when + ". A set trap can still catch fish.";
            }
            return (long)available * 3 <= stock.Capacity ? "Only a few fish are rising. A set trap can still catch them." : null;
        }

        internal void AddCastRows(Entity actor, Zone zone, InventoryActionList rows, bool fromPack = false)
        {
            var schools = Schools(actor, zone).ToList();
            var bank = fromPack && schools.Count > 1 ? zone.GetEntityCell(actor) : null;
            foreach (var (anchor, shore) in schools)
            {
                string species = FishSpecies.ForPond(zone, anchor);
                string reason = Unavailable(anchor.GetPart<FishStockPart>(), WorldClock.CurrentTick);
                if (reason != null && SillPerchRun.Owns(anchor) && anchor.GetPart<FishStockPart>() is { } stock
                    && stock.AvailableAt(WorldClock.CurrentTick) > 0 && stock.BelowNet(WorldClock.CurrentTick))
                    reason = "The perch have dived. A trap can still fish here. Cast again next Flourishing.";
                var pack = actor.GetPart<InventoryPart>();
                int weight = HarvestablePart.Factory == null ? -1 : SiftableStockPart.Weight(HarvestablePart.Factory, species);
                if (reason == null && (weight <= 0 || pack.MaxWeight >= 0 && (long)pack.GetCarriedWeight() + weight > pack.MaxWeight))
                    reason = weight <= 0 ? "You cannot land this fish." : "Make room in your pack for one fish.";
                // Only the pack needs a bearing. The stock holder may be out of
                // sight. Prefer a visible straight cast over a diagonal one.
                string direction = "";
                if (bank != null)
                {
                    var edge = shore.OrderBy(c => c.X != bank.X && c.Y != bank.Y)
                        .ThenBy(c => c.Y).ThenBy(c => c.X).First();
                    direction = " " + SoundingRodPart.Bearing(edge.X - bank.X, edge.Y - bank.Y);
                }
                string title = $"cast net{direction} for {FishSpecies.NameOf(species)}";
                string hint = SillPerchRun.Owns(anchor)
                    ? "Land one fish now. The shoal dives. Cast again next Flourishing."
                    : "Land one fish now. The rest of the shoal will stay deep for a day.";
                var row = reason == null
                    ? rows.AddActionWithHint(Name, title, Command(anchor, zone), hint, time: ActionTime.OneAction)
                    : rows.AddDisabled(Name, title, "cannot-cast", reason);
                foreach (var c in shore) row.AtCell(c.X, c.Y);
            }
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != "GetInventoryActions" && e.ID != "InventoryAction") return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = PreparationActions.ZoneFor(e, actor);
            if (e.ID == "GetInventoryActions")
            {
                var rows = e.GetParameter<InventoryActionList>("Actions");
                if (rows == null) return true;
                AddCastRows(actor, zone, rows, fromPack: e.GetParameter<Cell>("WorldToolCell") == null);
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (command?.StartsWith(Cast, StringComparison.Ordinal) != true) return true;
            var (target, shore) = Schools(actor, zone).FirstOrDefault(s => Command(s.anchor, zone) == command);
            if (target == null) return true;
            // The stock holder can be across the pond. Animate the selected shore
            // cell, or use the bearing advertised in the pack for an untargeted cast.
            var edge = e.GetParameter<Cell>("WorldToolCell");
            if (!shore.Contains(edge))
            {
                var bank = zone.GetEntityCell(actor);
                edge = shore.OrderBy(c => c.X != bank.X && c.Y != bank.Y)
                    .ThenBy(c => c.Y).ThenBy(c => c.X).First();
            }
            if (!Land(actor, zone, target, edge, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
            e.Handled = true;
            return false;
        }

        bool Land(Entity actor, Zone zone, Entity anchor, Cell edge, InventoryTransaction tx)
        {
            var pack = actor.GetPart<InventoryPart>();
            var prior = anchor.GetPart<FishStockPart>();
            int now = WorldClock.CurrentTick;
            if (tx == null || Unavailable(prior, now) != null || !tx.TryClaim(ParentEntity, actor, Cast)
                || !tx.TryClaim(anchor, actor, Cast) || !tx.TryClaim(actor, actor, Cast)) return false;
            string species = FishSpecies.ForPond(zone, anchor);
            var fish = HarvestablePart.Factory?.CreateEntity(species);
            if (fish == null) return false;
            int available = prior?.Available ?? 0, last = prior?.LastTick ?? 0, cast = prior?.LastNetCast ?? -1;
            var receipt = InventoryTransferSnapshot.Capture(pack, fish);
            tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => pack.AddObject(fish)) || !receipt.ClaimChanges(tx, actor, Cast)) return false;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(() => now == WorldClock.CurrentTick && actor.GetPart<InventoryPart>() == pack
                && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight)
                && Schools(actor, zone).Any(s => s.anchor == anchor) && anchor.GetPart<FishStockPart>() == prior
                && Unavailable(prior, now) == null && (prior == null || prior.Available == available && prior.LastTick == last && prior.LastNetCast == cast));
            FishStockPart stock = null;
            tx.ApplyAtCommit(() =>
            {
                stock = FishStockPart.For(zone, anchor, now);
                stock.Reconcile(now);
                stock.Available--;
                stock.LastNetCast = now;
            }, () =>
            {
                if (stock == null) return;
                if (prior == null) anchor.RemovePart(stock);
                else { stock.Available = available; stock.LastTick = last; stock.LastNetCast = cast; }
            });
            // Wake the current view. RefreshFishMarks compares each visible
            // school with the new ledger and retires every changed mark.
            tx.AfterCommit(() => ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(actor),"Net cast"));
            tx.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, edge, ToolGesture.CastNet));
            tx.AfterCommit(() => GuidedLesson.Accomplish(actor, GuidedLesson.Fish));
            tx.AfterCommit(() => MessageLog.Add($"You land one {FishSpecies.NameOf(species)}. The rest of the shoal slips into deeper water."));
            return true;
        }
    }
}
