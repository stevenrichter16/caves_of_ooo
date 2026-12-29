using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexNozzleIgnitionAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/HearthNozzleIgnitionAudit20261201";
    const string Game = "d3c56928ecec4cd0a4532b3402867974";
    const string Original = Base + "/checkpoints/HearthNozzleIceCue20261127/Frozen2760/" + Game;

    public static void BuildAndPrepare()
    {
        if (!Application.isBatchMode || Application.dataPath != Base + "/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var state = SaveGameService.LoadState(Path.Combine(Original, "Quick.sav.gz"), factory);
        var player = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        var at = zone.GetEntityCell(player);
        var nozzle = player.GetPart<InventoryPart>().Objects.Single(item => item.ID == "2732" && item.BlueprintName == "HearthNozzle");
        var hearth = zone.GetReadOnlyEntities().Single(item => item.ID == "2147" && item.BlueprintName == "CampHearth");
        var fuel = hearth.GetPart<FuelPart>();
        if (state.TurnManager.TickCount != 2760 || at.X != 41 || at.Y != 9 || fuel.FuelMass != 9.25f)
            throw new InvalidOperationException("The retained nozzle checkpoint differs from its receipt.");
        var oil = factory.CreateEntity("LampOil");
        if (oil.GetPart<StackerPart>()?.StackCount != 1 || !zone.AddEntity(oil, at.X, at.Y))
            throw new InvalidOperationException("Could not place the single private oil measure.");
        string folder = Path.Combine(Run, "oil-on-ground", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "fixture-ids.json"), JsonConvert.SerializeObject(new { source = Original,
            tick = state.TurnManager.TickCount, player = player.ID, oil = oil.ID, nozzle = nozzle.ID, hearth = hearth.ID, fuel = fuel.FuelMass,
            placement = new[] { at.X, at.Y } }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }
}
