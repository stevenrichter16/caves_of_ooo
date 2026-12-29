using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>One output, its actual recipe and a purchase price for each
    /// supplied input. A shop can issue its own materials for an opted-in recipe.</summary>
    internal sealed class LocalRecipe
    {
        internal readonly string Goods, Occupation, Bench;
        internal readonly int Cost;
        readonly (string name, int count, int unitPrice)[] ingredients;

        static readonly LocalRecipe Oil = new LocalRecipe("LampOil", "oil strainer", "oil press", 2,
            ("FrogOil", OilStrainingPart.InputGourds, 8));
        static readonly LocalRecipe Ink = new LocalRecipe("InkVial", "ink maker", "pigment table", BotanicalInkDeskPart.Fee,
            ("SootrootPulp", BotanicalInkDeskPart.PulpRequired, 3),
            ("PitchpodResin", BotanicalInkDeskPart.ResinRequired, 3));
        static readonly LocalRecipe Point = new LocalRecipe("IronSpikeComponent", "point smith", "dressing anvil", 2,
            ("RecoveredIronBlank", 1, 8));
        internal bool UsesAnvil => this == Point;
        internal bool AcceptsShopInputs => this == Oil;

        LocalRecipe(string goods, string occupation, string bench, int labor,
            params (string name, int count, int unitPrice)[] inputs)
        {
            Goods = goods;
            Occupation = occupation;
            Bench = bench;
            ingredients = inputs;
            Cost = labor + inputs.Sum(i => i.count * i.unitPrice);
        }

        internal static LocalRecipe For(string goods) =>
            goods == Oil.Goods ? Oil : goods == Ink.Goods ? Ink : goods == Point.Goods ? Point : null;

        // Frog oil is an authored gourd, without the general Item tag.
        // Both paths use the same ingredient checks as player preparation.
        static bool Ingredient(Entity worker, Entity item, string name, int price)
        {
            var pack = worker.GetPart<InventoryPart>();
            if (item?.BlueprintName != name || item.GetPart<CommercePart>()?.Value != price
                || item.GetPart<PhysicsPart>() is not { Takeable: true, Solid: false } physics
                || physics.Weight != (name == "RecoveredIronBlank" ? 3 : 1)
                || item.HasTag("Quest") || item.HasTag("QuestItem") || item.HasTag("Owned")
                || item.Properties.ContainsKey("Owner") || item.Properties.ContainsKey("OwnerID")
                || item.Properties.ContainsKey("QuestID") || item.HasTag("NoTake")
                || LocalPorterReservationPart.Blocks(item)) return false;
            if (name == "FrogOil") return OilStrainingPart.RawCarried(worker, item);
            if (!LooseStock.IsFree(item)) return false;
            if (name == "RecoveredIronBlank")
                return WorldResourceActions.Carried(worker, item, false) && pack.CanConsumeOne(item)
                    && item.GetPart<MaterialProcessInputPart>()?.ProcessIds == "point"
                    && item.GetPart<MaterialPart>()?.MaterialID == "Iron";
            return BotanicalInkDeskPart.CanSpend(worker, pack, item);
        }

        // Only issue individually carried ingredients. The adjacent worker takes
        // the actual goods from the counter before doing the normal bench work.
        // An already paid-for gourd earns no second material reimbursement.
        internal bool SupplyShortfall(Entity worker, Entity counter, InventoryTransaction tx, out int payment)
        {
            payment = Cost;
            if (!AcceptsShopInputs) return true;
            var pack = worker.GetPart<InventoryPart>();
            foreach (var (name, count, price) in ingredients)
            {
                int need = count - pack.Objects.Where(i => Ingredient(worker, i, name, price)).Take(count).Sum(BarterDeal.Units);
                if (need <= 0) continue;
                var issue = ShopInputs(counter, name, price).Take(need).ToArray();
                if (issue.Length != need) return false;
                foreach (var item in issue)
                    if (!CommercialExchange.MoveExact(counter, worker, item, tx)) return false;
                payment -= price * need;
            }
            return true;
        }

        // Frog oil has no Item tag. Use the recipe's strict carried-gourd
        // checks without relaxing CommercialStock for any other kind of trade.
        static IEnumerable<Entity> ShopInputs(Entity counter, string name, int price) =>
            counter.GetPart<InventoryPart>().Objects.Where(item => Ingredient(counter, item, name, price)
                && BarterDeal.Units(item) == 1 && !item.HasTag("NoTrade") && !item.HasTag("RegionalSituationCargo")
                && !CommercialLotPart.Held(item) && !EarnedStockPart.Committed(counter, item)
                && !MerchantStockService.IsSpecial(counter, item) && TradeSystem.AllowsTraderItem(counter, item, true))
                .Skip(MerchantStockService.RetailMinimum(counter, name));

        internal int ShopInputCount(Entity counter, string blueprint)
        {
            foreach (var (name, _, price) in ingredients)
                if (name == blueprint) return ShopInputs(counter, name, price).Count();
            return 0;
        }

        // One explicit opening endowment only. Keep stock as physical units,
        // respecting authored stack limits, weight, and the existing inventory.
        internal bool Stock(EntityFactory factory, Entity worker, int batches, InventoryTransaction tx, Entity shopTool = null)
        {
            var pack = worker.GetPart<InventoryPart>();
            if (pack == null || batches < 1 || batches > 100) return false;
            var incoming = new List<Entity>();
            if (UsesAnvil && shopTool == null)
            {
                var hammer = factory.CreateEntity("Warhammer");
                if (hammer == null || !tx.TryClaim(hammer, worker, "OpenWorkshop")) return false;
                incoming.Add(hammer);
            }
            foreach (var (name, count, price) in ingredients)
            {
                int remaining = count * batches;
                while (remaining > 0)
                {
                    if (!factory.Blueprints.ContainsKey(name)) return false;
                    var item = factory.CreateEntity(name);
                    var stack = item?.GetPart<StackerPart>();
                    if (item == null || BarterDeal.Units(item) != 1 || stack?.MaxStack < 1
                        || item.SpatialZone != null || item.GetPart<PhysicsPart>() is not { InInventory: null, Equipped: null }
                        || !tx.TryClaim(item, worker, "OpenWorkshop")) return false;
                    int amount = Math.Min(remaining, stack?.MaxStack ?? 1);
                    if (stack != null) stack.StackCount = amount;
                    remaining -= amount;
                    incoming.Add(item);
                    tx.BeforeCommit(() => Ingredient(worker, item, name, price) && BarterDeal.Units(item) == amount);
                }
            }
            var receipt = InventoryTransferSnapshot.Capture(pack, incoming.ToArray());
            tx.Do(null, receipt.Restore);
            if (!receipt.Apply(() => incoming.All(pack.AddRetrievedObject))) return false;
            receipt.WatchChangedOwners(tx);
            return true;
        }

        internal bool TryMake(EntityFactory factory, Entity worker, Entity station, Entity counter, InventoryTransaction tx,
            out Entity product)
        {
            product = null;
            if (!factory.Blueprints.ContainsKey(Goods) || this == Oil && !OilStrainingPart.OutputTemplate(factory))
                return false;
            var source = worker.GetPart<InventoryPart>();
            var destination = counter.GetPart<InventoryPart>();
            var selected = new List<Entity>();
            foreach (var (name, count, price) in ingredients)
            {
                int needed = count;
                foreach (var item in source.Objects)
                {
                    if (!Ingredient(worker, item, name, price)) continue;
                    int take = Math.Min(needed, BarterDeal.Units(item));
                    for (int i = 0; i < take; i++) selected.Add(item);
                    needed -= take;
                    if (needed == 0) break;
                }
                if (needed != 0) return false;
            }
            foreach (var item in selected.Distinct())
                if (!tx.TryClaim(item, worker, "ProduceGoods")) return false;

            if (UsesAnvil)
            {
                bool Suitable(Entity tool) => tool?.BlueprintName == "Warhammer" && LooseStock.IsFree(tool)
                    && AnvilPointWorkReceipt.Available(worker, selected[0], station, tool, worker.SpatialZone, factory);
                var hammer = source.Objects.FirstOrDefault(Suitable);
                bool Ready() => AnvilPointWorkReceipt.Supports(MaterialProcessRegistry.Get("point"))
                    && station?.GetPart<AnvilWorkPart>() is { } anvil
                    && !anvil.TryBlock(station, worker.SpatialZone, out _) && Suitable(hammer);
                if (!Ready() || !tx.TryClaim(hammer, worker, "DressPoint")) return false;
                tx.BeforeCommit(Ready);
            }

            var fresh = factory.CreateEntity(Goods);
            if (!Finished(fresh) || fresh.GetPart<PhysicsPart>().InInventory != null
                || this == Ink && !BotanicalInkDeskPart.FreshInk(fresh, Goods)
                || !tx.TryClaim(fresh, worker, "ProduceGoods")) return false;

            var debit = InventoryTransferSnapshot.Capture(source);
            tx.Do(null, debit.Restore);
            if (!debit.Apply(() => selected.All(item => source.TryStageConsumeOne(item, tx)))) return false;
            debit.WatchChangedOwners(tx);

            // Keep one exact unit for the next order. Do not merge an output
            // into a player's reserved lot or into the counter's retail stack.
            var credit = InventoryTransferSnapshot.Capture(destination, fresh);
            tx.Do(null, credit.Restore);
            if (!credit.Apply(() => destination.AddRetrievedObject(fresh))) return false;
            credit.WatchChangedOwners(tx);
            product = fresh;
            return true;
        }

        internal bool Finished(Entity item) => item?.BlueprintName == Goods && !string.IsNullOrEmpty(item.ID)
            && item.SpatialZone == null && item.GetPart<PhysicsPart>() is { Equipped: null, Takeable: true, Solid: false } physics
            && physics.Weight == (UsesAnvil ? 3 : 1)
            && BarterDeal.Units(item) == 1 && MerchantStockService.ValidFreshPayload(item)
            && LooseStock.IsFree(item) && (this == Oil ? OilStrainingPart.Oil(item)
                : UsesAnvil ? item.HasPart<WeaponComponentPart>() : item.GetPart<InkVialPart>()?.InkAmount == 25);
    }
}
