using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public sealed partial class PeatWorksClayOrderPart
    {
        private const string SupplyPrefix = "PeatRouteSupply|";
        private const int MaximumSupplyLeg = 32;
        public Entity RouteSupplyBox, RouteSupplyVessel, RouteSupplyPool;
        public string RouteSupplyBinding;
        public int RouteSupplyX, RouteSupplyY;

        private sealed class SupplyQuote
        {
            internal readonly Entity Vessel, Pool;
            internal readonly Cell Stance;
            internal readonly List<Cell> Approach;
            internal readonly int Cost;

            internal SupplyQuote(Entity vessel, Entity pool, Cell stance, List<Cell> approach, int cost)
            {
                Vessel = vessel;
                Pool = pool;
                Stance = stance;
                Approach = approach;
                Cost = cost;
            }
        }

        internal static bool IsSupplyCommand(string command) => command?.StartsWith(SupplyPrefix, StringComparison.Ordinal) == true;

        internal static void AddSupplyActions(Entity actor, Entity box, Zone zone, InventoryActionList rows)
        {
            var order = At(zone);
            if (rows == null || order == null || !order.CanAssignSupply(actor, box, zone)) return;
            if (order.AssignedTo(box, zone))
            {
                rows.AddActionWithHint("RevokePeatRouteSupply", "withdraw Ressa’s flask permission", order.RevokeSupplyKey(),
                    "The flask stays in the box and the clay sale continues.", '\0', 63, time: ActionTime.Free);
                return;
            }
            var pad = zone.GetEntityCell(box);
            foreach (var quote in order.QuoteSupplies(actor, box, zone))
            {
                var liquid = quote.Pool.GetPart<LiquidPoolPart>();
                int volume = liquid.Volume;
                string name = LiquidRegistry.Get(liquid.LiquidId)?.DisplayName ?? liquid.LiquidId;
                var wet = zone.GetEntityCell(quote.Pool);
                rows.AddActionWithHint("AuthorizePeatRouteSupply", $"let Ressa collect {volume} units of {name}",
                    order.SupplyKey(box, quote, zone), $"Pool {DirectionFrom(pad, wet)} of this box. "
                    + "Ressa fills the flask if it opens a shorter safe walk. The flask stays here.", '\0', 63, time: ActionTime.Free);
            }
        }

        private bool SupplyActive(Zone zone) => CurrentAccount(zone) && !string.IsNullOrEmpty(OrderID)
            && (Phase is PeatClayOrderPhase.AwaitingPickup or PeatClayOrderPhase.Returning);

        private bool CanAssignSupply(Entity actor, Entity box, Zone zone) => SupplyActive(zone) && actor == Seller && box != Box
            && PlayerCanUse(actor, box, zone) && SupplyBoxCurrent(box, zone);

        private bool AssignedTo(Entity box, Zone zone) => RouteSupplyBox == box && RouteSupplyPool != null && RouteSupplyVessel != null
            && SupplyBinding(box, RouteSupplyPool, zone) is { } current && RouteSupplyBinding == current;

        private string SupplyStatus(Zone zone) => RouteSupplyBox != null && AssignedTo(RouteSupplyBox, zone)
            && RouteWorkMenu.Visible(zone.GetEntityCell(RouteSupplyBox))
            && StoredVesselCurrent(RouteSupplyBox, RouteSupplyVessel, zone) && EmptyVessel(RouteSupplyVessel)
            ? " A flask is set aside for the shallow crossing." : "";

        internal static bool TrySetSupply(Entity actor, Entity box, Zone zone, string command, InventoryTransaction tx)
        {
            var order = At(zone);
            if (tx == null || order == null || !order.CanAssignSupply(actor, box, zone)
                || !tx.TryClaim(order.ParentEntity, actor, command) || !tx.TryClaim(box, actor, command)) return false;
            bool revoke = order.AssignedTo(box, zone) && command == order.RevokeSupplyKey();
            SupplyQuote FindQuote() => order.QuoteSupplies(actor, box, zone)
                .FirstOrDefault(candidate => command == order.SupplyKey(box, candidate, zone));
            var quote = revoke ? null : FindQuote();
            if (!revoke && (quote == null
                || !tx.TryClaim(quote.Vessel, actor, command) || !tx.TryClaim(quote.Pool, actor, command))) return false;

            var before = (order.RouteSupplyBox, order.RouteSupplyVessel, order.RouteSupplyPool, order.RouteSupplyBinding,
                order.RouteSupplyX, order.RouteSupplyY);
            (Entity, Entity, Entity, string, int, int) after = revoke ? default
                : (box, quote.Vessel, quote.Pool, order.SupplyBinding(box, quote.Pool, zone), quote.Stance.X, quote.Stance.Y);
            tx.Do(() => order.SetSupply(after), () => order.SetSupply(before));
            tx.BeforeCommit(() => order.CanAssignSupply(actor, box, zone) && (revoke ? order.RouteSupplyBox == null
                : order.AssignedTo(box, zone) && FindQuote() != null));
            tx.AfterCommit(() => MessageLog.Add(revoke ? "You withdraw Ressa’s permission to use the flask."
                : "You set aside the flask for Ressa’s clay trip."));
            return true;
        }

        private void SetSupply((Entity box, Entity vessel, Entity pool, string binding, int x, int y) state)
            => (RouteSupplyBox, RouteSupplyVessel, RouteSupplyPool, RouteSupplyBinding, RouteSupplyX, RouteSupplyY) = state;

        private string SupplyBinding(Entity box, Entity pool, Zone zone)
        {
            if (zone.GetEntityCell(box) is not { } at || zone.GetEntityCell(pool) is not { } wet
                || box.GetPart<InstallationMarkerPart>() is not { } marker
                || box.GetPart<PackableFixturePart>() is not { } fixture) return null;
            return FormattableString.Invariant(
                $"{OrderID}|{marker.InstallationId}|{marker.Revision}|{fixture.PlacementSerial}|{at.X},{at.Y}|{wet.X},{wet.Y}|{pool.GetPart<LiquidPoolPart>()?.LiquidId}");
        }

        private string SupplyKey(Entity box, SupplyQuote quote, Zone zone) => FormattableString.Invariant(
            $"{SupplyPrefix}{box.ID}|{quote.Vessel.ID}|{quote.Pool.ID}|{SupplyBinding(box, quote.Pool, zone)}|{quote.Stance.X},{quote.Stance.Y}|{quote.Pool.GetPart<LiquidPoolPart>().Volume}|{quote.Vessel.GetPart<LiquidVesselPart>().Capacity}");

        private string RevokeSupplyKey() => $"{SupplyPrefix}withdraw|{RouteSupplyBox?.ID}|{RouteSupplyBinding}";

        private IEnumerable<SupplyQuote> QuoteSupplies(Entity actor, Entity box, Zone zone)
        {
            var stock = MaterialProcessStock.Resolve(actor, box, zone);
            if (stock == null) return Array.Empty<SupplyQuote>();
            var vessels = stock.Container.Contents.Where(item => EmptyVessel(item) && stock.Contains(item)
                && StoredVesselCurrent(box, item, zone)).Take(2).ToArray();
            if (vessels.Length != 1 || !LocalGatheringClaims.Alive(Buyer)) return Array.Empty<SupplyQuote>();
            var normal = OrderLeg(zone);
            var pad = zone.GetEntityCell(box);
            var quotes = new Dictionary<Entity, SupplyQuote>();
            for (int y = pad.Y - 1; y <= pad.Y + 1; y++)
                for (int x = pad.X - 1; x <= pad.X + 1; x++)
                {
                    var stance = zone.GetCell(x, y);
                    if (stance == null) continue;
                    for (int sy = y - 1; sy <= y + 1; sy++)
                        for (int sx = x - 1; sx <= x + 1; sx++)
                        {
                            var sourceCell = zone.GetCell(sx, sy);
                            if (!RouteWorkMenu.Visible(sourceCell)) continue;
                            foreach (var pool in sourceCell.Objects)
                            {
                                if (!WorldResourceActions.DisclosedGroundOccupant(pool, zone, sourceCell)) continue;
                                var option = PlanDrain(zone, box, vessels[0], pool, stance, normal);
                                if (option != null && (!quotes.TryGetValue(pool, out var prior) || option.Cost < prior.Cost))
                                    quotes[pool] = option;
                            }
                        }
                }
            return quotes.Values.OrderBy(option => option.Cost).ThenBy(option => option.Pool.ID, StringComparer.Ordinal);
        }

        private List<Cell> OrderLeg(Zone zone, Cell start = null, Entity drained = null)
        {
            bool returning = Phase == PeatClayOrderPhase.Returning;
            var target = returning ? zone.GetCell(PeatWorksCutterSite.RigX, PeatWorksCutterSite.RigY) : zone.GetEntityCell(Box);
            var endpoint = returning ? Home(zone) : Landing(zone);
            return drained == null ? LocalPorterPart.RouteToCell(Buyer, target, zone, cell => cell == endpoint, start)
                : LocalPorterPart.RouteToCellAfterDrain(Buyer, target, zone, cell => cell == endpoint, start, drained);
        }

        private SupplyQuote PlanDrain(Zone zone, Entity box, Entity vessel, Entity pool, Cell stance, List<Cell> normal)
        {
            if (pool?.BlueprintName != LiquidVesselService.PoolBlueprint || stance == null
                || DistanceTo(stance, zone.GetEntityCell(box)) > 1
                || !LocalPorterPart.ClearStep(Buyer, zone, stance)
                || !LiquidVesselService.CanDrainToEmptyVessel(pool, vessel, zone, stance)) return null;
            var onward = OrderLeg(zone, stance, pool);
            if (onward == null || !onward.Contains(zone.GetEntityCell(pool))) return null;
            var approach = LocalPorterPart.RouteToExactCell(Buyer, stance, zone, MaximumSupplyLeg);
            if (approach == null) return null;
            int cost = approach.Count + 1 + onward.Count;
            return cost <= MaximumSupplyLeg && (normal == null || cost < normal.Count)
                ? new SupplyQuote(vessel, pool, stance, approach, cost) : null;
        }

        private bool TrySupplyStop(Zone zone, List<Cell> normal, Func<bool> tripCurrent)
        {
            var box = RouteSupplyBox;
            var pool = RouteSupplyPool;
            var vessel = RouteSupplyVessel;
            bool Current() => SupplyActive(zone) && tripCurrent() && AssignedTo(box, zone) && RouteSupplyPool == pool
                && RouteSupplyVessel == vessel && StoredVesselCurrent(box, vessel, zone);
            if (box == null || !Current() || !EmptyVessel(vessel)) return false;
            var stance = zone.GetCell(RouteSupplyX, RouteSupplyY);
            var plan = PlanDrain(zone, box, vessel, pool, stance, normal);
            if (plan == null) return false;
            if (plan.Approach.Count > 0) return Step(zone, plan.Approach, Current);

            return Execute(tx =>
            {
                const string verb = "PeatWorksRouteDrain";
                bool AtBox() => Current() && zone.GetEntityCell(Buyer) == stance
                    && LocalPorterPart.CanDoLocalWork(Buyer, zone);
                if (!AtBox() || !ClaimParticipants(Buyer, tx) || !tx.TryClaim(box, Buyer, verb)
                    || !LiquidVesselService.TryDrainStoredVessel(Buyer, vessel, pool, zone, AtBox, tx)) return false;
                tx.AfterCommit(() =>
                {
                    SetSupply(default);
                    if (stance.IsVisible && RouteWorkMenu.Visible(zone.GetEntityCell(box)))
                        MessageLog.Add("Ressa fills the flask and opens the shallow crossing.");
                    Diag.Record("ai", "PeatWorksRouteDrain", Buyer, box, new { pool = pool.ID, vessel = vessel.ID, order = OrderID });
                });
                return true;
            });
        }

        private static bool SupplyBoxCurrent(Entity box, Zone zone) => box?.BlueprintName == "CampBox"
            && ExactGround(box, zone) && HeldFixtureActions.IsPlayerHeld(box) && !LocalPorterReservationPart.Blocks(box)
            && box.GetPart<ContainerPart>() is { IsLocked: false, AllowsCleanAccess: true } container && container.ParentEntity == box
            && box.GetPart<PackableFixturePart>()?.Kind == CampKinds.Box && !box.HasEffect<BrokenEffect>()
            && box.GetPart<DestructiblePart>() is not { Gone: true } && box.GetPart<DestructiblePart>()?.HP is not <= 0;

        private static bool EmptyVessel(Entity vessel) => vessel?.GetPart<LiquidVesselPart>() is { Volume: 0, Capacity: > 0 } liquid
            && liquid.ParentEntity == vessel && string.IsNullOrEmpty(liquid.LiquidId);

        private static bool StoredVesselCurrent(Entity box, Entity item, Zone zone) => SupplyBoxCurrent(box, zone)
            && item != null && item.HasTag("Item") && !item.HasPart<ContainerPart>() && !item.HasPart<WaterskinPart>()
            && !LocalPorterReservationPart.Blocks(item) && item.SpatialZone == null
            && item.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Equipped: null } physics
            && physics.ParentEntity == item && physics.InInventory == box
            && (item.GetPart<StackerPart>()?.StackCount ?? 1) == 1
            && box.GetPart<ContainerPart>().Contents.Where(entry => entry?.ID == item.ID).Take(2).ToArray() is { Length: 1 } copies
            && copies[0] == item && !zone.GetReadOnlyEntities().Any(entity => entity.ID == item.ID)
            && !MaterialProcessStock.ListedInGroundedContainer(zone, item, box);

        private static int DistanceTo(Cell a, Cell b) => b == null ? int.MaxValue
            : Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        private static string DirectionFrom(Cell box, Cell pool)
        {
            int x = pool.X - box.X, y = pool.Y - box.Y;
            string horizontal = x == 0 ? "" : $"{Math.Abs(x)} {(x < 0 ? "west" : "east")}";
            string vertical = y == 0 ? "" : $"{Math.Abs(y)} {(y < 0 ? "north" : "south")}";
            return horizontal.Length == 0 ? vertical : vertical.Length == 0 ? horizontal : vertical + ", " + horizontal;
        }
    }
}
