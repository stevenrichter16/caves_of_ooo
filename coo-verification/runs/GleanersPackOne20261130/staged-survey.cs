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
}
