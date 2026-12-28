using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    public enum PeatClayOrderPhase { Open, AwaitingPickup, Returning, Delivered, HandedOver, Lost, KeptAfterRepair }

    /// <summary>One local clay purchase retained by the original cutters' notice.</summary>
    public sealed partial class PeatWorksClayOrderPart : Part, IInventoryActionReceiptOwner, IDescribeQuickWorldState, IMenuStatus
    {
        internal const int Price = 16;
        internal const string BookPrefix = "PeatClayBook|";
        private const string CancelPrefix = "PeatClayCancel|";
        private const string PayoutPrefix = "PeatClayPayout|";
        private const string BoxPayoutPrefix = "PeatClayBoxPayout|";
        private const string HandoverPrefix = "PeatClayHandover|";

        public override string Name => "PeatWorksClayOrder";
        public Entity Buyer, Rig, Seller, Still, Box, Cargo, Stock, LoadingGround;
        public int Budget, Escrow, Payout, Revision, DraftRevision, LoadingX, LoadingY, ExpiresAt;
        public string OrderID;
        public string PayoutBoxPlacement;
        public PeatClayOrderPhase Phase;
        public bool RequiresLoadingGuard;
        public BookedFreightWalk PickupWalk;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 37;

        private static Entity Notice(Zone zone)
        {
            if (zone?.ZoneID != SoddenDistrictPlan.WorksZoneID) return null;
            var notices = zone.GetCell(8, 11).Objects.Where(owner => owner.BlueprintName == "SoddenRouteNotice"
                && owner.GetProperty(SoddenDistrictBuilder.RoleKey) == "notice" && ExactGround(owner, zone)).Take(2).ToArray();
            return notices.Length == 1 ? notices[0] : null;
        }

        internal static PeatWorksClayOrderPart At(Zone zone) => Notice(zone)?.GetPart<PeatWorksClayOrderPart>();

        internal static PeatWorksClayOrderPart PendingForPlan(FieldPickupPlanPart plan, Entity actor, Zone zone)
            => plan != null && At(zone) is { } order && order.Still == plan.ParentEntity && order.Seller == actor
                && order.PendingStockCurrent(zone) ? order : null;
        internal static bool ReservesTradeStock(Entity buyer, Entity item, Zone zone)
            => item != null && At(zone) is { } order && order.Buyer == buyer
                && (order.Phase is PeatClayOrderPhase.Open or PeatClayOrderPhase.AwaitingPickup or PeatClayOrderPhase.Returning or PeatClayOrderPhase.Delivered)
                && (item == order.Stock || item == order.Cargo);

        internal static bool AcceptsClay(Entity item, Zone zone)
            => RepairMaterialPart.ReadPayment(WorldLocationContext.For(zone)?.Factory ?? HarvestablePart.Factory,
                item, RepairRecipeRegistry.Get(FieldWorkRigRules.Recipe), out _);

        private bool CurrentAccount(Zone zone) => At(zone) == this && ParentEntity?.GetPart<PeatWorksClayOrderPart>() == this;
        private static Cell Home(Zone zone) => zone.GetCell(PeatWorksCutterSite.HomeX, PeatWorksCutterSite.HomeY);
        private Cell Landing(Zone zone) => zone.GetCell(LoadingX, LoadingY);

        internal static bool RoleCommand(string command) => command != null && (command.StartsWith(BookPrefix, StringComparison.Ordinal)
            || command.StartsWith(CancelPrefix, StringComparison.Ordinal) || command.StartsWith(PayoutPrefix, StringComparison.Ordinal)
            || command.StartsWith(HandoverPrefix, StringComparison.Ordinal));

        public bool OwnsInventoryReceipt(string command) => command != null
            && (command.StartsWith(PayoutPrefix, StringComparison.Ordinal) || command.StartsWith(CancelPrefix, StringComparison.Ordinal));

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
            var zone = context.Zone;
            if (Seller == null || context.Viewer != Seller || !CurrentAccount(zone)
                || box != null && (box != Box || !WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box)))) return;
            switch (Phase)
            {
                case PeatClayOrderPhase.AwaitingPickup:
                    string source = box == null ? "your camp box" : "this box";
                    lines.Add(Cargo != null && OneClay(Box, zone) == Cargo && OwnMark() != null
                        ? $"One measure of clay reserved in {source}." : "The reserved clay is unavailable for pickup.");
                    if (Escrow == Price) lines.Add($"Payment held: {Price} drams. Ready when Ressa picks up.");
                    if (HasDoorVisit) lines.Add($"Ressa may use the door at {ThresholdX},{ThresholdY} for this pickup only.");
                    if (LoadingAdvice(zone) is { } advice) lines.Add(advice);
                    lines.Add("You can cancel at the cutters' notice before pickup.");
                    if (PickupWalk?.Route is { } walk) lines.Add($"Booked walk: {walk.Name}.");
                    break;
                case PeatClayOrderPhase.Returning:
                    lines.Add(ExactCarried(Buyer, Cargo) ? "Ressa has the clay and is returning to the rig." : "Ressa is missing the clay.");
                    break;
                case PeatClayOrderPhase.Delivered:
                    lines.Add(HandoffHint(context.Viewer, zone) ?? "Ressa brought the clay back to the rig.");
                    break;
                case PeatClayOrderPhase.HandedOver:
                    lines.Add(Rig?.GetPart<RepairablePart>()?.Repaired == true
                        ? "The rig is repaired." : "Ressa handed you both measures for the rig.");
                    break;
                case PeatClayOrderPhase.KeptAfterRepair:
                    lines.Add("Ressa kept the clay when the rig stopped needing the order.");
                    break;
                case PeatClayOrderPhase.Lost:
                    lines.Add("The clay did not reach the rig.");
                    break;
            }
            if (HasDoorVisit && Entrance(zone) is { } visit
                && WorldResourceActions.DisclosedGroundOccupant(visit.Door.ParentEntity, zone, visit.Sill))
            {
                var brace = DoorBraceActions.InstalledBrace(visit.Door.ParentEntity, zone);
                if (brace != null && WorldResourceActions.DisclosedGroundOccupant(brace, zone, visit.Sill))
                    lines.Add("Remove the brace so Ressa can use the door.");
                else if (LocalPorterPart.ObserveApproachStep(zone, visit.Outside, Buyer) == false)
                    lines.Add("Clear the step outside the door for Ressa.");
            }
            if (Payout == Price)
                lines.Add($"Payment ready: {Price} drams. " + (box != null && OriginalPaymentBox(box, zone)
                    ? "Collect here, at the cutters' notice" : "Collect at the cutters' notice")
                    + (LocalGatheringClaims.Alive(Buyer) ? " or from Ressa." : "."));
            else if (Phase is PeatClayOrderPhase.Returning or PeatClayOrderPhase.Delivered or PeatClayOrderPhase.HandedOver
                or PeatClayOrderPhase.KeptAfterRepair or PeatClayOrderPhase.Lost)
                lines.Add("Payment collected.");
            if (Phase is PeatClayOrderPhase.AwaitingPickup or PeatClayOrderPhase.Returning
                && SupplyStatus(zone).Trim() is { Length: > 0 } supply) lines.Add(supply);
        }

        private string LoadingAdvice(Zone zone)
        {
            var landing = Landing(zone);
            if (!CellStatusReadout.IsDisclosedCell(zone, landing) || !LayoutCurrent(zone)) return null;
            if (zone.GetEntityCell(Seller) == landing) return "Step off the loading square to let Ressa in.";
            if (!LoadingGuardReady(zone)) return "Ressa is waiting for the loading guard. Set up or restore the guard.";
            if (!LandingSafe(zone)) return "The loading square is unsafe or blocked. Clear it so Ressa can pick up.";
            return null;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction")) return true;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone;
            return AtNotice(actor, zone) ? HandleAccountAction(actor, zone, e, atBuyer: false) : true;
        }

        internal static bool HandleCutter(PeatWorksCutterPart role, GameEvent e)
        {
            if (e.ID is not ("GetInventoryActions" or "InventoryAction" or "Died") && e.ID != AIBoredEvent.ID) return true;
            var buyer = role.ParentEntity;
            var zone = e.GetParameter<Zone>("Zone") ?? buyer?.SpatialZone;
            var order = At(zone);
            if (order?.Buyer == buyer && e.ID == "Died" && e.GetParameter<Entity>("Target") == buyer)
            {
                order.ResolveInvalid(zone);
                return true;
            }
            if (order?.Buyer == buyer && e.ID == AIBoredEvent.ID && order.BuyerTurn(zone))
            {
                e.Handled = true;
                return false;
            }
            if (e.ID is not ("GetInventoryActions" or "InventoryAction")) return true;
            var seller = e.GetParameter<Entity>("Actor");
            if (!AtCutter(seller, buyer, zone)) return true;
            if (e.ID == "GetInventoryActions" || LocalCarrierOutfitting.IsCommand(e.GetStringParameter("Command")))
            {
                bool AtDutyPost(Zone area) => role.IsCurrent(area) && area.GetEntityCell(buyer) == Home(area)
                    && LocalPorterPart.CanDoLocalWork(buyer, area)
                    && (At(area) is not { } active || active.Buyer != buyer
                        || active.Phase is not (PeatClayOrderPhase.AwaitingPickup or PeatClayOrderPhase.Returning));
                if (!LocalCarrierOutfitting.Handle(buyer, e, AtDutyPost)) return false;
            }
            if (e.ID == "GetInventoryActions")
            {
                var rows = e.GetParameter<InventoryActionList>("Actions");
                if (rows != null && (order == null || order.Phase == PeatClayOrderPhase.Open) && role.IsCurrent(zone))
                    AddBookingRows(role, seller, zone, order, rows);
                return order?.Buyer == buyer ? order.HandleAccountAction(seller, zone, e, atBuyer: true) : true;
            }
            string command = e.GetStringParameter("Command");
            if (command?.StartsWith(BookPrefix, StringComparison.Ordinal) != true)
                return order?.Buyer == buyer ? order.HandleAccountAction(seller, zone, e, atBuyer: true) : true;
            if (e.GetParameter<InventoryTransaction>("InventoryTransaction") is { } tx)
                e.Handled = Book(role, seller, zone, command, tx);
            return !e.Handled;
        }

        private static void AddBookingRows(PeatWorksCutterPart role, Entity seller, Zone zone, PeatWorksClayOrderPart order, InventoryActionList rows)
        {
            bool offered = false;
            string refusal = null;
            foreach (var still in zone.GetReadOnlyEntitiesWithPart<FieldPickupPlanPart>())
            {
                if (!Quote(role, seller, zone, order, still, out var plan, out var clay, out var landing, out var outward, out var inward, out var entry, out string reason))
                {
                    refusal ??= reason;
                    continue;
                }
                var buyer = role.ParentEntity;
                int there = outward.Count;
                string key = BookingKey(seller, buyer, plan, clay, landing, order?.Revision ?? 0, there, inward.Count, entry);
                key += PorterMealCache.Terms(seller, plan, zone, out string serving);
                string guard = plan.RequireLoadingGuard ? " Guard must reach pickup." : "";
                string payment = "No fee. Pay ready at pickup. Your box, Ressa or cutters' notice." + serving;
                string loaded = $"{inward.Count} loaded to rig.";
                int pace = buyer.GetStatValue("Speed", TurnManager.DefaultSpeed);
                int loadedPace = buyer.GetPart<InventoryPart>().SpeedWithAddedObject(clay);
                var backTurns = LocalPorterQuote.EstimateWalkingTurns(inward, loadedPace, out _);
                if (entry != null)
                {
                    rows.AddActionWithHint("BookPeatClay", $"sell 1 {InventoryPart.GetUnitDisplayName(clay)} ({Price} drams) — let Ressa use my door",
                        key, $"This pickup only. Ressa opens your door at {entry.Sill.X},{entry.Sill.Y} and closes it if clear. "
                            + $"{there} steps in, {inward.Count} back, plus two door actions.{guard} {payment}",
                        'v', 55, time: ActionTime.OneAction);
                    offered = true;
                    continue;
                }
                var standard = rows.AddActionWithHint("BookPeatClay", $"sell one measure of {InventoryPart.GetUnitDisplayName(clay)} ({Price} drams) — standard route", key,
                    $"{there} {(there == 1 ? "step" : "steps")} to pickup, {loaded}{guard} {payment}",
                    'v', 55, time: ActionTime.OneAction);
                standard.WorldMenuAside = WalkingEstimate(outward, pace, backTurns);
                BookedFreightWalk.AddOccupiedStartRows(rows, "BookPeatClayViaWalk", seller, buyer, landing);
                foreach (var choice in PickupWalks(seller, buyer, zone, landing))
                {
                    var saved = rows.AddActionWithHint("BookPeatClayViaWalk", $"sell one measure of {InventoryPart.GetUnitDisplayName(clay)} ({Price} drams) — saved route: {choice.walk.Route.Name}",
                        key + "|" + choice.key,
                        $"About {choice.steps.Count} {(choice.steps.Count == 1 ? "step" : "steps")} to pickup (saved route), {loaded}{guard} {payment}",
                        '\0', 54, time: ActionTime.OneAction);
                    saved.WorldMenuAside = WalkingEstimate(choice.steps, pace, backTurns);
                }
                offered = true;
            }
            if (!offered)
                rows.AddDisabled("BookPeatClay", "sell one measure of clay", "pickup-not-ready",
                    refusal ?? "Plan a pickup from your camp still and put one measure of clay in its box.", 'v', 55);
        }

        private static string WalkingEstimate(IReadOnlyList<Cell> outward, int pace, int? back)
        {
            var there = LocalPorterQuote.EstimateWalkingTurns(outward, pace, out _);
            return there.HasValue && back.HasValue ? $"≈{there.Value}/{back.Value} turns" : null;
        }

        private static bool Quote(PeatWorksCutterPart role, Entity seller, Zone zone, PeatWorksClayOrderPart order, Entity still,
            out FieldPickupPlanPart plan, out Entity clay, out Cell landing, out IReadOnlyList<Cell> outward,
            out IReadOnlyList<Cell> inward, out PickupEntrance entry, out string refusal)
        {
            plan = still.GetPart<FieldPickupPlanPart>(); clay = null; landing = null; outward = inward = null;
            entry = null;
            refusal = null;
            var buyer = role.ParentEntity;
            if (plan == null || !plan.TryGetStillPickupLayout(seller, zone, out landing) || LocalPorterReservationPart.Blocks(plan.Storage))
                return false;
            if (!role.IsCurrent(zone) || Notice(zone) == null || !AtCutter(seller, buyer, zone)
                || !LocalPorterPart.CanDoLocalWork(buyer, zone) || zone.GetEntityCell(buyer) != Home(zone)
                || (order != null && (order.HasDoorVisit || order.Phase != PeatClayOrderPhase.Open || order.Buyer != buyer || order.Rig != role.Rig
                    || order.Budget != Price || order.Escrow != 0 || order.Payout != 0 || order.Revision == int.MaxValue
                    || !ExactCarried(buyer, order.Stock))) || CountClay(buyer) != (order == null ? 0 : 1))
                return Hold("Ressa is not ready for a pickup. Check with her again at the rig.", out refusal);
            clay = OneClay(plan.Storage, zone);
            if (clay == null) return Hold("Put one compatible measure of clay in the planned box.", out refusal);
            if (!Fits(buyer, clay)) return Hold("Ressa cannot carry this load with her current gear.", out refusal);
            if (plan.RequireLoadingGuard && !plan.LoadingGuardReady(zone, landing))
                return Hold("Assign a guard to the box that can reach the loading square.", out refusal);
            if (!LocalPorterPart.ClearStep(buyer, zone, landing) || PlacementCheck.Hazard(zone, landing, buyer))
                return Hold("Ressa needs a clear loading square. Clear it or choose a different one at the still.", out refusal);
            var stop = landing;
            outward = LocalPorterPart.Route(buyer, plan.Storage, zone, cell => cell == stop);
            inward = RouteHome(buyer, zone, stop);
            if (outward != null && inward != null) return true;
            entry = PickupEntrance.Offer(seller, buyer, zone, stop, Home(zone), out outward, out inward);
            if (entry == null)
                return Hold("Ressa needs a short, clear route to the box and back. Clear a passage or set up closer.", out refusal);
            return true;
        }

        private static bool Hold(string explanation, out string refusal)
        {
            refusal = explanation;
            return false;
        }

        private static IEnumerable<(BookedFreightWalk walk, IReadOnlyList<Cell> steps, string key)> PickupWalks(
            Entity seller, Entity buyer, Zone zone, Cell landing)
        {
            if (RouteRecording.Get(seller)?.Saved is not { } routes) yield break;
            foreach (var route in routes.Take(RouteRecording.MaxRoutes))
            {
                if (string.IsNullOrWhiteSpace(route?.Name) || route.Name.Length > RouteRecording.MaxNameLength) continue;
                var walk = BookedFreightWalk.FromLocalToLanding(route, buyer, zone, landing, out var steps);
                if (walk == null) continue;
                string key = Uri.EscapeDataString(route.Name) + ":"
                    + string.Join(",", walk.Route.Points.Select(point => $"{point.X}/{point.Y}/{point.Required}")) + ":"
                    + string.Join(",", steps.Select(step => $"{step.X}/{step.Y}"));
                yield return (walk, steps, key);
            }
        }

        private static bool Book(PeatWorksCutterPart role, Entity seller, Zone zone, string command, InventoryTransaction tx)
        {
            var bits = command.Split('|');
            if (bits.Length is not (11 or 12)) return false;
            var still = WorldResourceActions.ExactGround(zone, bits[3]);
            var anchor = Notice(zone);
            var account = At(zone);
            if (still == null || anchor == null || !Quote(role, seller, zone, account, still, out var plan, out var clay,
                    out var landing, out var outward, out var inward, out var entry, out _)) return false;
            var buyer = role.ParentEntity;
            string key = BookingKey(seller, buyer, plan, clay, landing, account?.Revision ?? 0, outward.Count, inward.Count, entry);
            key += PorterMealCache.Terms(seller, plan, zone, out _);
            string walkKey = bits.Length == 12 ? bits[11] : null;
            if (entry != null && walkKey != null) return false;
            var walk = walkKey == null ? null : PickupWalks(seller, buyer, zone, landing).FirstOrDefault(choice => choice.key == walkKey).walk;
            if (walkKey == null ? command != key : walk == null || command != key + "|" + walkKey) return false;
            var box = plan.Storage;
            if (!tx.TryClaim(anchor, seller, BookPrefix) || !tx.TryClaim(buyer, seller, BookPrefix)
                || !tx.TryClaim(box, seller, BookPrefix) || !tx.TryClaim(clay, seller, BookPrefix)
                || !tx.TryClaim(still, seller, BookPrefix)) return false;

            // Opening the work purse assigns one finite measure once to this exact native visitor.
            // Cancellation reuses this saved purse and stock.
            if (account == null)
            {
                var factory = WorldLocationContext.For(zone)?.Factory;
                var stock = factory?.CreateEntity("FireClay");
                var inventory = buyer.GetPart<InventoryPart>();
                if (stock?.BlueprintName != "FireClay" || stock.ID == clay.ID || stock.SpatialZone != null || !IsOneClay(stock, zone)
                    || stock.GetPart<PhysicsPart>()?.InInventory != null || !Fits(buyer, stock)
                    || zone.GetReadOnlyEntities().Any(owner => owner.ID == stock.ID || owner.GetPart<InventoryPart>()?.Objects.Any(item => item.ID == stock.ID) == true
                        || owner.GetPart<ContainerPart>()?.Contents.Any(item => item.ID == stock.ID) == true)
                    || Notice(zone) != anchor || At(zone) != null || CountClay(buyer) != 0 || !tx.TryClaim(stock, seller, BookPrefix)) return false;
                account = new PeatWorksClayOrderPart { Buyer = buyer, Rig = role.Rig, Budget = Price, Stock = stock };
                var issued = account;
                tx.Do(() => anchor.AddPart(issued), () => anchor.RemovePart(issued));
                var pack = InventoryTransferSnapshot.Capture(inventory, stock);
                tx.Do(null, pack.Restore);
                if (!pack.Apply(() => inventory.AddRetrievedObject(stock)) || !ExactCarried(buyer, stock) || !Fits(buyer, clay)) return false;
            }
            return account.Begin(seller, still, plan, clay, landing, command, walk, walkKey, entry, zone, tx);
        }

        private bool Begin(Entity seller, Entity still, FieldPickupPlanPart plan, Entity cargo, Cell landing, string command,
            BookedFreightWalk walk, string walkKey, PickupEntrance entry, Zone zone, InventoryTransaction tx)
        {
            var box = plan.Storage;
            PorterMealCache.Bind(seller, Buyer, plan, zone, command, tx);
            var mark = new LocalPorterReservationPart { Ledger = ParentEntity, OrderID = command };
            int revision = Revision;
            tx.Do(() =>
            {
                Box = box; Still = still; Seller = seller; Cargo = cargo; LoadingGround = plan.LoadingGround;
                LoadingX = landing.X; LoadingY = landing.Y; DraftRevision = plan.Revision;
                RequiresLoadingGuard = plan.RequireLoadingGuard;
                PickupWalk = walk;
                SetVisit(entry);
                ExpiresAt = (int)Math.Min(int.MaxValue, (long)WorldClock.CurrentTick + WorldClock.DayLengthTicks);
                Budget = 0; Escrow = Price; Revision = revision + 1; OrderID = command;
                Phase = PeatClayOrderPhase.AwaitingPickup;
                box.AddPart(mark);
            }, () =>
            {
                box.RemovePart(mark);
                ClearDraft(); SetVisit(null); Budget = Price; Escrow = 0; Revision = revision; Phase = PeatClayOrderPhase.Open;
            });
            tx.BeforeCommit(() => AtCutter(seller, Buyer, zone) && PendingStockCurrent(zone)
                && LocalPorterPart.CanDoLocalWork(Buyer, zone) && CanLoad(zone)
                && (entry == null || !entry.Door.IsOpen && entry.Approach(Buyer, zone) != null)
                && (walk == null || PickupWalk == walk && PickupWalks(seller, Buyer, zone, landing).Any(choice => choice.key == walkKey)));
            tx.AfterCommit(() => MessageLog.Add(entry != null
                ? $"Ressa sets aside {Price} drams. She can use your door for this pickup only."
                : walk == null
                ? $"Ressa sets aside {Price} drams and will collect one measure at the agreed spot."
                : $"Ressa sets aside {Price} drams and will collect the clay via {walk.Route.Name}."));
            return true;
        }

        private bool HandleAccountAction(Entity actor, Zone zone, GameEvent e, bool atBuyer)
        {
            if (actor != Seller || !CurrentAccount(zone)) return true;
            if (e.ID == "GetInventoryActions")
            {
                var rows = e.GetParameter<InventoryActionList>("Actions");
                if (Phase == PeatClayOrderPhase.AwaitingPickup)
                    rows?.AddActionWithHint("CancelPeatClay", "cancel clay sale", Key(CancelPrefix),
                        "Release the reserved measure and leave it in the same box.", '\0', 56, time: ActionTime.Free);
                if (Payout == Price)
                    rows?.AddActionWithHint("CollectPeatClay", $"collect clay payment ({Price} drams)", Key(PayoutPrefix),
                        "Take the money Ressa set aside at pickup.", '\0', 57, time: ActionTime.Free);
                if (atBuyer && AtRepairHandoff(zone))
                {
                    if (LoadRefusal(actor) is string refusal)
                        rows?.AddDisabled("TakePeatWorkClay", "take two measures for the rig", "rig-clay-load",
                            refusal, 'v', 55);
                    else
                        rows?.AddActionWithHint("TakePeatWorkClay", "take two measures for the rig", Key(HandoverPrefix),
                            "Use Repair on the rig with these two measures.", 'v', 55, time: ActionTime.OneAction);
                }
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (!RoleCommand(command) || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx) return true;
            bool Near() => atBuyer ? AtCutter(actor, Buyer, zone) : AtNotice(actor, zone);
            e.Handled = command == Key(CancelPrefix) ? Near() && Cancel(actor, zone, tx, Near)
                : command == Key(PayoutPrefix) ? Near() && Pay(actor, zone, tx, Near)
                : atBuyer && command == Key(HandoverPrefix) && Near() && Handover(actor, zone, tx);
            return !e.Handled;
        }

        private bool Pay(Entity actor, Zone zone, InventoryTransaction tx, Func<bool> nearby)
        {
            if (Payout != Price || (long)TradeSystem.GetDrams(actor) + Price > int.MaxValue
                || !tx.TryClaim(ParentEntity, actor, PayoutPrefix)) return false;
            tx.Do(() => Payout = 0, () => Payout = Price);
            tx.DeferCurrencyCredit(actor, Price);
            tx.BeforeCommit(() => CurrentAccount(zone) && Seller == actor && nearby());
            tx.AfterCommit(() =>
            {
                string hint = HandoffHint(actor, zone);
                MessageLog.Add($"You collect {Price} drams for the clay." + (hint == null ? "" : " " + hint));
            });
            return true;
        }

        internal static bool IsBoxPayout(string command) => command?.StartsWith(BoxPayoutPrefix, StringComparison.Ordinal) == true;

        private bool OriginalPaymentBox(Entity box, Zone zone)
        {
            if (box != Box || !FieldSitePart.StandingBox(box, zone) || !ExactGround(box, zone)
                || !WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box))) return false;
            string stamp = PayoutBoxPlacement;
            // Earlier unpaid orders retained the original box placement on the agreed plan.
            if (string.IsNullOrEmpty(stamp) && Still?.GetPart<FieldPickupPlanPart>() is { } plan
                && plan.ParentEntity == Still && plan.SiteOwner == Seller && plan.Storage == box && plan.Revision == DraftRevision)
                stamp = plan.StoragePlacement;
            return !string.IsNullOrEmpty(stamp) && FieldPickupPlanPart.Placement(box, zone) == stamp;
        }

        private bool CanReachPaymentBox(Entity actor, Entity box, Zone zone) => actor == Seller
            && PlayerCanUse(actor, box, zone) && OriginalPaymentBox(box, zone);

        internal void AddBoxPayment(Entity actor, Entity box, Zone zone, InventoryActionList rows)
        {
            if (Payout == Price && CanReachPaymentBox(actor, box, zone))
                rows?.AddActionWithHint("CollectPeatClay", $"collect clay payment ({Price} drams)", Key(BoxPayoutPrefix),
                    "Take the payment Ressa left at pickup.", '\0', 57, time: ActionTime.Free);
        }

        internal bool TakeBoxPayment(Entity actor, Entity box, Zone zone, string command, InventoryTransaction tx)
        {
            bool Near() => CanReachPaymentBox(actor, box, zone);
            return tx != null && Payout == Price && command == Key(BoxPayoutPrefix) && Near()
                && tx.TryClaim(box, actor, BoxPayoutPrefix) && Pay(actor, zone, tx, Near);
        }

        private bool Cancel(Entity actor, Zone zone, InventoryTransaction tx, Func<bool> nearby = null)
        {
            if (Phase != PeatClayOrderPhase.AwaitingPickup || Escrow != Price || Budget != 0
                || !tx.TryClaim(ParentEntity, actor, CancelPrefix)) return false;
            var box = Box; var mark = OwnMark();
            PorterMealCache.Release(box, OrderID, tx);
            var saved = (Seller, Still, Box, Cargo, LoadingGround, LoadingX, LoadingY, DraftRevision, ExpiresAt, OrderID, RequiresLoadingGuard, PickupWalk);
            tx.Do(() =>
            {
                if (mark != null) box.RemovePart(mark);
                ClearDraft(); Budget = Price; Escrow = 0; Phase = PeatClayOrderPhase.Open;
            }, () =>
            {
                (Seller, Still, Box, Cargo, LoadingGround, LoadingX, LoadingY, DraftRevision, ExpiresAt, OrderID, RequiresLoadingGuard, PickupWalk) = saved;
                if (mark != null) box.AddPart(mark);
                Budget = 0; Escrow = Price; Phase = PeatClayOrderPhase.AwaitingPickup;
            });
            tx.BeforeCommit(() => CurrentAccount(zone) && Phase == PeatClayOrderPhase.Open && (nearby == null || nearby()));
            tx.AfterCommit(() =>
            {
                var here = zone.GetEntityCell(Buyer);
                if (!OpenedForPickup && here != zone.GetCell(InsideX, InsideY) && here != zone.GetCell(ThresholdX, ThresholdY))
                    SetVisit(null);
                MessageLog.Add(HasDoorVisit ? "Ressa releases the clay. She can still leave by the same door."
                    : "Ressa releases the reserved clay.");
            });
            return true;
        }

        private void ClearDraft()
        {
            Seller = Still = Box = Cargo = LoadingGround = null;
            LoadingX = LoadingY = DraftRevision = ExpiresAt = 0;
            OrderID = null;
            RequiresLoadingGuard = false;
            PickupWalk = null;
        }

        private bool BuyerTurn(Zone zone)
        {
            if (!CurrentAccount(zone) || !LocalPorterPart.CanDoLocalWork(Buyer, zone)) return false;
            var here = zone.GetEntityCell(Buyer);
            if (Phase == PeatClayOrderPhase.AwaitingPickup)
            {
                if (!PendingStockCurrent(zone))
                {
                    Execute(tx => Cancel(Buyer, zone, tx));
                    return true;
                }
                if (!LandingSafe(zone)) return true;
                if (HasDoorVisit) return EnterForPickup(zone, here);
                if (PickupWalk is { } walk)
                {
                    var result = walk.Advance(Buyer, zone, next => StepTo(zone, next,
                        () => PickupWalk == walk && PendingStockCurrent(zone) && LandingSafe(zone)));
                    if (result == FreightWalkResult.LegComplete && here == Landing(zone)) Execute(tx => Collect(zone, tx));
                    return true;
                }
                if (here == Landing(zone))
                {
                    Execute(tx => Collect(zone, tx));
                    return true;
                }
                var landing = Landing(zone);
                var route = LocalPorterPart.Route(Buyer, Box, zone, cell => cell == landing);
                bool OutwardCurrent() => PendingStockCurrent(zone) && LandingSafe(zone);
                return TrySupplyStop(zone, route, OutwardCurrent) || Step(zone, route, OutwardCurrent);
            }
            if (Phase == PeatClayOrderPhase.Returning)
            {
                if (!CarryingBoth()) return Execute(MarkLost);
                if (!FitsWhileLoaded()) return true;
                bool AtPaidStop() => Phase == PeatClayOrderPhase.Returning && CurrentAccount(zone) && CarryingBoth()
                    && zone.GetEntityCell(Buyer) == Landing(zone) && LocalPorterPart.CanDoLocalWork(Buyer, zone)
                    && PayoutBoxPlacement == FieldPickupPlanPart.Placement(Box, zone);
                if (PorterMealCache.TryPickupServing(Buyer, Seller, Box, zone, OrderID, AtPaidStop)) return true;
            }
            if (HasDoorVisit && LeavePickup(zone, here)) return true;
            if (Phase != PeatClayOrderPhase.Returning) return false;
            if (here == Home(zone))
            {
                Phase = PeatWorksCutterSite.DamagedRig(Rig, zone) ? PeatClayOrderPhase.Delivered : PeatClayOrderPhase.KeptAfterRepair;
                if (here.IsVisible) MessageLog.Add(Phase == PeatClayOrderPhase.Delivered
                    ? HandoffHint(Seller, zone) ?? "Ressa brings the clay back to the rig."
                    : "Ressa returns and keeps the clay she bought.");
                return true;
            }
            var inward = RouteHome(Buyer, zone);
            bool ReturnCurrent() => Phase == PeatClayOrderPhase.Returning && CarryingBoth() && FitsWhileLoaded();
            return TrySupplyStop(zone, inward, ReturnCurrent) || Step(zone, inward, ReturnCurrent);
        }

        private bool Step(Zone zone, List<Cell> route, Func<bool> stillAllowed)
        {
            if (route is { Count: > 0 }) StepTo(zone, route[0], stillAllowed);
            return true;
        }

        private bool StepTo(Zone zone, Cell next, Func<bool> stillAllowed)
        {
            var here = zone.GetEntityCell(Buyer);
            return MovementSystem.TryMoveChecked(Buyer, zone, next.X - here.X, next.Y - here.Y,
                () => CurrentAccount(zone) && zone.GetEntityCell(Buyer) == here && LocalPorterPart.CanDoLocalWork(Buyer, zone)
                    && stillAllowed() && LocalPorterPart.ClearStep(Buyer, zone, next));
        }

        private bool Collect(Zone zone, InventoryTransaction tx)
        {
            bool AtPickup() => zone.GetEntityCell(Buyer) == Landing(zone) && LocalPorterPart.CanDoLocalWork(Buyer, zone) && CanLoad(zone);
            if (!PendingStockCurrent(zone) || !AtPickup() || !ClaimParticipants(Buyer, tx)
                || !tx.TryClaim(Box, Buyer, BookPrefix)) return false;
            var box = Box.GetPart<ContainerPart>();
            var mark = OwnMark();
            var source = InventoryTransferSnapshot.Capture(box);
            var inventory = Buyer.GetPart<InventoryPart>();
            tx.Do(null, source.Restore);
            if (!source.Apply(() => box.RemoveItem(Cargo))) return false;
            var destination = InventoryTransferSnapshot.Capture(inventory, Cargo);
            tx.Do(null, destination.Restore);
            if (!destination.Apply(() => inventory.AddRetrievedObject(Cargo)) || !CarryingBoth()) return false;
            var walk = PickupWalk;
            var oldPlacement = PayoutBoxPlacement;
            string placement = Still.GetPart<FieldPickupPlanPart>().StoragePlacement;
            tx.Do(() =>
            {
                Box.RemovePart(mark);
                Phase = PeatClayOrderPhase.Returning;
                Escrow = 0;
                Payout = Price;
                PickupWalk = null;
                PayoutBoxPlacement = placement;
            }, () =>
            {
                Box.AddPart(mark);
                Phase = PeatClayOrderPhase.AwaitingPickup;
                Escrow = Price;
                Payout = 0;
                PickupWalk = walk;
                PayoutBoxPlacement = oldPlacement;
            });
            tx.BeforeCommit(() => CurrentAccount(zone) && LayoutCurrent(zone) && Box.GetPart<ContainerPart>() == box
                && !box.Contents.Contains(Cargo) && CarryingBoth() && zone.GetEntityCell(Buyer) == Landing(zone)
                && FitsWhileLoaded() && LandingSafe(zone) && LocalPorterPart.CanDoLocalWork(Buyer, zone)
                && (HasDoorVisit ? EntryReady(zone) : RouteHome(Buyer, zone) != null));
            tx.AfterCommit(() =>
            {
                if (Landing(zone).IsVisible) MessageLog.Add("Ressa takes the clay from the box. Your payment is ready.");
            });
            return true;
        }

        internal string HandoffHint(Entity actor, Zone zone)
        {
            if (actor != Seller || !LocalGatheringClaims.PlayerAvailable(actor, zone) || !CurrentAccount(zone)
                || Buyer?.GetPart<PeatWorksCutterPart>()?.Rig != Rig || FactionManager.IsHostile(Buyer, actor)) return null;
            if (Phase == PeatClayOrderPhase.Returning && CarryingBoth() && PeatWorksCutterSite.DamagedRig(Rig, zone))
                return "Take both measures when Ressa returns to the rig.";
            return AtRepairHandoff(zone) ? LoadRefusal(actor) ?? "Take both measures from Ressa by the rig." : null;
        }

        private string LoadRefusal(Entity actor)
        {
            long weight = (long)InventoryPart.GetItemWeight(Cargo) + InventoryPart.GetItemWeight(Stock);
            return CarriedStorage.FitsCombinedLoad(actor.GetPart<InventoryPart>(), weight)
                ? null : $"Make room for Ressa's clay ({weight} lb).";
        }

        private bool Handover(Entity actor, Zone zone, InventoryTransaction tx)
        {
            var pack = actor.GetPart<InventoryPart>();
            var source = Buyer.GetPart<InventoryPart>();
            if (!AtRepairHandoff(zone) || LoadRefusal(actor) != null || !ClaimParticipants(actor, tx)) return false;
            var withdraw = InventoryTransferSnapshot.Capture(source);
            var receive = InventoryTransferSnapshot.Capture(pack, Cargo, Stock);
            tx.Do(null, withdraw.Restore);
            if (!withdraw.Apply(() => source.RemoveObject(Cargo) && source.RemoveObject(Stock))) return false;
            tx.Do(null, receive.Restore);
            if (!receive.Apply(() => pack.AddRetrievedObject(Cargo) && pack.AddRetrievedObject(Stock))) return false;
            tx.Do(() => Phase = PeatClayOrderPhase.HandedOver, () => Phase = PeatClayOrderPhase.Delivered);
            tx.BeforeCommit(() => CurrentAccount(zone) && Seller == actor && AtCutter(actor, Buyer, zone)
                && PeatWorksCutterSite.DamagedRig(Rig, zone) && zone.GetEntityCell(Buyer) == Home(zone)
                && ExactCarried(actor, Cargo) && ExactCarried(actor, Stock));
            tx.AfterCommit(() => MessageLog.Add("Ressa hands you both measures. Choose Repair at the rig."));
            return true;
        }

        internal static void Reconcile(Entity player, Zone zone)
        {
            if (player?.HasTag("Player") == true && player.SpatialZone == zone) At(zone)?.ResolveInvalid(zone);
        }

        private void ResolveInvalid(Zone zone)
        {
            if (!CurrentAccount(zone)) return;
            if (Phase == PeatClayOrderPhase.AwaitingPickup && !PendingStockCurrent(zone)) Execute(tx => Cancel(Seller ?? Buyer, zone, tx));
            if ((Phase is PeatClayOrderPhase.Returning or PeatClayOrderPhase.Delivered) && !CarryingBoth()) Execute(MarkLost);
            else if (Phase == PeatClayOrderPhase.Delivered && !PeatWorksCutterSite.DamagedRig(Rig, zone))
                Phase = PeatClayOrderPhase.KeptAfterRepair;
        }

        private bool MarkLost(InventoryTransaction tx)
        {
            if (!tx.TryClaim(ParentEntity, Seller ?? Buyer, BookPrefix)) return false;
            PorterMealCache.Release(Box, OrderID, tx);
            var previous = Phase;
            tx.Do(() => Phase = PeatClayOrderPhase.Lost, () => Phase = previous);
            return true;
        }

        private bool AtRepairHandoff(Zone zone) => Phase == PeatClayOrderPhase.Delivered && CarryingBoth() && FitsWhileLoaded()
            && PeatWorksCutterSite.DamagedRig(Rig, zone) && zone.GetEntityCell(Buyer) == Home(zone);
        private bool AtNotice(Entity actor, Zone zone) => CurrentAccount(zone) && PlayerCanUse(actor, ParentEntity, zone);
        private static bool AtCutter(Entity actor, Entity buyer, Zone zone) => LocalGatheringClaims.Alive(buyer)
            && PlayerCanUse(actor, buyer, zone) && !FactionManager.IsHostile(buyer, actor);
        private static bool PlayerCanUse(Entity actor, Entity target, Zone zone) => actor?.HasTag("Player") == true
            && PreparationActions.CurrentActor(actor, zone) && WorldResourceActions.Nearby(actor, target, zone)
            && RouteWorkMenu.Visible(zone.GetEntityCell(target)) && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;
        private bool PendingStockCurrent(Zone zone) => Phase == PeatClayOrderPhase.AwaitingPickup && Escrow == Price && Budget == 0
            && WorldClock.CurrentTick < ExpiresAt && CurrentAccount(zone) && LocalGatheringClaims.Alive(Buyer)
            && ExactGround(Buyer, zone) && PeatWorksCutterSite.DamagedRig(Rig, zone) && LayoutCurrent(zone)
            && ExactCarried(Buyer, Stock) && CountClay(Buyer) == 1 && OneClay(Box, zone) == Cargo && OwnMark() != null;
        internal bool HasReservedGuardedPickup(FieldPickupPlanPart plan, Zone zone) => RequiresLoadingGuard
            && plan.ParentEntity == Still && plan.SiteOwner == Seller && plan.Storage == Box
            && PendingStockCurrent(zone);

        internal bool TryStageLandingMove(FieldPickupPlanPart prior, FieldPickupPlanPart next, Entity seller, Zone zone, InventoryTransaction tx)
        {
            var mark = OwnMark();
            if (HasDoorVisit || mark == null || PendingForPlan(prior, seller, zone) != this || next.Storage != Box
                || next.RequireLoadingGuard != RequiresLoadingGuard || !ClaimParticipants(seller, tx)) return false;
            var previous = (LoadingGround, LoadingX, LoadingY, DraftRevision, PickupWalk);
            var moved = (next.LoadingGround, next.LoadingX, next.LoadingY, next.Revision);
            string id = OrderID;
            int deadline = ExpiresAt;
            tx.Do(() => { (LoadingGround, LoadingX, LoadingY, DraftRevision) = moved; PickupWalk = null; },
                () => (LoadingGround, LoadingX, LoadingY, DraftRevision, PickupWalk) = previous);
            tx.BeforeCommit(() => OrderID == id && ExpiresAt == deadline && OwnMark() == mark && PendingStockCurrent(zone));
            return true;
        }
        private bool LayoutCurrent(Zone zone) => Still?.GetPart<FieldPickupPlanPart>() is { } plan && plan.Revision == DraftRevision
            && plan.RequireLoadingGuard == RequiresLoadingGuard
            && plan.Storage == Box && plan.LoadingGround == LoadingGround && plan.TryGetStillPickupLayout(Seller, zone, out var landing)
            && landing == Landing(zone);
        private bool LoadingGuardReady(Zone zone) => !RequiresLoadingGuard
            || Still?.GetPart<FieldPickupPlanPart>()?.LoadingGuardReady(zone, Landing(zone)) == true;
        private bool LandingSafe(Zone zone) => LocalPorterPart.ClearStep(Buyer, zone, Landing(zone))
            && !PlacementCheck.Hazard(zone, Landing(zone), Buyer) && LoadingGuardReady(zone);
        private bool CanLoad(Zone zone) => LandingSafe(zone) && Fits(Buyer, Cargo)
            && (HasDoorVisit ? EntryReady(zone) : RouteHome(Buyer, zone, Landing(zone)) != null);
        private bool FitsWhileLoaded() => LocalPorterPart.FitsWeight(Buyer, Cargo, InventoryPart.GetItemWeight(Cargo), true, out _)
            && LocalPorterPart.FitsWeight(Buyer, Stock, InventoryPart.GetItemWeight(Stock), true, out _);
        private bool CarryingBoth() => LocalGatheringClaims.Alive(Buyer) && Cargo != Stock && ExactCarried(Buyer, Cargo) && ExactCarried(Buyer, Stock);
        private bool ClaimParticipants(Entity actor, InventoryTransaction tx) => tx.TryClaim(ParentEntity, actor, BookPrefix)
            && tx.TryClaim(Buyer, actor, BookPrefix) && tx.TryClaim(Cargo, actor, BookPrefix) && tx.TryClaim(Stock, actor, BookPrefix);
        private LocalPorterReservationPart OwnMark() => Box?.GetPart<LocalPorterReservationPart>() is { } mark
            && mark.Ledger == ParentEntity && mark.OrderID == OrderID && !string.IsNullOrEmpty(OrderID) ? mark : null;
        private static bool ExactGround(Entity entity, Zone zone) => WorldResourceActions.Ground(entity, zone)
            && WorldResourceActions.ExactGround(zone, PreparationActions.Escaped(entity)) == entity;
        private static bool ExactCarried(Entity actor, Entity item) => IsOneClay(item, actor?.SpatialZone) && PreparationActions.Carried(actor, item)
            && WorldResourceActions.ExactCarried(actor, PreparationActions.Escaped(item)) == item;
        private static bool IsOneClay(Entity item, Zone zone) => item?.GetPart<StackerPart>() is { StackCount: 1 } stack && stack.ParentEntity == item
            && item.HasTag("Item") && !item.HasPart<ContainerPart>() && !item.HasPart<InstallablePart>()
            && item.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Equipped: null } physics && physics.ParentEntity == item
            && AcceptsClay(item, zone);
        private static Entity OneClay(Entity box, Zone zone)
        {
            if (!ExactGround(box, zone) || box.GetPart<ContainerPart>() is not { IsLocked: false } contents || contents.ParentEntity != box) return null;
            var candidates = contents.Contents.Where(item => IsOneClay(item, zone) && item.SpatialZone == null
                && item.GetPart<PhysicsPart>().InInventory == box && !LocalPorterReservationPart.Blocks(item)).Take(2).ToArray();
            if (candidates.Length != 1) return null;
            var candidate = candidates[0];
            return contents.Contents.Count(item => item?.ID == candidate.ID) == 1
                && !zone.GetReadOnlyEntities().Any(owner => owner.ID == candidate.ID) ? candidate : null;
        }
        private static bool Fits(Entity buyer, Entity item) => LocalPorterPart.FitsWeight(buyer, item, InventoryPart.GetItemWeight(item), false, out _);
        private static List<Cell> RouteHome(Entity buyer, Zone zone, Cell from = null)
            => LocalPorterPart.RouteToCell(buyer, zone.GetCell(PeatWorksCutterSite.RigX, PeatWorksCutterSite.RigY), zone, cell => cell == Home(zone), from);
        private static long CountClay(Entity actor) => actor.GetPart<InventoryPart>().Objects
            .Where(item => AcceptsClay(item, actor.SpatialZone))
            .Sum(item => (long)Math.Max(0, item.GetPart<StackerPart>()?.StackCount ?? 1));
        private string Key(string prefix) => $"{prefix}{ParentEntity.ID}|{Seller.ID}|{Revision}";
        private static string BookingKey(Entity seller, Entity buyer, FieldPickupPlanPart plan, Entity cargo, Cell stop,
            int revision, int there, int back, PickupEntrance entry)
            => FormattableString.Invariant($"{BookPrefix}{seller.ID}|{buyer.ID}|{PreparationActions.Escaped(plan.ParentEntity)}|{plan.Storage.ID}|{cargo.ID}|{plan.Revision}|{revision}|{stop.X},{stop.Y}|{there}|{back}")
                + (entry == null ? "" : ":visit:" + entry.Stamp);

        private bool Execute(Func<InventoryTransaction, bool> apply)
        {
            var transaction = new InventoryTransaction();
            try
            {
                if (!apply(transaction)) return false;
                transaction.Commit();
                return transaction.IsCommitted;
            }
            catch (Exception error)
            {
                Diag.Record("ai", "PeatClayOrderInterrupted", Buyer, Box,
                    payload: new { phase = Phase.ToString(), error = error.GetType().Name });
                return transaction.IsCommitted;
            }
            finally { if (!transaction.IsCommitted) transaction.Rollback(); }
        }
    }
}
