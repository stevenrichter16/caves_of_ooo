using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Concerns;
using CavesOfOoo.Storylets;

partial class Survey
{
    static void Run(string side)
    {
        var baseDir = root + "Assets/Resources/Content/";
        ConversationActions.Factory = factory;
        ConversationLoader.LoadAll();
        foreach (var f in Directory.GetFiles(baseDir + "Conversations", "*.json"))
            ConversationLoader.LoadFromJson(File.ReadAllText(f), f);
        foreach (var f in Directory.GetFiles(baseDir + "Data/Concerns", "*.json"))
            ConcernRegistry.LoadFromJson(File.ReadAllText(f), f);
        PlaceConditionCatalog.LoadFromJson(File.ReadAllText(baseDir + "Data/PlaceConditions.json"));
        typeof(ReadableDocumentCatalog).GetMethod("Load", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new[] { File.ReadAllText(baseDir + "Data/Documents/CodexDocuments.json") });
        Console.WriteLine("seed=" + m.WorldSeed + " level=" + p.GetStatValue("Level") + " Gantry cached=" + m.CachedZones.ContainsKey("Overworld.7.8.0") + " Wellmeet cached=" + m.CachedZones.ContainsKey("Overworld.8.16.0") + " pan cached=" + m.CachedZones.ContainsKey("Overworld.8.17.0"));
        if (z.ZoneID != "Overworld.7.8.0")
            Travel(7, 8);
        var registrar = z.GetReadOnlyEntities().First(e => e.BlueprintName == "GantryRegistrar");
        Near(registrar);
        string gid = "gantry.manifest";
        var concern = ConcernRegistry.Get(gid);
        Console.WriteLine("Gantry fork " + registrar.GetDisplayName() + "#" + registrar.ID + " " + loc(registrar) + " " + ConcernConversation.StateOf(concern, registrar, p) + " health=" + p.GetStatValue("Hitpoints") + " purse=" + TradeSystem.GetDrams(p) + " pack=" + Goods(p.GetPart<InventoryPart>().Objects));
        if (side == "decline")
            Check(ConcernConversation.Refuse(registrar, p, gid) == null, "decline both counts");
        else
        {
            Check(ConcernConversation.Accept(registrar, p, gid) == null, "accept actual sixth crate");
            var doc = z.GetReadOnlyEntities().First(e => e.GetPart<ReadableDocumentPart>()?.DocumentId == "gantry-manifest");
            Console.WriteLine("original posted roll " + doc.GetDisplayName() + "#" + doc.ID + " at " + loc(doc));
            if (side == "six")
            {
                Near(doc);
                Do(doc, a => a.Command == "ReadDocument", "read original manifest");
            }
            else
                Check(ConcernConversation.TakeOffer(registrar, p, "gantry.manifest|sign") == null, "countersign the Exchange five");
            StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);
            Near(registrar);
            Check(ConcernConversation.Report(registrar, p, gid) == null, "report count");
        }

