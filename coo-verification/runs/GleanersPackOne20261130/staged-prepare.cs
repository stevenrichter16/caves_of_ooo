using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;
internal static class CodexGleanersPackOneAudit
{
    const string Work = "/Users/steven/coo-verification/runs/GleanersPackOne20261130";
    internal const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    static string Slot(string label) => Path.Combine(Work, label, Game);
    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }
    public static void Survey()
    {
        var factory = Factory();
        var game = SaveGameService.LoadState(Path.Combine(Slot("earned"),"Quick.sav.gz"),factory);
        var zone = game.ZoneManager.ActiveZone;
        var pack = game.Player.GetPart<InventoryPart>();
        var clay = pack.Objects.Single(x => x.ID == "11850" && x.BlueprintName == "FireClay");
        if (clay.GetPart<StackerPart>()?.StackCount != 2) throw new InvalidOperationException("The ordinary screened lot is missing.");
        game.ZoneManager.CachedZones.TryGetValue(GleanersDistrict.SurfaceID, out var glade);
        var sites = glade?.GetReadOnlyEntities().Where(e => e.BlueprintName is "GleanersLoadingMarker" or "RepairLinedWell"
            || e.HasPart<GleanersClayBuyerPart>()).Select(e => new { e.ID, e.BlueprintName,
                at = glade.GetEntityPosition(e).ToString(), water = e.GetPart<WellPart>()?.IsUsable,
                buyer = e.GetPart<GleanersClayBuyerPart>()?.Phase.ToString() }).ToArray();
        File.WriteAllText(Path.Combine(Work,"survey.json"),JsonConvert.SerializeObject(new {
            player = game.Player.ID, zone = zone.ZoneID, at = zone.GetEntityPosition(game.Player).ToString(), tick = game.TurnManager.TickCount,
            funds = TradeSystem.GetDrams(game.Player), clay = clay.ID, count = clay.GetPart<StackerPart>().StackCount, gladeCached = glade != null, sites,
            other = pack.Objects.Select(e => new {e.ID,e.BlueprintName}).ToArray()
        }, Formatting.Indented));
    }

    public static void Prepare()
    {
        var factory = Factory();
        var game = SaveGameService.LoadState(Path.Combine(Slot("earned"),"Quick.sav.gz"), factory);
        var glade = game.ZoneManager.CachedZones[GleanersDistrict.SurfaceID];
        var installer = typeof(Zone).Assembly.GetType("CavesOfOoo.Core.GleanersBuyerSite")
            .GetMethod("TryInstall", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        if (!(bool)installer.Invoke(null, new object[] { glade, factory }))
            throw new InvalidOperationException("The ordinary steward install refused the saved glade");
        var marker = glade.GetReadOnlyEntities().Single(e => e.BlueprintName == "GleanersLoadingMarker");
        var order = marker.GetPart<GleanersClayBuyerPart>();
        var clay = game.Player.GetPart<InventoryPart>().Objects.Single(x => x.ID == "11850" && x.BlueprintName == "FireClay");
        if (clay.GetPart<StackerPart>()?.StackCount != 2 || order is null || order.Budget != 16 || order.Escrow != 0)
            throw new InvalidOperationException("Unexpected starting lot or buyer");
        Directory.CreateDirectory(Slot("fixture"));
        File.Copy(Path.Combine(Slot("earned"),"Quick.json"), Path.Combine(Slot("fixture"),"Quick.json"));
        using (var file = File.Create(Path.Combine(Slot("fixture"),"Quick.sav.gz")))
        using (var zip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(zip));

        File.WriteAllText(Path.Combine(Work,"fixture-setup.json"), JsonConvert.SerializeObject(new {
            stash = glade.GetEntityPosition(order.Box).ToString(), post = marker.ID, box = order.Box.ID, buyer = order.Buyer.ID, well = order.Well.ID,
            clay = clay.ID, count = clay.GetPart<StackerPart>().StackCount, stock = order.Stock.ID, budget = order.Budget
        }, Formatting.Indented));
    }
}
