using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Pell's single funded provision order and the counter's exact receipt.</summary>
    public sealed class WestBankProduceOrderPart : Part, IPostCommitInventoryActionNotification, IDescribeState, IMenuStatus
    {
        public const string PostID = "morrowfast-west-bank-produce";
        private const string SellPrefix = "WestBankProduceSell:";
        private const string SellAction = "WestBankSellHearthbulb";
        private const string Crop = "Hearthbulb";
        private const string Cooked = "RoastedHearthbulb";
        private const int Price = 8;
        private const int X = 22;
        private const int Y = 14;

        public override string Name => "WestBankProduceOrder";
        public int Budget;
        public Entity PaidSeller;
        public Entity ReceivedCrop;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;
        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(SellPrefix, StringComparison.Ordinal) == true;
        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        internal static void EnsurePost(Zone zone, EntityFactory factory, MorrowfastSceneStatePart state)
        {
            if (state == null || state.WestBankProducePostPlaced || factory == null
                || zone?.ZoneID != MorrowfastSceneRuntime.ZoneID || MorrowfastSceneRuntime.GetState(zone) != state
                || !factory.Blueprints.ContainsKey("Signpost")) return;
            var cell = zone.GetCell(X, Y);
            bool Clear() => !cell.BlocksMovement()
                && cell.Objects.All(owner => owner.HasTag(MorrowfastSceneRuntime.TerrainTag) && !owner.HasPart<LiquidPoolPart>())
                && !zone.GetReadOnlyEntities().Any(owner => owner.ID == PostID);
            if (!Clear()) return;

            Entity post = null;
            try
            {
                post = factory.CreateEntity("Signpost");
                if (post?.GetPart<PhysicsPart>() is not { Takeable: false } physics
                    || post.GetPart<RenderPart>() is not { } render || post.GetPart<ExaminablePart>() is not { } examine) return;
                post.ID = PostID;
                physics.Solid = false;
                if (post.GetPart<RegionalSignpostPart>() is { } directionSign) post.RemovePart(directionSign);
                render.DisplayName = "west-bank produce counter";
                render.RenderLayer = 7;
                examine.Text = "Pell keeps this counter on the near side of the bridge for provisions from the western plots.";
                post.AddPart(new InventoryPart { MaxWeight = 1 });
                post.AddPart(new WestBankProduceOrderPart { Budget = Price });
                if (Clear() && zone.AddEntity(post, X, Y) && zone.GetEntityCell(post) == cell)
                    state.WestBankProducePostPlaced = true;
            }
            catch (Exception error)
            {
                Diag.Record("worldgen", "WestBankProducePostRefused", target: post,
                    payload: new { error = error.GetType().Name });
            }
            finally
            {
                if (!state.WestBankProducePostPlaced && post?.SpatialZone == zone) zone.RemoveEntity(post);
            }
        }

        public string DescribeState(DescribeContext context)
        {
            if (ReceivedCrop != null && PaidSeller != null) return "Pell’s order is filled. The hearthbulb is held here for The Dry Hem.";
            if (!Open(context.Zone)) return "Pell’s produce order is unavailable.";
            return $"Pell will pay {Price} drams for one raw hearthbulb.";
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines) => lines.Add(DescribeState(context));

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction")) return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (!AtPost(actor, zone)) return true;
            if (e.ID == "GetInventoryActions")
            {
                if (!Open(zone)) return true;
                var actions = e.GetParameter<InventoryActionList>("Actions");
                var crop = OfferedCrop(actor, zone);
                if (crop == null)
                    actions?.AddDisabled(SellAction, "sell one hearthbulb", "west-bank-bulb-unavailable",
                        "Carry one raw hearthbulb and have room for the payment.", 'v', 45);
                else
                    actions?.AddActionWithHint(SellAction, $"sell one hearthbulb ({Price} drams)", Key(actor, crop),
                        "Pell buys one raw bulb for The Dry Hem. You keep any others.", 'v', 45, time: ActionTime.OneAction);
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (!OwnsInventoryReceipt(command)) return true;
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            e.Handled = tx != null && Accept(actor, zone, command, tx);
            return !e.Handled;
        }

        private bool Accept(Entity seller, Zone zone, string command, InventoryTransaction tx)
        {
            var crop = OfferedCrop(seller, zone);
            if (crop == null || command != Key(seller, crop) || !tx.TryClaim(ParentEntity, seller, command)
                || !tx.TryClaim(crop, seller, command)) return false;
            var pack = seller.GetPart<InventoryPart>();
            var stock = ParentEntity.GetPart<InventoryPart>();
            var context = new InventoryContext(seller, zone);
            if (Count(crop) > 1)
            {
                var split = new SeparateOneCommand(crop);
                if (!split.Execute(context, tx).Success) return false;
                crop = split.SeparatedItem;
            }
            if (!Open(zone) || !AtPost(seller, zone) || seller.GetPart<InventoryPart>() != pack
                || !IsRawBulb(crop) || !WorldResourceActions.Carried(seller, crop)
                || !tx.TryClaim(crop, seller, command)) return false;
            var source = InventoryTransferSnapshot.Capture(pack);
            var destination = InventoryTransferSnapshot.Capture(stock, crop);
            tx.Do(null, source.Restore);
            tx.Do(null, destination.Restore);
            if (!source.Apply(() => pack.RemoveObject(crop))
                || !destination.Apply(() => stock.AddRetrievedObject(crop))) return false;
            source.WatchChangedOwners(tx);
            destination.WatchChangedOwners(tx);
            tx.Do(() => { Budget = 0; PaidSeller = seller; ReceivedCrop = crop; },
                () => { Budget = Price; PaidSeller = null; ReceivedCrop = null; });
            tx.DeferCurrencyCredit(seller, Price);
            tx.BeforeCommit(() => AtPost(seller, zone) && BuyerPresent(zone) && seller.GetPart<InventoryPart>() == pack
                && ParentEntity.GetPart<InventoryPart>() == stock && stock.Objects.Count == 1
                && stock.EquippedItems.Count == 0 && stock.Objects[0] == crop && WorldResourceActions.Carried(ParentEntity, crop)
                && IsRawBulb(crop) && Budget == 0 && PaidSeller == seller && ReceivedCrop == crop);
            tx.AfterCommit(() =>
            {
                MessageLog.Add($"You leave one hearthbulb for The Dry Hem and receive {Price} drams.");
                Diag.Record("event", "WestBankProduceReceived", seller, ParentEntity, new { item = crop.ID, drams = Price });
            });
            return true;
        }

        private bool AtPost(Entity actor, Zone zone) => actor?.HasTag("Player") == true
            && RouteWorkMenu.ActorReady(actor, zone) && ParentEntity?.ID == PostID
            && ParentEntity.GetPart<WestBankProduceOrderPart>() == this && MorrowfastSceneRuntime.GetState(zone)?.WestBankProducePostPlaced == true
            && WorldResourceActions.Nearby(actor, ParentEntity, zone) && zone.GetEntityPosition(ParentEntity) == (X, Y)
            && zone.GetReadOnlyEntities().Count(owner => owner.ID == PostID) == 1
            && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone);

        private static bool BuyerPresent(Zone zone) =>
            LocalGatheringClaims.Alive(MorrowfastSceneRuntime.FindOwner(zone, "western-shopkeeper"));

        private bool Open(Zone zone) => Budget == Price && PaidSeller == null && ReceivedCrop == null && BuyerPresent(zone)
            && ParentEntity.GetPart<InventoryPart>() is { } stock && stock.Objects.Count == 0 && stock.EquippedItems.Count == 0;

        private Entity OfferedCrop(Entity actor, Zone zone)
        {
            if (!Open(zone) || TradeSystem.GetDrams(actor) > int.MaxValue - Price) return null;
            var pack = actor.GetPart<InventoryPart>();
            return pack?.Objects.FirstOrDefault(crop => IsRawBulb(crop) && pack.CanConsumeOne(crop)
                && !LocalPorterReservationPart.Blocks(crop) && WorldResourceActions.Carried(actor, crop, false)
                && (Count(crop) == 1 || new SeparateOneCommand(crop).Validate(new InventoryContext(actor, zone)).IsValid));
        }

        private static bool IsRawBulb(Entity item) => item?.BlueprintName == Crop
            && item.GetPart<FoodPart>() != null && item.GetPart<CookablePart>()?.Into == Cooked
            && item.GetPart<PhysicsPart>()?.Weight == 1;

        private static int Count(Entity crop) => crop.GetPart<StackerPart>()?.StackCount ?? 1;
        private static string Key(Entity seller, Entity crop) => $"{SellPrefix}{seller.ID}:{crop.ID}:{Count(crop)}";
    }
}