        bool Flag(string condition) => m.SettlementManager.HasExistingCondition("Overworld.7.8.0", "Gantry." + condition);
        Console.WriteLine("aftermath six=" + Flag("ManifestEntered") + " five=" + Flag("ShortCountSigned") + " cash=" + TradeSystem.GetDrams(p));
        Travel(8, 16);
        ConcernWorld.OnZoneEntered(p, z);
        var seller = z.GetReadOnlyEntities().First(e => e.GetPart<RegionalRequestPart>()?.DefinitionId == "wellmeet-filters");
        Near(seller);
        var req = seller.GetPart<RegionalRequestPart>();
        var bag = p.GetPart<InventoryPart>();
        int Count(string bp) => TradeSystem.GetTraderStock(seller).Where(i => i.BlueprintName == bp).Sum(U);
        int Pile(string bp) => bag.Objects.Where(i => i.BlueprintName == bp).Sum(U);
        Console.WriteLine("Wellmeet seller " + seller.GetDisplayName() + "#" + seller.ID + " " + loc(seller) + " initial accepted=" + req.Accepted + " complete=" + req.Completed + " carried sand=" + Pile("SilverSand") + " stock=" + Count("SilverSand") + " news=" + PlaceConsequences.LineFor(z.ZoneID));
        Console.WriteLine("offered " + string.Join("; ", Rows(seller).Where(a => a.Command.StartsWith("RegionalRequest")).Select(a => a.Command + " / " + a.Display)));
        Check(req.TryAct(p, z, "accept"), "accept original job at Wellmeet");
        var instance = req.InstanceId;
        Travel(8, 17);
        var parcel = z.GetReadOnlyEntities().Single(e => e.ID == instance + ":source");
        var sourceZone = z;
        int stock = Count("SilverSand");
        Near(parcel);
        Check(parcel.GetPart<ContainerPart>() == null, "sealed sack has no separately lootable contents");
        var pos = z.GetEntityCell(parcel);
        Walk(pos.X, pos.Y, 0);
        Console.WriteLine("original parcel " + parcel.GetDisplayName() + "#" + parcel.ID + " bp=" + parcel.BlueprintName + " at " + loc(parcel) + " tags=" + string.Join(",", parcel.Tags.Keys));
        Console.WriteLine("check pickup " + bag.GetCarriedWeight() + "/" + bag.MaxWeight + " item " + InventoryPart.GetItemWeight(parcel) + " pickup " + new CavesOfOoo.Core.Inventory.Commands.PickupCommand(parcel).Validate(new CavesOfOoo.Core.Inventory.InventoryContext(p, z)).ErrorMessage + " owns " + bag.Objects.Contains(parcel) + " cell " + loc(p));
        if ((long)bag.GetCarriedWeight() + InventoryPart.GetItemWeight(parcel) > bag.MaxWeight)
        {
            Check(!InventorySystem.Pickup(p, parcel, z), "overweight pickup refused");
            var leave = bag.Objects.Where(i => i != parcel).OrderByDescending(InventoryPart.GetItemWeight).First();
            Console.WriteLine("make room by leaving " + leave.BlueprintName + "#" + leave.ID + " weight=" + InventoryPart.GetItemWeight(leave) + " in the pan");
            Check(InventorySystem.Drop(p, leave, z), "put down original gear");
        }

