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

    public static void Verify()
    {
        var factory = Factory();
        var labels = new[] { "earned", "fixture", "baseline-arrival", "old-near", "packed", "stowed", "booked", "carrying",
            "continued", "paid", "at-well", "released", "repaired", "well-continued", "drank" };
        var states = labels.Select(label =>
        {
            var game = SaveGameService.LoadState(Path.Combine(Slot(label), "Quick.sav.gz"), factory);
            var zone = game.ZoneManager.ActiveZone;
            var glade = game.ZoneManager.CachedZones[GleanersDistrict.SurfaceID];
            var marker = glade.GetReadOnlyEntities().Single(e => e.ID == "2696");
            var order = marker.GetPart<GleanersClayBuyerPart>();
            var well = glade.GetReadOnlyEntities().Single(e => e.ID == "2689");
            var pack = game.Player.GetPart<InventoryPart>();
            var publicParcel = glade.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == "LiningClayParcel"
                && glade.GetEntityPosition(e) == glade.GetEntityPosition(marker));
            var inputs = pack.Objects.Where(e => e.BlueprintName is "FireClay" or "PreparedLiningClay");
            var delivery = order?.Box.GetPart<ContainerPart>().Contents;
            var remainder = glade.GetReadOnlyEntities().Concat(publicParcel?.GetPart<ContainerPart>().Contents ?? new System.Collections.Generic.List<Entity>())
                .Where(e => e.ID == "11850").Select(e => new { e.ID, holder = e.GetPart<PhysicsPart>().InInventory?.ID,
                    count = e.GetPart<StackerPart>().StackCount }).ToArray();
            var grit = game.ZoneManager.CachedZones["Overworld.2.5.0"].GetReadOnlyEntities().Single(e => e.ID == "9286")
                .GetPart<ContainerPart>().Contents.Single(e => e.ID == "11852");
            return new { label, tick = game.TurnManager.TickCount, zone = zone.ZoneID, at = zone.GetEntityPosition(game.Player).ToString(),
                purse = TradeSystem.GetDrams(game.Player), grit = grit.ID, hp = game.Player.GetStatValue("Hitpoints"),
                income = order?.Payout, held = order?.Escrow, budget = order?.Budget, phase = order?.Phase.ToString(), id = order?.OrderID,
                buyerAt = order != null ? glade.GetEntityPosition(order.Buyer).ToString() : null,
                goods = order?.Box.ID, holder = order?.Box.GetPart<PhysicsPart>().InInventory?.ID, sold = order?.Cargo?.ID,
                approved = order?.Stock?.ID, wellReady = well.GetPart<WellPart>().IsUsable,
                pack = inputs.Select(e => new {e.ID,e.BlueprintName,count = e.GetPart<StackerPart>().StackCount}).ToArray(),
                loaded = delivery?.Select(e => new {e.ID,e.BlueprintName,count = e.GetPart<StackerPart>().StackCount,
                    holder = e.GetPart<PhysicsPart>().InInventory?.ID, mark = e.GetPart<LocalPorterReservationPart>()?.OrderID}).ToArray(),
                remainder };
        }).ToArray();
        File.WriteAllText(Path.Combine(Work,"save-graph.json"),JsonConvert.SerializeObject(states, Formatting.Indented));
    }
}
