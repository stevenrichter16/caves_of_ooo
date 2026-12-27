using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A counter that is short of something its own settlement used to supply. While the
    /// installation named by <see cref="SiteId"/> is out of order this counter pays the
    /// full local worth of <see cref="Wants"/> instead of its haggled price, and says so.
    /// Once the site is mended the premium ends by itself: the settlement supplies itself
    /// again, which is the visible consequence of having mended it.
    ///
    /// The premium is capped at the lot's own worth and at the buyer's purse, the same two
    /// ceilings a shortage delivery keeps (<see cref="MerchantKitchenPart.ShortageOffer"/>),
    /// so a shop still sells dearer than it buys and no counter can be drained.
    /// </summary>
    public sealed class PlaceDemandPart : Part, IDescribeState, ICommercialNeed
    {
        public override string Name => "PlaceDemand";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;

        public string Place = "", SiteId = "", Wants = "";
        /// <summary>Sales that took at least one unit under the premium. Never reset: it is what the counter owes
        /// the traveller who kept it going while its own supply was down.</summary>
        public int Lots;
        /// <summary>Units taken under the premium, ever. A sale of four counts one lot and four units.</summary>
        public int TotalUnits;
        /// <summary>Finite needs only: units set aside toward the present need. Saved, so a fresh
        /// purse, a reopened menu, travel or Continue cannot restore an allowance already used.</summary>
        public int Units;
        /// <summary>Finite needs only: the place has done its work with the present units and that work stands.</summary>
        public bool Staked;
        /// <summary>Finite needs only: how many times the place has done that work from deliveries.</summary>
        public int Rounds;
        /// <summary>The site's recorded turns for this counter's completed patch. Older saves have no attribution.</summary>
        public int CrewPatchResolvedAtTurn = -1, CrewPatchRelapseAtTurn = -1;

        internal PlaceDemandDefinition Definition()
        {
            var trader = ParentEntity?.GetPart<TraderPart>();
            var demand = trader == null ? null : PlaceDemands.For(ParentEntity.SpatialZone?.ZoneID, trader.StockTable);
            return demand != null && demand.SiteId == SiteId && demand.Wants == Wants ? demand : null;
        }

        private RepairableSiteState Site() => SettlementManager.Current?.GetSite(ParentEntity?.SpatialZone?.ZoneID, SiteId);

        string ICommercialNeed.Purpose => "site." + SiteId;

        // Remaining can synchronise a relapse or complete a patch. A quote
        // must leave both actions to the owner, even when it is already due.
        int ICommercialNeed.OpenUnits(Entity sample, int tick)
        {
            var demand = Definition();
            var zone = ParentEntity?.SpatialZone;
            var settlements = WorldLocationContext.For(zone)?.SettlementManager ?? SettlementManager.Current;
            if (demand == null || !demand.Finite || !demand.Accepts(sample?.BlueprintName)
                || Units < 0 || Staked || settlements == null || zone == null
                || !settlements.TryGetExistingSite(zone.ZoneID, SiteId, out var site)
                || site.Stage >= RepairStage.TemporarilyPurified || demand.HasPendingContract(settlements, zone.ZoneID)) return 0;
            return Math.Max(0, demand.Need - Units);
        }

        /// <summary>
        /// Brings a finite need up to date with the site, lazily, when someone looks or
        /// trades: no per-turn simulation. Work done from deliveries that has since failed
        /// opens a new need; a full need whose work could not be done yet is tried again.
        /// </summary>
        private void Sync(PlaceDemandDefinition demand)
        {
            if (demand == null || !demand.Finite || Site() is not { } site) return;
            bool broken = site.Stage < RepairStage.TemporarilyPurified;
            if (Staked && broken)
            {
                Staked = false;
                Units = 0;
                CrewPatchResolvedAtTurn = CrewPatchRelapseAtTurn = -1;
            }
            else if (!Staked && broken && Units >= demand.Need) Fulfil(demand);
        }

        private bool HasCrewPatchRecord => CrewPatchResolvedAtTurn >= 0 && CrewPatchRelapseAtTurn > CrewPatchResolvedAtTurn;

        private bool CrewPatchIsCurrent(RepairableSiteState site) => Staked && HasCrewPatchRecord
            && site.ResolvedByMethod == RepairMethodId.PatchedRepair && site.OutcomeTier == RepairOutcomeTier.Temporary
            && site.ResolvedAtTurn == CrewPatchResolvedAtTurn && site.RelapseAtTurn == CrewPatchRelapseAtTurn;

        /// <summary>
        /// Units this counter would still take at the premium right now. A standing
        /// shortage has no limit; a finite need has what is left of it, and nothing while
        /// the site is patched or mended by anyone.
        /// </summary>
        public int Remaining
        {
            get
            {
                var demand = Definition();
                string zone = ParentEntity?.SpatialZone?.ZoneID;
                if (demand == null || !PlaceDemands.Unmet(demand, zone)) return 0;
                if (!demand.Finite) return int.MaxValue;
                Sync(demand);
                return Site() is { } site && site.Stage < RepairStage.TemporarilyPurified ? Math.Max(0, demand.Need - Units) : 0;
            }
        }

        /// <summary>
        /// Where the counter that is short of this stands, from where the viewer stands:
        /// a compass word, not a position. Found in play on 2026-12-12: the weir said who
        /// buys timber for it and a quarter of an hour of walking did not find him, because
        /// nothing in the town says which way to go. Empty when nobody in this zone is
        /// short for that installation, or when the viewer is standing with them.
        /// </summary>
        public static string WhereTheCounterStands(Zone zone, Entity viewer, string siteId)
        {
            if (zone == null || viewer == null || string.IsNullOrEmpty(siteId)) return "";
            var here = zone.GetEntityCell(viewer);
            if (here == null) return "";
            foreach (var other in zone.GetAllEntities())
            {
                var demand = other?.GetPart<PlaceDemandPart>();
                if (demand == null || demand.SiteId != siteId || !demand.IsShort()) continue;
                return Bearing(zone, viewer, other);
            }
            return "";
        }

        /// <summary>A compass word from one entity to another in the same zone, or "".</summary>
        internal static string Bearing(Zone zone, Entity from, Entity to)
        {
            var here = from == null ? null : zone.GetEntityCell(from);
            var there = to == null ? null : zone.GetEntityCell(to);
            if (here == null || there == null) return "";
            int dx = there.X - here.X, dy = there.Y - here.Y;
            if (Math.Abs(dx) < 3 && Math.Abs(dy) < 3) return "close by";
            var word = "";
            if (dy <= -3) word += "north";
            else if (dy >= 3) word += "south";
            if (dx <= -3) word += (word.Length > 0 ? "-" : "") + "west";
            else if (dx >= 3) word += (word.Length > 0 ? "-" : "") + "east";
            return word.Length == 0 ? "close by" : word;
        }

        /// <summary>
        /// What a broken installation says about everyone who is buying something because
        /// of it, and which way they stand: one line each, from the counters that are
        /// actually in this zone and actually short. Tine's gapped weir has two -- the
        /// quartermaster wants the timber that would stake it, and the inn is buying the
        /// perch it is not catching -- so standing at the broken thing is where a player
        /// can learn there is a living in either.
        /// </summary>
        public static List<string> PointerLines(Zone zone, Entity origin, string siteId, bool includeSupplyLead = false)
        {
            var lines = new List<string>();
            if (zone == null || string.IsNullOrEmpty(siteId)) return lines;
            string lead = null;
            foreach (var other in zone.GetAllEntities().OrderBy(item => item?.ID, StringComparer.Ordinal))
            {
                var demand = other?.GetPart<PlaceDemandPart>();
                if (demand == null || demand.SiteId != siteId || !demand.IsShort()) continue;
                var definition = demand.Definition();
                string pointer = definition?.Pointer;
                if (string.IsNullOrEmpty(pointer)) continue;
                // Two counters can be carrying one need -- a part left on an outranked
                // trader by an older save, say. The need is still one need: say it once.
                if (lines.Any(line => line.StartsWith(pointer, StringComparison.Ordinal))) continue;
                string way = Bearing(zone, origin, other);
                lines.Add(pointer + (way == "" ? "" : way == "close by" ? " They are close by." : " They are somewhere " + way + " of here."));
                if (includeSupplyLead) lead ??= TimberLead(zone, definition);
            }
            if (lead != null) lines.Add(lead);
            return lines;
        }

        // Directions follow the open timber order. Never load the works or look up what remains there.
        private static string TimberLead(Zone zone, PlaceDemandDefinition demand)
        {
            if (zone?.ZoneID != TineCompositionPlan.ZoneID || demand.SiteId != SettlementManager.WeirSiteId
                || demand.Wants != "SalvagedTimber") return null;
            var world = WorldLocationContext.For(zone);
            if (world?.ActiveZone != zone || world.SettlementManager != SettlementManager.Current
                || !SoddenDistrict.Eligible(world, SoddenDistrictPlan.StopZoneID)
                || !SoddenDistrict.Eligible(world, SoddenDistrictPlan.CrossingZoneID)
                || !SoddenDistrict.Eligible(world, SoddenDistrictPlan.WorksZoneID)) return null;
            return "Try the old peat works with a sound hatchet. Two stretches east to Sella's dressing shelter, then two more across Cutbank.";
        }

        /// <summary>Whether this counter is still short.</summary>
        public bool IsShort() => Remaining > 0;

        private string ContractTerms(PlaceDemandDefinition demand)
            => demand.Finite && SettlementManager.Current?.WeirContractStatus(ParentEntity?.SpatialZone?.ZoneID, SiteId) is string booked
                ? $"{booked} Only the counter rate for {demand.WantsName} now." : null;

        /// <summary>
        /// A keeper who is short says so when you talk to them. Found in play on
        /// 2026-12-12: the quartermaster who wanted six lengths said nothing about
        /// timber in conversation, and only his examine text carried the need.
        /// </summary>
        public static string AppendText(string original, Entity speaker, string nodeId)
            => AppendText(original, speaker, nodeId, null);

        public static string AppendText(string original, Entity speaker, string nodeId, Entity listener)
        {
            if (nodeId != "Start") return original;
            var demand = Of(speaker);
            var definition = demand?.Definition();
            if (definition == null) return original;
            int left = demand.Remaining;
            string ask = left > 0 ? definition.Asks : demand.ContractTerms(definition) ?? definition.SuppliedAsk;
            if (string.IsNullOrEmpty(ask)) return original;
            // Replace, never string.Format: a stray brace in authored content would throw
            // inside the conversation's own text property, which renders every frame.
            if (left == 1) ask = ask.Replace("{0} more lengths", "1 more length");
            string said = ask.Replace("{0}", left == int.MaxValue ? "" : left.ToString());
            if (left > 0) said += definition.PatchDuration;
            if (!definition.Finite && !string.IsNullOrEmpty(definition.ShelfMeal))
                said += demand.CounterLine(definition, listener);
            if (left > 0 && listener?.SpatialZone == speaker.SpatialZone
                && PlaceConsequences.InstalledSite(speaker.SpatialZone, definition.Place, definition.SiteId) is { } site)
            {
                string way = Bearing(speaker.SpatialZone, listener, site);
                string verb = site.GetPart<PlaceSiteObjectPart>()?.Plural == true ? "are" : "is";
                if (way.Length > 0) said += $" The {demand.SiteName()} {verb} {way}" + (way == "close by" ? "." : " of here.");
                if (TimberLead(speaker.SpatialZone, definition) is string lead) said += "\n" + lead;
            }
            var terms = demand.BarterTerms(definition, left);
            if (!string.IsNullOrEmpty(terms)) said += " " + terms;
            return string.IsNullOrEmpty(original) ? said : original + "\n\n" + said;
        }

        // A patch can fail before the last meal sells, or be finished before the
        // next lot arrives. Looking never reconciles the stock or stages a sale.
        private string CounterLine(PlaceDemandDefinition demand, Entity listener)
        {
            var keeper = ParentEntity;
            var shelf = keeper.GetPart<InventoryPart>();
            if (shelf == null) return "";
            long count = 0;
            string dish = null;
            foreach (var item in shelf.Objects)
            {
                if (item?.BlueprintName != demand.ShelfMeal || item.GetPart<PhysicsPart>()?.InInventory != keeper
                    || EarnedStockPart.Committed(keeper, item) || !TradeSystem.CanBeTraded(item, listener, keeper, "Buy")) continue;
                count += BarterDeal.Units(item);
                dish = InventoryPart.GetUnitDisplayName(item);
            }
            string line = count > 0 ? $" On the shelf: {count} {dish}." : "";
            if (listener?.SpatialZone != keeper.SpatialZone || listener?.GetPart<InventoryPart>() is not { } pack
                || Tender.For(keeper) == TenderKind.Barter) return line;
            if (demand.Accepts(FishBladeActions.Fish) && FishBladeActions.Blades(listener).Any())
                line += ThawLead(keeper.SpatialZone);
            foreach (var lot in pack.Objects)
            {
                if (!demand.Accepts(lot?.BlueprintName) || lot.GetPart<CommercePart>() == null
                    || lot.GetPart<PhysicsPart>()?.InInventory != listener
                    || !TradeSystem.CanBeTraded(lot, listener, keeper, "Sell")) continue;
                int units = TradeSystem.GetCashLimit(listener, keeper, lot, buying: false).Units;
                if (units <= 0) return line + " I can't settle that catch in cash today.";
                int price = TradeSystem.GetSellPrice(lot, TradeSystem.GetTradePerformance(listener), keeper, units);
                if (price > 0) return line + $" For your {InventoryPart.GetUnitDisplayName(lot)} ×{units}, {price} "
                    + (price == 1 ? "dram." : "drams.");
            }
            return line;
        }

        // A route to a public oven, never a claim to know the heat or stock there.
        private static string ThawLead(Zone zone)
        {
            const string kitchen = KitchenBatchPart.KitchenZoneID;
            var world = WorldLocationContext.For(zone);
            if (world?.Exploration is not { Enabled: true } plan || world.ActiveZone != zone
                || !plan.TryGetPlacement(world, kitchen, out var entry)
                || entry.Family != SpreadExplorationFamily.WaysideKitchen || plan.DispositionFor(kitchen) == 1
                || !WorldMap.IsOverworldZoneID(zone.ZoneID) || zone.ZoneID == kitchen) return "";
            var from = WorldMap.FromZoneID(zone.ZoneID);
            var to = WorldMap.FromZoneID(kitchen);
            var steps = RegionalGuidance.MapSteps(to.x - from.x, to.y - from.y);
            return $" Thaw that blade first. Try the public oven at the Wayside kitchen, {steps} on the map.";
        }

        public string DescribeState(DescribeContext context)
        {
            var demand = Definition();
            if (demand == null || context.Zone == null || context.Zone != ParentEntity?.SpatialZone) return null;
            string bought = Lots <= 0 ? "" : $" Has taken {Lots} lot{(Lots == 1 ? "" : "s")} from travellers.";
            if (!demand.Finite) return (IsShort() ? demand.Reason : demand.Supplied) + bought;

            int left = Remaining;   // syncs
            var site = Site();
            string history = (Rounds <= 0 ? "" : $" Travellers have supplied this repair {Rounds} time{(Rounds == 1 ? "" : "s")}.") + bought;
            if (ContractTerms(demand) is string booked) return booked + history;
            if (site == null || site.Stage >= RepairStage.StableRepair) return demand.Supplied + history;
            if (site.Stage == RepairStage.TemporarilyPurified)
            {
                int turns = site.RelapseAtTurn.HasValue && SettlementManager.Current != null
                    ? site.RelapseAtTurn.Value - SettlementManager.Current.GetCurrentTurn() : 0;
                int days = turns / WorldClock.DayLengthTicks;
                string holds = turns <= 0 ? " for now" : days >= 2 ? $" for about {days} more days" : days == 1 ? " for about a day more"
                    : " for less than a day more";
                return CrewPatchIsCurrent(site)
                    ? $"{demand.Standing}{holds}. When they give, {Place} will want {demand.Need} more {demand.WantsName}; until then it pays only the counter rate.{history}"
                    : $"The patch on the {SiteName()} is holding{holds}. The usual counter rate applies to {demand.WantsName} until the patch gives."
                        + (!Staked && Units > 0 ? $" {Units} of {demand.Need} are already set aside." : "") + history;
            }
            string want = $"{demand.Reason} Wants {left} more {demand.QuantityName(left)}"
                + (Units > 0 ? $" ({Units} of {demand.Need} set aside)" : $" ({demand.Need} in all)")
                + $" {demand.Use}, at what it is worth here; any past that fetches the counter rate.";
            string barterTerms = BarterTerms(demand, left);
            return want + demand.PatchDuration + (barterTerms == "" ? "" : " " + barterTerms) + Carrying(demand, context.Viewer, left) + history;
        }

        private Entity ShelfGood(PlaceDemandDefinition demand)
        {
            if (string.IsNullOrEmpty(demand?.BarterGood) || Tender.For(ParentEntity) != TenderKind.Barter) return null;
            return ParentEntity.GetPart<InventoryPart>()?.Objects.FirstOrDefault(item =>
                item?.BlueprintName == demand.BarterGood && BarterDeal.Units(item) > 0
                && TradeSystem.CanBeTraded(item, null, ParentEntity, "Buy"));
        }

        private string BarterTerms(PlaceDemandDefinition demand, int left)
        {
            var good = ShelfGood(demand);
            if (good == null) return "";
            string name = good.GetDisplayName(includeStackCount: false);
            return left == demand.Need
                ? $"Trade all {demand.Need} together for one {name}, or put their value toward other goods."
                : $"Each remaining measure counts toward the price of {name} or other goods on the shelf.";
        }

        private string SiteName() => PlaceSiteCatalog.Get(Place, SiteId)?.Name ?? "site";

        /// <summary>What the viewer's own stack would fetch here, split at the need: a real quote for goods in hand.</summary>
        private string Carrying(PlaceDemandDefinition demand, Entity viewer, int left)
        {
            var pack = viewer?.GetPart<InventoryPart>();
            if (pack == null || left <= 0) return "";
            var usable = pack.Objects.Where(item => item != null && demand.Accepts(item.BlueprintName)
                && item.GetPart<CommercePart>() != null && TradeSystem.CanBeTraded(item, viewer, ParentEntity, "Sell")).ToList();
            if (usable.Count == 0) return "";
            bool barter = Tender.For(ParentEntity) == TenderKind.Barter;
            if (usable.Count > 1)
            {
                var counts = usable.GroupBy(item => item.GetDisplayName(includeStackCount: false))
                    .Select(group => $"{group.Key} ×{group.Sum(item => (long)BarterDeal.Units(item))}");
                string terms = barter ? "Choose goods from this shelf in exchange." : $"The crew will pay the premium for {left} more in total.";
                return $" In your pack: {string.Join(", ", counts)}. {terms}";
            }
            var stack = usable[0];
            int units = stack.GetPart<StackerPart>()?.StackCount ?? 1, premium = Math.Min(units, left);
            int quote = TradeSystem.GetSellPrice(stack, TradeSystem.GetTradePerformance(viewer), ParentEntity, units);
            if (barter) return $" You carry {units}, worth {quote} in barter here. Choose goods from this shelf in exchange.";
            string drams = quote == 1 ? "1 dram" : quote + " drams";
            return units <= left
                ? $" You carry {units}: {drams} for the lot, " + (left == units ? "which is all it wants." : $"and it would still want {left - units}.")
                : $" You carry {units}: {premium} at the camp's price and {units - premium} at the counter rate, {drams} in all.";
        }

        /// <summary>
        /// What this counter pays for a lot: full local worth for the units it still needs,
        /// the ordinary rate for any beyond them, as far as its purse reaches. Returns
        /// <paramref name="ordinary"/> unchanged for anything it does not need, so no item
        /// is named anywhere but in the authored demand.
        /// </summary>
        public int Offer(Entity cargo, int units, int ordinary, int pledged = 0, double performance = 0.35)
        {
            var buyer = ParentEntity;
            var demand = Definition();
            if (buyer == null || cargo == null || units <= 0 || demand?.Accepts(cargo.BlueprintName) != true) return ordinary;
            // Units earlier lines of the same deal have already put against the need.
            int left = Math.Max(0, Remaining - Math.Max(0, pledged));
            int premium = Math.Min(units, left);
            if (premium <= 0) return ordinary;
            int worth = (int)(TradeSystem.GetItemValue(cargo, premium) * RegionalValue.Modifier(cargo, buyer));
            if (ShelfGood(demand) is Entity good)
            {
                // Price each unit's share of the shelf good. Cumulative whole values keep
                // a mixed or split basket worth exactly as much as a single full stack.
                long price = TradeSystem.GetBuyPrice(good, performance, buyer, 1);
                int delivered = demand.Need - left;
                long share = price * (delivered + premium) / demand.Need - price * delivered / demand.Need;
                worth = Math.Max(worth, (int)share);
            }
            int rest = units - premium;
            int beyond = rest <= 0 ? 0 : (int)((long)ordinary * rest / units);
            // Barter is settled against the goods actually chosen from the shelf.
            // An empty dram purse affects only a counter offering cash.
            int value = (int)Math.Min(int.MaxValue, (long)worth + beyond);
            if (Tender.For(buyer) != TenderKind.Barter) value = Math.Min(value, TradeSystem.GetDrams(buyer));
            return Math.Max(ordinary, value);
        }

        /// <summary>The offer a counter in this zone makes, or the ordinary price.</summary>
        public static int OfferFrom(Entity buyer, Entity cargo, int units, int ordinary, int pledged = 0, double performance = 0.35)
            => Of(buyer) is { } demand ? demand.Offer(cargo, units, ordinary, pledged, performance) : ordinary;

        /// <summary>This counter's own standing need, or null. A part re-parented by hand
        /// belongs to nobody and offers nothing.</summary>
        public static PlaceDemandPart Of(Entity buyer)
            => buyer?.GetPart<PlaceDemandPart>() is { } demand && demand.ParentEntity == buyer ? demand : null;

        /// <summary>
        /// Whether this counter would pay its premium for <paramref name="cargo"/> right
        /// now: it is the goods the authored demand names and some of the need is left.
        /// </summary>
        public bool Wanted(Entity cargo) => cargo != null && Definition()?.Accepts(cargo.BlueprintName) == true && IsShort();

        /// <summary>
        /// Units a completed transfer of <paramref name="units"/> would put under the
        /// premium. Read before the transfer, credited after it with
        /// <see cref="Credit(Entity, string, int)"/>, so every way of completing a trade
        /// (a whole stack, part of one, a barter line) counts the same sale the same way.
        /// </summary>
        public static int PremiumUnits(Entity buyer, Entity cargo, int units, int pledged = 0)
            => Of(buyer) is { } demand && cargo != null && demand.Definition()?.Accepts(cargo.BlueprintName) == true && units > 0
                ? Math.Min(units, Math.Max(0, demand.Remaining - Math.Max(0, pledged))) : 0;

        internal static bool SetAsideDelivery(Entity buyer, int premiumUnits, InventoryTransferSnapshot delivery, InventoryTransaction transaction)
            => premiumUnits == 0 || Of(buyer)?.Definition()?.Finite != true || delivery.TryConsumeReceivedUnits(premiumUnits, transaction);

        /// <summary>
        /// One completed transfer counted once: one lot, and its units. For a finite need
        /// the units leave the shelf at once, because they are for the work and not for
        /// resale, and when the need is met the place does the work.
        /// </summary>
        public static bool Credit(Entity buyer, string blueprint, int premiumUnits)
        {
            if (premiumUnits <= 0)
            {
                // A sale of the very goods this counter wants, which got the ordinary rate
                // because the allowance is spent. It is the one price a player comes back
                // confused about, so it leaves a record saying which need is already met.
                if (Of(buyer) is { } met && met.Definition() is { Finite: true } authored && authored.Accepts(blueprint)
                    && Diag.IsChannelEnabled("trade"))
                    Diag.Record("trade", "DemandAllowanceSpent", actor: null, target: buyer,
                        payload: new { place = met.Place, site = met.SiteId, wants = blueprint, held = met.Units,
                            need = authored.Need, staked = met.Staked, rounds = met.Rounds });
                return false;
            }
            return Credit(buyer, new[] { (blueprint, premiumUnits) });
        }

        // The transfer already reserved the delivered units. Count the whole basket
        // only after every item moved and its payment committed.
        internal static bool Credit(Entity buyer, IReadOnlyList<(string Blueprint, int Units)> goods)
        {
            if (goods == null || goods.Count == 0 || Of(buyer) is not { } demand
                || demand.Definition() is not { } definition) return false;
            long premiumUnits = 0;
            foreach (var line in goods)
            {
                if (line.Units <= 0 || !definition.Accepts(line.Blueprint)) return false;
                premiumUnits += line.Units;
            }
            demand.Lots++;
            demand.TotalUnits = (int)Math.Min(int.MaxValue, (long)demand.TotalUnits + premiumUnits);
            if (!definition.Finite) return true;
            demand.Units = (int)Math.Min(int.MaxValue, (long)demand.Units + premiumUnits);
            if (Diag.IsChannelEnabled("trade"))
                Diag.Record("trade", "DemandSetAside", actor: null, target: buyer,
                    payload: new { place = demand.Place, site = demand.SiteId, wants = definition.Wants, units = premiumUnits, held = demand.Units, need = definition.Need });
            if (demand.Units >= definition.Need) demand.Fulfil(definition);
            return true;
        }

        /// <summary>The whole-stack form the counter sale has always used.</summary>
        public static bool Credit(Entity buyer, Entity cargo)
            => cargo != null && Credit(buyer, cargo.BlueprintName,
                PremiumUnits(buyer, cargo, cargo.GetPart<StackerPart>()?.StackCount ?? 1));

        /// <summary>
        /// The place does its own work with what it was brought: the site's ordinary
        /// patch, through the settlement's own record, so it reads, relapses and can be
        /// properly repaired exactly as a patch made by hand. Never a lasting repair.
        /// </summary>
        private void Fulfil(PlaceDemandDefinition demand)
        {
            string zone = ParentEntity?.SpatialZone?.ZoneID;
            bool done = SettlementManager.Current?.PatchPlaceSiteFromSupply(zone, SiteId, demand.Fulfilled, demand.Holds, RecordCrewPatch) == true;
            if (Diag.IsChannelEnabled("trade"))
                Diag.Record("trade", done ? "DemandFulfilled" : "DemandFulfilmentDeferred", actor: null, target: ParentEntity,
                    payload: new { place = Place, site = SiteId, units = Units, need = demand.Need, rounds = Rounds });
        }

        private void RecordCrewPatch(int resolvedAtTurn, int relapseAtTurn)
        {
            CrewPatchResolvedAtTurn = resolvedAtTurn;
            CrewPatchRelapseAtTurn = relapseAtTurn;
            Staked = true;
            Rounds++;
        }
    }
}
