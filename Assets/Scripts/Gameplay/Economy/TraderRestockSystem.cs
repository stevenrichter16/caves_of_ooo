using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// ALPHA-READINESS item 7 SM3 — periodic trader dram restock. Once
    /// the player sold a village out of drams, the trader could NEVER
    /// buy again: blueprint Drams were seeded at spawn and only ever
    /// drained. On each zone entry (InputHandler.HandleZoneTransition),
    /// villager-faction entities and explicitly authored TraderPart merchants
    /// that carry a Drams property and whose last restock is more than
    /// <see cref="RestockIntervalTurns"/> old are topped back up to
    /// <see cref="DramsFloor"/>. Other factions require a nonempty declared
    /// TraderPart.StockTable; a stock property alone does not grant eligibility.
    ///
    /// <para>Save-safe: the per-trader stamp lives in the entity's int
    /// properties (round-trip through the save graph, like Drams
    /// itself). Deliberately a FLOOR top-up, not a blueprint-value
    /// restore — resolving each trader's original blueprint value would
    /// need factory plumbing through the input layer; the alpha need is
    /// "traders can buy again", and rich traders are unaffected
    /// (top-up only applies below the floor).</para>
    /// </summary>
    public static class TraderRestockSystem
    {
        // Basic stock remains frequent. The special lot rotates once a day.
        public const int RestockIntervalTurns = WorldClock.DayLengthTicks / 40;
        public const int DramsFloor = 100;
        public const string LastRestockProp = "LastRestockTurn";

        /// <summary>STARTING TOWN — shop-shelf restock threshold: a
        /// keeper with fewer positive units from their stock table than this
        /// receives one full authored roll on the restock tick. Sold unrelated
        /// items are retained but do not block useful stock.</summary>
        public const int ShelfLowWaterMark = 3;
        public const string ShopStockTableProp = "ShopStockTable";
        internal const string StockOrigin = "GeneratedStockOrigin";

        // Bind once on successful generation. Cached zones, restored saves and
        // itinerant traders keep their existing identities and selection streams.
        internal static void BindGeneratedShops(Zone zone, int worldSeed)
        {
            foreach (var actor in zone.GetEntitiesWithTag("Creature"))
            {
                string table = actor.GetProperty(ShopStockTableProp);
                if (string.IsNullOrEmpty(table) || actor.Properties.ContainsKey(StockOrigin)) continue;
                var at = zone.GetEntityCell(actor);
                if (at == null) continue;
                // A cell's placement order distinguishes otherwise identical
                // counters without relying on the tag index's enumeration order.
                int slot = 0;
                foreach (var prior in at.Objects)
                {
                    if (prior == actor) break;
                    if (prior.BlueprintName == actor.BlueprintName && prior.GetProperty(ShopStockTableProp) == table)
                        slot++;
                }
                actor.Properties[StockOrigin] = System.FormattableString.Invariant(
                    $"shop-v1:{worldSeed}:{zone.ZoneID}:{at.X}:{at.Y}:{(int)at.Level}:{actor.BlueprintName}:{table}:{slot}");
            }
        }

        /// <summary>
        /// STARTING TOWN — factory for shelf refills, wired by
        /// GameBootstrap (CorpsePart.Factory convention). Null = the
        /// original drams-only restock (documented A6 behavior).
        /// </summary>
        public static CavesOfOoo.Data.EntityFactory Factory;

        // The role is present before the first wage and survives Continue.
        // A commission or a workshop payment can bypass wage escrow, and a
        // customer can spend the last dram of a finite opening budget.
        static bool HasWorkAccount(Entity actor) =>
            actor.HasPart<LocalPorterPart>() || actor.HasPart<GuardDutyPart>()
            || actor.HasPart<LocalProducerPart>() || actor.HasPart<FieldEquipmentOrderPart>()
            || actor.HasPart<LocalShipmentSponsorPart>() || actor.HasPart<LocalShipmentEmploymentPart>()
            || actor.GetIntProperty(WorkEscrowPart.Earnings, 0) != 0;

        /// <summary>Restock eligible traders in the zone. Returns the
        /// number of purse top-ups plus shelf refill attempts; one trader
        /// may contribute both.</summary>
        public static int RestockZone(Zone zone, int currentTurn)
        {
            if (zone == null) return 0;

            int restocked = 0;
            var creatures = zone.GetEntitiesWithTag("Creature");
            for (int i = 0; i < creatures.Count; i++)
            {
                var e = creatures[i];
                if (e.HasPart<RoadTravelerPart>()) continue; // Personal budget, even while trading.
                string faction;
                // Authored non-village merchants seed their purse and stock
                // through TraderPart too. Preserve legacy Villagers, while a
                // forged stock property alone cannot opt another creature in.
                var declaredTrader = e.GetPart<TraderPart>();
                bool authoredTrader = declaredTrader != null && !string.IsNullOrEmpty(declaredTrader.StockTable);
                if ((!e.Tags.TryGetValue("Faction", out faction) || faction != "Villagers") && !authoredTrader)
                    continue;
                if (!authoredTrader && HasWorkAccount(e)) continue;
                // "Is a trader" = carries the Drams property at all
                // (blueprint-seeded); ordinary villagers have none.
                int drams = e.GetIntProperty(TradeSystem.CURRENCY_PROP, -1);
                if (drams < 0)
                    continue;

                // Specials have their own saved day window, independent of purse
                // replenishment. Opted-in staples replace the old low-shelf roll.
                MerchantStockService.Reconcile(e, zone, currentTurn);
                // A settlement with an installation out of order has a counter that buys
                // what the installation used to supply. Authored content, one pass.
                PlaceDemands.Ensure(e, zone);
                ShelfPrice.SellThrough(e, currentTurn);

                int last = e.GetIntProperty(LastRestockProp, int.MinValue);
                if (last != int.MinValue && (long)currentTurn - last <= RestockIntervalTurns)
                    continue;

                // EC6 (Docs/ECONOMY-SYSTEM.md §12.3): drams are dead weight to a barter trader, so its
                // buying power is salt: topped up to DramsFloor worth at its local salt price.
                if (!e.HasPart<EarnedStockPart>() && Tender.For(e) == TenderKind.Barter)
                {
                    if (TopUpSalt(e)) restocked++;
                }
                else if (!e.HasPart<EarnedStockPart>())
                {
                    int balance = WorkEscrowPart.RetailBalance(e);
                    if (balance < DramsFloor && Ledger.TryCredit(e, DramsFloor - balance, "trader-restock", out _)) restocked++;
                }

                // STARTING TOWN: a shopkeeper whose shelf has run low
                // re-rolls their themed stock table (Factory-gated —
                // contexts without the factory keep drams-only).
                string stockTable = e.GetProperty(ShopStockTableProp);
                if (Factory != null && !string.IsNullOrEmpty(stockTable) && !MerchantStockService.ManagesStaples(e))
                {
                    var inv = e.GetPart<InventoryPart>();
                    bool low = inv != null && CountStockUnits(inv, stockTable) < ShelfLowWaterMark;
                    // Once a day a shop also gets in the kinds of goods it has run out of,
                    // so buying the last of one thing does not wait on the rest selling.
                    bool daily = inv != null && DayPassed(e, currentTurn);
                    if (low || daily)
                    {
                        var origin = e.GetProperty(StockOrigin);
                        int offset = origin == null ? e.ID.GetHashCode()
                            : unchecked((int)MerchantStockService.StableHash(origin + ":shelf:" + stockTable));
                        var rng = new System.Random(unchecked(currentTurn * 31 + offset));
                        var rolled = CavesOfOoo.Data.LootTableRegistry.Roll(stockTable, rng);
                        var missing = new HashSet<string>(rolled);
                        foreach (var held in inv.Objects) if (held != null) missing.Remove(held.BlueprintName);
                        foreach (var bp in rolled)
                        {
                            if (!Factory.Blueprints.ContainsKey(bp) || EarnedStockPart.Supplies(e,bp)) continue;
                            if (!low && !missing.Contains(bp)) continue;
                            var item = Factory.CreateEntity(bp);
                            if (item != null) inv.AddObject(item);
                        }
                        if (low || missing.Count > 0) restocked++;
                    }
                }

                e.SetIntProperty(LastRestockProp, currentTurn);
            }
            return restocked;
        }

        internal const string LastDeliveryProp = "LastShelfDeliveryTurn";

        // The first visit only starts the clock: the shop's opening stock is still fresh.
        static bool DayPassed(Entity trader, int turn)
        {
            int last = trader.GetIntProperty(LastDeliveryProp, int.MinValue);
            bool passed = last != int.MinValue && (long)turn - last >= WorldClock.DayLengthTicks;
            if (passed || last == int.MinValue || last > turn) trader.SetIntProperty(LastDeliveryProp, turn);
            return passed;
        }

        /// <summary>The salt a barter trader keeps as its purse.</summary>
        public const string SaltPurseBlueprint = "PaleSalt";

        /// <summary>Units of salt worth <see cref="DramsFloor"/> at this trader's local salt price (EC5).</summary>
        public static int SaltFloorUnits(Entity trader, Entity salt)
        {
            double unit = TradeSystem.GetItemValue(salt, 1) * RegionalValue.Modifier(salt, trader);
            return unit <= 0 ? 0 : (int)System.Math.Ceiling(DramsFloor / unit);
        }

        // Factory-gated like shelf refills. Counts every salt good the trader holds, so salt the player
        // traded in counts toward the purse rather than being topped up again.
        private static bool TopUpSalt(Entity trader)
        {
            if (Factory == null || !Factory.Blueprints.ContainsKey(SaltPurseBlueprint)) return false;
            var inv = trader.GetPart<InventoryPart>();
            if (inv == null) return false;
            var salt = Factory.CreateEntity(SaltPurseBlueprint);
            if (salt == null) return false;
            int floor = SaltFloorUnits(trader, salt), held = 0;
            foreach (var item in inv.Objects)
                if (item != null && !CompanionLoans.Borrowed(item) && item.HasTag(RegionalValue.SaltTag)) held += item.GetPart<StackerPart>()?.StackCount ?? 1;
            if (held >= floor) return false;
            var stacker = salt.GetPart<StackerPart>();
            if (stacker != null) stacker.StackCount = floor - held;
            if (!inv.AddObject(salt)) return false;
            if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("trade"))
                CavesOfOoo.Diagnostics.Diag.Record("trade", "SaltRestocked", actor: trader, target: trader,
                    payload: new { units = floor - held, floor, held });
            return true;
        }

        // Membership is rebuilt per refill check: registry replacement and a keeper's
        // current authored table remain authoritative, with no persisted cache.
        private static int CountStockUnits(InventoryPart inventory, string stockTable)
        {
            var names = new HashSet<string>(System.StringComparer.Ordinal);
            var visited = new HashSet<string>(System.StringComparer.Ordinal);
            var pending = new Stack<string>(); pending.Push(stockTable);
            while (pending.Count > 0)
            {
                string name = pending.Pop();
                if (!visited.Add(name)) continue;
                var table = LootTableRegistry.Get(name);
                if (table?.Entries == null || (table.PickOne && System.Math.Max(table.MinPicks, table.MaxPicks) <= 0)) continue;
                foreach (var entry in table.Entries)
                {
                    if (entry == null || System.Math.Max(entry.MinCount, entry.MaxCount) <= 0
                        || (table.PickOne ? entry.Weight <= 0 : entry.Chance <= 0)) continue;
                    // The roller ignores Chance in weighted mode and prefers TableRef
                    // when an entry contains both fields. Match that exact contract.
                    if (!string.IsNullOrEmpty(entry.TableRef)) pending.Push(entry.TableRef);
                    else if (!string.IsNullOrEmpty(entry.Blueprint)) names.Add(entry.Blueprint);
                }
            }
            int units = 0;
            var seen = new HashSet<Entity>();
            foreach (var item in inventory.Objects)
            {
                if (item == null || CompanionLoans.Borrowed(item) || !seen.Add(item) || !names.Contains(item.BlueprintName)) continue;
                int count = item.GetPart<StackerPart>()?.StackCount ?? 1;
                if (count <= 0) continue;
                if (count >= ShelfLowWaterMark - units) return ShelfLowWaterMark;
                units += count;
            }
            return units;
        }
    }
}
