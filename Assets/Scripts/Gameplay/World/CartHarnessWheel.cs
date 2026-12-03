using System;
using System.Collections.Generic;
using System.Linq;

namespace CavesOfOoo.Core
{
    public sealed partial class CartHarnessPart
    {
        public const string WheelPrefix = "ReleaseCartWheel|";
        public Entity Strongbox;
        public int WheelX, WheelY;
        public bool WheelReleased;

        // The builder supplies only the objects it actually created in this placement.
        // An already-visited cart cannot identify its box from their positions alone.
        void BindWheel(Zone zone, IReadOnlyList<Entity> placed)
        {
            var (x, y) = zone.GetEntityPosition(ParentEntity);
            var boxes = placed.Where(e => e?.BlueprintName == "StrongBox").ToArray();
            if (boxes.Length != 1) return;
            var box = boxes[0];
            if (zone.GetEntityPosition(box) != (x, y + 1) || !WorldResourceActions.Ground(box, zone)
                || string.IsNullOrEmpty(box.ID) || string.IsNullOrEmpty(ParentEntity.ID) || box.ID == ParentEntity.ID
                || box.HasPart<CartWheelClaspPart>() || box.GetPart<LockPart>() is not { IsLocked: true, KeyId: "iron" }
                || box.GetPart<ContainerPart>() is not { Locked: false, NeedsRepair: false }) return;
            box.AddPart(new CartWheelClaspPart { Cart = ParentEntity, OriginalPair = PairKey(ParentEntity, box) });
            if (ParentEntity.GetPart<ExaminablePart>() is { } description)
                description.Description = "A two-wheeled cart lies on its side, its axle snapped clean at the hub. The shafts are empty.";
            Strongbox = box;
            WheelX = x;
            WheelY = y;
        }

        static string PairKey(Entity cart, Entity box) => cart.ID + "|" + box.ID;

        bool PairPresent(Zone zone)
        {
            var cart = ParentEntity;
            var box = Strongbox;
            return box != null && Current(zone) && box.BlueprintName == "StrongBox" && box.ID != cart.ID
                && box.GetPart<CartWheelClaspPart>() is { } link && link.ParentEntity == box && link.Cart == cart
                && link.OriginalPair == PairKey(cart, box) && WorldResourceActions.Ground(box, zone)
                && !box.Parts.OfType<DestructiblePart>().Any(part => part.Gone || part.HP <= 0)
                && zone.GetEntityPosition(cart) == (WheelX, WheelY) && zone.GetEntityPosition(box) == (WheelX, WheelY + 1)
                && WorldResourceActions.ExactGround(zone, cart.ID) == cart && WorldResourceActions.ExactGround(zone, box.ID) == box;
        }

        bool PairVisible(Zone zone) => Strongbox != null && zone != null
            && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone.GetEntityCell(ParentEntity))
            && WorldResourceActions.DisclosedGroundOccupant(Strongbox, zone, zone.GetEntityCell(Strongbox)) && PairPresent(zone);

        bool AxleCool() => !ParentEntity.HasEffect<BurningEffect>() && ParentEntity.GetPart<ThermalPart>() is { } heat
            && heat.Temperature <= heat.AmbientTemperature && heat.Temperature < heat.FlameTemperature;

