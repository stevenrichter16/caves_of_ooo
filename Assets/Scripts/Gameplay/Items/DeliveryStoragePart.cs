using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>Admits suitable clay to a parcel, a handover shelf, or public loose storage.</summary>
    public sealed class DeliveryStoragePart : Part, IPostCommitInventoryActionNotification, IDescribeQuickWorldState, IMenuStatus
    {
        public override string Name => "DeliveryStorage";
        public bool ReceivesParcels;
        public bool AcceptsLooseStock;
        public bool ContentsWithdrawn;
        public int MeasureCapacity = Measures;

        private const int Measures = 2;
        private const string TakeOnePrefix = "TakeOneLooseClay|";
        private const string PackOnePrefix = "PackOneClay|";
        private bool IsFixed => ReceivesParcels || AcceptsLooseStock;
        private bool SingleMeasureParcel => !IsFixed && MeasureCapacity == 1;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 25;

        public string DescribeState(DescribeContext context) => IsFixed && context?.Owner == ParentEntity
            ? GleanersClayBuyerPart.HandoffAt(ParentEntity, context.Viewer, context.Zone, context.Cell) : null;

        public void AppendMenuStatus(DescribeContext context, System.Collections.Generic.List<string> lines)
        {
            if (DescribeState(context) is string hint) lines.Add(hint);
        }

        public bool OwnsInventoryReceipt(string command) => AcceptsLooseStock && command?.StartsWith(TakeOnePrefix, StringComparison.Ordinal) == true
            || SingleMeasureParcel && command?.StartsWith(PackOnePrefix, StringComparison.Ordinal) == true;
        public bool NotifyAfterCommit(string command) => OwnsInventoryReceipt(command);

        public override bool HandleEvent(GameEvent e)
        {
            if (!AcceptsLooseStock && !SingleMeasureParcel) return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (e.ID == "GetInventoryActions")
            {
                if (SingleMeasureParcel)
                    AddPackOneRows(actor, zone, e.GetParameter<InventoryActionList>("Actions"));
                else if (SingleStack(actor, zone, out _) is { } stock)
                    e.GetParameter<InventoryActionList>("Actions")?.AddActionWithHint("Take one measure",
                        $"take one measure of {InventoryPart.GetUnitDisplayName(stock)}", TakeOneQuote(actor, stock),
                        $"{HandlingService.GetWeight(stock)} lb. Take one of two and leave one here.", '\0', 23, time: ActionTime.OneAction);
            }
            string command = e.GetStringParameter("Command");
            if (e.ID != "InventoryAction" || !OwnsInventoryReceipt(command)) return true;
            var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            e.Handled = SingleMeasureParcel ? TryPackOne(actor, zone, command, tx) : TryTakeOne(actor, zone, command, tx);
            return !e.Handled;
        }

        private bool EmptyReachableParcel(Entity actor, Zone zone) => SingleMeasureParcel && CanReach(actor, zone)
            && !ParentEntity.HasPart<ContainedLiquidSourcePart>() && !LocalPorterReservationPart.Blocks(ParentEntity)
            && ReadMeasures(zone) == 0;

        private static MaterialProcessTemplate PackSourceTemplate(Entity actor, Zone zone, Entity stock)
        {
            if (!PreparationActions.Carried(actor, stock) || !Unique(stock, actor.GetPart<InventoryPart>().Objects)
                || LocalPorterReservationPart.Blocks(stock) || ReadMeasure(stock, zone) != Measures
                || stock.GetPart<StackerPart>()?.CanSplit() != true || zone.GetReadOnlyEntities().Any(e => e.ID == stock.ID))
                return null;
            var factory = WorldLocationContext.For(zone)?.Factory ?? HarvestablePart.Factory;
            var template = MaterialProcessTemplate.Capture(factory, stock.BlueprintName);
            return template?.Matches(stock, allowClayStamp: true) == true ? template : null;
        }

        private string PackOneQuote(Entity actor, Zone zone, Entity stock)
        {
            var (x, y) = zone.GetEntityPosition(ParentEntity);
            return $"{PackOnePrefix}{ParentEntity.ID}|{x}|{y}|{actor.ID}|{stock.ID}|{stock.BlueprintName}|{ConnectedClayProvenance.Mask(stock, LocalGatheringClaims.WorldKeyFor(zone))}";
        }

        private void AddPackOneRows(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !EmptyReachableParcel(actor, zone)) return;
            foreach (var clay in actor.GetPart<InventoryPart>().Objects)
            {
                if (PackSourceTemplate(actor, zone, clay) == null) continue;
                actions.AddActionWithHint("Pack one measure", $"pack one measure of {InventoryPart.GetUnitDisplayName(clay)}",
                    PackOneQuote(actor, zone, clay), "Put one of the two carried measures in this box. Keep the other in your pack.",
                    '\0', 24, time: ActionTime.Free);
            }
        }

        private bool TryPackOne(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null || !EmptyReachableParcel(actor, zone)) return false;
            var parcel = ParentEntity;
            var container = parcel.GetPart<ContainerPart>();
            var parcelCell = zone.GetEntityCell(parcel);
            var actorCell = zone.GetEntityCell(actor);
            var pack = actor.GetPart<InventoryPart>();
            var stock = pack.Objects.FirstOrDefault(item => item != null && PackOneQuote(actor, zone, item) == command);
            var template = PackSourceTemplate(actor, zone, stock);
            var original = template?.Snapshot(stock, allowClayStamp: true);
            if (original == null || !tx.TryClaim(parcel, actor, command)) return false;

            string world = LocalGatheringClaims.WorldKeyFor(zone);
            int marks = ConnectedClayProvenance.Mask(stock, world);
            var context = new InventoryContext(actor, zone);
            var split = new SeparateOneCommand(stock, announce: false);
            if (!split.Execute(context, tx).Success || !original.MatchesAfterPayment(1) || !EmptyReachableParcel(actor, zone)
                || zone.GetEntityCell(parcel) != parcelCell || zone.GetEntityCell(actor) != actorCell) return false;
            var unit = split.SeparatedItem;
            var prepared = template.Snapshot(unit, allowClayStamp: true);
            if (prepared == null || (ConnectedClayProvenance.Mask(stock, world) | ConnectedClayProvenance.Mask(unit, world)) != marks
                || !ConnectedClayProvenance.CanMerge(stock, unit)) return false;

            var deposit = new PutInContainerCommand(parcel, unit);
            if (!deposit.Validate(context).IsValid || !deposit.Execute(context, tx).Success) return false;
            tx.BeforeCommit(() => SingleMeasureParcel && actor.GetPart<InventoryPart>() == pack && parcel.GetPart<ContainerPart>() == container
                && Unique(stock, pack.Objects) && PreparationActions.Carried(actor, stock)
                && original.MatchesAfterPayment(1) && ReadMeasure(stock, zone) == 1 && !LocalPorterReservationPart.Blocks(stock)
                && container.Contents.Count == 1 && container.Contents[0] == unit && HeldBy(unit, parcel)
                && prepared.Matches() && ReadMeasure(unit, zone) == 1 && !LocalPorterReservationPart.Blocks(parcel)
                && !LocalPorterReservationPart.Blocks(unit));
            return true;
        }

        private Entity SingleStack(Entity actor, Zone zone, out MaterialProcessTemplate template)
        {
            template = null;
            var tray = ParentEntity;
            if (!CanReach(actor, zone) || LocalPorterReservationPart.Blocks(tray) || tray.HasPart<ContainedLiquidSourcePart>()) return null;
            var items = tray.GetPart<ContainerPart>().Contents;
            if (items.Count != 1 || ReadMeasures(zone) != Measures) return null;
            var stock = items[0];
            if (!CanWithdraw(actor, stock, zone) || LocalPorterReservationPart.Blocks(stock)
                || stock.GetPart<StackerPart>()?.CanSplit() != true || !HandlingService.CanLift(actor, stock, out _)) return null;
            int weight = HandlingService.GetWeight(stock);
            var pack = actor.GetPart<InventoryPart>();
            if (weight <= 0 || pack.MaxWeight >= 0 && (long)pack.GetCarriedWeight() + weight > pack.MaxWeight) return null;
            var factory = WorldLocationContext.For(zone)?.Factory ?? HarvestablePart.Factory;
            template = MaterialProcessTemplate.Capture(factory, stock.BlueprintName);
            return template?.Matches(stock, allowClayStamp: true) == true ? stock : null;
        }

        private string TakeOneQuote(Entity actor, Entity stock) =>
            $"{TakeOnePrefix}{ParentEntity.ID}|{actor.ID}|{stock.ID}|{stock.BlueprintName}|{HandlingService.GetWeight(stock)}|{stock.GetPart<ConnectedClayOriginPart>()?.Units ?? 0}";

        private bool TryTakeOne(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (tx == null) return false;
            var stock = SingleStack(actor, zone, out var template);
            if (stock == null || TakeOneQuote(actor, stock) != command) return false;
            var tray = ParentEntity;
            var container = tray.GetPart<ContainerPart>();
            var pack = actor.GetPart<InventoryPart>();
            var stack = stock.GetPart<StackerPart>();
            var payload = template.Snapshot(stock, allowClayStamp: true);
            if (payload == null || !tx.TryClaim(actor, actor, command) || !tx.TryClaim(tray, actor, command)
                || !tx.TryClaim(stock, actor, command)) return false;

            var unit = stock.CloneForStack();
            unit.GetPart<StackerPart>().StackCount = 1;
            if (!payload.Matches() || !template.Matches(unit, allowClayStamp: true) || SingleStack(actor, zone, out _) != stock
                || TakeOneQuote(actor, stock) != command || actor.GetPart<InventoryPart>() != pack
                || !WatchLooseTransfer(actor, zone, tx, -1) || !tx.TryClaim(unit, actor, command)) return false;

            var progress = ConnectedSpreadProgress.CaptureTransfer(actor, stock, zone, tray);
            var gathering = LocalGatheringClaims.CaptureTake(actor, stock, zone, tray);
            var source = InventoryTransferSnapshot.Capture(container);
            var destination = InventoryTransferSnapshot.Capture(pack, unit);
            tx.Do(null, source.Restore);
            tx.Do(null, destination.Restore);
            if (!source.Apply(() => { stack.StackCount--; ConnectedClayProvenance.Split(stock, unit, 1); return true; })) return false;
            string world = LocalGatheringClaims.WorldKeyFor(zone);
            int remainingMark = ConnectedClayProvenance.Mask(stock, world);
            int deliveredMark = ConnectedClayProvenance.Mask(unit, world);
            Entity received = null;
            if (!destination.Apply(() => pack.AddCraftedUnitWithinCapacity(unit, out received))
                || !destination.ClaimChanges(tx, actor, command)) return false;
            int receivedCount = received.GetPart<StackerPart>().StackCount;
            tx.BeforeCommit(() => actor.GetPart<InventoryPart>() == pack && tray.GetPart<ContainerPart>() == container
                && container.Contents.Count == 1 && container.Contents[0] == stock && stock.GetPart<StackerPart>() == stack && stack.StackCount == 1
                && ConnectedClayProvenance.Mask(stock, world) == remainingMark && Unique(received, pack.Objects)
                && PreparationActions.Carried(actor, received) && received.GetPart<StackerPart>()?.StackCount == receivedCount
                && (ConnectedClayProvenance.Mask(received, world) & deliveredMark) == deliveredMark
                && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight));
            tx.AfterCommit(() =>
            {
                var taken = GameEvent.New("Taken");
                taken.SetParameter("Actor", (object)actor);
                taken.SetParameter("Item", (object)unit);
                unit.FireEventAndRelease(taken);
                MessageLog.Add($"You take one measure of {InventoryPart.GetUnitDisplayName(unit)} and leave the other in the tray.");
                Diag.Record("event", "LooseClayMeasureTaken", actor, received, new { tray = tray.ID, source = stock.ID, unit = unit.ID, deliveredMark, remainingMark });
            });
            LocalGatheringClaims.RecordTake(gathering, tx, unit);
            ConnectedSpreadProgress.RecordTransfer(progress, tx);
            return true;
        }

        internal bool CanReach(Entity actor, Zone zone)
        {
            var owner = ParentEntity;
            if (!PreparationActions.CurrentActor(actor, zone) || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                || !Ground(owner, zone)) return false;
            var from = zone.GetEntityCell(actor);
            var at = zone.GetEntityCell(owner);
            return Math.Max(Math.Abs(from.X - at.X), Math.Abs(from.Y - at.Y)) <= 1
                && zone.GetReadOnlyEntities().Count(e => e.ID == owner.ID) == 1;
        }

        internal string RefuseDeposit(Entity actor, Entity item, Zone zone)
        {
            if (!CanReach(actor, zone)) return "Stand beside the storage first.";
            var container = ParentEntity.GetPart<ContainerPart>();
            var pack = actor.GetPart<InventoryPart>();
            if (!PreparationActions.Carried(actor, item) || !Unique(item, pack.Objects)
                || item.ID == ParentEntity.ID || item.ID == actor.ID
                || zone.GetReadOnlyEntities().Any(e => e.ID == item.ID)
                || container.Contents.Any(e => e == item || e?.ID == item.ID))
                return "That item is no longer in your pack.";

            if (ReceivesParcels)
            {
                if (container.Contents.Count != 0) return "The receiving shelf already holds a box.";
                return ParcelWeightOrZero(item, zone, ParentEntity) > 0
                    ? null : $"The shelf takes one box packed with {ParcelMeasureText(ParentEntity, zone)} measures of lining clay.";
            }

            int stored = ReadMeasures(zone);
            int incoming = ReadMeasure(item, zone);
            if (incoming <= 0) return "This storage takes fire clay or prepared lining clay.";
            if (container.Contents.Any(e => !ConnectedClayProvenance.CanMerge(e, item)))
                return "These measures overlap the marks on the clay already stored here.";
            if (stored >= 0 && incoming <= MeasureCapacity - stored) return null;
            return MeasureCapacity == 1 ? "This box holds one measure. Separate a single measure first."
                : "This storage holds two measures. Separate a smaller stack first.";
        }

        internal bool CanWithdraw(Entity actor, Entity item, Zone zone)
        {
            if (!CanReach(actor, zone) || !HeldBy(item, ParentEntity)) return false;
            var pack = actor.GetPart<InventoryPart>();
            var container = ParentEntity.GetPart<ContainerPart>();
            if (AcceptsLooseStock)
            {
                if (ReadMeasures(zone) < 0) return false;
                string world = LocalGatheringClaims.WorldKeyFor(zone);
                int origin = ConnectedClayProvenance.Mask(item, world);
                if (pack.EquippedItems.Values.Any(owner => owner?.ID == item.ID)
                    || origin != 0 && pack.Objects.Concat(pack.EquippedItems.Values)
                        .Any(owner => (origin & ConnectedClayProvenance.Mask(owner, world)) != 0)) return false;
            }
            return item.ID != actor.ID && item.ID != ParentEntity.ID && Unique(item, container.Contents)
                && pack.Objects.All(e => e != item && e?.ID != item.ID)
                && zone.GetReadOnlyEntities().All(e => e.ID != item.ID)
                && pack.FindEquippedBodyPart(item) == null && !pack.EquippedItems.ContainsValue(item);
        }

        internal bool WatchLooseTransfer(Entity actor, Zone zone, InventoryTransaction transaction, int change)
        {
            if (!AcceptsLooseStock && MeasureCapacity != 1) return true;
            if (!CanReach(actor, zone)) return false;
            int previous = ReadMeasures(zone);
            int total = previous + change;
            if (previous < 0 || total < 0 || total > MeasureCapacity) return false;
            var tray = ParentEntity;
            var trayCell = zone.GetEntityCell(tray);
            var actorCell = zone.GetEntityCell(actor);
            transaction.BeforeCommit(() => ParentEntity == tray && CanReach(actor, zone)
                && zone.GetEntityCell(tray) == trayCell && zone.GetEntityCell(actor) == actorCell
                && ReadMeasures(zone) == total);
            return true;
        }

        internal void RecordWithdrawal(InventoryTransaction transaction)
        {
            // A returned shipment can prove continuous packing only until its first committed withdrawal.
            if (!IsFixed && !ContentsWithdrawn)
                transaction.AfterCommit(() => ContentsWithdrawn = true);
        }

        private static bool AcceptsOneMeasure(Entity shelf, Zone zone) =>
            zone?.ZoneID == GleanersDistrict.SurfaceID
            && shelf?.BlueprintName == GleanersReceivingSite.ShelfBlueprint
            && !shelf.HasPart<LocalShipmentReceiverPart>();

        internal static string ParcelMeasureText(Entity shelf, Zone zone) =>
            AcceptsOneMeasure(shelf, zone) ? "one or two" : "two";

        internal static int ParcelWeightOrZero(Entity item, Zone zone, Entity shelf = null)
        {
            var storage = item?.GetPart<DeliveryStoragePart>();
            if (storage == null || storage.IsFixed || storage.MeasureCapacity != Measures) return 0;
            int measures = storage.ReadMeasures(zone);
            if (measures != Measures && !(measures == 1 && AcceptsOneMeasure(shelf, zone))) return 0;
            int weight = HandlingService.GetWeight(item);
            return weight is > 0 and <= 8 ? weight : 0;
        }

        internal int ReadMeasures(Zone zone)
        {
            var box = ParentEntity;
            var container = box?.GetPart<ContainerPart>();
            if (ReceivesParcels || !Intact(box, container) || !AcceptsLooseStock && box.GetPart<ContainerLoadPart>()?.ParentEntity != box
                || box.HasPart<StackerPart>() || container.Contents.Count > MeasureCapacity) return -1;
            int count = 0;
            int originMask = 0;
            foreach (var clay in container.Contents)
            {
                if (clay?.ID == box.ID || !HeldBy(clay, box) || !Unique(clay, container.Contents)
                    || zone.GetReadOnlyEntities().Any(e => e.ID == clay.ID)) return -1;
                int units = ReadMeasure(clay, zone);
                if (units <= 0 || units > MeasureCapacity - count) return -1;
                var origin = clay.GetPart<ConnectedClayOriginPart>();
                if (origin != null && (originMask & origin.Units) != 0) return -1;
                originMask |= origin?.Units ?? 0;
                count += units;
            }
            return count;
        }

        private bool Ground(Entity owner, Zone zone)
        {
            var container = owner?.GetPart<ContainerPart>();
            if (!Intact(owner, container) || container.IsLocked || owner.SpatialZone != zone
                || owner.GetPart<RenderPart>()?.Visible != true) return false;
            var at = zone.GetEntityCell(owner);
            return at?.ParentZone == zone && Unique(owner, at.Objects)
                && owner.GetPart<PhysicsPart>() is PhysicsPart physics && physics.ParentEntity == owner
                && physics.Takeable != IsFixed && physics.InInventory == null && physics.Equipped == null;
        }

        internal bool Intact(Entity owner, ContainerPart container) => owner != null && container?.ParentEntity == owner
            && owner.GetPart<DeliveryStoragePart>() == this && owner.Parts.Count(p => p is DeliveryStoragePart) == 1
            && owner.Parts.All(p => p?.ParentEntity == owner) && owner.Parts.Count(p => p is ContainerPart) == 1 && container.Contents != null
            && (!AcceptsLooseStock || !ReceivesParcels && !owner.HasPart<ContainerLoadPart>() && !owner.HasPart<StackerPart>())
            && MeasureCapacity is 1 or Measures && (!IsFixed || MeasureCapacity == Measures)
            && container.MaxItems == (ReceivesParcels ? 1 : MeasureCapacity) && !owner.HasPart<SpatialFootprintPart>();

        private static bool HeldBy(Entity item, Entity owner) => item != null && !string.IsNullOrEmpty(item.ID)
            && item.SpatialZone == null && item.GetPart<PhysicsPart>() is PhysicsPart p
            && p.ParentEntity == item && p.Takeable && p.InInventory == owner && p.Equipped == null;

        private static bool Unique(Entity item, System.Collections.Generic.IEnumerable<Entity> entries) => item != null
            && !string.IsNullOrEmpty(item.ID) && entries.Contains(item) && entries.Count(e => e?.ID == item.ID) == 1;

        internal static int ReadMeasure(Entity item, Zone zone)
        {
            if (item?.GetPart<StackerPart>() is not StackerPart stack || stack.ParentEntity != item
                || stack.StackCount < 1 || stack.StackCount > Measures || stack.StackCount > stack.MaxStack
                || item.HasPart<ContainerPart>() || item.HasTag("Creature") || item.HasTag("Terrain")
                || item.HasPart<SpatialFootprintPart>() || MaterialProcessService.IsProtected(item)) return 0;
            var recipe = RepairRecipeRegistry.Get("clay-well-lining");
            var factory = WorldLocationContext.For(zone)?.Factory ?? HarvestablePart.Factory;
            if (!RepairMaterialPart.ReadPayment(factory, item, recipe, out _)) return 0;
            var origin = item.GetPart<ConnectedClayOriginPart>();
            if (origin != null && origin.Units != 0 && ConnectedClayProvenance.Mask(item, LocalGatheringClaims.WorldKeyFor(zone)) == 0)
                return 0;
            return stack.StackCount;
        }
    }
}
