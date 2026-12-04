using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Concerns;
using CavesOfOoo.Storylets;

partial class Survey
{
    static void Run(string approach)
    {
        var baseDir = root + "Assets/Resources/Content/";
        ConversationActions.Factory = factory;
        ConversationLoader.LoadAll();
        foreach (var f in Directory.GetFiles(baseDir + "Conversations", "*.json"))
            ConversationLoader.LoadFromJson(File.ReadAllText(f), f);
        foreach (var f in Directory.GetFiles(baseDir + "Data/Concerns", "*.json"))
            ConcernRegistry.LoadFromJson(File.ReadAllText(f), f);
        PlaceConditionCatalog.LoadFromJson(File.ReadAllText(baseDir + "Data/PlaceConditions.json"));
        if (z.ZoneID != "Overworld.10.10.0")
            Travel(10, 10);
        var folks = z.GetReadOnlyEntities();
        Console.WriteLine("SILL " + string.Join("; ", folks.Where(e => e.HasPart<ConversationPart>()).Select(e => e.BlueprintName + "#" + e.ID + loc(e))));
        Console.WriteLine("STOCK " + string.Join("; ", folks.Where(e => e.HasPart<ContainerPart>()).Select(e => e.BlueprintName + "#" + e.ID + loc(e) + "=" + Goods(e.GetPart<ContainerPart>().Contents))));
        var keeper = folks.First(e => e.BlueprintName == "WellKeeper");
        var elder = folks.First(e => e.BlueprintName == "Elder" && e.ID == "10009");
        string id = "sill.well";
        var c = ConcernRegistry.Get(id);
        Console.WriteLine("initial " + ConcernConversation.StateOf(c, keeper, p) + " " + m.SettlementManager.GetSite(z.ZoneID, "MainWell").Stage + " pack=" + Goods(p.GetPart<InventoryPart>().Objects));
        Near(keeper);
        Talk(keeper);
        foreach (var x in ConversationManager.VisibleChoices)
            Console.WriteLine("keeper " + x.Text + "|" + x.Target);
        ConversationManager.EndConversation();
        if (approach == "decline")
            Check(ConcernConversation.Refuse(keeper, p, id) == null, "refused well");
        else
        {
            Check(ConcernConversation.Accept(keeper, p, id) == null, "accepted well");
            if (approach == "hand")
            {
                Near(elder);
                Talk(elder);
                Want("WellTrouble");
                Want("GiveManual");
                Want("Start");
                ConversationManager.EndConversation();
                Near(keeper);
                Talk(keeper);
                Want("Fouled");
                Want("AfterRepair");
                ConversationManager.EndConversation();
            }
            else
            {
                var chest = folks.First(e => e.GetPart<ContainerPart>()?.Contents.Any(i => i.BlueprintName == "KindleRiteGrimoire") == true);
                Near(chest);
                var trader = folks.Where(e => e.HasPart<TraderPart>() && e.HasPart<ConversationPart>()).OrderBy(e => SpatialQuery.Distance(z, p, e)).First();
                foreach (var item in chest.GetPart<ContainerPart>().Contents.Where(i => i.BlueprintName.Contains("Grimoire")).ToArray())
                {
                    Near(chest);
                    Check(InventorySystem.TakeFromContainer(p, chest, item), "withdraw " + item.BlueprintName + "#" + item.ID);
                    Near(trader);
                    int before = TradeSystem.GetDrams(p);
                    Check(TradeSystem.SellToTrader(p, trader, item, out var reason), "sell at " + trader.GetDisplayName() + " " + reason);
                    Console.WriteLine("sale=" + (TradeSystem.GetDrams(p) - before));
                }

                Near(keeper);
                Check(ConcernConversation.TakeOffer(keeper, p, "sill.well|contract") == null, "pay sixty for mason");
            }

            StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);
            Check(ConcernConversation.Report(keeper, p, id) == null, "report well");
        }

        string sill = z.ZoneID;
        void Well(string stage)
        {
            var state = m.SettlementManager.GetSite(sill, "MainWell");
            Console.WriteLine(stage + " well=" + state.Stage + "/" + state.ResolvedByMethod + " wallet=" + TradeSystem.GetDrams(p) + " waterPriceFactor=" + PlaceConsequences.PriceModifier(keeper) + " factor=" + m.CachedZones[sill].GetReadOnlyEntities().Count(e => e.BlueprintName == "ConcordFactor") + " skins=" + Goods(TradeSystem.GetTraderStock(keeper).Where(i => i.BlueprintName == "Waterskin")));
        }

        PlaceConsequences.OnZoneEntered(p, z, true);
        Well("after choice");
        Travel(7, 8);
        ClockEnter();
        var registrar = z.GetReadOnlyEntities().First(e => e.BlueprintName == "GantryRegistrar");
        Near(registrar);
        string gid = "gantry.manifest";
        Console.WriteLine("Gantry news " + PlaceConsequences.LineFor(z.ZoneID) + " manifest=" + ConcernConversation.StateOf(ConcernRegistry.Get(gid), registrar, p));
        Check(ConcernConversation.Accept(registrar, p, gid) == null, "accept sixth crate");
        Check(ConcernConversation.TakeOffer(registrar, p, "gantry.manifest|sign") == null, "countersign published five in person");
        StoryletPart.Current.OnTickEnd(NarrativeStatePart.Current);
        Check(ConcernConversation.Report(registrar, p, gid) == null, "report at Gantry");
        Console.WriteLine("Gantry short-count signed=" + m.SettlementManager.HasExistingCondition(z.ZoneID, "Gantry.ShortCountSigned") + " price=" + PlaceConsequences.PriceModifier(registrar) + " cash=" + TradeSystem.GetDrams(p));
        Travel(10, 10);
        ClockEnter();
        Well("return to Sill");
        Console.WriteLine("route moves=" + moves + " atlas=" + atlas + " final position=" + loc(p));
    }

    static void ClockEnter()
    {
        PlaceConsequences.OnZoneEntered(p, z, true);
    }

    static void Talk(Entity e)
    {
        Check(ConversationManager.StartConversation(e, p), "talk " + e.ID);
    }

    static void Want(string target)
    {
        var rows = ConversationManager.VisibleChoices;
        int i = Enumerable.Range(0, rows.Count).FirstOrDefault(i => rows[i].Target == target, -1);
        if (i < 0)
            throw new Exception("missing " + target + " in " + ConversationManager.CurrentNode.ID + " menu=" + string.Join(";", rows.Select(r => r.Text + "/" + r.Target)));
        Console.WriteLine("select " + rows[i].Text);
        Check(ConversationManager.SelectChoice(i), "selected " + target);
    }
}
