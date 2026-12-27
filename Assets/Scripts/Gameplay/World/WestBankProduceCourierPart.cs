using System;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>A porter who works the west-bank counter's provision order.</summary>
    public sealed class WestBankProduceCourierPart : Part, IPostCommitInventoryActionNotification, IPorterDuty, IDescribeState
    {
        public const int CourierHomeX = 16;
        public const int CourierHomeY = 14;
        public const string CourierId = "morrowfast-owner:west-bank-courier";
        internal const string FieldCourierId = "morrowfast-owner:allotment-courier";
        private const string ComponentId = "west-bank-courier";
        private const string FieldComponentId = "allotment-courier";
        private const string AllotmentNoticeId = "repair-cultivation:allotment-notice";
        private const string Blueprint = "GleanersPorter";
        private static readonly (int x, int y)[] NoticeNeighbors =
        {
            (0, 1), (1, 1), (-1, 1), (1, 0), (-1, 0), (0, -1), (1, -1), (-1, -1)
        };

        public override string Name => "WestBankProduceCourier";
        public Entity Counter;
        public bool Field;
        public bool ReadyToCross;

        bool IPorterDuty.HasActiveDuty => Counter?.GetPart<WestBankProduceOrderPart>()?.HasWorkFor(ParentEntity) == true;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;
        public string DescribeState(DescribeContext context)
            => Field && ParentEntity != null && context.Owner == ParentEntity
                ? Counter?.GetPart<WestBankProduceOrderPart>()?.FieldDirections(ParentEntity, context.Zone ?? ParentEntity.SpatialZone)
                : null;

        [NonSerialized] private bool _advancing;

        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<WestBankProduceCourierPart>() == this
            && WestBankProduceOrderPart.IsCourierCommand(command);
        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction" or "Died" or AIBoredEvent.ID)) return true;
            var courier = ParentEntity;
            if (courier == null || Counter?.GetPart<WestBankProduceOrderPart>() is not { } order
                || (Field ? order.FieldCourier : order.Courier) != courier) return true;
            if (e.ID == "Died")
            {
                if (e.GetParameter<Entity>("Target") == courier) order.OnCourierDied(courier);
                return true;
            }
            if (e.ID != AIBoredEvent.ID) return order.HandleCourierEvent(courier, e);

            if (_advancing || courier.GetPart<MerchantPickupCarrierPart>()?.HasActiveOrder == true
                || courier.SpatialZone is not { } zone) return true;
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
                courier = CreateCourier(factory, counter, field: false);
                if (courier == null) return;
                SetHome(courier, home);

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

        internal static void EnsureFieldCourier(Zone field, Zone town, EntityFactory factory)
        {
            if (field?.ZoneID != RepairCultivationSite.ZoneID || factory?.Blueprints.ContainsKey(Blueprint) != true
                || WestBankProduceOrderPart.AtCounter(town) is not { FieldCourier: null } order) return;

            Entity notice = null;
            foreach (var owner in field.GetReadOnlyEntities())
            {
                if (owner.ID == FieldCourierId) return;
                if (owner.ID != AllotmentNoticeId) continue;
                if (notice != null) return;
                notice = owner;
            }
            foreach (var owner in town.GetReadOnlyEntities())
                if (owner.ID == FieldCourierId) return;

            var noticeCell = notice == null ? null : field.GetEntityCell(notice);
            bool CurrentSite() => noticeCell != null && notice.ID == AllotmentNoticeId
                && notice.GetProperty(RepairCultivationSite.RoleKey) == "notice"
                && WorldResourceActions.Ground(notice, field) && field.GetEntityCell(notice) == noticeCell
                && order.FieldCourier == null && WestBankProduceOrderPart.AtCounter(town) == order
                && WorldResourceActions.Ground(order.ParentEntity, town);
            if (!CurrentSite()) return;

            Entity courier = null;
            try
            {
                courier = CreateCourier(factory, order.ParentEntity, field: true);
                if (courier == null || !CurrentSite()) return;
                var playerEdge = field.GetCell(79, 22);
                var departure = field.GetCell(79, 21);
                foreach (var (x, y) in NoticeNeighbors)
                {
                    var home = field.GetCell(noticeCell.X + x, noticeCell.Y + y);
                    if (!RepairCultivationSite.Bare(home) || !LocalPorterPart.ClearStep(courier, field, home)
                        || LocalPorterPart.RouteToCell(courier, playerEdge, field, cell => cell == departure, plannedStart: home) == null)
                        continue;

                    SetHome(courier, home);
                    if (!field.AddEntity(courier, home.X, home.Y) || field.GetEntityCell(courier) != home || !CurrentSite()) return;
                    order.FieldCourier = courier;
                    ZoneRenderHooks.MarkCellDirty(home, "WestBankFieldCourierPlaced");
                    Diag.Record("worldgen", "WestBankFieldCourierPlaced", courier, notice,
                        new { x = home.X, y = home.Y, departureX = departure.X, departureY = departure.Y });
                    return;
                }
            }
            catch (Exception error)
            {
                Diag.Record("worldgen", "WestBankFieldCourierPlacementRefused", target: courier,
                    payload: new { error = error.GetType().Name });
            }
            finally
            {
                if (courier?.SpatialZone == field && order.FieldCourier != courier) field.RemoveEntity(courier);
            }
        }

        private static Entity CreateCourier(EntityFactory factory, Entity counter, bool field)
        {
            var courier = factory.CreateEntity(Blueprint);
            if (courier?.HasTag("Creature") != true || !courier.HasPart<BrainPart>()
                || courier.GetPart<RenderPart>() is not { } render || courier.GetPart<ExaminablePart>() is not { } examine
                || courier.GetPart<LocalPorterPart>() is not { } originalRole) return null;

            courier.ID = field ? FieldCourierId : CourierId;
            courier.SetTag("Faction", "Stillcord");
            courier.RemovePart(originalRole);
            courier.AddPart(new MorrowfastPropPart { ComponentId = field ? FieldComponentId : ComponentId });
            courier.AddPart(new WestBankProduceCourierPart { Counter = counter, Field = field });
            render.DisplayName = field ? "Nell Barrow" : "Mira Reed";
            examine.Text = field ? "Nell carries allotment produce to Pell’s counter in Morrowfast."
                : "Mira brings food from the western plots to Pell’s counter. She can take one raw hearthbulb.";
            return courier;
        }

        private static void SetHome(Entity courier, Cell home)
        {
            var brain = courier.GetPart<BrainPart>();
            brain.CurrentZone = home.ParentZone;
            brain.StartingCellX = home.X;
            brain.StartingCellY = home.Y;
            brain.Rng = new Random(7183 + home.X * 97 + home.Y);
        }
    }
}
