using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace CavesOfOoo.Core
{
    public sealed partial class LiquidSettlingPart
    {
        public const string SurfaceBakeCommand = "BakeSurfaceClay|";

        private abstract class BakeFeed
        {
            internal readonly Entity Owner;
            internal readonly int Volume;
            protected BakeFeed(Entity owner, int volume) { Owner = owner; Volume = volume; }
            internal abstract string Location { get; }
            internal abstract bool Current(int expected);
            internal abstract void Debit(int left);
            internal abstract void Refund();
            internal virtual void Publish() { }
        }

        private sealed class FlaskBakeFeed : BakeFeed
        {
            private readonly Entity actor;
            private readonly LiquidVesselPart vessel;
            private readonly int capacity;
            private readonly Func<bool> identity;

            internal FlaskBakeFeed(Entity actor, Entity owner, LiquidVesselPart vessel) : base(owner, vessel.Volume)
            {
                this.actor = actor;
                this.vessel = vessel;
                capacity = vessel.Capacity;
                identity = RouteWorkMenu.Identity(owner);
            }

            internal override string Location => "flask";
            internal override bool Current(int expected) => identity() && WorldResourceActions.Carried(actor, Owner)
                && Owner.GetPart<LiquidVesselPart>() == vessel && vessel.Capacity == capacity
                && vessel.Volume == expected && vessel.LiquidId == (expected == 0 ? "" : Feed);

            internal override void Debit(int left)
            {
                vessel.Volume = left;
                vessel.LiquidId = left == 0 ? "" : Feed;
            }

            internal override void Refund()
            {
                if (Owner.GetPart<LiquidVesselPart>() != vessel || vessel.ParentEntity != Owner
                    || !(vessel.LiquidId == Feed || vessel.Volume == 0 && string.IsNullOrEmpty(vessel.LiquidId))) return;
                vessel.Volume = WaterQuantityUndo.Restore(vessel.Volume, -ClayRatio, vessel.Capacity);
                if (vessel.Volume > 0) vessel.LiquidId = Feed;
            }
        }

        // Inventory action strings can outlive a menu. A loaded or replaced entity with the
        // same saved ID must receive a fresh quote. Keys do not retain retired world entities.
        private sealed class SurfaceIdentity { internal readonly string Token = Guid.NewGuid().ToString("N"); }
        private static readonly ConditionalWeakTable<Entity, SurfaceIdentity> SurfaceIdentities = new();
        private static string SurfaceToken(Entity owner) => SurfaceIdentities.GetValue(owner, _ => new SurfaceIdentity()).Token;

        private sealed class SurfaceBakeFeed : BakeFeed
        {
            private readonly Zone zone;
            private readonly Entity still;
            private readonly Entity actor;
            private readonly Cell bank;
            private readonly Cell sourceCell;
            private readonly LiquidPoolPart pool;
            private readonly PackableFixturePart kit;
            private readonly int placement;
            private readonly Func<bool> identity;
            internal readonly string Side;

            internal SurfaceBakeFeed(Entity actor, Entity still, Zone zone, Cell bank, Cell sourceCell, Entity source,
                LiquidPoolPart pool, string side) : base(source, pool.Volume)
            {
                this.actor = actor;
                this.still = still;
                this.zone = zone;
                this.bank = bank;
                this.sourceCell = sourceCell;
                this.pool = pool;
                kit = still.GetPart<PackableFixturePart>();
                placement = kit.PlacementSerial;
                identity = RouteWorkMenu.Identity(source);
                Side = side;
            }

            internal string Command(Entity fire) => fire == null ? null : FormattableString.Invariant(
                $"{SurfaceBakeCommand}{SurfaceToken(actor)}|{SurfaceToken(still)}|{placement}|{bank.X},{bank.Y}|{Side}|{SurfaceToken(Owner)}|{Volume}|{SurfaceToken(fire)}");
            internal override string Location => "surface pool";

            internal override bool Current(int expected) => identity() && zone.GetEntityCell(still) == bank
                && SurfaceStill(still, zone, bank) && still.GetPart<PackableFixturePart>() == kit && kit.PlacementSerial == placement
                && zone.GetEntityCell(Owner) == sourceCell && Owner.GetPart<LiquidPoolPart>() == pool
                && pool.Volume == expected && LiquidVesselService.IsSurfaceBakeSource(zone, Owner, bank);

            internal override void Debit(int left) => pool.Volume = left;
            internal override void Refund()
            {
                if (Owner.GetPart<LiquidPoolPart>() == pool && pool.ParentEntity == Owner && pool.LiquidId == Feed && pool.Volume >= 0)
                    pool.Volume = WaterQuantityUndo.Restore(pool.Volume, -ClayRatio);
            }

            internal override void Publish() => LiquidVesselService.PublishCommittedPoolDraw(zone, Owner, pool, sourceCell);
        }

        private static bool SurfaceStill(Entity still, Zone zone, Cell cell) => still?.BlueprintName == "CampStill"
            && still.GetPart<PackableFixturePart>() is { Kind: CampKinds.Still, SetTick: >= 0 }
            && still.GetPart<InstallablePart>() is { Mode: InstallablePart.Portable, State: InstallablePart.Installed }
            && still.GetPart<PhysicsPart>() is { Takeable: false }
            && !still.HasEffect<BrokenEffect>() && !still.HasEffect<FrozenEffect>()
            && WorldResourceActions.DisclosedGroundOccupant(still, zone, cell);

        private static readonly (int X, int Y, string Side)[] StillSides =
            { (0, -1, "north"), (1, 0, "east"), (0, 1, "south"), (-1, 0, "west") };

        private IEnumerable<SurfaceBakeFeed> SurfaceFeeds(Entity actor, Zone zone)
        {
            var still = ParentEntity;
            var bank = zone?.GetEntityCell(still);
            if (actor == null || bank == null || !SurfaceStill(still, zone, bank)) yield break;
            foreach (var (x, y, side) in StillSides)
            {
                var cell = zone.GetCell(bank.X + x, bank.Y + y);
                if (cell?.IsVisible != true || !cell.Explored) continue;
                foreach (var source in cell.Objects)
                {
                    if (source.GetPart<LiquidPoolPart>() is not { Volume: > 0, LiquidId: Feed } pool
                        || !LiquidVesselService.IsSurfaceBakeSource(zone, source, bank)) continue;
                    yield return new SurfaceBakeFeed(actor, still, zone, bank, cell, source, pool, side);
                }
            }
        }

        private string DescribeSurface(DescribeContext context)
        {
            var zone = context.Zone ?? ParentEntity?.SpatialZone;
            if (context.Viewer == null || zone == null || !SurfaceStill(ParentEntity, zone, zone.GetEntityCell(ParentEntity))) return null;
            var surfaces = SurfaceFeeds(context.Viewer, zone)
                .Select(source => $"{source.Volume} mire at the {source.Side} side").ToArray();
            return surfaces.Length == 0 ? "The still's low intake opens at ground level on all four sides."
                : "At the low intake: " + string.Join(", ", surfaces) + $". One firing takes {ClayRatio} mire and {ClayFuel} fuel.";
        }

        private void AddSurfaceRows(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (AlchemyStillPart.Factory == null || !WorldResourceActions.Nearby(actor, ParentEntity, zone)) return;
            (Entity Fire, string Code, string Reason)? heat = null;
            foreach (var source in SurfaceFeeds(actor, zone))
            {
                string label = $"bake {ClayRatio} surface mire from the {source.Side} side to 1 fire clay";
                if (source.Volume < ClayRatio)
                {
                    actions.AddDisabled("BakeClay", label, "too_little", $"The pool holds {source.Volume} mire. Firing takes {ClayRatio}.", '\0', 8);
                    continue;
                }
                heat ??= BakingHeat(zone, FindNaturalHeat(zone));
                var offer = heat.Value;
                string reason = offer.Reason ?? BakingRoom(actor.GetPart<InventoryPart>());
                if (reason != null) actions.AddDisabled("BakeClay", label, offer.Code ?? "no_room", reason, '\0', 8);
                else
                {
                    int left = source.Volume - ClayRatio;
                    string remainder = left == 0 ? "The pool empties." : $"{left} mire stays in the pool.";
                    actions.AddActionWithHint("BakeClay", label, source.Command(offer.Fire),
                        FuelQuote(zone, offer.Fire, ClayFuel) + " " + remainder, '\0', 8, false, ActionTime.OneAction);
                }
            }
        }
    }
}