        Check(InventorySystem.Pickup(p, parcel, z), "pick up original sealed parcel");
        Travel(8, 16);
        Near(seller);
        int dr = TradeSystem.GetDrams(p), clay = Pile("FireClay");
        Check(req.TryAct(p, z, "deliver"), "deliver original parcel");
        Check(req.Completed && !bag.Objects.Contains(parcel) && Count("SilverSand") == stock + 2 && TradeSystem.GetDrams(p) == dr + 12 && Pile("FireClay") == clay + 1, "stock gained two sand, player gained 12dr and one fire clay");
        Console.WriteLine("handover " + seller.ID + " stock=" + Count("SilverSand") + " wallet=" + TradeSystem.GetDrams(p) + " fire clay=" + Pile("FireClay") + " map=" + atlas + " local=" + moves);
        var scales = z.GetReadOnlyEntities().Single(e => e.BlueprintName == "PanScales");
        Console.WriteLine("repair stock " + string.Join("; ", z.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>()).SelectMany(e => TradeSystem.GetTraderStock(e).Where(i => new[] { "SilverSand", "CoarseGrit", "IronSpikeComponent", "LeatherBindingComponent" }.Contains(i.BlueprintName)).Select(i => e.GetDisplayName() + "/" + i.BlueprintName + " x" + U(i) + " @" + TradeSystem.GetBuyPrice(i, TradeSystem.GetTradePerformance(p), e, 1) + " whole=" + TradeSystem.GetBuyPrice(i, TradeSystem.GetTradePerformance(p), e) + " tender=" + Tender.For(e)))));
        Near(scales);
        Console.WriteLine("repair rows " + string.Join("; ", Rows(scales).Where(a => a.Name.StartsWith("PlaceSite")).Select(a => a.Name + " " + a.DisabledReason + " " + a.Hint)));
        Near(seller);
        var deal = new BarterDeal(p, seller);
        int left = 2;
        foreach (var entry in TradeSystem.GetTraderStock(seller).Where(i => i.BlueprintName == "SilverSand"))
        {
            int take = Math.Min(left, U(entry));
            if (take > 0)
            {
                Check(deal.SetTake(entry, take), "choose " + take + " loose sand");
                left -= take;
            }
        }

        Console.WriteLine("repurchase tender=" + deal.Tender + " two sand ask=" + deal.TakeValue + " pack barter=" + string.Join(",", bag.Objects.Where(i => i.HasPart<CommercePart>()).Select(i => i.BlueprintName + "=" + TradeSystem.GetSellPrice(i, deal.Performance, seller, 1))));
        if (deal.Tender == TenderKind.Barter)
        {
            var alt = new BarterDeal(p, seller);
            foreach (var t in deal.Takes)
                alt.SetTake(t.Item, t.Count);
            foreach (var seed in bag.Objects.Where(i => i.BlueprintName is "CandyCarrotSeed" or "EmberwheatSeed"))
                alt.SetGive(seed, U(seed));
            Console.WriteLine("alternative seed-only offer value=" + alt.GiveValue + " for=" + alt.TakeValue + " accepted=" + (alt.Refusal() == null));
            var clayReward = bag.Objects.First(i => i.BlueprintName == "FireClay");
            Check(deal.SetGive(clayReward, 1), "offer wage clay as barter");
            if (deal.Refusal() != null)
            {
                var good = bag.Objects.Where(i => i != clayReward && i.HasPart<CommercePart>()).OrderBy(i => TradeSystem.GetSellPrice(i, deal.Performance, seller, 1)).First(i => TradeSystem.GetSellPrice(i, deal.Performance, seller, 1) >= -deal.Balance);
                Check(deal.SetGive(good, 1), "offer " + good.BlueprintName + " to settle remainder");
            }
        }

        int buyback = deal.DramsFromPlayer, prior = TradeSystem.GetDrams(p);
        Console.WriteLine("tendered value=" + deal.GiveValue + " for=" + deal.TakeValue + " tender=" + deal.Tender);
        Check(left == 0 && Barter.TryDeal(deal, out _) && Pile("SilverSand") == 2 && TradeSystem.GetDrams(p) == prior - buyback, "bought back exact two measures: " + buyback + " drams");
        Near(scales);
        var quotes = z.GetReadOnlyEntities().Where(owner => owner.HasPart<TraderPart>())
            .SelectMany(owner => TradeSystem.GetTraderStock(owner).Select(item => new {
                Owner = owner, Item = item, Price = TradeSystem.GetBuyPrice(item, deal.Performance, owner)
            })).ToList();
        Do(scales, a => a.Name == "PlaceSitePatch", "prop the actual scales with two bought sand");
        foreach (var quote in quotes)
        {
            int working = TradeSystem.GetBuyPrice(quote.Item, deal.Performance, quote.Owner);
            if (working != quote.Price)
                Console.WriteLine("changed actual quote " + quote.Owner.GetDisplayName() + " / " + quote.Item.BlueprintName
                    + "#" + quote.Item.ID + " x" + U(quote.Item) + " " + quote.Price + " -> " + working);
        }
        Console.WriteLine("after buyback + patch cash=" + TradeSystem.GetDrams(p) + " sand=" + Pile("SilverSand") + " stock=" + Count("SilverSand") + " local rate=" + PlaceConsequences.PriceModifier(seller));
        Travel(7, 8);
        Travel(8, 16);
        Check(req.Completed && !req.CanAct(p, z, "accept") && !req.CanAct(p, z, "deliver") && Count("SilverSand") == stock && sourceZone.GetEntityCell(parcel) == null, "on revisit shipment and earnings remain; cannot deliver twice");
    }
}
