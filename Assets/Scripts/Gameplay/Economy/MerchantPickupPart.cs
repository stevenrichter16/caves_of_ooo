using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public enum MerchantPickupPhase { Ready, Collecting, Carrying, Delivered, Released }

    // One funded local sale. The box stays installed, and the material keeps
    // its identity from the seller's box through the carrier to the buyer.
    public sealed partial class MerchantPickupPart : Part, IInventoryActionReceiptOwner, IDescribeQuickWorldState, IMenuStatus
    {
        private const string Book = "MerchantPickupBook|", Cancel = "MerchantPickupCancel|", Pay = "MerchantPickupPay|";

        public override string Name => "MerchantPickup";
        public Entity Worker, Seller, Box, Cargo;
        public string MaterialBlueprint, MaterialName, OrderID, Note;
        /// <summary>
        /// Every blueprint this order's intake takes, comma-separated, when it takes more
        /// than <see cref="MaterialBlueprint"/>. Empty means the one blueprint, which is
        /// every order that existed before a shop wanted a choice of materials. The three
        /// intakes -- a one-off booking, a handoff at the loading point and the daily
        /// return -- all read it through <see cref="Accepts"/>, so a shop that adds a
        /// material adds it here and nowhere in the porter's walk or the payment.
        /// </summary>
        public string MaterialBlueprintsRaw;
        public int MaxUnits, Units, Price, Fare, Escrow, Payout, Revision;
        // A partial reservation keeps the whole physical stack in its box until pickup.
        // Older bookings reserved exact lots, represented by zero here.
        public int ReservedStackSize;
        public long PayoutRevision;
        public int BoxX, BoxY, LandingX, LandingY;
        public bool DailyReturn;
        public BookedFreightWalk LoadedWalk;
        public MerchantPickupPhase Phase;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;
        private Entity Buyer => ParentEntity;
        internal bool Active => Phase is MerchantPickupPhase.Collecting or MerchantPickupPhase.Carrying;
        private bool Funded => Price > 0 && Fare > 0 && Escrow == (long)Price + Fare;
        private string PickupBuyerName => Buyer.GetProperty("LocalPersonalName", Buyer.GetDisplayName());
        private string PaymentKey => $"{Pay}{Buyer.ID}|{PayoutRevision}|{Payout}";
        private string CancellationKey => Cancel + OrderID;

        public override void OnAfterLoad(SaveReader reader)
        {
            // Towns keep their original residents. Refresh this workshop's catalogue
            // without touching the cargo, price or reservation of an existing trip.
            if (Buyer?.BlueprintName == "Weaponsmith" && MaterialBlueprint == "FireMoss"
                && Worker?.BlueprintName == CinderholdCompositionPlan.WorkshopPorter
                && Worker.GetPart<MerchantPickupCarrierPart>()?.Buyer == Buyer)
            {
                MaterialBlueprintsRaw = WorkshopQuenchStock.AcceptedRaw;
                MaterialName = WorkshopQuenchStock.AcceptedNames;
            }
        }

        public bool OwnsInventoryReceipt(string command) => command != null
            && (command.StartsWith(Book, StringComparison.Ordinal) || command.StartsWith(Cancel, StringComparison.Ordinal)
                || command.StartsWith(Pay, StringComparison.Ordinal) || IsScheduleCommand(command) || IsHandoffCommand(command));

        public string DescribeState(DescribeContext context)
        {
            var lines = new List<string>();
            AppendMenuStatus(context, lines);
            return lines.Count > 0 ? string.Join("\n", lines) : null;
        }

        public void AppendMenuStatus(DescribeContext context, List<string> lines)
            => AppendPickupStatus(context, lines, box: null);

        internal void AppendPickupStatus(DescribeContext context, List<string> lines, Entity box)
        {
            var viewer = context.Viewer;
            var zone = context.Zone;
            if (viewer == null || !CurrentZone(zone)) return;
            if (viewer == Seller && (box == null || box == Box))
            {
                string lot = $"{Units} {CargoName()}";
                string source = box != null ? "this box" : Box == LoadingPost ? "the loading point" : "your camp box";
                string carrier = Worker?.GetProperty("LocalPersonalName", Worker.GetDisplayName()) ?? "The porter";
                bool buyerPresent = BuyerCurrent(zone);
                bool canUseBuyer = buyerPresent && !FactionManager.IsHostile(Buyer, viewer);
                string counter = canUseBuyer ? PickupBuyerName : !buyerPresent && CarrierCurrent(zone) ? carrier : null;
                string collect = counter == null ? "" : $" Collect from {counter}.";
                if (Active && LoadedWalk?.Route != null) lines.Add($"Agreed route to the buyer: {LoadedWalk.Route.Name}.");
                switch (Phase)
                {
                    case MerchantPickupPhase.Collecting:
                        if (Pending(zone))
                        {
                            lines.Add($"{lot} reserved in {source}.");
                            if (ReservedStackSize > Units)
                                lines.Add($"{ReservedStackSize - Units} will stay in the box.");
                            if (WorldResourceActions.DisclosedGroundOccupant(box, zone, context.Cell)
                                && box.GetPart<ContainerPart>() is { } storage && storage.Contents.Any(item => item != null && item != Cargo))
                                lines.Add("Other items stay in the box until pickup or cancellation.");
                        }
                        else lines.Add("The reserved lot is unavailable for pickup.");
                        if (Funded) lines.Add($"Payment held: {DramAmount(Price)}. Ready after delivery to {PickupBuyerName}.");
                        if (CellStatusReadout.IsDisclosedCell(zone, zone.GetCell(LandingX, LandingY))
                            && zone.GetEntityCell(viewer) == zone.GetCell(LandingX, LandingY))
                            lines.Add("Step off the loading square to let the porter in.");
                        else if (!string.IsNullOrEmpty(Note)) lines.Add(Note);
                        if (Box == LoadingPost && LoadingPointCurrent(zone)) lines.Add(canUseBuyer
                            ? "You can cancel at the loading point or with the buyer."
                            : "You can cancel at the loading point before pickup.");
                        else if (canUseBuyer) lines.Add($"You can cancel with {PickupBuyerName} before pickup.");
                        break;
                    case MerchantPickupPhase.Carrying:
                        lines.Add(Loaded() ? $"{carrier} is carrying {lot} to {PickupBuyerName}." : "The porter is missing the reserved lot.");
                        if (Funded) lines.Add($"Payment held: {DramAmount(Price)}. Ready after delivery.");
                        if (!string.IsNullOrEmpty(Note)) lines.Add(Note);
                        break;
                    case MerchantPickupPhase.Delivered:
                        if (Cargo != null) lines.Add($"{PickupBuyerName} received {lot}.");
                        lines.Add(Payout > 0 ? $"Payment ready: {DramAmount(Payout)}.{collect}" : "Payment collected.");
                        break;
                    case MerchantPickupPhase.Released:
                        lines.Add("Pickup ended without a sale. You can recover any surviving goods.");
                        break;
                }
                if (Payout > 0 && Phase != MerchantPickupPhase.Delivered)
                    lines.Add($"Earlier deliveries: {DramAmount(Payout)} ready to collect.{collect}");
            }
            if (box != null && box != ScheduleBox) return;
            string schedule = ScheduleDescription(context.Viewer, context.Zone);
            if (schedule != null) lines.Add(schedule);
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "Died" && e.GetParameter<Entity>("Target") == Buyer)
            {
                EndOnDeath(e.GetParameter<Zone>("Zone") ?? Buyer.SpatialZone);
                return true;
            }
            return HandleCounter(Buyer, e);
        }

        internal bool HandleCounter(Entity counter, GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction")) return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            if (actor?.HasTag("Player") != true || !CurrentZone(zone) || !PreparationActions.CurrentActor(actor, zone)
                || !WorldResourceActions.Nearby(actor, counter, zone)) return true;
            bool atBuyer = counter == Buyer && BuyerCurrent(zone) && !FactionManager.IsHostile(Buyer, actor);
            bool atLoadingPoint = counter == LoadingPost && LoadingPointCurrent(zone);
            bool canCancel = (atBuyer || atLoadingPoint && Box == LoadingPost)
                && actor == Seller && Phase == MerchantPickupPhase.Collecting;
            bool canBookBox = atBuyer && (!UsesPublicHandoff || PermittedBoxVerge(zone) != null
                || PermittedBoxVerge(zone, westBank: true) != null);
            // The carrier can release earned funds if the shopkeeper died after receipt.
            bool atPayment = atBuyer || counter == Worker && !BuyerCurrent(zone) && CarrierCurrent(zone);
            if (!atPayment && !atLoadingPoint) return true;
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                if (actions == null) return true;
                if (atPayment && actor == Seller && Payout > 0)
                    actions.AddActionWithHint("Collect merchant payment", $"collect delivery payment ({DramAmount(Payout)})",
                        PaymentKey, "Take the earnings from goods already received.", '\0', 57, time: ActionTime.Free);
                if (canCancel)
                    actions.AddActionWithHint("Cancel merchant pickup", "cancel pickup", CancellationKey,
                        Box == LoadingPost ? "Release the fish onto the ground at the loading point."
                            : "Release the reservation. The goods stay in your box.", '\0', 56, time: ActionTime.Free);
                if (atLoadingPoint && !Active && Payout == 0)
                    AddHandoffs(actor, zone, actions);
                if (canBookBox && !Active && Payout == 0)
                    AddQuotes(actor, zone, actions);
                if (atBuyer && !UsesPublicHandoff) AddStopSchedule(actor, zone, actions);
                return true;
            }
            var command = e.GetStringParameter("Command");
            if (!OwnsInventoryReceipt(command) || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx)
                return true;
            if (atPayment && command == PaymentKey && actor == Seller) e.Handled = CollectPayment(actor, counter, zone, tx);
            else if (canCancel && command == CancellationKey)
                e.Handled = Release(zone, tx);
            else if (atLoadingPoint && IsHandoffCommand(command)) e.Handled = TryHandoff(actor, zone, command, tx);
            else if (canBookBox) e.Handled = IsScheduleCommand(command)
                ? !UsesPublicHandoff && ChangeSchedule(actor, zone, command, tx) : TryBook(actor, zone, command, tx);
            return !e.Handled;
        }

        private string CargoName() => Cargo == null ? MaterialName : InventoryPart.GetUnitDisplayName(Cargo);
        private bool CurrentZone(Zone zone) => zone != null && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone);
        private bool BuyerCurrent(Zone zone) => WorldResourceActions.Ground(Buyer, zone) && Buyer.GetPart<MerchantPickupPart>() == this
            && Buyer.HasPart<TraderPart>() && Buyer.HasPart<InventoryPart>() && LocalGatheringClaims.Alive(Buyer);
        private bool CarrierCurrent(Zone zone) => WorldResourceActions.Ground(Worker, zone) && LocalGatheringClaims.Alive(Worker)
            && Worker.GetPart<MerchantPickupCarrierPart>()?.Buyer == Buyer;

        internal string QuenchPickupGreeting(Zone zone)
        {
            if (!BuyerCurrent(zone) || !CarrierCurrent(zone) || !WorkshopQuenchStock.IsCommission(this)) return "";
            if (WorkshopQuenchStock.IntakeRoom(this) == 0)
                return " My pickup list is full. You can still offer more at the counter.";
            if (Active) return " My porter’s out on a pickup.";
            if (Payout > 0) return "";
            if (!UsesPublicHandoff)
                return LoadingPost == null && CinderholdLoadingVerge.IsMarked(CinderholdLoadingVerge.CellIn(zone))
                    ? $" My porter collects from a camp box set down {CinderholdLoadingVerge.Landmark}."
                    : " My porter collects from a camp box set down here in the area.";
            return LoadingPointCurrent(zone) ? $" Ask about pickup at the {HandoffPlace}." : "";
        }

        private IEnumerable<(Entity Box, string Material)> BoxMaterials(Zone zone)
        {
            foreach (var box in zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>())
            {
                if (!AcceptsCampBox(box, zone) || box.GetPart<ContainerPart>() is not { IsLocked: false } store)
                    continue;
                foreach (var material in store.Contents.Select(item => item?.BlueprintName).Where(Accepts).Distinct())
                    yield return (box, material);
            }
        }

        private void AddQuotes(Entity actor, Zone zone, InventoryActionList actions)
        {
            bool offered = false;
            bool canSchedule = !UsesPublicHandoff && ScheduleId == null;
            string firstWait = null;
            foreach (var (box, material) in BoxMaterials(zone))
            {
                bool oneOff = TryQuote(actor, zone, box, material, out var quote, out string wait);
                firstWait ??= wait;

                string camp = box.GetPart<PackableFixturePart>()?.CampName;
                string site = string.IsNullOrWhiteSpace(camp) ? "camp box" : camp;
                if (oneOff)
                {
                    var (x, y) = zone.GetEntityPosition(box);
                    int left = Count(quote.Cargo) - quote.Units;
                    string remainder = left > 0 ? $", leave {left} in the box" : "";
                    actions.AddActionWithHint("Book merchant pickup",
                        $"send {LotText(quote)} to {PickupBuyerName} ({DramAmount(quote.Price)}){remainder}",
                        quote.Command, $"{site} at {x},{y}. {DeliveryTerms(quote)}",
                        'v', 55, time: ActionTime.OneAction);
                    BookedFreightWalk.AddOccupiedStartRows(actions, "Book merchant pickup", actor, Worker,
                        zone.GetEntityCell(Buyer), loadedFrom: zone.GetEntityCell(box));
                    offered = true;
                }
                foreach (var route in SavedWalks(actor))
                {
                    if (!TryQuote(actor, zone, box, material, out var guided, out _, recorded: route)) continue;
                    actions.AddActionWithHint("Book merchant pickup",
                        $"send {LotText(guided)} via {route.Name} ({DramAmount(guided.Price)})",
                        guided.Command, $"{site}. {DeliveryTerms(guided)}", 'v', 54, time: ActionTime.OneAction);
                    offered = true;
                }
                if (canSchedule)
                    foreach (var daily in ScheduleChoices(actor, box, material, zone))
                        AddScheduleQuote(actor, box, site, daily, actions);
            }
            // A full commission is said even when a standing agreement is still on offer:
            // the agreement is about future mornings, and the traveller standing here with
            // a boxful today is owed the reason nothing can be sent now.
            if (WorkshopQuenchStock.IntakeRoom(this) == 0)
                actions.AddDisabled("Book merchant pickup", $"book a pickup for {MaterialName}", "merchant-pickup-full",
                    $"The workshop has booked or received its {WorkshopQuenchStock.Commission} units. A daily blade uses one. You can still sell at the counter.");
            else if (!offered)
                actions.AddDisabled("Book merchant pickup", $"book a pickup for {MaterialName}", "merchant-pickup-not-ready",
                    firstWait ?? StockingHint(zone), 'v', 55);
        }

        private string StockingHint(Zone zone)
        {
            if (LoadingPost == null && !UsesPublicHandoff && WorkshopQuenchStock.IsCommission(this))
            {
                if (!CarrierCurrent(zone))
                    return "The weaponsmith, porter and installed camp box must be in the same area.";
                if (!CarrierAvailableForBooking(zone))
                    return "The workshop porter can’t make a pickup just now.";
                int room = Math.Min(MaxUnits, WorkshopQuenchStock.IntakeRoom(this));
                string amount = $"{room} {(room == 1 ? "unit" : "units")}";
                bool installed = false;
                foreach (var box in zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>())
                {
                    if (!AcceptsCampBox(box, zone)) continue;
                    installed = true;
                    if (box.GetPart<ContainerPart>() is { IsLocked: false } && !LocalPorterReservationPart.Blocks(box))
                        return $"Leave a tradeable stack in your installed camp box. Room for {amount}. "
                            + WorkshopQuenchStock.OreCounterAdvice;
                }
                if (installed) return "The porter needs access to the camp box. Check for locks, damage or another pickup.";
                var grass = CinderholdLoadingVerge.CellIn(zone);
                if (grass != null && !CinderholdLoadingVerge.IsMarked(grass))
                    return "Pickup needs an installed camp box here. The loading spot is unmarked. " + WorkshopQuenchStock.OreCounterAdvice;
                string site = grass != null ? CinderholdLoadingVerge.Landmark : "in this area";
                return $"Use ‘Set down’ {site}. Put up to {amount} in your camp box. " + WorkshopQuenchStock.OreCounterAdvice;
            }
            string where = LoadingPost != null
                ? $"Bring {MaterialName} to {LoadingPost.GetDisplayName()}, or put it in your installed camp box on the loading verge."
                : $"Put tradeable {MaterialName} in your installed camp box{(UsesPublicHandoff ? " on the loading verge" : "")}.";
            return $"{where} The porter takes up to {MaxUnits} per trip and leaves the rest. The route must be clear and the buyer must have funds.";
        }

        private sealed class Quote
        {
            public Entity Cargo;
            public Cell Landing;
            public int Units, Price, Fare, Steps, ReturnSteps;
            public string Command, WalkKey;
            public BookedFreightWalk Walk;
            public Quote For(Entity cargo) => new Quote { Cargo = cargo, Landing = Landing, Units = Units, Price = Price,
                Fare = Fare, Steps = Steps, ReturnSteps = ReturnSteps, Command = Command, Walk = Walk, WalkKey = WalkKey };
        }

        private static string DramAmount(int amount) => amount == 1 ? "1 dram" : $"{amount} drams";

        private static string LotText(Quote quote) => $"{quote.Units} {InventoryPart.GetUnitDisplayName(quote.Cargo)}";

        private static string WalkingTerms(Quote quote)
        {
            int toPickup = quote.Steps - quote.ReturnSteps;
            string saved = quote.Walk == null ? "" : " (saved route)";
            return $"{toPickup} {(toPickup == 1 ? "step" : "steps")} to pickup, {quote.ReturnSteps} loaded{saved}.";
        }

        private static string DeliveryTerms(Quote quote) =>
            $"About {WalkingTerms(quote)} Buyer pays the {quote.Fare}-dram fare. Collect from the buyer after delivery.";

        private bool TryQuote(Entity actor, Zone zone, Entity box, string material, out Quote quote, out string wait,
            bool dailyReturn = false, bool dispatch = false, RecordedRoute recorded = null)
        {
            quote = null;
            wait = null;
            if (Active || Payout > 0 && (!dispatch || actor != Seller) || Revision == int.MaxValue
                || !BuyerCurrent(zone) || !CarrierCurrent(zone)
                || !AcceptsCampBox(box, zone) || LocalPorterReservationPart.Blocks(box)
                || WorldClock.CurrentTick < 0 || !CarrierAvailableForBooking(zone)
                || TradeSystem.TraderUnableToTrade(Buyer, out _)
                || box.GetPart<ContainerPart>() is not { IsLocked: false } store) return false;
            bool workshop = WorkshopQuenchStock.IsCommission(this);
            var matches = store.Contents.Where(item => Accepts(item?.BlueprintName)
                && (material == null || item.BlueprintName == material)
                && UsableForBuyer(item)).Take(2).ToArray();
            if (matches.Length != 1)
            {
                if (matches.Length == 0 && workshop && material != null && store.Contents.Any(item => item?.BlueprintName == material))
                    wait = "The stock in the box cannot temper a blade. Leave a tradeable lot with the right quenching effect.";
                else if (matches.Length == 0 && dispatch && ScheduleMaterialName != null)
                    wait = $"Waiting for {ScheduleMaterialName} in the agreed box.";
                else if (matches.Length > 1)
                    wait = "Leave one matching stack in the box so the porter can identify the load.";
                return false;
            }
            var cargo = matches[0];
            // A finite commission is the buyer's own ceiling, on top of what one porter
            // can carry: she is paying a fare for this lot, so she will not book more
            // than she can still use right now. Three boundaries matter here. A lot
            // already on the road keeps its agreed payment however the shelf fills while
            // it walks, so this is a booking rule and not a delivery rule. A standing
            // daily agreement is about future mornings, not this one, so it is not capped
            // here either -- the dispatch has always checked the shelf on the day
            // (MerchantPickupSchedule). And a pickup order for anything else is none of
            // this rule's business.
            int room = dailyReturn && !dispatch ? MaxUnits : WorkshopQuenchStock.IntakeRoom(this);
            if (dispatch)
            {
                long held = workshop ? WorkshopQuenchStock.Held(Buyer) : Buyer.GetPart<InventoryPart>().Objects
                    .Where(item => Accepts(item?.BlueprintName) && WorldResourceActions.Carried(Buyer, item, single: false))
                    .Sum(item => (long)Count(item));
                room = (int)Math.Min(room, Math.Max(0L, MaxUnits - held));
                if (room == 0) { wait = "The workshop still has stock to use."; return false; }
            }
            int units = CarryableUnits(cargo, room);
            if (units < 1 || !Contained(box, cargo) || LocalPorterReservationPart.Blocks(cargo)
                || !TradeSystem.CanBeTraded(cargo, actor, Buyer, "Sell")) return false;
            quote = QuoteFor(actor, zone, box, cargo, out wait, dailyReturn, units, recorded);
            return quote != null;
        }

        private bool UsableForBuyer(Entity item)
        {
            if (WorkshopQuenchStock.IsCommission(this)) return WorkshopLot(item);
            var kitchen = Buyer?.GetPart<MerchantKitchenPart>();
            return kitchen == null || !kitchen.HasRecipeFor(item?.BlueprintName) || kitchen.UsableRecipe(item);
        }

        private static bool WorkshopLot(Entity item) => item != null && !item.HasTag("NoTrade")
            && item.GetPart<CommercePart>()?.Value > 0 && item.GetStatValue("Hitpoints", 1) > 0
            && WorkshopQuenchStock.MaterialOf(item) != null;

        private Quote QuoteFor(Entity actor, Zone zone, Entity source, Entity cargo, out string wait, bool dailyReturn = false, int units = 0, RecordedRoute recorded = null)
        {
            wait = null;
            BookedFreightWalk walk = null;
            string walkKey = null;
            List<Cell> there, back;
            Cell landing;
            if (recorded != null)
            {
                walk = PlanLoadedWalk(recorded, source, zone, dailyReturn, out landing, out there, out back);
                if (walk == null)
                {
                    var end = recorded.Points?.LastOrDefault();
                    var shop = zone.GetEntityCell(Buyer);
                    bool atShop = end != null && shop != null && end.ZoneId == zone.ZoneID
                        && Math.Max(Math.Abs((long)end.X - shop.X), Math.Abs((long)end.Y - shop.Y)) == 1;
                    wait = atShop ? $"Waiting for a clear approach and a safe walk along {recorded.Name}."
                        : $"Waiting for {PickupBuyerName} at the end of {recorded.Name}.";
                    return null;
                }
                walkKey = LoadedWalkKey(walk.Route);
            }
            else if (!PlanStandard(source, zone, dailyReturn, out landing, out there, out back, out wait)) return null;
            int steps = there.Count + back.Count;
            int fare = WalkingFare(steps);
            if (units <= 0 || units > Count(cargo)) units = Count(cargo);
            // This price reads a standing shortage like any other, but the courier pays
            // through its own deferred credit and never calls PlaceDemandPart.Credit -- it
            // cannot, because the carrier may die on the road and the buyer is refunded. So
            // a counter that books couriers must not also hold a *finite* need, or the
            // premium would be paid daily against an allowance nothing spends. Pinned by
            // ACounterNeverBothBooksACourierAndCarriesAFiniteNeed.
            int price = TradeSystem.GetSellPrice(cargo, TradeSystem.GetTradePerformance(actor), Buyer, units);
            // A kitchen with nothing left to cook pays over its counter rate for one delivery,
            // down to the ordinary price when the fare has eaten its purse.
            price = MerchantKitchenPart.ShortageOffer(Buyer, cargo, price, TradeSystem.GetDrams(Buyer) - fare, units);
            if (price <= 0 || (long)Payout + price > int.MaxValue) return null;
            if ((long)price + fare > TradeSystem.GetDrams(Buyer))
            {
                if (LoadingPost == null && !UsesPublicHandoff && WorkshopQuenchStock.IsCommission(this))
                    wait = "The workshop can’t cover the price and the porter’s fare right now.";
                return null;
            }
            var (x, y) = zone.GetEntityPosition(source);
            return new Quote {
                Cargo = cargo, Units = units, Price = price, Fare = fare, Landing = landing, Walk = walk, WalkKey = walkKey, Steps = steps, ReturnSteps = back.Count,
                Command = $"{(source == LoadingPost ? Handoff : Book)}{Buyer.ID}|{actor.ID}|{Revision}|{source.ID}|{cargo.ID}|{units}|{price}|{fare}|{steps}|{x}|{y}|{landing.X}|{landing.Y}|{Count(cargo)}" + (walkKey == null ? "" : "|" + walkKey)
            };
        }

        private bool PlanStandard(Entity source, Zone zone, bool dailyReturn, out Cell landing, out List<Cell> there,
            out List<Cell> back, out string wait)
        {
            wait = null;
            landing = null;
            back = null;
            there = LocalPorterPart.Route(Worker, source, zone);
            if (there == null)
            {
                wait = "The porter needs a clear walk to the box.";
                return false;
            }
            landing = there.LastOrDefault() ?? zone.GetEntityCell(Worker);
            back = ReturnRoute(zone, landing, dailyReturn);
            if (back == null && source != LoadingPost)
            {
                // The nearest side of a box may leave no legal loaded walk.
                // Keep that approach when it works and otherwise try the other sides.
                there = LocalPorterPart.Route(Worker, source, zone,
                    cell => ReturnRoute(zone, cell, dailyReturn) != null);
                if (there != null)
                {
                    landing = there.LastOrDefault() ?? zone.GetEntityCell(Worker);
                    back = ReturnRoute(zone, landing, dailyReturn);
                }
            }
            if (back == null)
            {
                wait = dailyReturn
                    ? $"The porter needs a clear walk of up to {DailyReturnSteps} steps from the box to the buyer."
                    : "The porter needs a clear walk from your box to the buyer.";
                return false;
            }
            return true;
        }

        private static IEnumerable<RecordedRoute> SavedWalks(Entity seller) =>
            RouteRecording.Get(seller)?.Saved?.Take(RouteRecording.MaxRoutes)
                .Where(route => !string.IsNullOrWhiteSpace(route?.Name) && route.Name.Length <= RouteRecording.MaxNameLength)
                ?? Enumerable.Empty<RecordedRoute>();

        private static string LoadedWalkKey(RecordedRoute route) => Uri.EscapeDataString(route.Name) + ":"
            + string.Join(",", route.Points.Select(point => $"{point.X}/{point.Y}/{point.Required}"));

        private BookedFreightWalk PlanLoadedWalk(RecordedRoute route, Entity source, Zone zone, bool daily, out Cell landing,
            out List<Cell> approach, out List<Cell> loaded)
        {
            landing = null;
            approach = loaded = null;
            int limit = daily ? DailyReturnSteps : LocalPorterPart.MaximumSteps;
            if (route?.Points is not { Count: >= 2 } points || points.Count > limit + 1
                || points[0] is not { } first || first.ZoneId != zone.ZoneID || zone.GetEntityCell(source) is not { } boxCell
                || Math.Max(Math.Abs((long)first.X - boxCell.X), Math.Abs((long)first.Y - boxCell.Y)) != 1) return null;
            landing = zone.GetCell(first.X, first.Y);
            if (landing == null || !LocalPorterPart.ClearStep(Worker, zone, landing)) return null;
            approach = LocalPorterPart.RouteToExactCell(Worker, landing, zone, LocalPorterPart.MaximumSteps);
            return approach == null ? null : BookedFreightWalk.FromLocal(route, Worker, Buyer, zone, out loaded, landing, limit);
        }

        private bool RecordedTermsCurrent(Entity actor, Entity box, Zone zone, Quote quote, bool scheduled)
        {
            bool Matches(RecordedRoute route) =>
                PlanLoadedWalk(route, box, zone, scheduled, out var stop, out var outward, out var loaded) is { } walk
                && stop == quote.Landing && outward.Count + loaded.Count == quote.Steps && loaded.Count == quote.ReturnSteps
                && LoadedWalkKey(walk.Route) == quote.WalkKey;
            return scheduled ? Matches(ScheduleWalk) : SavedWalks(actor).Any(Matches);
        }

        private bool TryBook(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (command?.StartsWith(Book, StringComparison.Ordinal) != true) return false;
            foreach (var (box, material) in BoxMaterials(zone))
            {
                if (TryQuote(actor, zone, box, material, out var quote, out _) && quote.Command == command)
                    return Reserve(actor, box, quote, zone, tx);
                foreach (var route in SavedWalks(actor))
                    if (TryQuote(actor, zone, box, material, out var guided, out _, recorded: route) && guided.Command == command)
                        return Reserve(actor, box, guided, zone, tx);
            }
            return false;
        }

        private bool Reserve(Entity actor, Entity box, Quote quote, Zone zone, InventoryTransaction tx, bool scheduled = false)
        {
            var cargo = quote.Cargo;
            bool campBox = box != LoadingPost;
            if (!Claim(tx, actor, cargo) || !tx.TryClaim(box, actor, Name)) return false;
            var previousWalk = LoadedWalk;
            tx.Do(() => LoadedWalk = quote.Walk, () => LoadedWalk = previousWalk);
            int previousSize = ReservedStackSize;
            tx.Do(() => ReservedStackSize = campBox && Count(cargo) > quote.Units ? Count(cargo) : 0,
                () => ReservedStackSize = previousSize);
            string order = Guid.NewGuid().ToString("N");
            var boxMark = new LocalPorterReservationPart { Ledger = Buyer, OrderID = order };
            var cargoMark = new LocalPorterReservationPart { Ledger = Buyer, OrderID = order };
            var prior = (Phase, Seller, Box, Cargo, OrderID, Revision, Units, Price, Fare, Escrow, BoxX, BoxY, LandingX, LandingY, Note, DailyReturn);
            tx.Do(null, () => {
                box.RemovePart(boxMark);
                cargo.RemovePart(cargoMark);
                (Phase, Seller, Box, Cargo, OrderID, Revision, Units, Price, Fare, Escrow, BoxX, BoxY, LandingX, LandingY, Note, DailyReturn) = prior;
            });
            (Phase, Seller, Box, Cargo, OrderID, Units, Price, Fare) =
                (MerchantPickupPhase.Collecting, actor, box, cargo, order, quote.Units, quote.Price, quote.Fare);
            (BoxX, BoxY) = zone.GetEntityPosition(box);
            (LandingX, LandingY) = (quote.Landing.X, quote.Landing.Y);
            DailyReturn = scheduled;
            Revision++;
            Escrow = Price + Fare;
            Note = null;
            box.AddPart(boxMark);
            cargo.AddPart(cargoMark);
            tx.DeferCurrencyDebit(Buyer, Escrow);
            tx.BeforeCommit(() => Pending(zone) && BuyerCurrent(zone) && CarrierCurrent(zone)
                && (box == LoadingPost ? HandoffReady(actor, zone, reserved: true)
                    : AcceptsCampBox(box, zone) && CarrierAvailableForBooking(zone) && (scheduled ? ScheduleMatches(actor, box, zone)
                        : WorldResourceActions.Nearby(actor, Buyer, zone)))
                && (quote.Walk == null ? !campBox || HomeRoute(zone, quote.Landing)?.Count == quote.ReturnSteps
                    && LocalPorterPart.RouteToExactCell(Worker, quote.Landing, zone, LocalPorterPart.MaximumSteps)?.Count
                        == quote.Steps - quote.ReturnSteps : RecordedTermsCurrent(actor, box, zone, quote, scheduled))
                && !FactionManager.IsHostile(Buyer, actor)
                && !TradeSystem.TraderUnableToTrade(Buyer, out _));
            tx.AfterCommit(() => {
                if (!scheduled || zone.GetEntityCell(Buyer)?.IsVisible == true)
                    MessageLog.Add($"{Buyer.GetDisplayName()} books the porter and sets aside {Price} drams for the sale.");
            });
            return true;
        }

        internal bool TakeIdleTurn(Zone zone)
        {
            if (!CurrentZone(zone)) return false;
            if (!Active) return TryScheduledPickup(zone);
            if (!BuyerCurrent(zone) || !CarrierCurrent(zone) || !LocalGatheringClaims.Alive(Seller)
                || (Phase == MerchantPickupPhase.Collecting ? !Pending(zone) : !Loaded()))
                return Execute(tx => Release(zone, tx));
            if (!LocalPorterPart.CanDoLocalWork(Worker, zone))
            {
                Note = "The porter has paused for safety.";
                return false;
            }
            if (PorterMealCache.TryEat(Worker, Seller, zone)) return true;
            var here = zone.GetEntityCell(Worker);
            if (Phase == MerchantPickupPhase.Collecting)
            {
                var landing = zone.GetCell(LandingX, LandingY);
                bool advanced = here == landing
                    ? CanLiftBookedLot() && CanLeaveLoadingPoint(zone) && Execute(tx => PickUp(zone, tx))
                    : Walk(zone, here, LocalPorterPart.RouteToExactCell(Worker, landing, zone, LocalPorterPart.MaximumSteps),
                        () => Pending(zone));
                Note = advanced ? null : "The porter needs a clear loading spot and a walk back.";
                return true;
            }
            if (!Fits(Cargo, alreadyCarried: true))
            {
                Note = "The porter is over capacity.";
                return true;
            }
            if (LoadedWalk is { } walk)
            {
                var result = walk.Advance(Worker, zone, next => Step(zone, here, next,
                    () => LoadedWalk == walk && Loaded() && Fits(Cargo, alreadyCarried: true)));
                if (result == FreightWalkResult.LegComplete)
                    Note = Execute(tx => Receive(zone, tx)) ? null : $"Waiting for {PickupBuyerName} at the end of {walk.Route.Name}.";
                else Note = result == FreightWalkResult.Stepped ? null : $"Waiting for a safe step on {walk.Route.Name}.";
                return true;
            }
            var home = HomeRoute(zone);
            if (home is { Count: 0 })
                Note = Execute(tx => Receive(zone, tx)) ? null : "The porter is waiting to hand over the goods.";
            else
                Note = Walk(zone, here, home, () => Loaded() && Fits(Cargo, alreadyCarried: true))
                    ? null : "The walk to the buyer is blocked.";
            return true;
        }

        private bool CanLeaveLoadingPoint(Zone zone) => LoadedWalk is { } walk ? walk.CanStart(Worker, zone) : HomeRoute(zone) != null;

        private List<Cell> HomeRoute(Zone zone, Cell start = null) =>
            ReturnRoute(zone, start, DailyReturn && !UsesPublicHandoff);

        private List<Cell> ReturnRoute(Zone zone, Cell start, bool daily) =>
            LocalPorterPart.RouteToCell(Worker, zone.GetEntityCell(Buyer), zone, plannedStart: start,
                maximumSteps: daily ? DailyReturnSteps : LocalPorterPart.MaximumSteps);

        private bool Walk(Zone zone, Cell here, List<Cell> route, Func<bool> stillCurrent)
            => route is { Count: > 0 } && Step(zone, here, route[0], stillCurrent);

        private bool Step(Zone zone, Cell here, Cell next, Func<bool> stillCurrent)
        {
            return MovementSystem.TryMoveChecked(Worker, zone, next.X - here.X, next.Y - here.Y,
                () => CurrentZone(zone) && BuyerCurrent(zone) && CarrierCurrent(zone) && zone.GetEntityCell(Worker) == here
                    && stillCurrent() && LocalPorterPart.CanDoLocalWork(Worker, zone) && LocalPorterPart.ClearStep(Worker, zone, next));
        }

        private bool PickUp(Zone zone, InventoryTransaction tx)
        {
            var box = Box;
            var cargo = Cargo;
            var publicPack = box == LoadingPost ? box.GetPart<InventoryPart>() : null;
            var store = publicPack == null ? box.GetPart<ContainerPart>() : null;
            var pack = Worker.GetPart<InventoryPart>();
            var mark = Mark(box);
            if (!Claim(tx, Worker, cargo) || !tx.TryClaim(box, Worker, Name)) return false;
            var source = publicPack == null ? InventoryTransferSnapshot.Capture(store)
                : InventoryTransferSnapshot.Capture(publicPack);
            tx.Do(null, source.Restore);
            if (ReservedStackSize > Units && store != null)
            {
                var original = cargo;
                var claim = Mark(original);
                tx.Do(() => original.RemovePart(claim), () => original.AddPart(claim));
                if (!source.Apply(() => (cargo = original.GetPart<StackerPart>()?.SplitStack(Units)) != null)
                    || !tx.TryClaim(cargo, Worker, Name)) return false;
                tx.Do(() => { cargo.AddPart(claim); Cargo = cargo; },
                    () => { cargo.RemovePart(claim); Cargo = original; });
                source.WatchChangedOwners(tx);
                tx.BeforeCommit(() => Contained(box, original) && Count(original) == ReservedStackSize - Units
                    && !LocalPorterReservationPart.Blocks(original));
            }
            else if (!source.Apply(() => publicPack == null ? store.RemoveItem(cargo) : publicPack.RemoveObject(cargo))) return false;
            var destination = InventoryTransferSnapshot.Capture(pack, cargo);
            tx.Do(null, destination.Restore);
            if (!destination.Apply(() => pack.AddRetrievedObject(cargo))) return false;
            tx.Do(() => { box.RemovePart(mark); Phase = MerchantPickupPhase.Carrying; },
                () => { box.AddPart(mark); Phase = MerchantPickupPhase.Collecting; });
            var here = zone.GetCell(LandingX, LandingY);
            tx.BeforeCommit(() => Loaded() && zone.GetEntityCell(Worker) == here && BuyerCurrent(zone)
                && CarrierCurrent(zone) && StandingSource(box, zone)
                && (publicPack == null ? box.GetPart<ContainerPart>() == store && !store.Contents.Contains(cargo)
                    : box.GetPart<InventoryPart>() == publicPack && !publicPack.Objects.Contains(cargo))
                && !LocalPorterReservationPart.Blocks(box) && CanLeaveLoadingPoint(zone));
            tx.AfterCommit(() => {
                if (here.IsVisible) MessageLog.Add(box == LoadingPost
                    ? $"{Worker.GetDisplayName()} collects the {CargoName()} from the loading point."
                    : $"{Worker.GetDisplayName()} takes the {CargoName()}. The camp box stays here.");
            });
            return true;
        }

        private bool Receive(Zone zone, InventoryTransaction tx)
        {
            var cargo = Cargo;
            if (!Loaded() || !BuyerCurrent(zone) || !WorldResourceActions.Nearby(Worker, Buyer, zone)
                || TradeSystem.TraderUnableToTrade(Buyer, out _) || !Claim(tx, Worker, cargo)) return false;
            var mark = Mark(cargo);
            tx.Do(() => cargo.RemovePart(mark), () => cargo.AddPart(mark));
            if (!TradeSystem.CanBeTraded(cargo, Seller, Buyer, "Sell")) return false;
            var carrierPack = Worker.GetPart<InventoryPart>();
            var buyerPack = Buyer.GetPart<InventoryPart>();
            var source = InventoryTransferSnapshot.Capture(carrierPack);
            var destination = InventoryTransferSnapshot.Capture(buyerPack, cargo);
            tx.Do(null, source.Restore);
            if (!source.Apply(() => carrierPack.RemoveObject(cargo))) return false;
            tx.Do(null, destination.Restore);
            if (!destination.Apply(() => buyerPack.AddRetrievedObject(cargo))) return false;
            var earlier = (Payout, PayoutRevision);
            tx.Do(() => { Phase = MerchantPickupPhase.Delivered; Escrow = 0; Payout += Price; PayoutRevision++; },
                () => { Phase = MerchantPickupPhase.Carrying; Escrow = Price + Fare; (Payout, PayoutRevision) = earlier; });
            tx.DeferCurrencyCredit(Worker, Fare);
            tx.BeforeCommit(() => CurrentZone(zone) && BuyerCurrent(zone) && CarrierCurrent(zone)
                && WorldResourceActions.Nearby(Worker, Buyer, zone) && WorldResourceActions.Carried(Buyer, cargo, single: false)
                && TermsMatch() && !LocalPorterReservationPart.Blocks(cargo) && !carrierPack.Objects.Contains(cargo)
                && TradeSystem.CanBeTraded(cargo, Seller, Buyer, "Sell"));
            tx.AfterCommit(() => {
                if (zone.GetEntityCell(Buyer)?.IsVisible == true) MessageLog.Add($"{Buyer.GetDisplayName()} receives the {CargoName()}. Your payment is ready.");
            });
            return true;
        }

        private bool CollectPayment(Entity actor, Entity counter, Zone zone, InventoryTransaction tx)
        {
            if (Payout <= 0 || !tx.TryClaim(Buyer, actor, Name)) return false;
            int amount = Payout;
            var cargo = Cargo;
            var box = Box;
            tx.Do(() => { Payout = 0; if (!Active) Cargo = Box = null; },
                () => { Payout = amount; Cargo = cargo; Box = box; });
            tx.DeferCurrencyCredit(actor, amount);
            tx.BeforeCommit(() => WorldResourceActions.Nearby(actor, counter, zone) && actor == Seller
                && (counter == Buyer ? BuyerCurrent(zone) : !BuyerCurrent(zone) && CarrierCurrent(zone)));
            tx.AfterCommit(() =>
            {
                string receipt = $"You collect {amount} dram{(amount == 1 ? "" : "s")} in delivery payments.";
                MessageLog.Add(receipt);
                MarketReceipts.Remember(actor, counter, receipt);
            });
            return true;
        }

        internal void EndOnDeath(Zone zone)
        {
            if (Active && CurrentZone(zone)) Execute(tx => Release(zone, tx));
        }

        private bool Release(Zone zone, InventoryTransaction tx)
        {
            var cargo = Cargo;
            if (!Active || Escrow <= 0 || !Claim(tx, Seller, cargo) || Box != null && !tx.TryClaim(Box, Seller, Name)) return false;
            bool atPublicPost = Phase == MerchantPickupPhase.Collecting && Box != null && Box == LoadingPost;
            var custodian = atPublicPost ? Box : Worker;
            if (WorldResourceActions.Carried(custodian, cargo, single: false)
                && (atPublicPost ? zone.GetCell(BoxX, BoxY) : zone.GetEntityCell(Worker)) is { } here)
            {
                var pack = custodian.GetPart<InventoryPart>();
                var origin = InventoryTransferSnapshot.Capture(pack);
                tx.Do(null, origin.Restore);
                if (!origin.Apply(() => pack.RemoveObject(cargo))) return false;
                tx.Do(null, () => { if (cargo.SpatialZone == zone) zone.RemoveEntity(cargo); });
                if (!zone.AddEntity(cargo, here.X, here.Y)) return false;
            }
            foreach (var entity in new[] { Box, cargo })
                if (Mark(entity) is { } mark)
                    tx.Do(() => entity.RemovePart(mark), () => entity.AddPart(mark));
            var phase = Phase;
            int money = Escrow;
            var sourceBox = Box;
            var note = Note;
            tx.Do(() => { Phase = MerchantPickupPhase.Released; Escrow = 0; Cargo = Box = null; Note = null; },
                () => { Phase = phase; Escrow = money; Cargo = cargo; Box = sourceBox; Note = note; });
            tx.DeferCurrencyCredit(Buyer, money);
            tx.AfterCommit(() => {
                if (zone.GetEntityCell(Worker)?.IsVisible == true || zone.GetEntityCell(Buyer)?.IsVisible == true)
                    MessageLog.Add("The pickup ends without a sale. Any surviving goods can be recovered.");
            });
            return true;
        }

        private bool Claim(InventoryTransaction tx, Entity actor, Entity cargo) => tx.TryClaim(Buyer, actor, Name)
            && tx.TryClaim(Worker, actor, Name) && tx.TryClaim(cargo, actor, Name);
        // The live order's own terms, re-checked at every step of the walk and before
        // every commit. It asks the intake what it takes, not one blueprint: a shop with
        // a choice of materials books the one that was actually in the box, and an order
        // for a single material is the same question with one answer.
        private bool TermsMatch() => Accepts(Cargo?.BlueprintName) && Units > 0
            && (Phase == MerchantPickupPhase.Collecting && ReservedStackSize > Units ? ReservedStackSize : Units) == Count(Cargo);
        private bool CanLiftBookedLot()
        {
            if (ReservedStackSize <= Units) return Fits(Cargo);
            long weight = (long)HandlingService.GetWeight(Cargo) * Units;
            return weight > 0 && weight <= int.MaxValue && LocalPorterPart.FitsWeight(Worker, Cargo, (int)weight, false, out _);
        }
        private bool Pending(Zone zone) => Phase == MerchantPickupPhase.Collecting && Funded && TermsMatch()
            && StandingSource(Box, zone) && zone.GetEntityPosition(Box) == (BoxX, BoxY)
            && Mark(Box) != null && Mark(Cargo) != null && SourceContains(Box, Cargo);
        private bool StandingSource(Entity source, Zone zone) => source != null && source == LoadingPost
            ? LoadingPointCurrent(zone) : FieldSitePart.StandingBox(source, zone);
        private bool SourceContains(Entity source, Entity cargo) => source == LoadingPost
            ? WorldResourceActions.Carried(source, cargo, single: false) : Contained(source, cargo);
        private bool Loaded() => Phase == MerchantPickupPhase.Carrying && Funded && TermsMatch() && Mark(Cargo) != null
            && WorldResourceActions.Carried(Worker, Cargo, single: false);
        private bool Fits(Entity cargo, bool alreadyCarried = false) =>
            LocalPorterPart.FitsWeight(Worker, cargo, InventoryPart.GetItemWeight(cargo), alreadyCarried, out _);
        internal static int WalkingFare(int steps) => 1 + (steps + 7) / 8;

        private static int Count(Entity item) => item?.GetPart<StackerPart>()?.StackCount ?? (item == null ? 0 : 1);
        /// <summary>Whether this order's intake takes that blueprint at all.</summary>
        internal bool Accepts(string blueprint)
        {
            if (string.IsNullOrEmpty(blueprint)) return false;
            if (string.IsNullOrEmpty(MaterialBlueprintsRaw)) return blueprint == MaterialBlueprint;
            foreach (var entry in MaterialBlueprintsRaw.Split(','))
                if (entry.Trim() == blueprint) return true;
            return false;
        }
        private static bool Contained(Entity box, Entity cargo) =>
            box.GetPart<ContainerPart>() is { IsLocked: false } store && cargo.SpatialZone == null
            && cargo.GetPart<PhysicsPart>() is { Takeable: true, Equipped: null } physics && physics.InInventory == box
            && store.Contents.Count(item => item?.ID == cargo.ID) == 1 && store.Contents.Contains(cargo);
        private LocalPorterReservationPart Mark(Entity entity) => entity?.GetPart<LocalPorterReservationPart>() is { } mark
            && mark.Ledger == Buyer && !string.IsNullOrEmpty(OrderID) && mark.OrderID == OrderID ? mark : null;

        private static bool Execute(Func<InventoryTransaction, bool> action)
        {
            var tx = new InventoryTransaction();
            try
            {
                if (!action(tx)) return false;
                tx.Commit();
                return true;
            }
            catch (Exception error)
            {
                Diag.Record("trade", "MerchantPickupInterrupted", payload: new { error = error.GetType().Name });
                return tx.IsCommitted;
            }
            finally { if (!tx.IsCommitted) tx.Rollback(); }
        }
    }

    public sealed class MerchantPickupCarrierPart : Part, IInventoryActionReceiptOwner, IDescribeQuickWorldState, IAcceptsWorkCrewCare
    {
        public override string Name => "MerchantPickupCarrier";
        public Entity Buyer;
        private MerchantPickupPart OrderPart => Buyer?.GetPart<MerchantPickupPart>() is { } order
            && order.Worker == ParentEntity ? order : null;
        internal bool HasActiveOrder => OrderPart?.Active == true;
        bool IAcceptsWorkCrewCare.AcceptsCareFrom(Entity actor, Zone zone) =>
            OrderPart is { Active: true } job && (job.Seller == actor || Buyer == actor)
            && WorldResourceActions.Ground(Buyer, zone);
        internal List<Cell> ReturnViaLoadingPoint(Zone zone) => OrderPart?.ReturnViaLoadingPoint(zone);
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;
        public bool OwnsInventoryReceipt(string command) => OrderPart?.OwnsInventoryReceipt(command) == true;
        public string DescribeState(DescribeContext context) => OrderPart?.DescribeState(context);

        public override bool HandleEvent(GameEvent e)
        {
            var order = OrderPart;
            if (order == null) return true;
            if (e.ID == "Died" && e.GetParameter<Entity>("Target") == ParentEntity)
                order.EndOnDeath(e.GetParameter<Zone>("Zone") ?? ParentEntity.SpatialZone);
            if (e.ID != AIBoredEvent.ID) return order.HandleCounter(ParentEntity, e);
            if (!order.TakeIdleTurn(ParentEntity.SpatialZone)) return true;
            e.Handled = true;
            return false;
        }
    }
}