        string DescribeWheel(DescribeContext context)
        {
            var zone = context.Zone ?? ParentEntity.SpatialZone;
            if (Strongbox == null || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone?.GetEntityCell(ParentEntity))) return null;
            if (WheelReleased) return "The wheel has dropped off the broken axle.";
            if (!PairVisible(zone)) return null;
            if (Strongbox.GetPart<LockPart>() is not { KeyId: "iron" } clasp) return null;
            if (!clasp.IsLocked) return "The iron lock on the strongbox beneath the wheel is already open.";
            if (!Cut && !Charred) return "The harness holds a wheel above the strongbox clasp. Trimming the strap would free the wheel.";
            if (ParentEntity.HasEffect<BurningEffect>())
                return "The wheel hangs loose above the strongbox. Douse the cart before it burns away.";
            return AxleCool() ? "The loose wheel rests on the broken axle above the strongbox. Push it off to break the clasp."
                : "The wheel hangs loose above the strongbox. The axle is still too hot to touch.";
        }

        RouteWorkMenu.Entry WheelChoice(Entity actor, Zone zone)
        {
            if (WheelReleased || !(Cut || Charred) || Strongbox == null || !RouteWorkMenu.ActorReady(actor, zone)
                || !AxleCool() || !PairVisible(zone) || TurnManager.Active == null) return null;
            var cart = ParentEntity;
            var box = Strongbox;
            var clasp = box.GetPart<LockPart>();
            var store = box.GetPart<ContainerPart>();
            if (clasp is not { KeyId: "iron", IsLocked: true } || store is not { Locked: false, NeedsRepair: false }) return null;
            var origin = zone.GetEntityCell(actor);
            var cell = zone.GetEntityCell(cart);
            var clock = TurnManager.Active;
            int tick = clock.TickCount;
            if (SpatialQuery.Distance(zone, actor, cart) != 1 || origin.BlocksMovement(actor)) return null;
            var sameCart = RouteWorkMenu.Identity(cart);
            var sameBox = RouteWorkMenu.Identity(box);
            bool CurrentWork() => Strongbox == box && sameCart() && sameBox() && PairVisible(zone) && (Cut || Charred)
                && AxleCool() && RouteWorkMenu.ActorReady(actor, zone) && zone.GetEntityCell(actor) == origin
                && !origin.BlocksMovement(actor) && TurnManager.Active == clock && clock.TickCount == tick
                && clasp.KeyId == "iron" && !store.Locked && !store.NeedsRepair
                && !LocalPorterReservationPart.Blocks(box) && !MaterialProcessService.IsProtected(box);
            bool Before() => !WheelReleased && clasp.IsLocked && CurrentWork();
            bool settled = false;
            bool Valid() => settled ? WheelReleased && !clasp.IsLocked && CurrentWork() : Before();

            return new RouteWorkMenu.Entry
            {
                Actor = actor, Zone = zone, Cell = cell, Key = WheelPrefix + PairKey(cart, box), Claims = new[] { box },
                Label = "Release the wheel onto the strongbox", Hint = "Push the wheel off the broken axle. Its weight will break the clasp.",
                Before = Before, After = Valid,
                Apply = tx =>
                {
                    if (!Before()) return false;
                    // Keep the box locked through all vetoable action events. A nested Take
                    // claims the contents independently and must never see speculative access.
                    tx.ApplyAtCommit(() =>
                    {
                        if (!Before()) throw new InvalidOperationException("The cart or strongbox moved.");
                        WheelReleased = true;
                        clasp.IsLocked = false;
                        settled = true;
                    }, () =>
                    {
                        if (!settled) return;
                        WheelReleased = false;
                        clasp.IsLocked = true;
                        settled = false;
                    });
                    return true;
                },
                Publish = () =>
                {
                    ZoneRenderHooks.MarkCellDirty(cell, "Fallen cart wheel released");
                    ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(box), "Strongbox clasp broken");
                    MessageLog.Add("The wheel drops from the broken axle and bends the strongbox clasp open.");
                }
            };
        }
    }

    /// <summary>The original iron clasp struck by this cart's wheel.</summary>
    public sealed class CartWheelClaspPart : Part, IDescribeState
    {
        public override string Name => "CartWheelClasp";
        public Entity Cart;
        public string OriginalPair;
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 38;

        public string DescribeState(DescribeContext context)
        {
            var zone = context.Zone ?? ParentEntity?.SpatialZone;
            return zone != null && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, zone.GetEntityCell(ParentEntity))
                && Cart?.GetPart<CartHarnessPart>() is { WheelReleased: true } wheel && wheel.Strongbox == ParentEntity
                ? "The wheel left a deep dent in this strongbox's iron clasp." : null;
        }
    }
}
