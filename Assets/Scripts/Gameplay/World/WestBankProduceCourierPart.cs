using System;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>The Dry Hem runner who works the west-bank counter's provision order.</summary>
    public sealed class WestBankProduceCourierPart : Part, IPostCommitInventoryActionNotification
    {
        public const int CourierHomeX = 16;
        public const int CourierHomeY = 14;
        public const string CourierId = "morrowfast-owner:west-bank-courier";
        private const string ComponentId = "west-bank-courier";
        private const string Blueprint = "GleanersPorter";

        public override string Name => "WestBankProduceCourier";
        public Entity Counter;

        [NonSerialized] private bool _advancing;

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<WestBankProduceCourierPart>() == this
            && WestBankProduceOrderPart.IsCourierCommand(command);
        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction" or "Died" or AIBoredEvent.ID)) return true;
            var courier = ParentEntity;
            if (courier == null || Counter?.GetPart<WestBankProduceOrderPart>() is not { } order
                || order.Courier != courier) return true;
            if (e.ID == "Died")
            {
                if (e.GetParameter<Entity>("Target") == courier) order.OnCourierDied(courier);
                return true;
            }
            if (e.ID != AIBoredEvent.ID) return order.HandleCourierEvent(courier, e);

            if (_advancing || courier.SpatialZone is not { } zone) return true;
            _advancing = true;
            try
            {
                if (!order.TryAdvanceCourier(courier, zone)) return true;
                e.Handled = true;
                return false;
            }
            finally { _advancing = false; }
        }

        internal static void EnsureCourier(Zone zone, EntityFactory factory, MorrowfastSceneStatePart state)
        {
            if (state?.WestBankProducePostPlaced != true || !MorrowfastSceneRuntime.IsActive(zone)
                || MorrowfastSceneRuntime.GetState(zone) != state || state.WasRemoved(ComponentId)
                || factory?.Blueprints.ContainsKey(Blueprint) != true) return;

            var counterCell = zone.GetCell(22, 14);
            Entity counter = null;
            foreach (var owner in counterCell.Objects)
            {
                if (owner.ID != WestBankProduceOrderPart.PostID) continue;
                if (counter != null) return;
                counter = owner;
            }
            var order = counter?.GetPart<WestBankProduceOrderPart>();
            var home = zone.GetCell(CourierHomeX, CourierHomeY);
            bool CurrentCounter() => order != null && order.ParentEntity == counter && order.Courier == null
                && counter.ID == WestBankProduceOrderPart.PostID
                && counter.GetPart<WestBankProduceOrderPart>() == order && WorldResourceActions.Ground(counter, zone)
                && zone.GetEntityCell(counter) == counterCell;
            bool ClearHome()
            {
                if (home.BlocksMovement() || zone.TileState.Get(CourierHomeX, CourierHomeY) is { IsEmpty: false }) return false;
                bool dryGround = false;
                foreach (var owner in home.Occupants)
                {
                    if (!owner.HasTag(MorrowfastSceneRuntime.TerrainTag) || owner.HasPart<LiquidPoolPart>()) return false;
                    dryGround = true;
                }
                if (!dryGround) return false;
                foreach (var owner in zone.GetReadOnlyEntities())
                    if (owner.ID == CourierId || (owner.ID == WestBankProduceOrderPart.PostID && owner != counter)) return false;
                return true;
            }
            if (!CurrentCounter() || !ClearHome()) return;

            Entity courier = null;
            try
            {
                courier = factory.CreateEntity(Blueprint);
                if (courier?.HasTag("Creature") != true || courier.GetPart<BrainPart>() is not { } brain
                    || courier.GetPart<RenderPart>() is not { } render || courier.GetPart<ExaminablePart>() is not { } examine
                    || courier.GetPart<LocalPorterPart>() is not { } originalRole) return;
                courier.ID = CourierId;
                courier.SetTag("Faction", "Stillcord");
                courier.RemovePart(originalRole);
                courier.AddPart(new MorrowfastPropPart { ComponentId = ComponentId });
                courier.AddPart(new WestBankProduceCourierPart { Counter = counter });
                render.DisplayName = "Mira Reed";
                examine.Text = "Mira brings food from the western plots to Pell’s counter. She can take one raw hearthbulb.";
                brain.CurrentZone = zone;
                brain.StartingCellX = CourierHomeX;
                brain.StartingCellY = CourierHomeY;
                brain.Rng = new Random(7183 + CourierHomeX * 97 + CourierHomeY);

                if (!CurrentCounter() || !ClearHome() || !zone.AddEntity(courier, CourierHomeX, CourierHomeY)
                    || zone.GetEntityCell(courier) != home || !CurrentCounter()) return;
                order.Courier = courier;
                if (state.Owners != null) state.Owners[ComponentId] = courier;
                ZoneRenderHooks.MarkCellDirty(home, "WestBankProduceCourierPlaced");
                Diag.Record("worldgen", "WestBankProduceCourierPlaced", courier, counter);
            }
            catch (Exception error)
            {
                Diag.Record("worldgen", "WestBankProduceCourierPlacementRefused", target: courier,
                    payload: new { error = error.GetType().Name });
            }
            finally
            {
                if (courier?.SpatialZone == zone && order.Courier != courier) zone.RemoveEntity(courier);
            }
        }
    }
}
